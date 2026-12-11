"""Compose an event krater's frieze texture from red-figure panels.

The krater's painted wall (Assets/Editor/KraterBuilder.cs) maps u once round the pot and v from the wall's foot to
its top. This lays the panels side by side round the pot (panel i centred at u = (i + 0.5) / n), stands them on a
shared ground line over a running meander band, puts a band of tongues under the lip, and pulls the black to Kiln
Black so the wall meets the glazed body without a seam. The black then wears like the body's glaze (krater_glaze.wear,
the same tile), and the alpha carries smoothness: glossy black, matte terracotta (KraterFrieze.mat reads it).

Panels are generated images (terracotta figures on black, ground line at the bottom). Per panel, give the row where
its own ground line starts (it is cropped off) and optionally boxes to paint out (stray signatures and the like).

    python Tools/Events/compose_frieze.py out.png panelA.png:656 panelB.png:663 panelC.png:673 \
        --blackout 2:1440,630,1536,673

Give the scene first, then the choices in option order. Round the pot the scene sits in the middle with the left
half of the choices to its left and the rest to its right, the way their tablets stand, so the krater turns toward the
side of the tablet you hover (EventKraterStage.OptionSteps; panel_order below must match it).
"""
import argparse
import math
import numpy as np
from PIL import Image, ImageDraw

import krater_glaze

WIDTH = 4096
HEIGHT = 768
TOP_BAND = 92        # tongues under the lip
BOTTOM_BAND = 84     # meander under the ground line
GROUND = 10          # the shared ground line
KILN = np.array([20, 17, 16], dtype=np.float32)
TERRACOTTA = np.array([214, 128, 66], dtype=np.float32)


def load_panel(spec, blackouts):
    path, _, crop = spec.partition(":")
    image = Image.open(path).convert("RGB")
    a = np.asarray(image).astype(np.float32)
    for (x0, y0, x1, y1) in blackouts:
        a[y0:y1, x0:x1] = 0
    if crop:
        a = a[: int(crop)]
    # Crush the near-black ground so the gain below can't lift it into a visible rectangle.
    a = np.clip((a - 12.0) * 255.0 / 243.0, 0, 255)
    # Even out the terracotta between panels: scale so the brightest figure tones match.
    figure = a[a.max(axis=2) > 90]
    if len(figure):
        gain = TERRACOTTA / np.percentile(figure, 90, axis=0)
        a = np.clip(a * gain, 0, 255)
    return a


def to_kiln(a):
    """Lift pure black to Kiln Black, leaving the terracotta where it is."""
    t = a / 255.0
    return KILN + t * (255.0 - KILN)


def tongues(width, height):
    img = Image.new("RGB", (width, height), tuple(int(c) for c in KILN))
    d = ImageDraw.Draw(img)
    tc = tuple(int(c) for c in TERRACOTTA)
    line = 5
    d.rectangle([0, 0, width, line], fill=tc)
    d.rectangle([0, height - line, width, height], fill=tc)
    count = 110
    step = width / count
    for i in range(count):
        # tongues hang from the line under the lip, rounded at their tips
        x0 = i * step + step * 0.12
        x1 = (i + 1) * step - step * 0.12
        top = line - 2
        bottom = height - line - 12
        r = (x1 - x0) / 2
        d.rectangle([x0, top, x1, bottom - r], fill=tc)
        d.ellipse([x0, bottom - 2 * r, x1, bottom], fill=tc)
    return np.asarray(img).astype(np.float32)


def meander(width, height):
    img = Image.new("RGB", (width, height), tuple(int(c) for c in KILN))
    d = ImageDraw.Draw(img)
    tc = tuple(int(c) for c in TERRACOTTA)
    line = 5
    d.rectangle([0, 0, width, line], fill=tc)
    d.rectangle([0, height - line, width, height], fill=tc)
    inner_top = line + 9
    inner_bottom = height - line - 9
    h = inner_bottom - inner_top
    cells = round(width / (h * 1.15))
    cw = width / cells
    w = max(4, int(h / 7))
    for i in range(cells):
        x = i * cw
        # a simple running key: up, across, down, in, up
        pts = [
            (x, inner_bottom),
            (x, inner_top),
            (x + cw * 0.78, inner_top),
            (x + cw * 0.78, inner_bottom - h * 0.30),
            (x + cw * 0.36, inner_bottom - h * 0.30),
            (x + cw * 0.36, inner_top + h * 0.34),
        ]
        d.line(pts, fill=tc, width=w, joint="curve")
        d.line([(x, inner_bottom), (x + cw, inner_bottom)], fill=tc, width=w)
    return np.asarray(img).astype(np.float32)


