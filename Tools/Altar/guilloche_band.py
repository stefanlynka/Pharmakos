"""Draws the guilloche band tile for the market's reward altar: two threads twisting round each other, the Fates'
spun thread (the market trades heartstrings), in place of the Greek key (see key_band.py, which this mirrors: same
rails, colours and 8 x 9 grid squashed into a 512 square, v = 0 is the band's outer edge). Each eye the threads make
holds a black dot, as on pottery.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_GuillocheBand.png.

Usage: python Tools/Altar/guilloche_band.py [--preview out.png]
"""
import math
import sys

from PIL import Image, ImageDraw

TERRACOTTA = (174, 92, 78)
BLACK = (14, 14, 14)
SIZE = 512
SS = 4
W, H = 8.0, 9.0

MID = 4.5
AMP = 2.35                 # how far each thread swings from the middle
STROKE = 0.78              # thread thickness (the key's lines are 1 unit)
GAP = 0.22                 # clear terracotta either side of the thread on top at a crossing
CROSS = 0.55               # half the length of the break round each crossing
DOT_R = 0.62
EYES_PER_PERIOD = 2

big = SIZE * SS
ux, uy = big / W, big / H


def px(p):
    return (p[0] * ux, big - p[1] * uy)


def thread_y(x, sign):
    return MID + sign * AMP * math.sin(math.pi * x * EYES_PER_PERIOD / W)


def stroke(d, sign, x0, x1, width, colour=BLACK):
    # The thread as a polygon offset either side of its centre line, with round ends
    n = 120
    r = width / 2
    left, right = [], []
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        y = thread_y(x, sign)
        dy = sign * AMP * math.pi * EYES_PER_PERIOD / W * math.cos(math.pi * x * EYES_PER_PERIOD / W)
        nx, ny = -dy, 1.0
        l = math.hypot(nx, ny)
        nx, ny = nx / l, ny / l
        left.append((x + nx * r, y + ny * r))
        right.append((x - nx * r, y - ny * r))
    d.polygon([px(p) for p in left + right[::-1]], fill=colour)
    for x in (x0, x1):
        y = thread_y(x, sign)
        d.ellipse([px((x - r, y + r)), px((x + r, y - r))], fill=colour)


def render():
    img = Image.new("RGB", (big, big), TERRACOTTA)
    d = ImageDraw.Draw(img)
    half = W / EYES_PER_PERIOD
    # Both threads whole, then at each crossing the thread on top is drawn again with a terracotta halo round it,
    # so the one underneath breaks there; the thread on top alternates crossing by crossing
    for sign in (1, -1):
        stroke(d, sign, -W, 2 * W, STROKE)
    for k in range(-EYES_PER_PERIOD, EYES_PER_PERIOD * 2 + 1):
        c = k * half
        top = 1 if k % 2 == 0 else -1
        stroke(d, top, c - CROSS, c + CROSS, STROKE + 2 * GAP, TERRACOTTA)
        stroke(d, top, c - CROSS - 0.4, c + CROSS + 0.4, STROKE)
    for k in range(-EYES_PER_PERIOD, EYES_PER_PERIOD * 2):
        cx = k * half + half / 2
        d.ellipse([px((cx - DOT_R, MID + DOT_R)), px((cx + DOT_R, MID - DOT_R))], fill=BLACK)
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
        out = "Assets/MeshyImports/RewardAltar/RewardAltar_GuillocheBand.png"
        img.save(out)
        print("wrote", out)
