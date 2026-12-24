#!/usr/bin/env python3
"""Give a figure a single cyclops eye: Flux paints two eyes on any face it can, whatever the prompt says.

    python3 Tools/Art/eyefix.py <finished.png> --eye 242,226 --rx 26 --cover 212,232,274,252 --out Claude/Art/eyefix/X

Works on a finished image (repaint a draft first: hecatomb_art.py gen --init draft.png --denoise 0.6). It covers the
natural eyes with skin sampled from the brow (--cover box, --skin point), paints a large eye on the brow, then repaints
the whole image lightly (denoise 0.4, 16 steps) with the image's own prompt from its .json sidecar, so the eye takes on
the painting's brushwork. Below about 0.3 the eye stays a sticker; above about 0.45 Flux paints it back into two eyes.
The result's sidecar is marked finished, so board.py installs it as it is.
"""
import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hecatomb_art as ha  # noqa: E402


def xy(s):
    return [int(v) for v in s.split(",")]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("image")
    ap.add_argument("--eye", type=xy, required=True, help="centre of the eye, x,y in image pixels")
    ap.add_argument("--rx", type=int, default=36, help="half-width of the eye (its height is 0.55 of that)")
    ap.add_argument("--cover", type=xy, help="x0,y0,x1,y1 box over the natural eyes, filled with skin")
    ap.add_argument("--skin", type=xy, help="where to sample skin for the cover (default: just above the eye)")
    ap.add_argument("--iris", default="160,65,18", help="iris colour r,g,b")
    ap.add_argument("--denoise", type=float, default=0.4)
    ap.add_argument("--steps", type=int, default=16)
    ap.add_argument("--out", required=True, help="output path without extension")
    ap.add_argument("--allow-busy", action="store_true")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    from PIL import Image, ImageDraw, ImageFilter
    src = os.path.splitext(a.image)[0]
    d = json.load(open(src + ".json"))
    base = Image.open(a.image).convert("RGB")
    cx, cy = a.eye
    if a.cover:
        skin = base.getpixel(tuple(a.skin) if a.skin else (cx, max(0, cy - int(a.rx * 0.9))))
        cover = Image.new("RGBA", base.size, (0, 0, 0, 0))
        ImageDraw.Draw(cover).ellipse(a.cover, fill=tuple(skin) + (255,))
        cover = cover.filter(ImageFilter.GaussianBlur(5))
        base.paste(cover, (0, 0), cover)
    rx = a.rx
    ry = int(rx * 0.55)
    iris = tuple(xy(a.iris))
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    p = ImageDraw.Draw(layer)
    p.ellipse((cx - rx - 6, cy - ry - 6, cx + rx + 6, cy + ry + 6), fill=(45, 20, 12, 255))   # lids
    p.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(215, 195, 165, 255))                 # white
    r = int(ry * 0.9)
    p.ellipse((cx - r, cy - r, cx + r, cy + r), fill=iris + (255,))                             # iris
    r2 = max(3, int(r * 0.45))
    p.ellipse((cx - r2, cy - r2, cx + r2, cy + r2), fill=(15, 6, 4, 255))                       # pupil
    h = max(2, int(r * 0.25))
    p.ellipse((cx - r + h, cy - r + h, cx - r + 3 * h, cy - r + 3 * h), fill=(255, 240, 220, 255))  # glint
    layer = layer.filter(ImageFilter.GaussianBlur(1.5))
    base.paste(layer, (0, 0), layer)
    os.makedirs(os.path.dirname(os.path.abspath(a.out)), exist_ok=True)
    painted = a.out + "_painted.png"
    base.save(painted)

    st = ha.load_styles()
    job = {k: d[k] for k in ("kind", "t5", "clip_l", "guidance", "impasto", "size", "subject", "tags", "static",
                             "guard", "unet") if k in d}
    job.update(init_kind=painted, denoise=a.denoise, steps=a.steps, cache=None)
    url = ha.preflight(a)
    run = os.path.relpath(os.path.dirname(os.path.abspath(a.out)), ha.OUT_ROOT)
    name = os.path.basename(a.out)
    made = ha.generate(url, st, job, name, [d["seed"]], run, 1, a.dry_run)
    if made and not a.dry_run:
        side = os.path.splitext(made[0])[0] + ".json"
        out = json.load(open(side))
        out.update(finished=True, note="single eye painted on %s at %s and repainted at denoise %.2f, %d steps"
                   % (os.path.relpath(a.image, ha.REPO), a.eye, a.denoise, a.steps))
        json.dump(out, open(side, "w"), indent=1)


if __name__ == "__main__":
    main()