def option_steps(option, options):
    """Panels round from the scene, negative to its left (counter-clockwise). Matches EventKraterStage.OptionSteps."""
    left = options // 2
    return option - left if option < left else option - left + 1


def panel_order(count):
    """slot -> index into the given panels (0 = scene, 1 + i = option i), for `count` panels round the pot."""
    options = count - 1
    order = [0] * count
    for i in range(options):
        order[option_steps(i, options) % count] = 1 + i
    return order


def main():
    p = argparse.ArgumentParser()
    p.add_argument("out")
    p.add_argument("panels", nargs="+", help="path[:groundRow]")
    p.add_argument("--blackout", action="append", default=[], help="panelIndex:x0,y0,x1,y1")
    p.add_argument("--no-wear", action="store_true", help="flat Kiln Black, no wear or smoothness alpha")
    args = p.parse_args()

    blackouts = {}
    for b in args.blackout:
        idx, _, box = b.partition(":")
        blackouts.setdefault(int(idx), []).append(tuple(int(v) for v in box.split(",")))

    given = [load_panel(s, blackouts.get(i, [])) for i, s in enumerate(args.panels)]
    order = panel_order(len(given))
    panels = [given[k] for k in order]
    strip_h = HEIGHT - TOP_BAND - BOTTOM_BAND - GROUND
    tallest = max(a.shape[0] for a in panels)
    scale = strip_h / tallest

    out = np.zeros((HEIGHT, WIDTH, 3), dtype=np.float32)
    slot = WIDTH / len(panels)
    strip_bottom = TOP_BAND + strip_h
    for i, a in enumerate(panels):
        h, w = a.shape[:2]
        nw, nh = round(w * scale), round(h * scale)
        resized = np.asarray(Image.fromarray(a.astype(np.uint8)).resize((nw, nh), Image.LANCZOS)).astype(np.float32)
        nw = min(nw, int(slot) - 8)
        cx = (i + 0.5) * slot
        x0 = int(round(cx - nw / 2))
        y0 = strip_bottom - nh
        out[y0:strip_bottom, x0:x0 + nw] = resized[:, (resized.shape[1] - nw) // 2:(resized.shape[1] - nw) // 2 + nw]

    out = to_kiln(out)
    out[strip_bottom:strip_bottom + GROUND] = TERRACOTTA
    out[:TOP_BAND] = tongues(WIDTH, TOP_BAND)
    out[strip_bottom + GROUND:] = meander(WIDTH, BOTTOM_BAND)

    if args.no_wear:
        Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(args.out)
    else:
        lum = out @ np.array([0.2126, 0.7152, 0.0722], np.float32)
        kiln_lum = float(KILN @ np.array([0.2126, 0.7152, 0.0722], np.float32))
        black = np.clip(1.0 - (lum - kiln_lum) / 30.0, 0, 1)
        # The wall's circumference at its mean radius (KraterBuilder), in krater units per pixel.
        smooth = krater_glaze.wear(out, 2 * math.pi * 0.46 / WIDTH, black)
        rgba = np.concatenate([out, smooth[..., None] * 255.0], axis=2)
        Image.fromarray(np.clip(rgba + 0.5, 0, 255).astype(np.uint8), "RGBA").save(args.out)
    names = ["scene" if k == 0 else "option %d" % (k - 1) for k in order]
    print("wrote", args.out, "round the pot:", ", ".join("%s at u=%.3f" % (n, (i + 0.5) / len(panels)) for i, n in enumerate(names)))


if __name__ == "__main__":
    main()
