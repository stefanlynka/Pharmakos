"""Paints the age on the reward altar's top (AltarKeyBand.WearMaterial): one transparent picture over the whole top,
band and panel, seen from above, so nothing repeats round the border the way damage in the key's tile would.

What it holds, back to front: glaze rubbed thin in broad patches and round the edges, the border's red paint worn off in
places, ash in the corners, fine scratches on the panel, a few hairline cracks running in from the edge, and chips
along the rims where the clay shows. Colours are before the material's tint (the altar materials' warm 0.6, 0.4, 0.31),
so the dust and ash are painted bluish to come out a neutral grey: painted grey, they read as red mist.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_Wear.png (2048 x 1536).

Usage: uv run --no-project --with numpy --with pillow python Tools/Altar/altar_wear.py [--strength 1.0] [--seed 7] [--preview out.png]
"""
import argparse
import math

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ap = argparse.ArgumentParser()
ap.add_argument("--strength", type=float, default=1.0, help="how worn, as a multiplier on every layer's opacity")
ap.add_argument("--seed", type=int, default=7)
ap.add_argument("--preview")
args = ap.parse_args()

W, H = 2048, 1536
WORLD_W, WORLD_H = 38.5, 28.0            # the top in world units, so marks come out round and even
INNER_U, INNER_V = 0.8016 / 0.9085, 0.4522 / 0.5648   # the panel, as a fraction of the half extents
GLAZE, CLAY, DUST, ASH = (22, 17, 15), (190, 118, 88), (104, 122, 138), (128, 148, 166)
rng = np.random.default_rng(args.seed)

x = (np.arange(W) + 0.5) / W * WORLD_W
y = (np.arange(H) + 0.5) / H * WORLD_H
X, Y = np.meshgrid(x, y)
panel_x0, panel_x1 = WORLD_W * (1 - INNER_U) / 2, WORLD_W * (1 + INNER_U) / 2
panel_y0, panel_y1 = WORLD_H * (1 - INNER_V) / 2, WORLD_H * (1 + INNER_V) / 2
edge = np.minimum(np.minimum(X, WORLD_W - X), np.minimum(Y, WORLD_H - Y))         # distance in from the outer edge
inside = np.minimum(np.minimum(X - panel_x0, panel_x1 - X), np.minimum(Y - panel_y0, panel_y1 - Y))
panel = inside > 0


def noise(size, octaves=4):
    """Smooth 0-1 noise whose largest blobs are about `size` world units across."""
    out, amp, total = np.zeros((H, W)), 1.0, 0.0
    for _ in range(octaves):
        gw, gh = int(WORLD_W / size) + 3, int(WORLD_H / size) + 3
        grid = Image.fromarray(rng.random((gh, gw)).astype(np.float32), mode="F")
        out += amp * np.asarray(grid.resize((W, H), Image.BICUBIC))
        total += amp
        amp *= 0.55
        size /= 2.1
    out /= total
    lo, hi = np.percentile(out, (1, 99))
    return np.clip((out - lo) / (hi - lo), 0, 1)


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


rgb = np.zeros((H, W, 3))
alpha = np.zeros((H, W))


def lay(colour, a):
    """Paints a layer over what's there (straight alpha)."""
    global rgb, alpha
    a = np.clip(a * args.strength, 0, 1)
    out = a + alpha * (1 - a)
    safe = np.maximum(out, 1e-5)[..., None]
    rgb = (np.array(colour, float) * a[..., None] + rgb * (alpha * (1 - a))[..., None]) / safe
    alpha = out


def drawn(draw_marks, blur=0.7):
    """A mask from marks drawn in world units, antialiased."""
    s = 2
    img = Image.new("L", (W * s, H * s), 0)
    draw_marks(ImageDraw.Draw(img), W * s / WORLD_W, H * s / WORLD_H)
    return np.asarray(img.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))) / 255.0


# Rubbed thin: broad cloudy patches, more where things are set down and dragged off
cloud, grain = noise(6, 5), noise(0.4, 3)
lay(DUST, step(0.45, 0.95, cloud) * step(0.15, 0.85, grain) * np.where(panel, 0.17, 0.12))
# Edges handled for centuries: the outer edge and the panel's rim
rubbed = noise(1.6)
lay(CLAY, step(0.55, 0.0, edge) * step(0.35, 0.75, rubbed) * 0.55)
lay(CLAY, step(0.28, 0.0, np.abs(inside)) * step(0.5, 0.85, rubbed) * 0.40)

# The border's paint worn off: ragged islands of bare glaze over the key
worn, ragged = noise(3.2, 5), noise(0.35, 2)
lay(GLAZE, step(0.70, 0.80, worn * 0.82 + ragged * 0.18) * ~panel * 0.80)
lay(GLAZE, step(0.62, 0.95, noise(0.7, 3)) * ~panel * 0.30)

# Ash gathered in the panel's corners and along its rim
corner = np.hypot(np.minimum(X - panel_x0, panel_x1 - X), np.minimum(Y - panel_y0, panel_y1 - Y))
lay(ASH, panel * (step(7.5, 0.0, corner) * 0.22 + step(1.1, 0.0, inside) * 0.14) * (0.35 + 0.65 * noise(1.2)))


