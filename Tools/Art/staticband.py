#!/usr/bin/env python3
"""Hide a god's eyes behind a band of static, painted on rather than prompted.

    python3 Tools/Art/staticband.py <draft.png> --eyes 384,250 --colour 40,60,170 --finish --out Claude/Art/staticband/X

Prompting the ritual art's eye static ("a band of dark blue static covers his eyes") keeps coming out as a blindfold,
a bandage or a smear of blood: Flux draws it as cloth tied round the head. This paints the static instead, the way the
shipped PoseidonMinor reads best: a ragged horizontal band of scan-line streaks in the god's colour and black, wider
than the head so it can't be anything worn. Then a light repaint (default denoise 0.2) with the image's own prompt
gives the streaks the painting's brushwork, and only the area round the band is kept from it (the rest of the image
stays the input's own pixels: a whole-image repaint, even at 0.2, shifted the colour). 0.2 keeps the scan-line static (21 Dec, Hephaestus and Dionysus);
0.3 already smooths it into a glossy ring like a halo, and higher turns it back into cloth.

Feed it a full-quality render (a spec round with "full": true) rather than a board draft. --finish takes a 6-step draft and first finishes it the way board.py does (repaint at 0.55, colour matched to the
draft), since the 0.55 finish would paint the static away if it ran afterwards. Pick the eye line from the finished
image (<out>_finish.png is kept). The result's sidecar is marked finished, so board.py installs it as it is.
"""
import argparse
import json
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hecatomb_art as ha  # noqa: E402


def xy(s):
    return [int(v) for v in s.split(",")]


