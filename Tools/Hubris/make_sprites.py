"""Sprites for the Hubris counter (HubrisHud).

Writes, into Assets/Resources/Hubris/:
  Bucranium.png   - an ox skull with its horns, white on transparent: one mark of the counter's frieze (tinted per
                    offering in the HUD). The bucranium is the Greek emblem of sacrifice, carved on altars and friezes.
  CounterDisc.png - the counter's body: a black-glaze dish seen from above, with a fired-clay rim (tongues and a wave
                    crest, like the discard bowl) and a sunk channel for the ring of marks.
  CounterRing.png - a plain white ring that fits the channel; the HUD cuts it into one segment per offering.
  CounterGlow.png - a soft white glow, behind the skull.
  IreVignette.png - a soft white frame, clear in the middle and dense at the edges: the Ire's tint (tinted per god).

Drawn at 4x and downsampled for clean edges. Edit the shapes here and rerun rather than painting the PNGs:
  python Tools/Hubris/make_sprites.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Hubris")


def mirror(points, width):
    return [(width - x, y) for (x, y) in points]


def bucranium(size=128, scale=4):
    s = size * scale
    k = s / 512.0
    img = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(img)

    def P(points):
        return [(x * k, y * k) for (x, y) in points]

    # Skull: a broad brow narrowing to a rounded muzzle.
    skull = [(150, 150), (362, 150), (372, 200), (350, 270), (318, 360), (300, 430), (288, 462),
             (256, 474), (224, 462), (212, 430), (194, 360), (162, 270), (140, 200)]
    d.polygon(P(skull), fill=255)
    d.ellipse(P([(146, 112), (366, 210)]), fill=255)

    # Horns: thick at the brow, sweeping out and up to a point.
    horn = [(168, 168), (120, 176), (82, 166), (52, 140), (32, 104), (24, 62), (30, 40),
            (44, 62), (56, 96), (80, 120), (112, 132), (150, 130), (176, 132)]
    d.polygon(P(horn), fill=255)
    d.polygon(P(mirror(horn, 512)), fill=255)

    # Eye sockets, nostrils and a brow line cut through, as on a carved metope.
    for cx, cy, rx, ry in [(204, 236, 24, 20), (308, 236, 24, 20)]:
        d.ellipse(P([(cx - rx, cy - ry), (cx + rx, cy + ry)]), fill=0)
    for cx in (236, 276):
        d.ellipse(P([(cx - 9, 420), (cx + 9, 444)]), fill=0)
    d.line(P([(256, 168), (256, 330)]), fill=0, width=int(10 * k))

    alpha = img.resize((size, size), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def vignette(width=512, height=288):
    img = Image.new("L", (width, height), 0)
    px = img.load()
    for y in range(height):
        for x in range(width):
            nx = (x + 0.5) / width * 2 - 1
            ny = (y + 0.5) / height * 2 - 1
            # Distance to the frame, rounder in the corners.
            r = (abs(nx) ** 3.2 + abs(ny) ** 3.2) ** (1 / 3.2)
            t = min(1.0, max(0.0, (r - 0.6) / 0.42))
            t = t * t * (3 - 2 * t)
            px[x, y] = int(255 * t)
    img = img.filter(ImageFilter.GaussianBlur(4))
    out = Image.new("RGBA", (width, height), (255, 255, 255, 0))
    out.putalpha(img)
    return out


def noise(size, cells, seed):
    r = np.random.default_rng(seed).random((cells, cells))
    im = Image.fromarray((r * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
    return np.asarray(im, float) / 255 - 0.5


# Radii of the counter, as shares of the sprite's half width. The channel and CounterRing must agree.
RIM_OUT, RIM_IN, CHANNEL_OUT, CHANNEL_IN = 0.95, 0.76, 0.735, 0.555


def polar(size):
    y, x = np.mgrid[0:size, 0:size].astype(float)
    x, y = (x + 0.5) / size * 2 - 1, (y + 0.5) / size * 2 - 1
    return x, y, np.hypot(x, y), np.arctan2(y, x)


def counter_disc(size=512, scale=2):
    s = size * scale
    x, y, r, a = polar(s)
    r = r + noise(s, 24, 1) * 0.008                       # thrown by hand, not turned on a lathe
    px = 2.0 / s
    inside = lambda edge: np.clip((edge - r) / (2 * px) + 0.5, 0, 1)
    band = lambda lo, hi: inside(hi) * (1 - inside(lo))

    glaze = np.array((27, 21, 19), float)
    clay = np.array((158, 74, 40), float)
    dark = np.array((13, 10, 9), float)
    col = np.ones((s, s, 3)) * glaze

    # Clay rim: a running wave between two lines
    col = np.where(band(RIM_IN, RIM_OUT)[..., None] > 0.5, clay, col)
    waves = 22
    u = (a / (2 * math.pi) * waves) % 1.0
    v = (r - RIM_IN) / (RIM_OUT - RIM_IN)                  # 0 inside, 1 outside
    crest = 0.24 + 0.50 * np.clip(u / 0.72, 0, 1) ** 1.6 * (u < 0.72)
    curl = np.hypot((u - 0.66) * 1.35, v - 0.55)
    wave = (v > 0.14) & ((v < crest) | ((curl < 0.24) & (curl > 0.0))) & (v < 0.80)
    eye = np.hypot((u - 0.60) * 1.35, v - 0.50) < 0.09
    col = np.where((wave & ~eye)[..., None], glaze * 0.9, col)
    lines = band(RIM_OUT - 0.022, RIM_OUT - 0.012) + band(RIM_IN + 0.010, RIM_IN + 0.018)
    col = col * (1 - 0.8 * lines[..., None]) + glaze * 0.8 * lines[..., None]

    # The channel the marks sit in, and a thin clay line round the centre
    ch = band(CHANNEL_IN, CHANNEL_OUT)[..., None]
    col = col * (1 - ch) + dark * ch
    ln = band(CHANNEL_IN - 0.035, CHANNEL_IN - 0.022)[..., None]
    col = col * (1 - ln) + clay * 0.8 * ln

    # Relief, lit from the upper left: a raised rim, a sunk channel, a shallow bowl
    h = np.zeros((s, s))
    mid = (RIM_IN + RIM_OUT) / 2
    h += 0.055 * np.clip(1 - ((r - mid) / (RIM_OUT - mid)) ** 4, 0, 1)
    h -= 0.022 * np.clip(band(CHANNEL_IN, CHANNEL_OUT), 0, 1)
    h += 0.05 * np.clip(r / CHANNEL_IN, 0, 1) ** 2 * (r < CHANNEL_IN) - 0.05 * (r < CHANNEL_IN)
    h += noise(s, 60, 2) * 0.004
    k = np.exp(-0.5 * (np.arange(-14, 15) / (s / 220)) ** 2)
    k /= k.sum()
    for axis in (0, 1):
        h = np.apply_along_axis(lambda line: np.convolve(line, k, mode="same"), axis, h)
    gy, gx = np.gradient(h, px)
    shade = np.clip(1 + (gx * 0.55 + gy * 0.8) * 1.1, 0.35, 1.9)
    col = col * shade[..., None]
    # Glaze sheen: one soft highlight, never a mirror
    sheen = np.exp(-(((x + 0.33) / 0.42) ** 2 + ((y + 0.42) / 0.22) ** 2)) * 16
    col += sheen[..., None] * np.array((1.0, 0.9, 0.82))
    col *= (1 + noise(s, 40, 3) * 0.22 + noise(s, 160, 4) * 0.10)[..., None]

    body = inside(RIM_OUT)
    shadow = np.clip(1 - (np.hypot(x - 0.012, y - 0.03) - 0.90) / 0.10, 0, 1) ** 2 * 0.75
    alpha = body + (1 - body) * shadow
    rgb = col * body[..., None]
    rgb = np.where(alpha[..., None] > 0, rgb / np.maximum(alpha, 1e-4)[..., None], 0)
    out = np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(out, "RGBA").resize((size, size), Image.LANCZOS)


def counter_ring(size=512, scale=2):
    s = size * scale
    x, y, r, a = polar(s)
    r = r + noise(s, 40, 5) * 0.010
    px = 2.0 / s
    lo, hi = CHANNEL_IN + 0.022, CHANNEL_OUT - 0.022
    alpha = np.clip((hi - r) / (2 * px) + 0.5, 0, 1) * np.clip((r - lo) / (2 * px) + 0.5, 0, 1)
    v = np.clip((r - lo) / (hi - lo), 0, 1)
    light = 0.72 + 0.28 * np.sin(v * math.pi) + noise(s, 70, 6) * 0.22   # a rounded, brushed inlay
    g = np.clip(light, 0, 1) * 255
    out = np.dstack([g, g, g, alpha * 255]).astype(np.uint8)
    return Image.fromarray(out, "RGBA").resize((size, size), Image.LANCZOS)


def counter_glow(size=256):
    _, _, r, _ = polar(size)
    a = np.clip(1 - r, 0, 1) ** 2.2
    out = np.dstack([np.full((size, size, 3), 255.0), a * 255]).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def main():
    os.makedirs(OUT, exist_ok=True)
    counter_disc().save(os.path.join(OUT, "CounterDisc.png"))
    counter_ring().save(os.path.join(OUT, "CounterRing.png"))
    counter_glow().save(os.path.join(OUT, "CounterGlow.png"))
    bucranium(256).save(os.path.join(OUT, "Bucranium.png"))
    vignette().save(os.path.join(OUT, "IreVignette.png"))
    print("wrote", OUT)


if __name__ == "__main__":
    main()
