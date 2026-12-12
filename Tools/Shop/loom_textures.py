"""Draws the loom shop's woven carpet and the warp threads rising from it (ShopArea/LoomShop).

Carpet (2048 x 1440, the carpet quad's 2.1 x 1.48 units): a dark warm weave (weft ribs over faint warp), a faint
terracotta lozenge lattice, and two thin terracotta borders with a running Greek key, drawn like Tools/Altar/key_band.py
but upright. Warp (2048 x 512, RGBA): the threads the carpet is being woven from, rising from its top edge into the
dark. Each thread takes the colour of the column it will weave: terracotta over the borders, dark warm black elsewhere;
they fade out toward the top. The two textures share their x layout, so the threads line up with the borders.

Usage: python Tools/Shop/loom_textures.py [out_folder]
"""
import math
import random
import sys
from PIL import Image, ImageDraw, ImageFilter

TERRACOTTA = (174, 92, 78)
# The carpet's border is woven a shade darker than the altar's painted terracotta: lit on a big upright cloth, the
# full colour shouted over the cards.
BORDER_TERRACOTTA = (138, 72, 60)
BLACK = (14, 13, 13)
GROUND = (31, 28, 27)

W, H = 2048, 1440           # carpet
WARP_H = 512
BORDER_X = 22               # border's inner offset from the carpet edge (px)
BORDER_W = 64               # border width (px)
OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Models/Materials/Shop"

rng = random.Random(11)


def in_border(x):
    return BORDER_X <= x < BORDER_X + BORDER_W or W - BORDER_X - BORDER_W <= x < W - BORDER_X


