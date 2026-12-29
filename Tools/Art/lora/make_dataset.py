#!/usr/bin/env python3
"""Build a kohya dataset folder for a Hecatomb style LoRA.

    python3 Tools/Art/lora/make_dataset.py Tools/Art/lora/captions_v0.json Claude/Art/lora/v0 [--repeats 10]

Copies each image named in the captions file (a file path, or a card class name looked up in
Assets/Resources/Images/Cards) into <out>/dataset/<repeats>_<trigger>/ with a .txt caption
"<trigger>, <caption>". Picker picks can be listed by path, e.g. Claude/Art/hubris/Nike/final.png.
"""
import argparse, json, os, shutil

REPO = os.path.realpath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CARDS = os.path.join(REPO, "Assets", "Resources", "Images", "Cards")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("captions")
    p.add_argument("out")
    p.add_argument("--repeats", type=int, default=10)
    a = p.parse_args()
    spec = json.load(open(a.captions))
    trig = spec["trigger"]
    sub = os.path.join(a.out, "dataset", "%d_%s" % (a.repeats, trig))
    if os.path.isdir(sub):
        shutil.rmtree(sub)
    os.makedirs(sub)
    for name, cap in spec["images"].items():
        src = os.path.join(REPO, name) if os.sep in name else os.path.join(CARDS, name + ".png")
        stem = os.path.splitext(os.path.basename(name))[0] if os.sep not in name else name.replace(os.sep, "_").rsplit(".", 1)[0]
        shutil.copyfile(src, os.path.join(sub, stem + ".png"))
        open(os.path.join(sub, stem + ".txt"), "w").write("%s, %s" % (trig, cap))
    print("%d images -> %s" % (len(spec["images"]), sub))


if __name__ == "__main__":
    main()
