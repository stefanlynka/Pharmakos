"""Builds the combat banner's brush stroke (turn and fight titles: CombatBanner) and its two emblems.

The stroke is black glaze dragged across the board from left to right by a wide brush: ragged where the brush touched
down, solid under the lettering, running dry at the far end. It's made from the painted ritual slam
(Tools/VFX/RitualPaint/slam_a.png, one oil stroke, black on white) laid on its side, with its dry and loaded stretches
pulled out to the banner's length: pulling along the bristles keeps them sharp.

Channels (data, not colour; the CombatBannerStroke shader paints them with its three-value ramp):
    R  how much clay shows through the glaze (0 = solid glaze)
    G  each bristle's own lead or lag, so the front of the stroke is ragged
    B  the wet sheen of thick paint
    A  the paint's density
The emblems are the tondos of the card backs (Images/CardBack, from Tools/Icons/card_back.py), cut out as discs.
    python Tools/VFX/build_banner_stroke.py
Output: Assets/Resources/Images/CombatBanner/{Stroke,EmblemPlayer,EmblemEnemy}.png
        (Stroke: Default, sRGB off, Clamp, mipmaps, uncompressed. Emblems: Sprite, mipmaps.)
Requires numpy and Pillow.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Tools", "VFX", "RitualPaint", "slam_a.png")
CARD_BACKS = os.path.join(ROOT, "Assets", "Resources", "Images", "CardBack")
OUT = os.path.join(ROOT, "Assets", "Resources", "Images", "CombatBanner")
W, H = 2048, 320
SEED = 11

# Where along the slam (0 = its dry start, 1 = its loaded foot) each point across the banner samples.
ALONG = [(0.00, 0.50), (0.07, 0.62), (0.16, 0.74), (0.30, 0.82), (0.62, 0.80),
         (0.74, 0.70), (0.84, 0.56), (0.93, 0.33), (1.00, 0.17)]
SPAN = (150, 368)  # the stroke's width in the source, with a margin either side


def blur(a, radius):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))) / 255.0


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise1d(n, cells, rng):
    return np.interp(np.linspace(0, cells, n), np.arange(cells + 1), rng.uniform(0, 1, cells + 1))


def sample(lum, u, v):
    """Bilinear lookup, u along the slam (rows), v across it (columns)."""
    y = np.clip(u, 0, 1) * (lum.shape[0] - 1)
    x = np.clip(v, 0, lum.shape[1] - 1.001)
    y0, x0 = np.minimum(y.astype(int), lum.shape[0] - 2), x.astype(int)
    fy, fx = y - y0, x - x0
    return ((lum[y0, x0] * (1 - fx) + lum[y0, x0 + 1] * fx) * (1 - fy)
            + (lum[y0 + 1, x0] * (1 - fx) + lum[y0 + 1, x0 + 1] * fx) * fy)


def stroke():
    rng = np.random.default_rng(SEED)
    lum = np.asarray(Image.open(SOURCE).convert("L")).astype(np.float64) / 255.0
    xs = (np.arange(W) + 0.5) / W
    ys = (np.arange(H) + 0.5) / H
    X, Y = np.meshgrid(xs, ys)
    along = np.interp(X, *zip(*ALONG))
    wander = 0.018 * np.sin(X * 4.1 + 0.6) + 0.007 * np.sin(X * 11.0)  # a hand, not a ruler
    across = SPAN[0] + np.clip(Y + wander, 0, 1) * (SPAN[1] - SPAN[0])
    dark = 1.0 - sample(lum, along, across)

    # Fine and coarse bristles, drifting slowly along the stroke
    row = Y + wander
    fine, coarse = noise1d(H * 2, 150, rng), noise1d(H * 2, 38, rng)
    pick = lambda a, k=0.0: np.interp(np.clip(row * 0.9 + 0.05 + k * np.sin(X * 5), 0, 1), np.linspace(0, 1, len(a)), a)
    bristle = 0.55 * pick(fine, 0.004) + 0.45 * pick(coarse, 0.003)

    # Each bristle touches down and runs dry in its own place: a slanted start, a long ragged tail
    tilt = Y - 0.5
    start = 0.045 + 0.05 * tilt + 0.055 * pick(coarse, 0.003) + 0.03 * pick(fine)
    end = 0.80 - 0.10 * tilt + 0.17 * (pick(coarse, 0.003) - 0.5) + 0.12 * (pick(fine) - 0.5)
    tail = smooth(-0.10, 0.17, X - end)          # 0 loaded, 1 dry
    head = 1 - smooth(-0.012, 0.03, X - start)
    # Paint skips along the bristles as it dries: noise pulled out along the stroke
    skips = np.asarray(Image.fromarray((rng.uniform(0, 1, (H // 2, 40)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)) / 255.0
    broken = 0.6 * bristle + 0.4 * skips
    body = smooth(0.0, 0.10, broken + 0.04 - 0.95 * np.maximum(tail, head))
    body *= np.where(X > 0.5, 1 - smooth(0.93, 1.0, X), 1)

    # The edges swell and thin with the hand's pressure, and fray where bristles leave the pack
    swell = 0.022 * np.sin(X * 7.3 + 1.0) + 0.012 * np.sin(X * 17.0)
    fray = np.asarray(Image.fromarray((rng.uniform(0, 1, (H // 5, 26)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)) / 255.0
    depth = np.minimum(row - 0.10 - swell, 0.90 + swell * 0.6 - row) - 0.05 * tail
    inside = smooth(0.0, 0.02, depth - 0.055 * fray)
    paint = np.clip(np.maximum(dark * smooth(0.08, 0.35, dark) * smooth(0.0, 0.05, X - 0.02), body * inside), 0, 1)
    alpha = np.clip(paint * (1 - smooth(0.96, 1.0, X)) * smooth(0.0, 0.02, X), 0, 1)

    # Clay between the bristles: along both edges and wherever the brush runs dry, faint under the lettering
    rim = np.exp(-((depth - 0.03) / 0.045) ** 2)
    clay = np.clip(smooth(0.35, 0.75, 0.6 * pick(fine, 0.004) + 0.4 * skips) * (0.75 * rim + 1.1 * tail + 0.8 * head + 0.13), 0, 1)
    sheen = np.clip(smooth(0.62, 0.95, pick(fine, 0.004)) * smooth(0.3, 1.0, blur(alpha, 6)), 0, 1)
    out = np.dstack([clay, bristle, sheen, alpha])
    Image.fromarray((out * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "Stroke.png"))


def emblem(source, name):
    im = Image.open(os.path.join(CARD_BACKS, source)).convert("RGBA")
    cx, cy, r = im.width / 2, im.height / 2, im.width * 0.337
    disc = im.crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r)))
    mask = Image.new("L", (disc.width * 4, disc.height * 4), 0)
    ImageDraw.Draw(mask).ellipse((8, 8, mask.width - 8, mask.height - 8), fill=255)
    disc.putalpha(mask.resize(disc.size, Image.LANCZOS))
    disc.resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    stroke()
    emblem("CardBack_Player.png", "EmblemPlayer")
    emblem("CardBack_Enemy.png", "EmblemEnemy")
    print(OUT)