# Scratches on the panel, mostly along the way things are pulled toward you
def scratches(d, sx, sy):
    for _ in range(70):
        px, py = rng.uniform(panel_x0 + 0.5, panel_x1 - 0.5), rng.uniform(panel_y0 + 0.5, panel_y1 - 0.5)
        a, length, bend = rng.normal(math.pi / 2, 0.75), rng.uniform(0.4, 2.4), rng.normal(0, 0.5)
        pts = []
        for k in range(9):
            pts.append((px * sx, py * sy))
            px, py = px + math.cos(a) * length / 8, py + math.sin(a) * length / 8
            a += bend / 8
        d.line(pts, fill=int(rng.uniform(70, 230)), width=int(rng.integers(1, 4)))


lay(DUST, drawn(scratches) * panel * 0.34)

# Hairline cracks in from the edge: dark, with a thin worn lip beside them
CRACKS = [(0.0, 0.31, 0.15, 11.0), (1.0, 0.70, math.pi + 0.35, 13.0), (0.71, 0.0, math.pi / 2 + 0.3, 7.5),
          (0.23, 1.0, -math.pi / 2 + 0.25, 8.5)]
paths = []


def grow(px, py, a, length, width, depth=0):
    pts, home, step_len = [(px, py)], a, 0.22
    for _ in range(int(length / step_len)):
        a = home + 0.75 * (a - home) + rng.normal(0, 0.33)
        px, py = px + math.cos(a) * step_len, py + math.sin(a) * step_len
        pts.append((px, py))
        if depth < 2 and rng.random() < 0.055:
            grow(px, py, a + rng.choice([-1, 1]) * rng.uniform(0.5, 1.0), length * rng.uniform(0.18, 0.4), width * 0.6, depth + 1)
    paths.append((pts, width))


for u, v, a, length in CRACKS:
    grow(u * WORLD_W, v * WORLD_H, a, length, 0.085)


def cracks(offset, scale):
    def draw(d, sx, sy):
        for pts, width in paths:
            n = len(pts)
            for i in range(n - 1):
                w = width * scale * (1 - 0.75 * i / n) * sx
                d.line([((pts[i][0] + offset) * sx, (pts[i][1] + offset) * sy),
                        ((pts[i + 1][0] + offset) * sx, (pts[i + 1][1] + offset) * sy)], fill=255, width=max(1, round(w)))
    return draw


lay((138, 128, 126), drawn(cracks(0.05, 1.5), 0.9) * 0.30)   # clay would read as a red vein
lay((6, 5, 5), drawn(cracks(0.0, 1.0), 0.6) * 0.92)


# Chips: bites out of the outer edge (biggest at the corners) and nicks along the panel's rim. The clay shows, darker
# on the side away from the light where the break is deepest.
def chip(d, sx, sy, cx, cy, size, shift=0.0, shrink=1.0):
    local = np.random.default_rng(int(cx * 977 + cy * 7919))
    n = 11
    pts = []
    for k in range(n):
        a = 2 * math.pi * (k + local.uniform(-0.3, 0.3)) / n
        r = size * local.uniform(0.55, 1.05) * shrink
        pts.append(((cx + shift + math.cos(a) * r) * sx, (cy + shift + math.sin(a) * r * 0.8) * sy))
    d.polygon(pts, fill=255)


chips = []
for cx, cy in ((0, 0), (WORLD_W, 0), (0, WORLD_H), (WORLD_W, WORLD_H)):
    chips.append((cx, cy, rng.uniform(0.55, 1.15)))
for _ in range(30):
    t, size = rng.random(), 0.16 + 0.55 * rng.random() ** 2.6
    side = rng.integers(0, 4)
    chips.append([(t * WORLD_W, 0, size), (t * WORLD_W, WORLD_H, size), (0, t * WORLD_H, size), (WORLD_W, t * WORLD_H, size)][side])
for _ in range(16):
    t, size = rng.random(), rng.uniform(0.09, 0.26)
    side = rng.integers(0, 4)
    px, py = panel_x0 + t * (panel_x1 - panel_x0), panel_y0 + t * (panel_y1 - panel_y0)
    chips.append([(px, panel_y0, size), (px, panel_y1, size), (panel_x0, py, size), (panel_x1, py, size)][side])

lay((40, 26, 22), drawn(lambda d, sx, sy: [chip(d, sx, sy, *c, shrink=1.12) for c in chips]) * 0.85)
lay(CLAY, drawn(lambda d, sx, sy: [chip(d, sx, sy, *c, shift=0.03, shrink=0.93) for c in chips]) * (0.55 + 0.4 * grain))

# Colour bled under the transparent parts, so mipmaps don't pull dark fringes in
rgb = np.where(alpha[..., None] < 0.004, np.array(GLAZE, float), rgb)
image = np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype(np.uint8)
out = "Assets/MeshyImports/RewardAltar/RewardAltar_Wear.png"
Image.fromarray(image, "RGBA").save(out)
print("wrote", out, "mean opacity %.3f" % alpha.mean())
if args.preview:
    back = Image.new("RGBA", (W, H), (30, 24, 22, 255))
    d = ImageDraw.Draw(back)
    for i in range(0, 14, 2):   # stand-in border
        k = 14 + i * 9
        d.rectangle([k, k, W - k, H - k], outline=(174, 92, 78, 255), width=7)
    d.rectangle([(1 - INNER_U) / 2 * W, (1 - INNER_V) / 2 * H, (1 + INNER_U) / 2 * W, (1 + INNER_V) / 2 * H], fill=(30, 24, 22, 255))
    Image.alpha_composite(back, Image.fromarray(image, "RGBA")).convert("RGB").save(args.preview)
