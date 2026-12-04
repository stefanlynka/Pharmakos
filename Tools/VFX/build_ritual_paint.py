"""Builds the big painted shapes of the painted ritual invocation (RitualTheme.Painted) from black-on-white sources.

Sources (Tools/VFX/RitualPaint/*.png) are single brush marks in thick black oil paint on white, generated with FLUX 2
Pro (fal) through the Unity MCP bridge: rings (an enso painted round the target on the board), a swirl (the wind-up), splashes (the strike,
flung flat across the board) and a slam (one broad stroke that comes down onto the target). For each stroke set the
paint is mapped through the set's three-value ramp (build_stroke_sets.SETS, god ramps included, plus Fire): the paint body sits on the mid
colour and the wet sheen of the thick paint lifts toward the highlight; the dark contour comes from the set's
living-paint material. Alpha is the paint's density, so dry-brush streaks stay ragged.

Each shape also gets a paint-order map (R: 0 paints first, 1 last) for BrushStrokeReveal's _USE_STROKE_ORDER: rings
paint round the circle from where the brush first touched, splashes from the middle out, the swirl
(the wind-up) from the outside in, the slam from the top down.
    python Tools/VFX/build_ritual_paint.py
Output: Assets/Resources/Images/RitualFX/Paint/<Set>/<shape>.png (import as Sprite, Full Rect) and
        Assets/Resources/Images/RitualFX/Paint/Order/<shape>.png (import as Default, sRGB off, uncompressed).
Requires numpy and Pillow.
"""
import os

import numpy as np
from PIL import Image, ImageFilter

from build_stroke_sets import SETS as STROKE_SETS, gradient

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Tools", "VFX", "RitualPaint")
OUT = os.path.join(ROOT, "Assets", "Resources", "Images", "RitualFX", "Paint")
SIZE = 512

RAMPS = {name: STROKE_SETS[name] for name in
         ("Sea", "Blood", "Ink", "Gold", "Growth", "Rose", "Wine", "Olive", "Lapis", "Sky", "Verdigris")}
RAMPS["Fire"] = ((0.35, 0.06, 0.03), (0.91, 0.38, 0.10), (1.00, 0.86, 0.55))

# shape -> (source file, paint order, extra). Ring start angles are where the brush touched down, in degrees
# counter-clockwise from the right (y up); the stroke then runs clockwise.
SHAPES = {
    "RingA": ("ring_a.png", "ring", 215),
    "RingB": ("ring_b.png", "ring", 30),
    "SplashA": ("splash_c.png", "radial", None),
    "SplashB": ("splash_d.png", "radial", None),
    "Swirl": ("splash_d.png", "inward", None),
    "Slam": ("slam_a.png", "down", None),
}


def load(path):
    im = Image.open(path).convert("L")
    lum = np.asarray(im).astype(np.float64) / 255.0
    density = np.clip((1.0 - lum - 0.06) / 0.55, 0, 1)
    return lum, density


def frame(lum, density, square):
    """Crops to the paint with a margin; rings and splashes stay square and centred on their own middle."""
    ys, xs = np.where(density > 0.05)
    top, bottom, left, right = ys.min(), ys.max(), xs.min(), xs.max()
    cy, cx = (top + bottom) / 2, (left + right) / 2
    h, w = bottom - top, right - left
    if square:
        h = w = max(h, w)
    margin = 0.04 * max(h, w)
    t, b = int(cy - h / 2 - margin), int(cy + h / 2 + margin)
    l, r = int(cx - w / 2 - margin), int(cx + w / 2 + margin)
    pad = max(0, -t, -l, b - lum.shape[0], r - lum.shape[1])
    if pad:
        lum = np.pad(lum, pad, constant_values=1.0)
        density = np.pad(density, pad, constant_values=0.0)
        t, b, l, r = t + pad, b + pad, l + pad, r + pad
    return lum[t:b, l:r], density[t:b, l:r]


def resize(a, size):
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize(size, Image.LANCZOS)
    return np.asarray(img).astype(np.float64) / 255.0


def paint_value(lum, density):
    """0.45 for the paint body, up to 1 in the wet sheen of thick paint (the light streaks inside solid black)."""
    solid = np.asarray(Image.fromarray((density * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))) / 255.0
    sheen = np.clip((lum - 0.05) / 0.25, 0, 1) ** 0.8 * solid ** 3
    return 0.45 + 0.55 * sheen


def heart(kind, w, h):
    """The small light heart the rules ask for (Docs/StyleGuide.md, rule 2): where the strike lands is the hottest
    paint, in the middle of the splashes and the swirl's eye and at the slam's foot. Rings have none."""
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float64)
    x = (xs + 0.5) / w - 0.5
    y = 0.5 - (ys + 0.5) / h
    if kind in ("radial", "inward"):
        return np.exp(-(x * x + y * y) / (2 * 0.11 ** 2))
    if kind == "down":
        return np.exp(-((y + 0.42) ** 2) / (2 * 0.07 ** 2))
    return np.zeros((h, w))


def order_map(kind, w, h, start):
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float64)
    x = (xs + 0.5) / w - 0.5
    y = 0.5 - (ys + 0.5) / h
    if kind == "ring":
        angle = np.degrees(np.arctan2(y, x))
        return ((start - angle) % 360.0) / 360.0
    if kind == "radial":
        return np.clip(np.sqrt(x * x + y * y) / 0.5, 0, 1)
    if kind == "inward":
        return 1.0 - np.clip(np.sqrt(x * x + y * y) / 0.5, 0, 1)
    return np.clip(0.5 - y, 0, 1)  # top first


def main():
    os.makedirs(os.path.join(OUT, "Order"), exist_ok=True)
    for shape, (file, kind, start) in SHAPES.items():
        lum, density = load(os.path.join(SOURCE, file))
        lum, density = frame(lum, density, square=kind != "down")
        aspect = lum.shape[1] / lum.shape[0]
        size = (SIZE, SIZE) if kind != "down" else (max(64, int(SIZE * aspect)), SIZE)
        lum, density = resize(lum, size), resize(density, size)
        value = np.clip(paint_value(lum, density) + 0.5 * heart(kind, size[0], size[1]), 0, 1)
        for name, stops in RAMPS.items():
            rgb = gradient(value, stops)
            out = np.concatenate([rgb, density[..., None]], axis=2)
            folder = os.path.join(OUT, name)
            os.makedirs(folder, exist_ok=True)
            Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(folder, shape + ".png"))
        order = order_map(kind, size[0] // 2, size[1] // 2, start)
        Image.fromarray((order * 255).astype(np.uint8), "L").save(os.path.join(OUT, "Order", shape + ".png"))
        print(shape, size)


if __name__ == "__main__":
    main()
