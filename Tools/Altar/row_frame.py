"""Paints the thin terracotta frame round each row of the starting devotion screen, straight onto the altar's black
glaze (it replaced a glossy marble slab, 2026-12). One brush line on a transparent ground: its width and edge waver a
little and the slip is thinner in places, so it reads as painted, not ruled.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_RowFrame.png (the row's sheet is 53 x 12 units).

Usage: python Tools/Altar/row_frame.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

TERRACOTTA = (174, 92, 78)          # the altar band's line colour (key_band.py, wave_band.py)
WIDTH, HEIGHT = 53.0, 12.0          # the row's sheet, world units
SIZE = (2048, 464)
INSET = 0.45                        # middle of the line from the sheet's edge
LINE = 0.2                          # line thickness
CORNER = 0.35                       # corner radius: a brush doesn't turn a square corner
OUT = Path(__file__).resolve().parents[2] / "Assets/MeshyImports/RewardAltar/RewardAltar_RowFrame.png"

rng = np.random.default_rng(7)


def waver(coord, period, amount):
    """Smooth noise along the line, in units."""
    knots = rng.uniform(-1, 1, int(max(WIDTH, HEIGHT) / period) + 4)
    x = coord / period
    i = np.floor(x).astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    return amount * (knots[i] * (1 - f) + knots[i + 1] * f)


def main():
    ss = 2
    w, h = SIZE[0] * ss, SIZE[1] * ss
    x, y = np.meshgrid((np.arange(w) + 0.5) / w * WIDTH, (np.arange(h) + 0.5) / h * HEIGHT)
    cx, cy = np.abs(x - WIDTH / 2), np.abs(y - HEIGHT / 2)
    horizontal = HEIGHT / 2 - cy < WIDTH / 2 - cx      # the nearest side is the top or bottom one
    along = np.where(horizontal, x, y)
    # The wavering dies away toward the corners, so the sides meet cleanly
    to_corner = np.where(horizontal, WIDTH / 2 - cx, HEIGHT / 2 - cy) - INSET
    steady = np.clip(to_corner / 1.5, 0, 1)

    qx, qy = cx - (WIDTH / 2 - INSET - CORNER), cy - (HEIGHT / 2 - INSET - CORNER)
    distance = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - CORNER
    distance = distance + steady * (waver(along, 5.0, 0.025) + waver(along, 1.1, 0.01))
    half = LINE / 2 + steady * waver(along, 3.0, 0.02)

    pixel = WIDTH / w
    line = np.clip((half - np.abs(distance)) / (pixel * 2) + 0.5, 0, 1)
    slip = np.clip(0.9 + steady * (waver(along, 2.2, 0.1) + waver(along, 0.35, 0.05)), 0.7, 1.0)

    alpha = (line * slip * 255).astype(np.uint8)
    rgb = np.empty((h, w, 4), np.uint8)
    rgb[..., :3] = TERRACOTTA
    rgb[..., 3] = alpha
    Image.fromarray(rgb).resize(SIZE, Image.LANCZOS).save(OUT)
    print(OUT)


main()