def weave():
    img = Image.new("RGB", (W, H), GROUND)
    px = img.load()
    # Warp columns (vertical threads, every 3 px) and weft rows (3 px ribs) each carry a little brightness noise
    cols = [rng.uniform(-5, 5) for _ in range(W // 3 + 1)]
    rows = [rng.uniform(-6, 6) for _ in range(H // 3 + 1)]
    for y in range(H):
        rib = rows[y // 3]
        shade = -6 if y % 3 == 2 else (3 if y % 3 == 0 else 0)   # the groove between ribs
        for x in range(W):
            v = cols[x // 3] * 0.5 + rib + shade + (2 if (x // 3 + y // 3) % 2 == 0 else -2)
            r, g, b = GROUND
            px[x, y] = (max(0, int(r + v)), max(0, int(g + v * 0.92)), max(0, int(b + v * 0.88)))
    return img


def lozenges(img):
    over = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    s = 154
    for gy in range(-s, H + s, s):
        for gx in range(-s, W + s, s):
            ox = gx + (s // 2 if (gy // s) % 2 else 0)
            r = s // 3
            d.polygon([(ox, gy - r), (ox + r, gy), (ox, gy + r), (ox - r, gy)], outline=TERRACOTTA + (26,), width=5)
            d.rectangle((ox - 5, gy - 5, ox + 5, gy + 5), fill=TERRACOTTA + (30,))
    base = img.convert("RGBA")
    base.alpha_composite(over)
    return base.convert("RGB")


def key_strip(width, length):
    """An upright running key: rails down both sides, the key between; 9 units across, 8 per period along."""
    ss = 4
    w, l = width * ss, length * ss
    img = Image.new("RGB", (w, l), BORDER_TERRACOTTA)
    d = ImageDraw.Draw(img)
    u = w / 9.0
    period = 8 * u

    def cell(a0, b0, a1, b1, p):
        # a across (0..9), b along (0..8) within period p
        y0 = p * period + b0 * u
        y1 = p * period + b1 * u
        d.rectangle([a0 * u, y0, a1 * u - 1, y1 - 1], fill=BLACK)

    d.rectangle([0, 0, u - 1, l], fill=BLACK)
    d.rectangle([w - u, 0, w, l], fill=BLACK)
    for p in range(int(l / period) + 2):
        cell(1, 0, 7, 1, p)
        cell(6, 0, 7, 7, p)
        cell(2, 6, 7, 7, p)
        cell(2, 2, 3, 7, p)
        cell(2, 2, 5, 3, p)
    return img.resize((width, length), Image.LANCZOS)


def woven_texture(img):
    """Give the flat key strip the carpet's weft ribs so it reads as woven, not printed."""
    px = img.load()
    for y in range(img.size[1]):
        k = 0.9 if y % 3 == 2 else (1.04 if y % 3 == 0 else 1.0)
        for x in range(img.size[0]):
            r, g, b = px[x, y]
            n = rng.uniform(0.95, 1.05) * k
            px[x, y] = (min(255, int(r * n)), min(255, int(g * n)), min(255, int(b * n)))
    return img


def carpet():
    img = lozenges(weave())
    strip = woven_texture(key_strip(BORDER_W, H))
    img.paste(strip, (BORDER_X, 0))
    img.paste(strip.transpose(Image.FLIP_LEFT_RIGHT), (W - BORDER_X - BORDER_W, 0))
    # Plain terracotta margins either side of each key, as in a woven border
    return img


def warp():
    img = Image.new("RGBA", (W, WARP_H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    x = 1.0
    while x < W - 1:
        xi = int(x)
        if in_border(xi):
            base = BORDER_TERRACOTTA
        else:
            base = rng.choice([(70, 62, 58), (56, 50, 47), (84, 74, 68), (44, 40, 38)])
        sway = rng.uniform(-1.5, 1.5)
        for y in range(WARP_H):
            t = 1 - y / (WARP_H - 1)            # 1 at the carpet (bottom of the texture), 0 at the top
            a = int(255 * min(1.0, t ** 1.3 * 1.15))
            k = 0.45 + 0.55 * t
            c = tuple(int(v * k) for v in base)
            xx = xi + sway * (1 - t)
            d.line([(xx, y), (xx + 1, y)], fill=c + (a,))
        x += rng.choice([4.0, 4.8, 5.6])
    # Loose ends where the weave stops (bottom rows)
    for _ in range(1600):
        xi = rng.randint(0, W - 1)
        base = BORDER_TERRACOTTA if in_border(xi) else (60, 54, 50)
        y0 = WARP_H - 1 - rng.randint(6, 22)
        d.line([(xi, WARP_H - 1), (xi + rng.randint(-3, 3), y0)], fill=base + (255,), width=1)
    return img


POST_W, POST_H = 512, 2048     # u runs round the bar, v along it (Unity's cylinder UVs)


def post_wear():
    """The loom's bars (LoomPostWear.png): black glaze worn the pottery's way, not new and never grimy: thin brownish
    brushing along the length, fine scratches, a few specks and nicks of bare terracotta clay, all wearing more towards
    the ends where hands hold the bars. Alpha is smoothness (glossy glaze 255, worn spots matte), read by the Lit shader
    from the albedo alpha. Tiles in both directions; the materials' tiling keeps specks round on each bar's shape."""
    import numpy as np
    rng = np.random.default_rng(11)
    W, H = POST_W, POST_H
    yy = np.arange(H)[:, None] / H
    # wear rises toward both ends of a tile (the material tiles the texture so a tile end meets a bar end)
    ends = np.clip(1 - np.minimum(yy, 1 - yy) / 0.12, 0, 1) ** 2

    def blur_axis(a, k, axis):
        # box blur three times (close to gaussian), wrapping so the texture still tiles
        for _ in range(3):
            c = np.cumsum(np.concatenate([np.take(a, range(-k - 1, 0), axis=axis), a, np.take(a, range(0, k), axis=axis)], axis=axis), axis=axis)
            n = a.shape[axis]
            a = (np.take(c, range(2 * k + 1, 2 * k + 1 + n), axis=axis) - np.take(c, range(0, n), axis=axis)) / (2 * k + 1)
        return a

    def wrap_blur(a, k):
        return blur_axis(blur_axis(a, k, 0), k, 1)

    # glaze thickness: big soft blotches of slightly browner black
    blot = wrap_blur(rng.random((H, W)), 40)
    blot = (blot - blot.min()) / (blot.max() - blot.min())

    # brushing: long thin streaks along v, a column of noise stretched lengthwise
    streak = blur_axis(blur_axis(rng.random((H, W)), 90, 0), 1, 1)
    streak = (streak - streak.mean()) / streak.std()
    streak = np.clip((streak - 0.6) / 2.0, 0, 1)

    base = np.array([10, 9, 9], float)
    brown = np.array([62, 43, 32], float)
    wear = np.clip(0.25 * blot + 0.9 * streak * (0.3 + 0.7 * blot) + 0.55 * ends * (0.5 + blot), 0, 1)
    rgb = base + (brown - base) * wear[..., None] * 0.85
    gloss = 240 - 150 * wear

    img = Image.fromarray(np.dstack([rgb, gloss]).clip(0, 255).astype("uint8"), "RGBA")
    d = ImageDraw.Draw(img)
    import random
    r = random.Random(5)

    def wrapped(draw_fn):
        for dx in (-W, 0, W):
            for dy in (-H, 0, H):
                draw_fn(dx, dy)

    # fine scratches, mostly along the bar, lighter and matte
    for _ in range(45):
        y = r.uniform(0, H) if r.random() < 0.4 else (r.uniform(0, H * 0.16) if r.random() < 0.5 else r.uniform(H * 0.84, H))
        x = r.uniform(0, W)
        L = r.uniform(12, 70)
        ang = r.uniform(-1.2, 1.2)
        x2, y2 = x + L * ang, y + L * r.choice((-1, 1))
        shade = r.randint(40, 66)
        col = (shade, int(shade * 0.8), int(shade * 0.68), 70)
        wrapped(lambda dx, dy: d.line([(x + dx, y + dy), (x2 + dx, y2 + dy)], fill=col, width=1))
    # specks and small nicks of bare clay; drawn squashed along v, as the tiling stretches them back to round
    for _ in range(110):
        x, y = r.uniform(0, W), r.uniform(0, H)
        near_end = min(y, H - y) < H * 0.15
        if not near_end and r.random() < 0.55:
            continue
        rw = r.uniform(1.2, 3.5) * (1.6 if near_end else 1)
        rh = rw * 0.5
        tone = r.choice([(150, 80, 62), (128, 68, 52), (104, 58, 46)])
        wrapped(lambda dx, dy: d.ellipse([x + dx - rw, y + dy - rh, x + dx + rw, y + dy + rh], fill=tone + (40,)))
    return img


if __name__ == "__main__":
    post_wear().save(f"{OUT}/LoomPostWear.png")
    carpet().save(f"{OUT}/LoomCarpet.png")
    warp().save(f"{OUT}/LoomWarp.png")
    print("wrote", OUT)
