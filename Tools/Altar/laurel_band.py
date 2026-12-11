"""Draws the laurel band tile for the temple's reward altar (and the ritual reward that follows a temple), in place of
the Greek key (see key_band.py, which this mirrors: same rails, colours and 8 x 9 grid squashed into a 512 square,
v = 0 is the band's outer edge). A running laurel branch as painted on pottery: a thin stem along the band's middle
with overlapping pairs of pointed black leaves leaning the way the band runs.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_LaurelBand.png.

Usage: python Tools/Altar/laurel_band.py [--preview out.png]
"""
import math
import sys

from PIL import Image, ImageDraw

TERRACOTTA = (174, 92, 78)
BLACK = (14, 14, 14)
SIZE = 512
SS = 4
W, H = 8.0, 9.0

STEM_Y = 4.5
STEM = 0.32                # stem thickness
LEAF_LEN = 3.0
LEAF_W = 0.95              # widest point of a leaf
LEAF_ANGLE = 36            # degrees off the stem, leaning forward (+x)
PAIRS = (0.5, 3.17, 5.83)      # where each pair leaves the stem, per period

big = SIZE * SS
ux, uy = big / W, big / H


def px(p):
    return (p[0] * ux, big - p[1] * uy)


def leaf(d, base, angle_deg):
    a = math.radians(angle_deg)
    along = (math.cos(a), math.sin(a))
    across = (-along[1], along[0])
    pts_l, pts_r = [], []
    n = 40
    for i in range(n + 1):
        t = i / n
        # Pointed at both ends, fullest a little before the middle, like a laurel leaf
        w = LEAF_W / 2 * math.sin(math.pi * t ** 0.85) ** 1.1
        cx, cy = base[0] + along[0] * LEAF_LEN * t, base[1] + along[1] * LEAF_LEN * t
        pts_l.append((cx + across[0] * w, cy + across[1] * w))
        pts_r.append((cx - across[0] * w, cy - across[1] * w))
    d.polygon([px(p) for p in pts_l + pts_r[::-1]], fill=BLACK)


def draw_period(d, ox):
    for x in PAIRS:
        leaf(d, (ox + x, STEM_Y + 0.05), LEAF_ANGLE)
        leaf(d, (ox + x, STEM_Y - 0.05), -LEAF_ANGLE)


def render():
    img = Image.new("RGB", (big, big), TERRACOTTA)
    d = ImageDraw.Draw(img)
    d.rectangle([0, big - (STEM_Y + STEM / 2) * uy, big, big - (STEM_Y - STEM / 2) * uy], fill=BLACK)
    for ox in (-W, 0, W):
        draw_period(d, ox)
    d.rectangle([0, big - 1 * uy, big, big], fill=BLACK)
    d.rectangle([0, 0, big, (H - 8) * uy - 1], fill=BLACK)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == "__main__":
    img = render()
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        strip = Image.new("RGB", (SIZE * 4, SIZE))
        for i in range(4):
            strip.paste(img, (i * SIZE, 0))
        strip = strip.resize((int(SIZE * 4 * (8 / 9)) // 2, SIZE // 2), Image.LANCZOS)
        strip.save(out)
        print("wrote", out)
    else:
        out = "Assets/MeshyImports/RewardAltar/RewardAltar_LaurelBand.png"
        img.save(out)
        print("wrote", out)
