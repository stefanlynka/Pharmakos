"""Paints the three textures behind the throne room's lightning (3DAreas/MenuTemple/Lightning):

    TempleStormSky.png   storm clouds seen through the clerestory windows (the Sky plane, tinted by TempleSky's
                         _BaseColor: nearly black at rest, lit by MenuIntro.SkyFlashColor in the flash)
    ThroneGlow.png       the light that pours in behind Hades' throne: a pool that dies to black before it reaches the
                         corners, with shafts falling from the windows and smoke in it (additive, black = nothing)
    ThroneGlowSide.png   the same, weaker, for the side walls

They are laid down as short brush strokes, so up close they are paint like the rest of the game, not a gradient.
    python Tools/MainMenu/storm_backdrop.py      Requires numpy, opencv.
"""
import os
import cv2
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "MenuTemple", "Textures")
rng = np.random.default_rng(11)


def noise(w, h, cells, octaves=5, stretch=1.0):
    out, amp, total = np.zeros((h, w), np.float32), 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        g = rng.random((max(2, int(c * h / w * stretch) + 2), int(c) + 2)).astype(np.float32)
        out += amp * cv2.resize(g, (w, h), interpolation=cv2.INTER_CUBIC)
        total += amp
        amp *= 0.55
    return out / total


def paint(image, sizes, density=1.0):
    """Repaints an image with bristly strokes that follow its contours, large to small."""
    h, w = image.shape[:2]
    grey = cv2.GaussianBlur(image.mean(axis=2), (0, 0), 6)
    angle = np.arctan2(cv2.Sobel(grey, cv2.CV_32F, 0, 1), cv2.Sobel(grey, cv2.CV_32F, 1, 0)) + np.pi / 2
    out = cv2.GaussianBlur(image, (0, 0), 12)
    for size in sizes:
        for _ in range(int(density * w * h / (size * size * 1.6))):
            x, y = int(rng.integers(0, w)), int(rng.integers(0, h))
            a, length = angle[y, x] + rng.normal(0, 0.25), size * rng.uniform(1.2, 2.6)
            colour = image[y, x] * rng.uniform(0.86, 1.14)
            dx, dy = np.cos(a), np.sin(a)
            for _ in range(5):  # the bristles
                o = rng.uniform(-0.5, 0.5) * size
                p = (int(x - dx * length / 2 - dy * o), int(y - dy * length / 2 + dx * o))
                q = (int(x + dx * length / 2 - dy * o), int(y + dy * length / 2 + dx * o))
                cv2.line(out, p, q, (colour * rng.uniform(0.9, 1.1)).tolist(), max(1, int(size * 0.3)), cv2.LINE_AA)
    return cv2.GaussianBlur(out, (0, 0), 0.8)


def save(name, rgb):
    rgb = np.clip(rgb, 0, 1) + rng.normal(0, 0.004, rgb.shape)
    cv2.imwrite(os.path.join(OUT, name), (np.clip(rgb[..., ::-1], 0, 1) * 255 + 0.5).astype(np.uint8))


def storm_sky(w=2048, h=512):
    n, m = noise(w, h, 7, 6, 1.7), noise(w, h, 18, 4, 1.5)
    cloud = np.clip((n - 0.40) * 3.4, 0, 1) * (0.55 + 0.6 * m)
    x, y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h))
    lit = sum(np.exp(-(((x - cx) / 0.085) ** 2 + ((y - 0.45) / 0.55) ** 2)) for cx in (0.196, 0.703))  # round the bolts
    v = cloud * (0.20 + 1.25 * lit)
    rgb = np.stack([v * 0.78, v * 0.86, v * 1.0], axis=2).astype(np.float32)
    save("TempleStormSky.png", paint(rgb, (34, 18, 10)))


def throne_glow(w=2048, h=1152):
    x, y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(0, 1, h))
    pool = 0.72 * np.exp(-((x / 0.36) ** 2 + ((y - 0.45) / 0.32) ** 2)) + 0.34 * np.exp(-((x / 0.72) ** 2 + ((y - 0.52) / 0.36) ** 2))
    shafts = np.zeros((h, w))
    for i in range(9):  # one from each window, leaning out from the middle as it falls
        cx = (i - 4) * 0.222
        lean, spread = cx * 0.30 * (y - 0.18), 0.045 + 0.10 * np.clip(y - 0.18, 0, 1)
        shafts += np.exp(-((x - cx - lean) / spread) ** 2) * np.clip((y - 0.15) / 0.05, 0, 1) * np.exp(-np.clip(y - 0.18, 0, 1) * 2.6) * np.exp(-(cx / 0.55) ** 2)
    smoke = 0.55 + 0.75 * np.clip((noise(w, h, 5, 6) - 0.33) * 2.6, 0, 1)
    edge = np.clip((1 - np.abs(x)) / 0.32, 0, 1) ** 1.5 * np.clip(y / 0.10, 0, 1) * np.clip((1 - y) / 0.30, 0, 1)
    v = (0.95 * pool + 0.60 * shafts) * smoke * edge
    rgb = np.stack([v * 0.74, v * 0.84, v * 1.0], axis=2).astype(np.float32)
    save("ThroneGlow.png", soft_paint(rgb) * np.clip(edge * 3, 0, 1)[..., None])


def side_glow(w=1024, h=768):
    """The same light spilling onto the side walls, much weaker, for the gods seated along them to stand against."""
    x, y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(0, 1, h))
    edge = np.clip((1 - np.abs(x)) / 0.5, 0, 1) ** 1.3 * np.clip(y / 0.25, 0, 1) * np.clip((1 - y) / 0.25, 0, 1)
    v = 0.30 * np.exp(-((x / 0.62) ** 2 + ((y - 0.55) / 0.32) ** 2)) * (0.6 + 0.7 * np.clip((noise(w, h, 5, 5) - 0.33) * 2.6, 0, 1)) * edge
    rgb = np.stack([v * 0.74, v * 0.84, v * 1.0], axis=2).astype(np.float32)
    save("ThroneGlowSide.png", soft_paint(rgb) * np.clip(edge * 3, 0, 1)[..., None])


def soft_paint(rgb):
    """Light in the air, not a painted wall: the strokes only just show through the haze."""
    return 0.45 * paint(rgb, (70, 40, 22), 0.8) + 0.55 * cv2.GaussianBlur(rgb, (0, 0), 14)


storm_sky()
throne_glow()
side_glow()
