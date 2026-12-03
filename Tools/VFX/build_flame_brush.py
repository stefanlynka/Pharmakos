"""Builds the seamless brush texture the braziers' painted flames are made of (Pharmakos/PaintedFlame, _BrushTex).

The painted fire strokes (Assets/Resources/Images/Particles/Fire) are scattered upright over a canvas that wraps on both
axes, so the shader can scroll it up through each flame's outline forever without a seam:
    R  coverage: how much paint is there (the strokes' alpha, overlapping strokes add up). Where it's thin the flame's
       edge tears and gaps open, so the flame is shaped by real brush marks rather than smooth noise.
    G  bristle: the strokes' own light and dark streaks (their luminance, normalised), used to shade the bands.
Deterministic (fixed seed).
    python Tools/VFX/build_flame_brush.py
Output: Assets/VFX/Fire/Textures/PaintedFlameBrush.png (import: sRGB off, Wrap Repeat).
Requires numpy and Pillow.
"""
import glob
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "Resources", "Images", "Particles", "Fire")
OUT = os.path.join(ROOT, "Assets", "VFX", "Fire", "Textures", "PaintedFlameBrush.png")

WIDTH, HEIGHT = 512, 1024
STROKES = 30
SEED = 7


def main():
    rng = np.random.default_rng(SEED)
    strokes = []
    for path in sorted(glob.glob(os.path.join(SOURCE, "*.png"))):
        im = Image.open(path).convert("RGBA")
        # Crop to the painted part so sizes mean what they say
        box = im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
        strokes.append(im.crop(box))

    coverage = np.zeros((HEIGHT, WIDTH), np.float32)
    bristle_sum = np.zeros((HEIGHT, WIDTH), np.float32)
    bristle_weight = np.zeros((HEIGHT, WIDTH), np.float32)

    for _ in range(STROKES):
        stroke = strokes[rng.integers(len(strokes))]
        height = int(rng.uniform(220, 440))
        width = int(height * stroke.width / stroke.height * rng.uniform(0.8, 1.15))
        if rng.random() < 0.5:
            stroke = stroke.transpose(Image.FLIP_LEFT_RIGHT)
        stroke = stroke.rotate(rng.uniform(-8, 8), resample=Image.BICUBIC, expand=True)
        stroke = stroke.resize((max(8, width), height), Image.LANCZOS)
        a = np.asarray(stroke, np.float32) / 255.0
        alpha = a[..., 3]
        lum = a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11
        x0 = int(rng.integers(WIDTH))
        y0 = int(rng.integers(HEIGHT))
        h, w = alpha.shape
        ys = (np.arange(h) + y0) % HEIGHT
        xs = (np.arange(w) + x0) % WIDTH
        # Wrap-around paste on both axes
        coverage[np.ix_(ys, xs)] += alpha
        bristle_sum[np.ix_(ys, xs)] += lum * alpha
        bristle_weight[np.ix_(ys, xs)] += alpha

    cov = np.clip(coverage, 0, 1)
    bristle = np.where(bristle_weight > 1e-3, bristle_sum / np.maximum(bristle_weight, 1e-3), 0)
    painted = bristle_weight > 0.05
    lo, hi = np.percentile(bristle[painted], [3, 97])
    bristle = np.clip((bristle - lo) / max(hi - lo, 1e-3), 0, 1)
    bristle = np.where(painted, bristle, 0.5)

    out = np.zeros((HEIGHT, WIDTH, 4), np.uint8)
    out[..., 0] = (cov * 255).astype(np.uint8)
    out[..., 1] = (bristle * 255).astype(np.uint8)
    out[..., 3] = 255
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray(out, "RGBA").save(OUT)
    print("coverage mean %.2f, painted %.0f%%" % (cov.mean(), painted.mean() * 100), OUT)


if __name__ == "__main__":
    main()
