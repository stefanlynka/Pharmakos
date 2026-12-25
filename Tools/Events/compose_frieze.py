"""Compose an event krater's frieze texture from red-figure panels.

The krater's painted wall (Assets/Editor/KraterBuilder.cs) maps u once round the pot and v from the wall's foot to
its top. This lays the panels side by side round the pot (panel i centred at u = (i + 0.5) / n), stands them on a
shared ground line over a running meander band, puts a band of tongues under the lip, and pulls the black to Kiln
Black so the wall meets the glazed body without a seam. The black then wears like the body's glaze (krater_glaze.wear,
the same tile), and the alpha carries smoothness: glossy black, matte terracotta (KraterFrieze.mat reads it).

Panels are generated images (terracotta figures on black, ground line at the bottom). Per panel, give the row where
its own ground line starts (it is cropped off) and optionally boxes to paint out (stray signatures and the like).
With --fit the ground line is found, paper borders and empty black at the sides are trimmed, and a panel wider than
its slot is shrunk to fit (events with four or five panels round the pot); compose_all.py builds every event this way.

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


def is_terracotta(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 110) & (r > g * 1.18) & (g > b * 1.05)


def find_ground(a):
    """Top row of the panel's own ground line: the lowest run of rows that are mostly terracotta."""
    h = a.shape[0]
    frac = is_terracotta(a).mean(axis=1)
    rows = [y for y in range(h - 1, int(h * 0.6), -1) if frac[y] > 0.75]
    if not rows:
        lit = np.where(a.max(axis=2).max(axis=1) > 60)[0]
        return int(lit[-1]) + 1 if len(lit) else h
    y = rows[0]
    while y - 1 > h * 0.6 and frac[y - 1] > 0.75:
        y -= 1
    return y


def border_box(a):
    """(top, left, right) of the picture inside any paper border: edge rows/columns that are mostly light."""
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    light = (lum > 120) & ~is_terracotta(a)
    h, w = lum.shape
    top = 0
    while top < 60 and light[top].mean() > 0.3:
        top += 1
    left, right = 0, w
    while left < 60 and light[:, left].mean() > 0.3:
        left += 1
    while w - right < 60 and light[:, right - 1].mean() > 0.3:
        right -= 1
    # a few more pixels past a border: generated paper edges are soft
    return top + (6 if top else 0), left + (6 if left else 0), right - (6 if right < w else 0)


def trim_sides(a, margin=18):
    """Drop empty black at the sides."""
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    cols = np.where((lum > 60).mean(axis=0) > 0.02)[0]
    if len(cols):
        a = a[:, max(0, cols[0] - margin):min(a.shape[1], cols[-1] + 1 + margin)]
    return a


def load_panel(spec, blackouts, fit=False):
    path, _, crop = spec.rpartition(":")
    if not crop.isdigit():  # no ground row given (and a drive letter's colon is not one)
        path, crop = spec, ""
    image = Image.open(path).convert("RGB")
    a = np.asarray(image).astype(np.float32)
    if fit:
        top, left, right = border_box(a)
        ground = int(crop) if crop else find_ground(a)
    for (x0, y0, x1, y1) in blackouts:
        a[y0:y1, x0:x1] = 0
    if fit:
        a = trim_sides(a[top:ground, left:right])
    elif crop:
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
    p.add_argument("--fit", action="store_true", help="find ground lines, trim borders, shrink panels to their slots")
    args = p.parse_args()

    blackouts = {}
    for b in args.blackout:
        idx, _, box = b.partition(":")
        blackouts.setdefault(int(idx), []).append(tuple(int(v) for v in box.split(",")))

    given = [load_panel(s, blackouts.get(i, []), args.fit) for i, s in enumerate(args.panels)]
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
        k = scale
        if args.fit and w * k > slot - 24:
            k = (slot - 24) / w
        nw, nh = round(w * k), round(h * k)
        resized = np.asarray(Image.fromarray(a.astype(np.uint8)).resize((nw, nh), Image.LANCZOS)).astype(np.float32)
        nw = min(nw, int(slot) - 8)
        cx = (i + 0.5) * slot
        x0 = int(round(cx - nw / 2))
        y0 = strip_bottom - nh
        piece = resized[:, (resized.shape[1] - nw) // 2:(resized.shape[1] - nw) // 2 + nw]
        if args.fit:
            # fade the sides into the black, so a figure the generator cut at its frame doesn't end in a hard edge
            # (a side where the figures end before the edge isn't cut, so it keeps them at full strength; the ground band
            # is judged on its own, since it often runs on past them)
            feet = int(nh * 0.86)
            ramp = np.ones((nh, nw), np.float32)
            for side in (1, -1):
                for rows, touching in ((slice(0, feet), 0.05), (slice(feet, nh), 0.12)):
                    edge = piece[rows, ::side][:, :6]
                    cut = (edge.max(axis=2) > 60).any(axis=1).mean() > touching
                    fade = min(90, nw // 8) if cut else 8
                    ramp[rows, ::side][:, :fade] *= np.linspace(0, 1, fade)[None, :]
            piece = piece * ramp[..., None]
        out[y0:strip_bottom, x0:x0 + nw] = piece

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
