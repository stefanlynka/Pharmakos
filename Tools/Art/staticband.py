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


def paint_strands(base, cx, cy, half_w, half_h, core, colour, seed, scale=3, texture=None, opacity=1.0):
    """The shipped paintings' static (PoseidonMinor, HephaestusMajor, DionysusMinor, AresMinor): a skein of thin dark
    strands, like frayed thread or wire, dense and solid over the eyes, thinning into stray hairlines past the head,
    with wiry fibres breaking out of its top and bottom edges so it can't read as a plank or a blindfold."""
    import math
    from PIL import Image, ImageDraw, ImageFilter
    rnd = random.Random(seed)
    W, H = base.size[0] * scale, base.size[1] * scale
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    p = ImageDraw.Draw(layer)
    r, g, b = colour
    dark = [((10, 9, 9), 0.55), ((r // 3, g // 3, b // 3), 0.3), ((r * 2 // 3, g * 2 // 3, b * 2 // 3), 0.15)]
    light = [(tuple(colour), 0.6), ((min(255, r + 70), min(255, g + 70), min(255, b + 70)), 0.4)]

    def pick(pal):
        x, acc = rnd.random(), 0
        for c, w in pal:
            acc += w
            if x <= acc:
                return c
        return pal[0][0]

    def strand(x0, x1, y, width, alpha, bend, pal, tilt=0.0):
        """A wavy line from x0 to x1 (output pixels), thinner at both ends, bending by `bend` half-heights at its tips."""
        amp, ph, f = rnd.uniform(0.3, 1.6), rnd.uniform(0, 6.3), rnd.uniform(0.02, 0.06)
        n = max(3, int(abs(x1 - x0) / 3))
        pts = []
        for i in range(n + 1):
            t = i / n
            x = x0 + (x1 - x0) * t
            out = max(0.0, (abs(x - cx) - core) / max(1, half_w - core))
            yy = y + amp * math.sin(ph + x * f) + bend * out * out * half_h + tilt * (x - cx)
            pts.append((x * scale, yy * scale, t))
        c = pick(pal)
        for (xa, ya, ta), (xb, yb, tb) in zip(pts, pts[1:]):
            taper = min(1.0, 4 * min(ta, 1 - ta) + 0.25)
            p.line([(xa, ya), (xb, yb)], fill=c + (alpha,), width=max(1, round(width * scale * taper)))

    # body: dense dark strands over the eyes, a soft-edged mass rather than a straight-edged bar
    for _ in range(int(half_h * 16)):
        v = rnd.gauss(0, 0.45)
        y = cy + max(-1.25, min(1.25, v)) * half_h
        reach = half_w * (1 - min(1, abs(v)) * 0.55)
        x0 = cx - core * rnd.uniform(1.0, 1.6) - rnd.uniform(0, reach - core) * rnd.random() ** 1.5
        x1 = cx + core * rnd.uniform(1.0, 1.6) + rnd.uniform(0, reach - core) * rnd.random() ** 1.5
        strand(x0, x1, y, rnd.choice([0.7, 1, 1.3, 1.8, 2.4]), rnd.randint(190, 250), rnd.uniform(-0.5, 0.5), dark,
               rnd.uniform(-0.025, 0.025))
    # sheen: thin lighter fibres in the god's colour running through it
    for _ in range(int(half_h * 2.5)):
        y = cy + rnd.uniform(-0.8, 0.8) * half_h
        x0, x1 = cx - rnd.uniform(core * 0.5, half_w * 0.8), cx + rnd.uniform(core * 0.5, half_w * 0.8)
        strand(x0, x1, y, rnd.choice([0.5, 0.7, 1.0]), rnd.randint(120, 210), rnd.uniform(-0.6, 0.6), light)
    # frayed edges: short wiry fibres breaking out of the top and bottom near the head
    for _ in range(int(half_h * 3)):
        side = rnd.choice([-1, 1])
        x = cx + rnd.uniform(-1, 1) * (core + (half_w - core) * 0.6)
        y = cy + side * half_h * rnd.uniform(0.6, 1.1)
        ln = rnd.uniform(0.4, 1.6) * half_h
        ang = rnd.uniform(-1.2, 1.2) + (0 if rnd.random() < 0.6 else side * 0.6)
        pts, ax, ay = [], x, y
        for i in range(8):
            pts.append((ax * scale, ay * scale))
            ax += math.cos(ang) * ln / 8 * rnd.choice([-1, 1]) if i == 0 else math.cos(ang) * ln / 8
            ay += side * abs(math.sin(ang)) * ln / 8 + rnd.uniform(-1, 1)
        p.line(pts, fill=pick(dark) + (rnd.randint(150, 230),), width=max(1, scale // 2))
    # stray hairlines that run on past the head
    for _ in range(int(half_h * 2)):
        y = cy + rnd.uniform(-0.7, 0.7) * half_h
        side = rnd.choice([-1, 1])
        x1 = cx + side * rnd.uniform(core * 1.5, half_w * 1.2)
        strand(min(cx, x1), max(cx, x1), y, 0.5, rnd.randint(140, 230), rnd.uniform(-2.5, 2.5), dark)
    layer = layer.resize(base.size, Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.35))
    if texture:
        layer = textured(base, layer, texture, cx, cy, half_w, half_h, colour)
    if opacity < 1:
        layer.putalpha(layer.getchannel("A").point(lambda v: int(v * opacity)))
    out = base.convert("RGBA")
    out.alpha_composite(layer)
    return out.convert("RGB")


def textured(base, layer, box, cx, cy, half_w, half_h, colour, mix=0.65):
    """Recolour the strands with a patch of the painting itself (the god's own hair) stretched sideways into streaks
    and tinted in his colour, so the static carries the painting's own brushwork instead of drawn lines."""
    from PIL import Image, ImageChops
    w, h = 2 * int(half_w * 1.25), 2 * int(half_h * 2.2)
    patch = base.crop(tuple(box)).convert("L")
    # stretch: rows smeared sideways read as fibres; tile so the whole band is covered without one long smear
    tile = patch.resize((max(8, patch.width * 3), h), Image.BICUBIC)
    tex = Image.new("L", (w, h))
    for x in range(0, w, tile.width):
        tex.paste(tile if (x // tile.width) % 2 == 0 else tile.transpose(Image.FLIP_LEFT_RIGHT), (x, 0))
    lo, hi = tex.getextrema()
    tex = tex.point(lambda v: int(255 * (v - lo) / max(1, hi - lo)))
    r, g, b = colour
    tint = Image.merge("RGB", [tex.point(lambda v, c=c: int(8 + (c * 1.15 + 30) * (v / 255.0) ** 1.6)) for c in (r, g, b)])
    full = layer.convert("RGB").copy()
    full.paste(tint, (int(cx - w / 2), int(cy - h / 2)))
    rgb = Image.blend(layer.convert("RGB"), full, mix)
    out = rgb.convert("RGBA")
    out.putalpha(layer.getchannel("A"))
    return out


def paint_tangle(base, cx, cy, half_w, half_h, core, colour, seed, scale=3, opacity=1.0):
    """HephaestusMajor's static: a cloud of dark wiry curls, dense over the eyes and frizzing out sideways, like wire
    wool caught in the hair. Curling random walks in black and the god's dark colour, a few lighter glints."""
    import math
    from PIL import Image, ImageDraw, ImageFilter
    rnd = random.Random(seed)
    W, H = base.size[0] * scale, base.size[1] * scale
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    p = ImageDraw.Draw(layer)
    r, g, b = colour
    pal = [((8, 8, 10), 0.62), ((r // 4, g // 4, b // 4), 0.26), ((r // 2, g // 2, b // 2), 0.09), (tuple(colour), 0.03)]

    def pick():
        x, acc = rnd.random(), 0
        for c, w in pal:
            acc += w
            if x <= acc:
                return c
        return pal[0][0]

    def fibre(x, y, steps, step, width, alpha, drift):
        ang, turn = rnd.uniform(0, 6.3), rnd.uniform(-0.5, 0.5)
        pts = [(x * scale, y * scale)]
        for _ in range(steps):
            turn += rnd.uniform(-0.25, 0.25)
            turn = max(-0.6, min(0.6, turn))
            ang += turn
            x += math.cos(ang) * step + drift
            y += math.sin(ang) * step * 0.4 + (cy - y) * 0.06  # curls flattened and pulled back to the eye line
            pts.append((x * scale, y * scale))
        p.line(pts, fill=pick() + (alpha,), width=max(1, round(width * scale)), joint="curve")

    # dense core over the eyes
    for _ in range(int(core * 9)):
        fibre(cx + rnd.uniform(-1, 1) * core * 1.1, cy + rnd.gauss(0, 0.35) * half_h, rnd.randint(10, 30),
              rnd.uniform(2.5, 5), rnd.choice([1, 1.3, 1.8, 2.5]), rnd.randint(200, 250), 0)
    # frizz thinning out sideways
    for _ in range(int(core * 3)):
        side = rnd.choice([-1, 1])
        fibre(cx + side * rnd.uniform(core * 0.6, core * 1.4), cy + rnd.gauss(0, 0.5) * half_h, rnd.randint(15, 45),
              rnd.uniform(3, 6), rnd.choice([0.6, 0.9, 1.2]), rnd.randint(150, 230), side * rnd.uniform(1.5, 4.5))
    layer = layer.resize(base.size, Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.35))
    if opacity < 1:
        layer.putalpha(layer.getchannel("A").point(lambda v: int(v * opacity)))
    out = base.convert("RGBA")
    out.alpha_composite(layer)
    return out.convert("RGB")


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
    ap.add_argument("--look", choices=["strands", "tangle", "scanlines"], default="strands",
                    help="strands: a skein of thread like DionysusMinor's (default); tangle: wiry curls like HephaestusMajor's; scanlines: the first, digital-looking try")
    ap.add_argument("--texture", default="", help="x0,y0,x1,y1: a patch of the painting (the god's hair) to colour the strands with")
    ap.add_argument("--opacity", type=float, default=1.0, help="strength of the painted band (below 1 for a second pass)")
    ap.add_argument("--say", default="", help="words added to the repaint prompt, e.g. 'a dark red line of static covers his eyes,'")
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
    painted = {"strands": paint_strands, "tangle": paint_tangle, "scanlines": paint_band}[a.look](base, a.eyes[0], a.eyes[1], a.half_width or round(w * 0.32), a.half_height or round(h * 0.032),
                         a.core or round(w * 0.09), xy(a.colour), d["seed"],
                         **({"texture": xy(a.texture) if a.texture else None, "opacity": a.opacity} if a.look == "strands" else
                            {"opacity": a.opacity} if a.look == "tangle" else {}))
    painted_path = a.out + "_painted.png"
    painted.save(painted_path)
    job.update(init_kind=painted_path, denoise=a.denoise, steps=a.steps, cache=None)
    if a.say:
        job["t5"] = job["t5"].replace(" heavy thick brushstrokes,", " %s heavy thick brushstrokes," % a.say.strip())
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
