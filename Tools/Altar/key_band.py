"""Draws the running Greek key (meander) tile laid over the reward altar's carved key band (AltarKeyBand).

One period of the key: 8 units wide, 9 units tall (a 1-unit rail at each edge, the key in between), lines and gaps
1 unit, black on terracotta in the altar texture's own colours. The tile repeats along u; v = 0 is the band's
outer edge. Writes Assets/MeshyImports/RewardAltar/RewardAltar_KeyBand.png (512 x 512: the 8 x 9 grid is squashed
into a square, AltarKeyBand's UVs stretch it back).

Usage: python Tools/Altar/key_band.py
"""
from PIL import Image, ImageDraw

TERRACOTTA = (174, 92, 78)
BLACK = (14, 14, 14)
SIZE = 512
SS = 4                     # supersampling
W, H = 8, 9                # grid units per period

big = SIZE * SS
img = Image.new("RGB", (big, big), TERRACOTTA)
d = ImageDraw.Draw(img)
ux, uy = big / W, big / H


def cell_rect(x0, y0, x1, y1):
    # Grid units, y up from the outer edge (image bottom)
    d.rectangle([x0 * ux, big - y1 * uy, x1 * ux - 1, big - y0 * uy - 1], fill=BLACK)


# Rails
cell_rect(0, 0, W, 1)
cell_rect(0, H - 1, W, H)
# The key, rising from the outer rail: up, across, down, back, up, across (lines 1 unit, centred on half units)
cell_rect(0, 1, 1, 7)      # up at x 0.5 to y 6.5
cell_rect(0, 6, 7, 7)      # across at y 6.5 to x 6.5
cell_rect(6, 2, 7, 7)      # down at x 6.5 to y 2.5
cell_rect(2, 2, 7, 3)      # back at y 2.5 to x 2.5
cell_rect(2, 2, 3, 5)      # up at x 2.5 to y 4.5
cell_rect(2, 4, 5, 5)      # across at y 4.5 to x 4.5

img = img.resize((SIZE, SIZE), Image.LANCZOS)
out = "Assets/MeshyImports/RewardAltar/RewardAltar_KeyBand.png"
img.save(out)
print("wrote", out)
