"""Bake the krater stage's back wall: ashlar in the dark behind the altar, caught by the brazier at its foot.

Writes the layout (courses and blocks) to Assets/Events/Krater/BackWall.json, which Assets/Editor/KraterBuilder.cs
turns into real geometry (each block a bevelled, slightly bulging slab standing proud of a recessed mortar bed), and
paints BackWall.png over the whole wall face: the generated limestone tile (Tools/Boards/gen/Troy_StoneTile.png)
sampled at its own spot per block, toned down to temple-interior stone, joints and block edges darkened, and the whole
wall fading to black upward and toward the sides, so it is felt more than seen (as the board back edges do).
Smoothness rides in the alpha.

The texture maps the wall rect planar: u = (x - X0) / WIDTH, v = y / HEIGHT, in the wall's own units (the stage's).

    python Tools/Events/krater_wall.py
"""
import json
import math
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
STONE = os.path.join(ROOT, 'Tools', 'Boards', 'gen', 'Troy_StoneTile.png')
OUT_DIR = os.path.join(ROOT, 'Assets', 'Events', 'Krater')

WIDTH, HEIGHT = 7.6, 2.0          # the wall, stage units; x runs -WIDTH/2..WIDTH/2, y 0..HEIGHT
X0 = -WIDTH / 2
TEX_W, TEX_H = 4096, 1078         # ~539 texels per unit, square
COURSE = (0.44, 0.58)             # course heights
PLINTH = 0.38                     # the bottom course, a little taller and set further forward
BLOCK = (0.95, 1.75)              # block widths
JOINT = 0.014                     # gap between blocks (the mortar bed shows in it)
TILE_UNITS = 1.4                  # one repeat of the stone tile
FADE_UP = (0.3, 1.3)              # the stone darkens to black between these heights
FADE_SIDE = (2.0, 3.6)            # ...and toward the sides (|x|)
STONE_TONE = np.array([1.0, 0.9, 0.78], np.float32)   # warm it toward the firelit floor
STONE_LUM = 0.13                  # mean display value of the stone


def layout(rng):
    courses = []
    y = 0.0
    first = True
    while y < HEIGHT - 1e-3:
        h = PLINTH if first else float(rng.uniform(*COURSE))
        if HEIGHT - (y + h) < COURSE[0] * 0.7:
            h = HEIGHT - y
        joints = []
        x = X0 - float(rng.uniform(0.0, BLOCK[1]))
        while x < -X0:
            joints.append(x)
            x += float(rng.uniform(*BLOCK)) * (1.3 if first else 1.0)
        joints.append(x)
        blocks = []
        for a, b in zip(joints[:-1], joints[1:]):
            x0, x1 = max(a, X0), min(b, -X0)
            if x1 - x0 < 0.05:
                continue
            blocks.append({
                'x0': round(x0, 4), 'x1': round(x1, 4), 'y0': round(y, 4), 'y1': round(y + h, 4),
                'proud': round(float(rng.uniform(0.02, 0.045)) + (0.03 if first else 0.0), 4),
                'bulge': round(float(rng.uniform(0.004, 0.014)), 4),
                'value': round(float(rng.uniform(0.82, 1.12)), 3),
                'ox': round(float(rng.uniform(0, 40)), 3), 'oy': round(float(rng.uniform(0, 40)), 3),
            })
        courses.append(blocks)
        y += h
        first = False
    return [b for c in courses for b in c]


def tileable(img, blend=0.25):
    h, w = img.shape[:2]
    shifted = np.roll(np.roll(img, h // 2, 0), w // 2, 1)
    yy = np.abs(np.arange(h, dtype=np.float32) / (h - 1) - 0.5) * 2
    xx = np.abs(np.arange(w, dtype=np.float32) / (w - 1) - 0.5) * 2
    edge = np.maximum(yy[:, None], xx[None, :])
    t = np.clip((edge - (1 - blend * 2)) / (blend * 2), 0, 1)
    t = (t * t * (3 - 2 * t))[..., None]
    return img * (1 - t) + shifted * t


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def main():
    rng = np.random.default_rng(1331)
    blocks = layout(rng)

    stone = np.asarray(Image.open(STONE).convert('RGB'), np.float32) / 255.0
    stone = tileable(stone)
    lum = stone @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    stone = stone * STONE_TONE * (STONE_LUM / float(lum.mean()))
    th, tw = stone.shape[:2]

    xs = X0 + (np.arange(TEX_W, dtype=np.float32) + 0.5) / TEX_W * WIDTH
    ys = (np.arange(TEX_H, dtype=np.float32) + 0.5) / TEX_H * HEIGHT
    X, Y = np.meshgrid(xs, ys)
    col = np.zeros((TEX_H, TEX_W, 3), np.float32)
    smooth = np.full((TEX_H, TEX_W), 0.18, np.float32)
    # The mortar bed: darker, rougher.
    col[:] = stone.mean((0, 1)) * 0.35

    for b in blocks:
        x0, x1, y0, y1 = b['x0'] + JOINT / 2, b['x1'] - JOINT / 2, b['y0'] + JOINT / 2, b['y1'] - JOINT / 2
        ix0, ix1 = int(math.floor((x0 - X0) / WIDTH * TEX_W)), int(math.ceil((x1 - X0) / WIDTH * TEX_W))
        iy0, iy1 = int(math.floor(y0 / HEIGHT * TEX_H)), int(math.ceil(y1 / HEIGHT * TEX_H))
        ix0, iy0 = max(ix0, 0), max(iy0, 0)
        ix1, iy1 = min(ix1, TEX_W), min(iy1, TEX_H)
        bx, by = X[iy0:iy1, ix0:ix1], Y[iy0:iy1, ix0:ix1]
        u = ((bx / TILE_UNITS + b['ox']) % 1.0) * tw
        v = ((-by / TILE_UNITS + b['oy']) % 1.0) * th
        s = stone[v.astype(np.int64) % th, u.astype(np.int64) % tw]
        # Edges of the block a touch darker (worn arrises catch dirt), the face's centre a touch lighter.
        d = np.minimum(np.minimum(bx - x0, x1 - bx), np.minimum(by - y0, y1 - by))
        edge = 0.72 + 0.28 * smoothstep(0.0, 0.05, d)
        inside = (d >= 0)[..., None]
        block_col = s * b['value'] * edge[..., None]
        col[iy0:iy1, ix0:ix1] = np.where(inside, block_col, col[iy0:iy1, ix0:ix1])
        smooth[iy0:iy1, ix0:ix1] = np.where(d >= 0, 0.2, smooth[iy0:iy1, ix0:ix1])

    fade = (1 - smoothstep(*FADE_UP, Y)) * (1 - smoothstep(*FADE_SIDE, np.abs(X)))
    col *= (0.04 + 0.96 * fade)[..., None]

    rgba = np.concatenate([col, smooth[..., None]], axis=2)[::-1]      # row 0 = top of the wall (v = 1)
    Image.fromarray(np.clip(rgba * 255 + 0.5, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT_DIR, 'BackWall.png'))
    data = {'width': WIDTH, 'height': HEIGHT, 'joint': JOINT, 'blocks': blocks}
    with open(os.path.join(OUT_DIR, 'BackWall.json'), 'w') as f:
        json.dump(data, f, indent=1)
    print('wrote BackWall.png (%dx%d) and BackWall.json, %d blocks' % (TEX_W, TEX_H, len(blocks)))


if __name__ == '__main__':
    main()