def keep_outside_band(base, painted, made_path, grow=14, feather=7):
    """Paste the repaint back only around the band: even a 0.2 repaint shifts the whole image's colour and softens it,
    so everything away from the static stays the input's own pixels."""
    from PIL import Image, ImageChops, ImageFilter
    made = Image.open(made_path).convert("RGB")
    diff = ImageChops.difference(base, painted).convert("L").point(lambda v: 255 if v > 6 else 0)
    mask = diff.filter(ImageFilter.MaxFilter(2 * (grow // 2) + 1)).filter(ImageFilter.MaxFilter(2 * (grow // 2) + 1))
    mask = mask.filter(ImageFilter.GaussianBlur(feather))
    Image.composite(made, base, mask).save(made_path)


def paint_band(base, cx, cy, half_w, half_h, core, colour, seed):
    """Scan-line static centred on (cx, cy). Always solid over the core (the face); ragged and broken beyond it."""
    from PIL import Image, ImageDraw, ImageFilter
    rnd = random.Random(seed)
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    p = ImageDraw.Draw(layer)
    r, g, b = colour
    dark = (max(0, r // 3), max(0, g // 3), max(0, b // 3))
    light = (min(255, r + 90), min(255, g + 90), min(255, b + 90))
    palette = [((8, 8, 10), 0.38), (dark, 0.24), (tuple(colour), 0.22), (light, 0.10), ((225, 225, 230), 0.06)]

    def pick():
        t, acc = rnd.random(), 0.0
        for c, w in palette:
            acc += w
            if t < acc:
                return c
        return palette[0][0]

    y = cy - half_h
    while y < cy + half_h:
        h = rnd.choice((1, 2, 2, 3))
        edge = abs(y - cy) / half_h                   # 0 at the eye line, 1 at the band's top and bottom
        reach = half_w * rnd.uniform(0.55, 1.1) * (1 - 0.35 * edge)
        x = cx - reach
        while x < cx + reach:
            n = rnd.randint(4, 26)
            inside = abs(x - cx) < core
            if inside or rnd.random() > 0.18 + 0.5 * (abs(x - cx) / max(1, reach)):
                a = 255 if inside else rnd.randint(150, 255)
                p.rectangle((x, y, x + n, y + h - 1), fill=pick() + (a,))
            x += n
        y += h
    layer = layer.filter(ImageFilter.GaussianBlur(0.6))
    out = base.copy()
    out.paste(layer, (0, 0), layer)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("image", help="a finished image with its .json sidecar, or a board draft with --finish")
    ap.add_argument("--eyes", type=xy, help="centre of the eye line, x,y in pixels (leave out with --finish-only)")
    ap.add_argument("--half-width", type=int, default=0, help="how far the band reaches each side (default: 0.32 of width)")
    ap.add_argument("--half-height", type=int, default=0, help="half the band's height (default: 0.032 of height)")
    ap.add_argument("--core", type=int, default=0, help="half-width that is always solid (default: 0.09 of width)")
    ap.add_argument("--colour", default="40,60,170", help="the god's static colour r,g,b")
    ap.add_argument("--finish", action="store_true", help="the image is a board draft: finish it first (0.55 + colour match)")
    ap.add_argument("--finish-only", action="store_true", help="stop after the finish, to read the eye line off it")
    ap.add_argument("--denoise", type=float, default=0.2)
    ap.add_argument("--steps", type=int, default=16)
    ap.add_argument("--whole", action="store_true", help="keep the whole repaint (default: only the band area changes)")
    ap.add_argument("--out", required=True, help="output path without extension")
    ap.add_argument("--allow-busy", action="store_true")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()

    from PIL import Image
    import board  # colour_match
    d = json.load(open(os.path.splitext(a.image)[0] + ".json"))
    st = ha.load_styles()
    url = ha.preflight(a)
    os.makedirs(os.path.dirname(os.path.abspath(a.out)), exist_ok=True)
    run = os.path.relpath(os.path.dirname(os.path.abspath(a.out)), ha.OUT_ROOT)
    name = os.path.basename(a.out)
    job = {k: d[k] for k in ("kind", "t5", "clip_l", "guidance", "impasto", "size", "subject", "tags", "static",
                             "guard", "eyes", "unet") if k in d}
    # "unet" stays as the draft's (Q8), as board.py finish does, so these match the other finished picks

    src = a.image
    if a.finish:
        fin = a.out + "_finish.png"
        if not os.path.exists(fin):
            job.update(init_kind=a.image, denoise=0.55, steps=max(4, round(st["model"]["steps"] * 0.55)), cache=None)
            made = ha.generate(url, st, job, name + "_finish_raw", [d["seed"]], run, 1, a.dry_run)
            if a.dry_run:
                return
            board.colour_match(made[0], a.image, fin)
            json.dump(dict(json.load(open(os.path.splitext(made[0])[0] + ".json")), note="finish of %s (0.55 + colour match)"
                           % os.path.relpath(a.image, ha.REPO)), open(a.out + "_finish.json", "w"), indent=1)
        src = fin
    if a.finish_only:
        print("finished: %s" % os.path.relpath(src, ha.REPO))
        return

    if not a.eyes:
        sys.exit("--eyes x,y is needed (run with --finish-only first to read it off the finished image)")
    base = Image.open(src).convert("RGB")
    w, h = base.size
    painted = paint_band(base, a.eyes[0], a.eyes[1], a.half_width or round(w * 0.32), a.half_height or round(h * 0.032),
                         a.core or round(w * 0.09), xy(a.colour), d["seed"])
    painted_path = a.out + "_painted.png"
    painted.save(painted_path)
    job.update(init_kind=painted_path, denoise=a.denoise, steps=a.steps, cache=None)
    made = ha.generate(url, st, job, name, [d["seed"]], run, 1, a.dry_run)
    if made and not a.dry_run and not a.whole:
        keep_outside_band(base, painted, made[0])
    if made and not a.dry_run:
        side = os.path.splitext(made[0])[0] + ".json"
        out = json.load(open(side))
        out.update(finished=True, note="static band painted on %s at %s (colour %s) and repainted at denoise %.2f, %d steps"
                   % (os.path.relpath(a.image, ha.REPO), a.eyes, a.colour, a.denoise, a.steps))
        json.dump(out, open(side, "w"), indent=1)
        print("saved %s" % os.path.relpath(made[0], ha.REPO))


if __name__ == "__main__":
    main()
