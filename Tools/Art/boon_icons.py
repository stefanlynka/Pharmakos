#!/usr/bin/env python3
"""Boss boon icons: the boss's portrait filling the icon frame's disc, inside a thin gold line, where every other
trinket is an object on white marble. Rerun after changing a portrait or a crop:  python3 Tools/Art/boon_icons.py"""
import os
from PIL import Image, ImageDraw, ImageFilter

IMAGES = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Images")
FRAME = os.path.join(IMAGES, "Icons", "Rituals", "RitualFrame.png")
CX, CY, R = 174.0, 174.0, 143.0  # the frame's disc, as in board.py
K = 4  # supersampling for the round edges
# boon: portrait, crop centre (x, y) and width, as fractions of the portrait
BOONS = {
    "StringsOfFate": ("Fates", .50, .36, .62),
    "GatesBeyond": ("TheGate", .50, .44, .72),
    "WhatTheSerpentSaw": ("Serpent", .49, .45, .82),
    "TheWatchman": ("Argus", .49, .28, .56),
    "ThreeJudgments": ("Judges", .50, .46, .94),
    "TwoFaces": ("Eidolon", .53, .33, .62),
    "WhatYouLeaveBehind": ("Thanatos", .49, .36, .72),
    "TheRoadNotTaken": ("Underworld", .49, .42, .80),
}


def make(portrait, x, y, width):
    folder = os.path.join(IMAGES, "Portraits")
    name = next(f for f in os.listdir(folder) if os.path.splitext(f)[0] == portrait)
    painting = Image.open(os.path.join(folder, name)).convert("RGBA")
    ground = Image.new("RGBA", painting.size, (8, 8, 8, 255))
    ground.alpha_composite(painting)
    w = ground.width
    half = width * w / 2
    cx, cy = min(max(x * w, half), w - half), min(max(y * w, half), w - half)
    d = round(2 * R) + 4
    art = ground.crop([round(v) for v in (cx - half, cy - half, cx + half, cy + half)]).resize((d, d), Image.LANCZOS)

    # A soft dark edge seats the painting in the ring
    shade = Image.new("L", (d, d), 0)
    ImageDraw.Draw(shade).ellipse((13, 13, d - 13, d - 13), fill=255)
    shade = shade.filter(ImageFilter.GaussianBlur(9)).point(lambda v: 90 + v * 165 // 255)
    art = Image.composite(art, Image.new("RGBA", (d, d), (10, 7, 5, 255)), shade)
    line = Image.new("RGBA", (d * K, d * K), (0, 0, 0, 0))
    ImageDraw.Draw(line).ellipse((3 * K, 3 * K, (d - 3) * K, (d - 3) * K), outline=(217, 180, 90, 255), width=4 * K)
    art.alpha_composite(line.resize((d, d), Image.LANCZOS))

    disc = Image.new("L", (d * K, d * K), 0)
    ImageDraw.Draw(disc).ellipse((2 * K, 2 * K, (d - 2) * K - 1, (d - 2) * K - 1), fill=255)
    disc = disc.resize((d, d), Image.LANCZOS)
    frame = Image.open(FRAME).convert("RGBA")
    at = (round(CX - d / 2), round(CY - d / 2))
    under = frame.crop((at[0], at[1], at[0] + d, at[1] + d))
    frame.paste(Image.composite(art, under, disc), at)
    return frame


if __name__ == "__main__":
    for boon, crop in BOONS.items():
        make(*crop).save(os.path.join(IMAGES, "Icons", "Trinkets", boon + ".png"))
        print(boon)
