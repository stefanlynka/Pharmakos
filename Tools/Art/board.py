#!/usr/bin/env python3
"""Drafting board for the picker (Claude/Tools/picker.py): rounds of drafts per item, then finishing and installing the picks.

    python3 Tools/Art/board.py draft Tools/Art/specs/hubris/zeus.json   # draft every round that isn't full yet
    python3 Tools/Art/board.py finish [--install] [--only A B]          # finish locked picks (and copy into Assets)
    python3 Tools/Art/board.py status                                   # what's locked, flagged, waiting

A board spec is {"group": "...", "defaults": {...}, "items": [...]}. Each item:
    name      class name (the file the game loads: Images/<install>/<name>.png)
    title     shown in the picker;  text: the card text;  current: the art it shows now (repo path)
    kind      hecatomb_art kind (card, god, event, particle);  install: Assets/Resources/Images subfolder
    subject, tags, guidance, impasto, static, guard, eyes, init, size: as in hecatomb_art batch specs
    rounds    optional redrafts: [{"note": "your note", "subject": "...", ...overrides}], round 2 onwards
    variants  optional: [{...overrides}, ...]; the round's seeds take them in turn (two prompt angles, or two denoise
              levels on an init, in one round of drafts)
Round k uses seeds k*1000+1 .. k*1000+count, so rerunning skips what's already drawn.
--root picks the board folder (default Claude/Art/hubris), e.g. --root Claude/Art/restyle for a separate job.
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
RUN = "hubris"  # ROOT relative to Claude/Art, where hecatomb_art writes runs
IMAGES = os.path.join(ha.REPO, "Assets", "Resources", "Images")
FRAME = os.path.join(IMAGES, "Icons", "Rituals", "RitualFrame.png")
DISC = (174.0, 174.0, 143.0)  # centre x, y and radius of the frame's marble disc


def birefnet_mask(url, raw_path):
    """The object's mask from ComfyUI's BiRefNet background remover (white = object): it drops the soft shadows,
    paper tones and halos a white-key cut leaves, and keeps white parts of the object."""
    import io
    from PIL import Image
    name = ha.upload(url, raw_path)
    g = {
        "load": {"class_type": "LoadImage", "inputs": {"image": name}},
        "model": {"class_type": "LoadBackgroundRemovalModel", "inputs": {"bg_removal_name": "birefnet.safetensors"}},
        "rm": {"class_type": "RemoveBackground", "inputs": {"image": ["load", 0], "bg_removal_model": ["model", 0]}},
        "img": {"class_type": "MaskToImage", "inputs": {"mask": ["rm", 0]}},
        "save": {"class_type": "SaveImage", "inputs": {"images": ["img", 0], "filename_prefix": "Hecatomb_Claude/masks/m"}},
    }
    data, _ = ha.run_graph(url, g, "save", timeout=300)
    return Image.open(io.BytesIO(data)).convert("L")


def frame_icon(raw_path, out_path, url=None):
    """Cut the object out of its background and set it on the marble disc of the icon frame, as the shipped icons are.
    With a ComfyUI url the cut is BiRefNet's mask (clean edges, no shadow); without one, the old white key (only the
    white touching the edges, so white parts of the object stay), which leaves shadows and paper tones behind."""
    from PIL import Image, ImageChops, ImageDraw, ImageFilter
    raw = Image.open(raw_path).convert("RGB")
    w, h = raw.size
    if url:
        mask = birefnet_mask(url, raw_path).resize(raw.size)
        # Firm up the soft mask (no ghostly fringe of background), eat the 1-2 px halo, then soften the edge.
        alpha = mask.point(lambda v: 0 if v < 64 else 255 if v > 192 else (v - 64) * 2)
        alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    else:
        key = (255, 0, 255)
        flood = raw.copy()
        for xy in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1), (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2)):
            if min(flood.getpixel(xy)) > 200:
                ImageDraw.floodfill(flood, xy, key, thresh=40)
        diff = ImageChops.difference(flood, Image.new("RGB", flood.size, key)).convert("L")
        alpha = diff.point(lambda v: 0 if v < 8 else 255).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1))
    obj = raw.convert("RGBA")
    obj.putalpha(alpha)
    box = alpha.getbbox() or (0, 0, w, h)
    obj = obj.crop(box)
    frame = Image.open(FRAME).convert("RGBA")
    cx, cy, r = DISC
    side = r * 1.5  # the object's longer side, as on the shipped icons
    scale = side / max(obj.size)
    obj = obj.resize((max(1, round(obj.width * scale)), max(1, round(obj.height * scale))), Image.LANCZOS)
    frame.alpha_composite(obj, (round(cx - obj.width / 2), round(cy - obj.height / 2)))
    frame.save(out_path)


def colour_match(img_path, ref_path, out_path):
    """Match a finished image's colour statistics (mean and spread of L, a, b) to the draft it was repainted from.
    The 0.55 finish makes picks warmer, sharper and more saturated; Stefan picked 0.55 + this (18 Dec). Pure PIL:
    split() gives a and b offset by 128 (neutral = 128), so every band is measured and mapped the same way. (numpy's
    view of a LAB image shows them as signed bytes instead; don't mix the two.)"""
    from PIL import Image, ImageCms, ImageStat
    srgb, lab = ImageCms.createProfile("sRGB"), ImageCms.createProfile("LAB")
    to_lab = ImageCms.buildTransformFromOpenProfiles(srgb, lab, "RGB", "LAB")
    to_rgb = ImageCms.buildTransformFromOpenProfiles(lab, srgb, "LAB", "RGB")
    img = Image.open(img_path).convert("RGB")
    ref = Image.open(ref_path).convert("RGB").resize(img.size)
    bands, rbands = list(ImageCms.applyTransform(img, to_lab).split()), list(ImageCms.applyTransform(ref, to_lab).split())
    out = []
    for b, r in zip(bands, rbands):
        bs, rs = ImageStat.Stat(b), ImageStat.Stat(r)
        k = rs.stddev[0] / (bs.stddev[0] or 1)
        b = b.point(lambda v: max(0, min(255, round((v - bs.mean[0]) * k + rs.mean[0]))))
        out.append(b)
    ImageCms.applyTransform(Image.merge("LAB", out), to_rgb).save(out_path)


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
        prev = dict(out[-1])
        if "subject" in r and "t5" not in r:
            prev.pop("t5", None)  # a full t5 prompt overrides the subject: a round with a new subject must not inherit one
        if "subject" in r and "variants" not in r:
            prev.pop("variants", None)  # nor the last round's variants, whose subjects and inits would override it
        out.append(dict(prev, **r, round=i + 2))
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
        entry = {"name": item["name"], "title": item.get("title", item["name"]), "group": item.get("group", spec.get("group", "")),
                 "kind": item.get("kind", d.get("kind", "card")), "text": item.get("text", ""),
                 "current": item.get("current"), "install": item.get("install", d.get("install")),
                 "aspect": item.get("aspect", d.get("aspect")),
                 "rounds": [{"round": r["round"], "note": r["note"],
                             "subject": " | ".join(dict(r, **v)["subject"] for v in r.get("variants") or [{}])} for r in rs]}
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
                if args.rounds and r["round"] not in args.rounds:
                    continue
                run = "%s/%s/r%d" % (RUN, item["name"], r["round"])
                n = r.get("count", args.count)
                seeds = [r["round"] * 1000 + i for i in range(1, n + 1)]
                print("== %s round %d" % (item["name"], r["round"]), flush=True)
                icon = r.get("kind") == "icon"
                variants = r.get("variants") or [{}]
                made = []
                for vi, v in enumerate(variants):
                    rv = dict(r, **v)
                    job = ha.build_job(st, rv.get("kind", "card"), rv["subject"], rv.get("tags", ""), rv.get("static"),
                                       guard=rv.get("guard"), eyes=rv.get("eyes"), guidance=rv.get("guidance"),
                                       impasto=rv.get("impasto"), size=rv.get("size"), t5=rv.get("t5"),
                                       clip_l=rv.get("clip_l"), init=rv.get("init"), denoise=rv.get("denoise"))
                    if not rv.get("full"):  # "full": true renders at full quality (no finish repaint needed afterwards)
                        job["steps"], job["unet"], job["cache"] = ha.DRAFT["steps"], ha.DRAFT["unet"], None
                    vs = seeds[vi::len(variants)]
                    made += ha.generate(url, st, job, item["name"] + "_draft", vs, run + ("/raw" if icon else ""), 1,
                                        args.dry_run) or []
                for m in (made if r.get("full") and not args.dry_run else []):
                    side = os.path.splitext(m)[0] + ".json"
                    meta = json.load(open(side))
                    if not meta.get("finished"):
                        json.dump(dict(meta, finished=True, note="full-quality render (spec round 'full'): installed as it is"),
                                  open(side, "w"), indent=1)
                for m in (made if icon and not args.dry_run else []):
                    out = os.path.join(ROOT, item["name"], "r%d" % r["round"], os.path.basename(m))
                    if not os.path.exists(out):
                        frame_icon(m, out, url)
                        shutil.copyfile(os.path.splitext(m)[0] + ".json", os.path.splitext(out)[0] + ".json")


def lift(src, dst, amount):
    """Slide a card painting up by this share of its height, so its subject lands in the strip a card with text shows
    (14% to 55% from the top). What's under the subject is stretched down to fill the bottom, which the text covers."""
    if not amount:
        shutil.copyfile(src, dst)
        return
    from PIL import Image
    im = Image.open(src).convert("RGB")
    w, h = im.size
    keep = 0.6  # of the result: the strip and a margin, moved without stretching
    top, cut = round(amount * h), round((amount + keep) * h)
    out = im.resize((w, h - round(keep * h)), Image.LANCZOS, box=(0, cut, w, h))
    full = Image.new("RGB", (w, h))
    full.paste(im.crop((0, top, w, cut)), (0, 0))
    full.paste(out, (0, cut - top))
    full.save(dst)


def cmd_finish(args):
    st = ha.load_styles()
    board = load(os.path.join(ROOT, "_items.json"), {"items": []})
    picks = load(os.path.join(ROOT, "_picks.json"), {})
    url = None
    for it in board["items"]:
        p = picks.get(it["name"])
        if not p or p.get("status") != "locked" or not p.get("pick"):
            continue
        if args.only and it["name"] not in args.only:
            continue
        src = os.path.join(ha.REPO, p["pick"])
        icon = it.get("kind") == "icon"
        picked_finished = json.load(open(os.path.splitext(src)[0] + ".json")).get("finished")
        if icon and not picked_finished:  # icons are picked framed; the repaint works on the raw painting and is framed again
            src = os.path.join(os.path.dirname(src), "raw", os.path.basename(src))
        final = os.path.join(ROOT, it["name"], "final.png")
        stamp = os.path.join(ROOT, it["name"], "final.from")
        if os.path.exists(final) and os.path.exists(stamp) and open(stamp).read().strip() == p["pick"]:
            done = True
        else:
            d = json.load(open(os.path.splitext(src)[0] + ".json"))
            if d.get("finished"):  # already full quality (a hand fix, like a painted-in eye): install as it is
                shutil.copyfile(src, final)
                open(stamp, "w").write(p["pick"])
                done = True
                job = None
            else:
                url = url or ha.preflight(args)  # only a repaint needs ComfyUI
                job = {k: d[k] for k in ("kind", "t5", "clip_l", "guidance", "impasto", "size", "subject", "tags",
                                         "static", "guard", "unet") if k in d}
            if job is not None:
                denoise = 0.2 if args.matte else args.denoise
                job.update(init_kind=src, denoise=denoise, cache=None,
                           steps=max(4, round(st["model"]["steps"] * denoise)))
                made = ha.generate(url, st, job, "final", [d["seed"]], "%s/%s" % (RUN, it["name"]), 1, args.dry_run)
                if args.dry_run:
                    continue
                painted = made[0]
                if not args.no_colour_match:
                    painted = os.path.splitext(made[0])[0] + "_matched.png"
                    colour_match(made[0], src, painted)
                if args.matte:
                    from matte import matte
                    soft = os.path.splitext(made[0])[0] + "_matte.png"
                    matte(src, painted, soft)
                    painted = soft
                if icon:
                    frame_icon(painted, final, url)
                else:
                    lift(painted, final, it.get("lift", 0))
                open(stamp, "w").write(p["pick"])
                done = True
        if done and args.install and it.get("install"):
            # the game's lookup: cards and rituals by class name, trinket icons by class name minus "Trinket"
            stem = it["name"][:-len("Trinket")] if it["install"] == "Icons/Trinkets" and it["name"].endswith("Trinket") else it["name"]
            dest = os.path.join(IMAGES, it["install"], stem + ".png")
            jpg = next((os.path.join(IMAGES, it["install"], stem + e) for e in (".jpg", ".jpeg")
                        if os.path.exists(os.path.join(IMAGES, it["install"], stem + e))), None)
            if not os.path.exists(dest) and jpg:
                # older art is a .jpg: overwrite it in place (a .png beside it would give Resources two assets with
                # one name; the .jpg keeps its .meta, so its GUID and import settings stay)
                done_jpg = os.path.join(ROOT, it["name"], "installed.from")  # a re-encoded .jpg never matches final.png's bytes
                if not os.path.exists(done_jpg) or open(done_jpg).read().strip() != p["pick"]:
                    from PIL import Image
                    Image.open(final).convert("RGB").save(jpg, quality=95, subsampling=0)
                    open(done_jpg, "w").write(p["pick"])
                    print("installed %s" % os.path.relpath(jpg, ha.REPO), flush=True)
            elif not os.path.exists(dest) or open(dest, "rb").read() != open(final, "rb").read():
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
    p.add_argument("--rounds", nargs="*", type=int, help="round numbers to draft (default: every round)")
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_draft)
    p = sub.add_parser("finish")
    p.add_argument("--install", action="store_true", help="copy finished picks into Assets/Resources/Images")
    p.add_argument("--denoise", type=float, default=0.55)
    p.add_argument("--matte", action="store_true", help="keep the draft's soft paint, with a little of a light repaint (matte.py)")
    p.add_argument("--only", nargs="*", help="item names to finish (default: every locked pick)")
    p.add_argument("--no-colour-match", action="store_true", help="keep the repaint's own colours (default: match them to the draft)")
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_finish)
    p = sub.add_parser("status")
    p.set_defaults(func=cmd_status)
    for sp in sub.choices.values():
        sp.add_argument("--root", help="board folder (default Claude/Art/hubris)")
    a = ap.parse_args()
    if a.root:
        global ROOT, RUN
        ROOT = os.path.abspath(a.root)
        RUN = os.path.relpath(ROOT, os.path.join(ha.REPO, "Claude", "Art"))
    a.func(a)


if __name__ == "__main__":
    main()
