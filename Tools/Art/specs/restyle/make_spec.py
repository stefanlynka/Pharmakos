#!/usr/bin/env python3
"""Builds a restyle board spec from a prompts file: fills in each card's title, text and current art from
Docs/Design/Catalogue.md and Assets/Resources/Images/Cards, so the prompts file holds only the art direction.

    python3 Tools/Art/specs/restyle/make_spec.py Tools/Art/specs/restyle/batch1_prompts.json > Tools/Art/specs/restyle/batch1.json
"""
import glob, json, os, re, sys

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))


def catalogue():
    rows = {}
    section = ""
    for line in open(os.path.join(REPO, "Docs/Design/Catalogue.md")):
        if line.startswith("## "):
            section = line[3:].split(" (")[0]
        if not line.startswith("| ") or line.startswith("|---"):
            continue
        c = [x.strip() for x in line.strip().strip("|").split("|")]
        m = re.search(r"\(`(\w+)`\)", c[0])
        cls = m.group(1) if m else c[0].replace(" ", "")
        title = re.sub(r"\s*\(`\w+`\)", "", c[0])
        if section == "Followers" and len(c) > 4:
            rows.setdefault(cls.lower(), (title, "%s · %s gold · %s\n%s" % (c[1], c[2], c[3], c[4].replace(" / ", "\n"))))
        elif section == "Spells" and len(c) > 2:
            rows.setdefault(cls.lower(), (title, "Spell · %s\n%s" % (c[1], c[2])))
    return rows


def main():
    src = json.load(open(sys.argv[1]))
    rows = catalogue()
    items = []
    for it in src["items"]:
        name = it["name"]
        cur = (glob.glob(os.path.join(REPO, "Assets/Resources/Images/Cards", name + ".png")) +
               glob.glob(os.path.join(REPO, "Assets/Resources/Images/Cards", name + ".jpg")))
        title, text = rows.get(name.lower(), (name, it.get("text", "")))
        out = {"name": name, "title": title, "text": it.get("text", text),
               "current": os.path.relpath(cur[0], REPO) if cur else None}
        out.update({k: v for k, v in it.items() if k not in ("name", "text")})
        if out.get("init") == "current":
            out["init"] = out["current"]
        for v in out.get("variants", []) + [v for r in out.get("rounds", []) for v in [r] + r.get("variants", [])]:
            if v.get("init") == "current":
                v["init"] = out["current"]
        items.append(out)
    json.dump(dict(src, items=items), sys.stdout, indent=1, ensure_ascii=False)
    print()


if __name__ == "__main__":
    main()
