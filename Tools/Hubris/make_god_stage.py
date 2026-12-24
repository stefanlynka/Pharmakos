"""Textures for the god fight stage (GodStage, HubrisMoment): the eye-cup eyes of the HECATOMB moment, and the stone and
gold key band of the gods' portrait holder.

    python Tools/Hubris/make_god_stage.py
Output: Assets/Resources/Hubris/GodStage/*.png. Requires numpy and Pillow. Then Tools > Hubris > Build God Stage.

The eyes are the apotropaic eyes painted on Greek drinking cups: an almond with a long tear duct, a black outline
reserved in clay, and an iris of concentric rings. White parts of EyeRing are tinted to the god's colour in game.
"""
import os
import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Hubris", "GodStage")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(12)
BONE, BLACK, CLAY = (226, 212, 184), (14, 11, 10), (196, 92, 46)


def noise(h, w, cells, seed):
    r = np.random.default_rng(seed)
    small = Image.fromarray((r.random((max(2, int(cells * h / w)), cells)) * 255).astype(np.uint8))
    return np.asarray(small.resize((w, h), Image.BICUBIC), float) / 255 - 0.5


def step(d, soft=2.0):
    return np.clip(0.5 - d / soft, 0, 1)


def save(name, rgb, a):
    out = np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1) * 255]).astype(np.uint8)
    Image.fromarray(out, "RGBA").save(os.path.join(OUT, name))


def almond(w, h):
    """Signed distance (roughly, in px) to the eye's edge: right end is the tear duct, long and drooping."""
    y, x = np.mgrid[0:h, 0:w].astype(float)
    u = (x - w * 0.445) / (w * 0.395)
    droop = np.where(u > 0.35, (np.maximum(u - 0.35, 0)) ** 1.6 * 0.42, 0)
    v = (y - h * 0.47) / (h * 0.40) - droop
    lens = np.where(u < 0, 1 - np.abs(u) ** 2.0, (1 - np.clip(u, 0, 1.12) / 1.12) ** 0.85 * (1 + 0.55 * np.clip(u, 0, 1)))
    upper = 0.86 * lens
    lower = 1.0 * lens
    half = np.where(v < 0, upper, lower)
    d = (np.abs(v) - half) * h * 0.40
    return d + noise(h, w, 26, 3) * 9 + noise(h, w, 90, 4) * 4


def eyes():
    w, h = 1024, 512
    d = almond(w, h)
    streak = noise(h, w, 60, 7) * 16
    # the white of the eye, also the mask the iris is clipped to
    rgb = np.ones((h, w, 3)) * BONE + streak[..., None]
    shade = np.clip((-d) / 90, 0, 1)[..., None]
    save("EyeWhite.png", rgb * (0.55 + 0.45 * shade), step(d + 10))
    # outline: a thick black line reserved in clay
    black, clay = step(np.abs(d + 4) - 17), step(np.abs(d - 18) - 8)
    a = np.maximum(black, clay)
    rgb = np.where((black > 0.5)[..., None], BLACK, np.array(CLAY) + streak[..., None])
    # the tear duct thins out like the end of a brush stroke instead of stopping at the texture's edge
    ramp = np.clip((w - 14 - np.arange(w)) / 80.0, 0, 1)[None, :]
    a = np.clip(a * 1.6 * ramp - 0.6 * (1 - ramp) + noise(h, w, 70, 13) * (1 - ramp), 0, 1) * (ramp > 0)
    save("EyeOutline.png", rgb, a)
    n = 512
    y, x = np.mgrid[0:n, 0:n].astype(float)
    r = np.hypot(x - n / 2, y - n / 2) + noise(n, n, 20, 8) * 8
    rgb = np.ones((n, n, 3)) * BLACK
    ring = lambda a0, b0: (step(a0 - r) * step(r - b0))[..., None]
    st = noise(n, n, 50, 9)[..., None] * 24
    rgb = rgb * (1 - ring(168, 206)) + (np.array(CLAY) + st) * ring(168, 206)
    save("EyeIris.png", rgb, step(r - 244))
    glow = step(np.abs(r - 122) - 15) + 0.35 * np.exp(-((r - 122) / 34) ** 2)
    save("EyeRing.png", np.ones((n, n, 3)) * 255, glow)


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


eyes(); marble(); key()
