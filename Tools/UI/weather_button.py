"""Weathered button sprite: Tools/UI/Button3_source.png -> Assets/Resources/Images/UI/Button3.png.

Keeps the source's shapes (rim, Greek key, field) and its 9-slice layout, and adds:
  - a deeper, redder fired-clay fill (CLAY_GAIN)
  - a convex "pillow" falloff and a top-lit bevel, only inside the border band, so the
    centre (under the label) stays brightest and readable
  - low-frequency clay mottling and worn black glaze, periodic with the tiled centre so
    tiled edges and centre repeat without seams
  - sparse pits, denser towards the edges

The sprite is drawn Image type Tiled at about 1/8 scale (Pixels Per Unit Multiplier 8.2) with
no mipmaps, so every feature is kept above ~20 source px or it would shimmer.

Run:  python Tools/UI/weather_button.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Tools", "UI", "Button3_source.png")
DST = os.path.join(ROOT, "Assets", "Resources", "Images", "UI", "Button3.png")

# 9-slice border from Button3.png.meta (Unity: x=left, y=bottom, z=right, w=top).
B_LEFT, B_BOTTOM, B_RIGHT, B_TOP = 230, 227, 212, 200

SEED = 7
CLAY_GAIN = np.array([0.94, 0.86, 0.83])  # (213,117,66) -> ~(200,101,55): deeper, redder
INK_WEAR = (58, 34, 22)                    # worn black glaze shows warm brown
INK_WEAR_AMOUNT = 0.55                     # max blend of ink towards INK_WEAR
MOTTLE = 0.055                             # +- value variation of the clay
MOTTLE_HUE = 0.03                          # +- red/yellow shift of the clay
PILLOW = 0.22                              # darkening at the outer edge (0 at the slice line)
BEVEL_TOP = 0.40                           # rim highlight on the top edge
BEVEL_BOTTOM = 0.50                        # rim shadow on the bottom edge
BEVEL_SIDE = 0.06                          # rim shadow on the sides
RIM = 22                                   # rim width (outside the outer black line)
PITS = 200                                 # pit count per tile period
PIT_DARK = 0.20


def periodic_noise(u, v, pu, pv, kmin, kmax, n, rng):
    """Sum of random Fourier waves with whole cycles per period: tiles seamlessly."""
    out = np.zeros_like(u)
    for _ in range(n):
        kx = rng.integers(-kmax, kmax + 1)
        ky = rng.integers(-kmax, kmax + 1)
        if max(abs(kx), abs(ky)) < kmin:
            continue
        ph = rng.uniform(0, 2 * np.pi)
        amp = 1.0 / np.hypot(kx, ky)
        out += amp * np.cos(2 * np.pi * (kx * u / pu + ky * v / pv) + ph)
    out -= out.mean()
    return out / (np.abs(out).max() + 1e-9)


def main():
    rng = np.random.default_rng(SEED)
    im = Image.open(SRC).convert("RGBA")
    a = np.asarray(im).astype(np.float64) / 255.0
    rgb, alpha = a[..., :3], a[..., 3]
    h, w = alpha.shape
    y, x = np.mgrid[0:h, 0:w].astype(np.float64)

    pu, pv = w - B_LEFT - B_RIGHT, h - B_TOP - B_BOTTOM  # centre tile size
    u, v = x - B_LEFT, y - B_TOP

    # Ink amount from luminance: clay ~0.55, glaze ~0.07.
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722])
    ink = np.clip((0.40 - lum) / (0.40 - 0.10), 0, 1)

    # Distances to each outer edge, and edge falloff that reaches 0 at each slice line.
    dl, dr, dt, db = x, w - 1 - x, y, h - 1 - y

    def fall(d, border, power=1.6):
        return np.clip(1 - d / border, 0, 1) ** power

    edge = np.maximum.reduce([fall(dl, B_LEFT), fall(dr, B_RIGHT), fall(dt, B_TOP), fall(db, B_BOTTOM)])

    # Clay mottling: broad (2-6 cycles per tile) plus finer (7-14), and a hue drift.
    broad = periodic_noise(u, v, pu, pv, 1, 6, 40, rng)
    fine = periodic_noise(u, v, pu, pv, 7, 14, 60, rng)
    hue = periodic_noise(u, v, pu, pv, 1, 4, 24, rng)
    wear = periodic_noise(u, v, pu, pv, 2, 9, 50, rng)

    value = 1 + MOTTLE * (0.75 * broad + 0.35 * fine) * (1 + 0.8 * edge)
    clay = rgb * CLAY_GAIN * value[..., None]
    hue_shift = np.stack([1 + MOTTLE_HUE * hue, 1 - 0.3 * MOTTLE_HUE * hue, 1 - MOTTLE_HUE * hue], -1)
    clay *= hue_shift

    # Worn glaze: patches where the black is rubbed towards warm brown, more near the edges.
    wear_amt = np.clip(0.5 + 0.9 * wear, 0, 1) ** 2 * INK_WEAR_AMOUNT * (0.55 + 0.45 * edge)
    worn = np.array(INK_WEAR) / 255.0
    out = clay + (worn - clay) * (ink * wear_amt)[..., None]

    # Pillow: the tile curves away from the light towards its edges.
    shade = 1 - PILLOW * edge

    # Rim bevel (outside the outer black line): lit on top, shadowed below, a little on the sides.
    def rim(d):
        return np.clip(1 - d / RIM, 0, 1) ** 0.8

    shade += BEVEL_TOP * rim(dt) - BEVEL_BOTTOM * rim(db) - BEVEL_SIDE * (rim(dl) + rim(dr))
    # Soft occlusion from the bottom edge creeping in (the slab's underside turning away).
    shade -= 0.06 * fall(db, B_BOTTOM, 3.0)

    # Pits: small soft dark spots, wrapped in tile space, denser near the edges.
    pits = np.ones((h, w))
    n = 0
    while n < PITS:
        pu0, pv0 = rng.uniform(0, pu), rng.uniform(0, pv)
        r = rng.uniform(9, 20)
        for ox in (-pu, 0, pu, 2 * pu):
            for oy in (-pv, 0, pv, 2 * pv):
                cx, cy = pu0 + ox + B_LEFT, pv0 + oy + B_TOP
                if not (-r <= cx < w + r and -r <= cy < h + r):
                    continue
                ex = max(1 - min(cx, w - 1 - cx) / B_LEFT, 1 - min(cy, h - 1 - cy) / B_TOP, 0)
                keep = 0.04 + 0.96 * ex ** 0.7  # fewer pits in the middle, under the label
                if rng.uniform() > keep:
                    continue
                x0, x1 = int(max(cx - r - 2, 0)), int(min(cx + r + 3, w))
                y0, y1 = int(max(cy - r - 2, 0)), int(min(cy + r + 3, h))
                if x0 >= x1 or y0 >= y1:
                    continue
                yy, xx = np.mgrid[y0:y1, x0:x1]
                d = np.hypot(xx - cx, yy - cy) / r
                spot = np.clip(1 - d, 0, 1) ** 1.5
                pits[y0:y1, x0:x1] *= 1 - PIT_DARK * spot
        n += 1

    out = out * shade[..., None] * pits[..., None]
    out = np.clip(out, 0, 1)
    res = np.dstack([out, alpha])
    Image.fromarray((res * 255 + 0.5).astype(np.uint8), "RGBA").save(DST, optimize=True)

    cy0, cx0 = B_TOP + pv // 2, B_LEFT + pu // 2
    print("centre clay", (out[cy0 - 40:cy0 + 40, cx0 - 40:cx0 + 40] * 255).reshape(-1, 3).mean(0).round(1))
    print("wrote", DST)


if __name__ == "__main__":
    main()
