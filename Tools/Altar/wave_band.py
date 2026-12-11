"""Draws the running wave (Vitruvian scroll) tile for the River Styx's reward altar, in place of the Greek key
(see key_band.py, which this mirrors: same rails, same colours, same 8 x 9 grid squashed into a 512 square, v = 0 is
the band's outer edge). Each period is one breaking wave: black water rising from the outer rail, its crest curling
over into a spiral that crashes back down onto the water, with a terracotta pocket under the curl.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_WaveBand.png. AltarKeyBand repeats it like the key; its
PeriodPerWidth (8/9 for the key's square cells) can be set per altar.

Usage: python Tools/Altar/wave_band.py [--preview out.png]
"""
import math
import sys

from PIL import Image, ImageDraw

TERRACOTTA = (174, 92, 78)
BLACK = (14, 14, 14)
SIZE = 512
SS = 4                     # supersampling
W, H = 8.0, 9.0            # grid units per period

# The wave, in grid units (y up from the outer edge)
TROUGH = 2.15              # water level where one wave meets the next
CENTRE = (4.75, 4.55)      # the curl's centre
R0 = 2.55                  # curl radius where the rising face meets it (on its left)
SHRINK = 1.45              # radius lost per turn
TURNS = 1.1                # how far the curl winds in
STROKE = 1.05              # thickness of the curl (the key's lines are 1 unit)
STROKE_END = 0.55          # ...tapering to this at its tip

big = SIZE * SS
ux, uy = big / W, big / H


def px(p):
    x, y = p
    return (x * ux, big - y * uy)


def bezier(p0, p1, p2, p3, n=40):
    pts = []
    for i in range(n + 1):
        t = i / n
        a = (1 - t) ** 3
        b = 3 * (1 - t) ** 2 * t
        c = 3 * (1 - t) * t ** 2
        d = t ** 3
        pts.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return pts


def curl_point(phi):
    # phi = angle wound so far, clockwise from the curl's left side
    r = R0 - SHRINK * phi / (2 * math.pi)
    theta = math.pi - phi
    return (CENTRE[0] + r * math.cos(theta), CENTRE[1] + r * math.sin(theta)), r


def draw_period(d, ox):
    cx, cy = CENTRE
    entry = (cx - R0, cy)
    half = STROKE / 2

    # Water body: from the trough, the wave's face rises (outer edge of the stroke) into the curl; its back (inner
    # edge) drops into the pocket and runs along the water to the next trough
    face = bezier((0, TROUGH), (1.25, TROUGH), (entry[0] - half, cy - 1.35), (entry[0] - half, cy))
    back = bezier((entry[0] + half, cy), (entry[0] + half, cy - 1.0), (entry[0] + 1.1, TROUGH + 0.1), (cx, TROUGH + 0.05))
    body = [(0, 0.5)] + face + back + [(W, TROUGH), (W, 0.5)]
    d.polygon([px((x + ox, y)) for x, y in body], fill=BLACK)

    # The curl: a tapering stroke wound clockwise over the top, down the right and in
    steps = 220
    total = TURNS * 2 * math.pi
    outer, inner = [], []
    for i in range(steps + 1):
        phi = total * i / steps
        (x, y), r = curl_point(phi)
        w = (STROKE + (STROKE_END - STROKE) * (i / steps) ** 1.5) / 2
        theta = math.pi - phi
        nx, ny = math.cos(theta), math.sin(theta)       # outward from the centre
        outer.append((x + nx * w + ox, y + ny * w))
        inner.append((x - nx * w + ox, y - ny * w))
    d.polygon([px(p) for p in outer + inner[::-1]], fill=BLACK)
    # Round tip
    (tx, ty), _ = curl_point(total)
    rr = STROKE_END / 2
    d.ellipse([px((tx + ox - rr, ty + rr)), px((tx + ox + rr, ty - rr))], fill=BLACK)


def render():
    img = Image.new("RGB", (big, big), TERRACOTTA)
    d = ImageDraw.Draw(img)
    # Draw the neighbours too so a curl or face that crosses the tile edge wraps cleanly
    for ox in (-W, 0, W):
        draw_period(d, ox)
    # Rails
    d.rectangle([0, big - 1 * uy, big, big], fill=BLACK)
    d.rectangle([0, 0, big, (H - 8) * uy - 1], fill=BLACK)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == "__main__":
    img = render()
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        # Four periods at the band's real proportions (8 x 9 cells)
        strip = Image.new("RGB", (SIZE * 4, SIZE))
        for i in range(4):
            strip.paste(img, (i * SIZE, 0))
        strip = strip.resize((int(SIZE * 4 * (8 / 9)), SIZE), Image.LANCZOS).resize((int(SIZE * 4 * (8 / 9)) // 2, SIZE // 2))
        strip.save(out)
        print("wrote", out)
    else:
        out = "Assets/MeshyImports/RewardAltar/RewardAltar_WaveBand.png"
        img.save(out)
        print("wrote", out)
