"""Draws the frame atlas for the reward altar's band overlay (AltarKeyBand): the corner rosette and the two solid
colours the frame's lines and fills sample.

Layout (1024 x 512):
  left square (u 0-0.5): a twelve-petal rosette in terracotta on black, the corner panels' ornament (the sculpt carves
                         one in each corner, but soft and blurred);
  right half, top    (u 0.5-1, v 0.5-1): solid terracotta (the lines);
  right half, bottom (u 0.5-1, v 0-0.5): solid black (the corner fill).
Colours are the key band's (key_band.py), so lines, key and rosette match.

Writes Assets/MeshyImports/RewardAltar/RewardAltar_BandFrame.png.

Usage: python Tools/Altar/band_frame.py [--preview out.png]
"""
import math
import sys

from PIL import Image, ImageDraw

TERRACOTTA = (174, 92, 78)
BLACK = (14, 14, 14)
H = 512
SS = 4

PETALS = 12
RING_OUTER = 0.46      # outer ring, as a fraction of the square
RING_WIDTH = 0.045
PETAL_OUTER = 0.375    # petal tips
PETAL_INNER = 0.135    # petal bases, just outside the centre's black ring
PETAL_HALF = 0.052     # half width of a petal at its widest (black gaps between petals)
CENTRE = 0.085         # centre boss radius


def rosette(size):
    img = Image.new("RGB", (size, size), BLACK)
    d = ImageDraw.Draw(img)
    c = size / 2

    def ring(r, fill):
        d.ellipse([c - r * size, c - r * size, c + r * size, c + r * size], fill=fill)

    ring(RING_OUTER, TERRACOTTA)
    ring(RING_OUTER - RING_WIDTH, BLACK)

    # Petals: rounded ovals from the centre out, widest past the middle
    for i in range(PETALS):
        a = 2 * math.pi * i / PETALS
        ux, uy = math.cos(a), math.sin(a)
        vx, vy = -uy, ux
        pts = []
        steps = 40
        for side in (1, -1):
            rng = range(steps + 1) if side == 1 else range(steps, -1, -1)
            for k in rng:
                t = k / steps
                r = PETAL_INNER + (PETAL_OUTER - PETAL_INNER) * t
                w = PETAL_HALF * math.sqrt(max(0.0, math.sin(math.pi * t ** 0.7)))
                pts.append((c + (ux * r + vx * w * side) * size, c + (uy * r + vy * w * side) * size))
        d.polygon(pts, fill=TERRACOTTA)

    ring(CENTRE, TERRACOTTA)
    return img


def render():
    big = H * SS
    atlas = Image.new("RGB", (2 * big, big), BLACK)
    atlas.paste(rosette(big), (0, 0))
    d = ImageDraw.Draw(atlas)
    d.rectangle([big, 0, 2 * big, big // 2 - 1], fill=TERRACOTTA)      # top of the image = v 0.5-1
    return atlas.resize((2 * H, H), Image.LANCZOS)


if __name__ == "__main__":
    img = render()
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
    else:
        out = "Assets/MeshyImports/RewardAltar/RewardAltar_BandFrame.png"
    img.save(out)
    print("wrote", out)
