"""Textures for the god fight stage (GodStage): the stone and
gold key band of the gods' portrait holder.

    python Tools/Hubris/make_god_stage.py
Output: Assets/Resources/Hubris/GodStage/*.png. Requires numpy and Pillow. Then Tools > Hubris > Build God Stage.
"""
import os
import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Hubris", "GodStage")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(12)
BLACK = (14, 11, 10)


def noise(h, w, cells, seed):
    r = np.random.default_rng(seed)
    small = Image.fromarray((r.random((max(2, int(cells * h / w)), cells)) * 255).astype(np.uint8))
    return np.asarray(small.resize((w, h), Image.BICUBIC), float) / 255 - 0.5


def step(d, soft=2.0):
    return np.clip(0.5 - d / soft, 0, 1)


def save(name, rgb, a):
    out = np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(os.path.join(OUT, name))


def marble():
    n = 1024
    big = noise(n, n, 5, 20) * 26 + noise(n, n, 14, 21) * 12
    y, x = np.mgrid[0:n, 0:n].astype(float)
    rgb = np.ones((n, n, 3)) * (178, 172, 160) + big[..., None]
    # a few deliberate veins
    for i in range(5):
        slope, off = rng.uniform(-0.8, 0.8), rng.uniform(0, n)
        path = off + slope * x + noise(n, n, 6, 30 + i) * 260 + noise(n, n, 24, 40 + i) * 40
        dist = np.abs((y - path + n / 2) % n - n / 2)
        rgb -= (np.exp(-(dist / 5) ** 2) * 46 + np.exp(-(dist / 26) ** 2) * 12)[..., None] * (1.0, 1.0, 0.9)
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "GodMarble.png"))


def key():
    """Gold meander on black glaze, tiling along x."""
    c, cols, rows = 32, 8, 8
    g = np.zeros((rows, cols))
    g[0, :] = g[7, :] = 1
    g[2, 0:6] = 1; g[2:7, 0] = 0
    pattern = ["11111111", "00000000", "11111110", "10000010", "10111010", "10100010", "10111110", "11111111"]
    pattern = ["11111111", "00000000", "01111110", "01000010", "01011010", "11010011", "00000000", "11111111"]
    g = np.array([[int(v) for v in row] for row in pattern], float)
    a = np.kron(np.tile(g, (1, 4)), np.ones((c, c)))
    h, w = a.shape
    a = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), float) / 255
    a = np.clip((a + noise(h, w, 80, 50) * 0.35 - 0.5) * 6 + 0.5, 0, 1)[..., None]
    gold = np.array((176, 132, 58)) + noise(h, w, 40, 51)[..., None] * 60
    Image.fromarray(np.clip(np.array(BLACK) * 1.3 * (1 - a) + gold * a, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "GodKey.png"))


marble(); key()
