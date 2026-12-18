#!/usr/bin/env python3
"""Drafting board for the picker (picker.py): rounds of drafts per item, then finishing and installing the picks.

    python3 Tools/Art/board.py draft Tools/Art/specs/hubris/zeus.json   # draft every round that isn't full yet
    python3 Tools/Art/board.py finish [--install]                       # finish locked picks (and copy into Assets)
    python3 Tools/Art/board.py status                                   # what's locked, flagged, waiting

A board spec is {"group": "...", "defaults": {...}, "items": [...]}. Each item:
    name      class name (the file the game loads: Images/<install>/<name>.png)
    title     shown in the picker;  text: the card text;  current: the art it shows now (repo path)
    kind      hecatomb_art kind (card, god, event, particle);  install: Assets/Resources/Images subfolder
    subject, tags, guidance, impasto, static, guard, eyes, init, size: as in hecatomb_art batch specs
    rounds    optional redrafts: [{"note": "your note", "subject": "...", ...overrides}], round 2 onwards
Round k uses seeds k*1000+1 .. k*1000+count, so rerunning skips what's already drawn.
"""
import argparse
import datetime
import json
import os
import shutil
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hecatomb_art as ha  # noqa: E402

ROOT = os.path.join(ha.REPO, "Claude", "Art", "hubris")
IMAGES = os.path.join(ha.REPO, "Assets", "Resources", "Images")
JOB_KEYS = ("kind", "subject", "tags", "static", "guard", "eyes", "guidance", "impasto", "size", "t5", "clip_l",
            "init", "denoise")


def load(path, default):
    return ha.json.load(open(path)) if os.path.exists(path) else default


def save(path, data):
    tmp = path + ".tmp"
    with open(tmp, "w") as f:
        json.dump(data, f, indent=1)
    os.replace(tmp, path)


def rounds_of(item, defaults):
    base = dict(defaults, **{k: v for k, v in item.items() if k != "rounds"})
    out = [dict(base, round=1, note="")]
    for i, r in enumerate(item.get("rounds", [])):
        out.append(dict(out[-1], **r, round=i + 2))
        out[-1].setdefault("note", "")
    return out


def register(spec):
    """Merge the spec's items into _items.json (the picker's list), keeping the order items were first added."""
    path = os.path.join(ROOT, "_items.json")
    board = load(path, {"items": []})
    known = {it["name"]: i for i, it in enumerate(board["items"])}
    d = spec.get("defaults", {})
    for item in spec["items"]:
        rs = rounds_of(item, d)
        entry = {"name": item["name"], "title": item.get("title", item["name"]), "group": spec.get("group", ""),
                 "kind": item.get("kind", d.get("kind", "card")), "text": item.get("text", ""),
                 "current": item.get("current"), "install": item.get("install", d.get("install")),
                 "aspect": item.get("aspect", d.get("aspect")),
                 "rounds": [{"round": r["round"], "subject": r["subject"], "note": r["note"]} for r in rs]}
        if item["name"] in known:
            board["items"][known[item["name"]]] = entry
        else:
            board["items"].append(entry)
    save(path, board)


def cmd_draft(args):
    st = ha.load_styles()
    os.makedirs(ROOT, exist_ok=True)
    specs = [json.load(open(p)) for p in args.specs]
    for spec in specs:
        register(spec)
    url = ha.preflight(args)
    for spec in specs:
        d = spec.get("defaults", {})
        for item in spec["items"]:
            if args.only and item["name"] not in args.only:
                continue
            for r in rounds_of(item, d):
                run = "hubris/%s/r%d" % (item["name"], r["round"])
                job = ha.build_job(st, r.get("kind", "card"), r["subject"], r.get("tags", ""), r.get("static"),
                                   guard=r.get("guard"), eyes=r.get("eyes"), guidance=r.get("guidance"),
                                   impasto=r.get("impasto"), size=r.get("size"), t5=r.get("t5"),
                                   clip_l=r.get("clip_l"), init=r.get("init"), denoise=r.get("denoise"))
                job["steps"], job["unet"], job["cache"] = ha.DRAFT["steps"], ha.DRAFT["unet"], None
                n = r.get("count", args.count)
                seeds = [r["round"] * 1000 + i for i in range(1, n + 1)]
                print("== %s round %d" % (item["name"], r["round"]), flush=True)
                ha.generate(url, st, job, item["name"] + "_draft", seeds, run, 1, args.dry_run)


def cmd_finish(args):
    st = ha.load_styles()
    board = load(os.path.join(ROOT, "_items.json"), {"items": []})
    picks = load(os.path.join(ROOT, "_picks.json"), {})
    url = None
    for it in board["items"]:
        p = picks.get(it["name"])
        if not p or p.get("status") != "locked" or not p.get("pick"):
            continue
        src = os.path.join(ha.REPO, p["pick"])
        final = os.path.join(ROOT, it["name"], "final.png")
        stamp = os.path.join(ROOT, it["name"], "final.from")
        if os.path.exists(final) and open(stamp).read().strip() == p["pick"]:
            done = True
        else:
            url = url or ha.preflight(args)
            d = json.load(open(os.path.splitext(src)[0] + ".json"))
            job = {k: d[k] for k in ("kind", "t5", "clip_l", "guidance", "impasto", "size", "subject", "tags",
                                     "static", "guard", "unet") if k in d}
            job.update(init_kind=src, denoise=args.denoise, cache=None,
                       steps=max(4, round(st["model"]["steps"] * args.denoise)))
            made = ha.generate(url, st, job, "final", [d["seed"]], "hubris/%s" % it["name"], 1, args.dry_run)
            if args.dry_run:
                continue
            shutil.copyfile(made[0], final)
            open(stamp, "w").write(p["pick"])
            done = True
        if done and args.install and it.get("install"):
            dest = os.path.join(IMAGES, it["install"], it["name"] + ".png")
            if not os.path.exists(dest) or open(dest, "rb").read() != open(final, "rb").read():
                shutil.copyfile(final, dest)
                print("installed %s" % os.path.relpath(dest, ha.REPO), flush=True)


def cmd_status(args):
    board = load(os.path.join(ROOT, "_items.json"), {"items": []})
    picks = load(os.path.join(ROOT, "_picks.json"), {})
    for it in board["items"]:
        p = picks.get(it["name"]) or {}
        last = len(it.get("rounds", []))
        st = p.get("status") or "waiting"
        if st == "redraft" and p.get("round", 0) < last:
            st = "redrafted (round %d)" % last
        fin = "final" if os.path.exists(os.path.join(ROOT, it["name"], "final.png")) else ""
        print("%-22s %-26s %-6s %s" % (it["name"], st, fin, (p.get("note") or "")[:90]))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("draft")
    p.add_argument("specs", nargs="+")
    p.add_argument("--count", type=int, default=8)
    p.add_argument("--only", nargs="*", help="item names to draft (default: all)")
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_draft)
    p = sub.add_parser("finish")
    p.add_argument("--install", action="store_true", help="copy finished picks into Assets/Resources/Images")
    p.add_argument("--denoise", type=float, default=0.55)
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_finish)
    p = sub.add_parser("status")
    p.set_defaults(func=cmd_status)
    a = ap.parse_args()
    a.func(a)


if __name__ == "__main__":
    main()
