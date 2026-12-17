"""Sprites for the Hecatomb prototype's counter (HecatombHud).

Writes, into Assets/Resources/Hecatomb/:
  Bucranium.png   - an ox skull with its horns, white on transparent: one mark of the counter's frieze (tinted per
                    offering in the HUD). The bucranium is the Greek emblem of sacrifice, carved on altars and friezes.
  IreVignette.png - a soft white frame, clear in the middle and dense at the edges: the Ire's tint (tinted per god).

Drawn at 4x and downsampled for clean edges. Edit the shapes here and rerun rather than painting the PNGs:
  python Tools/Hecatomb/make_sprites.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Hecatomb")


def mirror(points, width):
    return [(width - x, y) for (x, y) in points]


def bucranium(size=128, scale=4):
    s = size * scale
    k = s / 512.0
    img = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(img)

    def P(points):
        return [(x * k, y * k) for (x, y) in points]

    # Skull: a broad brow narrowing to a rounded muzzle.
    skull = [(150, 150), (362, 150), (372, 200), (350, 270), (318, 360), (300, 430), (288, 462),
             (256, 474), (224, 462), (212, 430), (194, 360), (162, 270), (140, 200)]
    d.polygon(P(skull), fill=255)
    d.ellipse(P([(146, 112), (366, 210)]), fill=255)

    # Horns: thick at the brow, sweeping out and up to a point.
    horn = [(168, 168), (120, 176), (82, 166), (52, 140), (32, 104), (24, 62), (30, 40),
            (44, 62), (56, 96), (80, 120), (112, 132), (150, 130), (176, 132)]
    d.polygon(P(horn), fill=255)
    d.polygon(P(mirror(horn, 512)), fill=255)

    # Eye sockets, nostrils and a brow line cut through, as on a carved metope.
    for cx, cy, rx, ry in [(204, 236, 24, 20), (308, 236, 24, 20)]:
        d.ellipse(P([(cx - rx, cy - ry), (cx + rx, cy + ry)]), fill=0)
    for cx in (236, 276):
        d.ellipse(P([(cx - 9, 420), (cx + 9, 444)]), fill=0)
    d.line(P([(256, 168), (256, 330)]), fill=0, width=int(10 * k))

    alpha = img.resize((size, size), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def vignette(width=512, height=288):
    img = Image.new("L", (width, height), 0)
    px = img.load()
    for y in range(height):
        for x in range(width):
            nx = (x + 0.5) / width * 2 - 1
            ny = (y + 0.5) / height * 2 - 1
            # Distance to the frame, rounder in the corners.
            r = (abs(nx) ** 3.2 + abs(ny) ** 3.2) ** (1 / 3.2)
            t = min(1.0, max(0.0, (r - 0.6) / 0.42))
            t = t * t * (3 - 2 * t)
            px[x, y] = int(255 * t)
    img = img.filter(ImageFilter.GaussianBlur(4))
    out = Image.new("RGBA", (width, height), (255, 255, 255, 0))
    out.putalpha(img)
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    bucranium().save(os.path.join(OUT, "Bucranium.png"))
    vignette().save(os.path.join(OUT, "IreVignette.png"))
    print("wrote", OUT)


if __name__ == "__main__":
    main()
