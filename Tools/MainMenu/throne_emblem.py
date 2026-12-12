"""Draws the game's emblem: the Throne of Hades as an H (two spines, an ox's horns on each, the seat as the bar), flat,
from the same strokes as the H engraved on the menu altar (THRONE_H in menu_altar_top.py), so the mark and the
inscription always match.

Writes, into Claude/MenuTemple/emblem/ (working files for the developer to judge; nothing in the game uses them yet):
  throne_emblem_bone.png        bone white on transparent, 1024 x 1024
  throne_emblem_terracotta.png  terracotta on the black glaze, 1024 x 1024
  throne_emblem_sizes.png       the mark at 256 / 128 / 64 / 32 / 16 px, to judge it as an icon

    python Tools/MainMenu/throne_emblem.py
"""
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import menu_altar_top as glyph  # noqa: E402  (the stroke geometry; importing builds no texture)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Claude", "MenuTemple", "emblem")

BONE = (232, 222, 199)
CLAY = (176, 97, 79)
GLAZE = (19, 18, 17)
SIZE = 1024
SS = 4                      # supersampling


def polygons():
    """Every stroke of the throne H as a polygon, in the logo's pixel space."""
    polys = []
    for pts, hw, sc, ec, so, eo in glyph.THRONE_H:
        for corners, _edges, _hw in glyph.stroke_quads(pts, hw, sc, ec, so, eo):
            polys.append(corners)
    return polys


def draw(colour, background, size=SIZE, pad=0.14):
    polys = polygons()
    xs = [p[0] for poly in polys for p in poly]
    ys = [p[1] for poly in polys for p in poly]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    span = max(x1 - x0, y1 - y0)
    s = size * SS * (1 - 2 * pad) / span
    ox = size * SS / 2 - (x0 + x1) / 2 * s
    oy = size * SS / 2 - (y0 + y1) / 2 * s
    im = Image.new("RGBA", (size * SS, size * SS), background)
    d = ImageDraw.Draw(im)
    for poly in polys:
        d.polygon([(p[0] * s + ox, p[1] * s + oy) for p in poly], fill=colour + (255,))
    return im.resize((size, size), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    bone = draw(BONE, (0, 0, 0, 0))
    bone.save(os.path.join(OUT, "throne_emblem_bone.png"))
    clay = draw(CLAY, GLAZE + (255,))
    clay.save(os.path.join(OUT, "throne_emblem_terracotta.png"))

    sizes = [256, 128, 64, 32, 16]
    sheet = Image.new("RGB", (sum(sizes) + 20 * (len(sizes) + 1), 256 * 2 + 60), GLAZE)
    x = 20
    for sz in sizes:
        b = draw(BONE, GLAZE + (255,), size=sz, pad=0.08).convert("RGB")
        c = draw(CLAY, GLAZE + (255,), size=sz, pad=0.08).convert("RGB")
        sheet.paste(b, (x, 20))
        sheet.paste(c, (x, 256 + 40))
        x += sz + 20
    sheet.save(os.path.join(OUT, "throne_emblem_sizes.png"))
    print("wrote", OUT)


if __name__ == "__main__":
    main()
