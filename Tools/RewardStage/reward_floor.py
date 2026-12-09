"""Paints the shared reward-stage floor: dark basalt flagstones sinking into black at the frame's edges.

  python Tools/RewardStage/reward_floor.py [--slabs] [--preview]

The reward screens (card, ritual, trinket, starter bundles) lay their choices on this floor in a pool of brazier light,
built like a combat board (Docs/StyleGuide.md, "The five layers": Stage). One texture set serves every area: the canvas
is a 2:1 rectangle in its own units (x -50..50, y -25..25, +y = away from the camera) and Tools > Reward Stage > Build
stretches it over each camera's footprint, so the fade always lands at the frame's edges.

The stone is a generated tile (gen/RewardTable_BasaltTile.png, FLUX 2 Pro through MCP for Unity's generate_image),
mixed at two scales so no repeat reads. Everything on it is drawn sparse and soft: no stacked noise layers.
--slabs adds flagstone joints. Tried and dropped: even irregular, they read as brickwork at the reward cameras' angle."""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'Boards'))

from boardgen import (Canvas, Noise, F32, lerp, smoothstep, blurf, normals, save_set, preview, load_rgb,  # noqa: E402
                      make_tileable, desaturate)
from boardkit import flagstones  # noqa: E402
from genkit import two_scale, tile_height, norm_lum, lum  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Materials', 'Stages', 'RewardFloor')
PREVIEW = os.path.join(ROOT, 'Claude', 'RewardStage')

RECT = (-50.0, 50.0, -25.0, 25.0)
SIZE = (4096, 2048)

MEAN = 0.12            # display-value mean of the stone before the fade (combat gaps read 0.08-0.20 lit)
TILE_SIZE = 13.0        # canvas units per repeat of the generated tile
SLAB = (17.0, 10.5)     # flagstone width, depth
JOINT = 0.32            # joint half-width (canvas units)


def stone_tile():
    img = load_rgb(os.path.join(HERE, 'gen', 'RewardTable_BasaltTile.png'))
    h, w, _ = img.shape
    c = int(min(h, w) * 0.04)                       # the generator leaves a dark rim on the image's edge
    img = img[c:h - c, c:w - c]
    l = lum(img)
    m = float(l.mean())
    # clamp outliers so no single bright fleck or dark pit repeats visibly
    k = np.clip(l, m * 0.55, m * 1.6) / np.maximum(l, 1e-4)
    return make_tileable(img * k[..., None])


def paint(plain=True):
    g = Canvas(RECT, SIZE)
    X, Y = g.X, g.Y
    n = Noise(41)
    t = stone_tile()

    alb = two_scale(n, t, X, Y, TILE_SIZE, offset=13)
    alb = desaturate(alb, 0.55)          # firelight brings the warmth; the stone stays near neutral
    alb = norm_lum(alb, MEAN)
    hgt = tile_height(alb, g, 0.9)

    # broad, quiet tone so the floor isn't uniform: worn paler where feet and offerings went, darker elsewhere
    tone = n.fbm(X, Y, 34, 3, offset=5)
    alb = alb * (0.88 + 0.24 * tone)[..., None]

    if not plain:
        # hand-laid, not a grid: joints wander (domain warp) and each course has its own stone length
        WX = X + 0.9 * (n.fbm(X, Y, 9, 3, offset=61) - 0.5) * 2
        WY = Y + 0.6 * (n.fbm(X, Y, 9, 3, offset=67) - 0.5) * 2
        course = np.floor((WY + 2.0) / SLAB[1])
        stretch = 0.75 + 0.5 * n.cellhash(course.astype(np.int64), course.astype(np.int64) * 7 + 3, 1)
        joint, sid, edge = flagstones(n, WX * stretch, WY + 2.0, SLAB[0], SLAB[1], gap=JOINT, stagger=0.5,
                                      jitter=0.6, offset=7)
        # each slab a touch lighter or darker, and set slightly unevenly
        alb = alb * (0.9 + 0.2 * sid)[..., None]
        hgt = hgt + (sid - 0.5) * 0.05
        # worn, rounded arrises: the slab falls away over its last half unit
        bevel = smoothstep(0.0, 0.55, edge)
        hgt = hgt - (1 - bevel) * 0.12
        # joints packed with dark grime, soft and a little irregular along their length
        irregular = 0.75 + 0.5 * n.fbm(X, Y, 3.5, 3, offset=17)
        j = 1 - smoothstep(JOINT * 0.2, JOINT * 1.4 * irregular, edge)
        # joints come and go with wear: packed full in places, open and dark in others
        open_ = 0.25 + 0.75 * smoothstep(0.3, 0.7, n.fbm(X, Y, 6, 3, offset=71))
        alb = alb * (1 - 0.5 * j * open_)[..., None]
        # the arris catches wear: a faint paler lip beside the joint
        lip = smoothstep(JOINT * 0.9, JOINT * 1.6, edge) * (1 - smoothstep(JOINT * 1.6, JOINT * 3.2, edge))
        alb = alb * (1 + 0.10 * lip)[..., None]

    # fade into darkness toward the frame's edges: the far edge to black (top-fade rule), the sides and the near edge
    # down hard, so the floor reads as lit by the pool, not as a mat
    far = smoothstep(8.0, 24.5, Y)
    side = smoothstep(22.0, 49.0, np.abs(X))
    near = smoothstep(-10.0, -24.5, Y)
    fade = np.clip(far * 1.0 + side * 0.85 + near * 0.55, 0, 1)
    fade = blurf(fade.astype(F32), 1.0, g)
    alb = alb * (1 - fade)[..., None]

    smooth = np.full(X.shape, 0.18, F32) + 0.08 * (1 - fade)
    nrm = normals(hgt, g, 1.0)
    os.makedirs(OUT, exist_ok=True)
    save_set(OUT, 'RewardFloor', g, np.clip(alb, 0, 1), nrm, smooth)
    return g, alb, nrm


if __name__ == '__main__':
    plain = '--slabs' not in sys.argv
    g, alb, nrm = paint(plain)
    if '--preview' in sys.argv:
        os.makedirs(PREVIEW, exist_ok=True)
        preview(os.path.join(PREVIEW, 'floor_%s.png' % ('plain' if plain else 'slabs')), g, alb, nrm, scale=0.3)
    print('ok', float(lum(alb[700:1350, 1300:2800]).mean()))
