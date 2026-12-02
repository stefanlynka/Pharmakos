"""Card rim-glow sprites (CardRimGlow on CardView.prefab).

    python Tools/Cards/card_rim_glow.py

Writes three white-on-transparent PNGs to Assets/Resources/Models/Materials/Card/:
    CardRimHalo.png      a thin bright line hugging the card edge plus a short soft halo outside it (Ready, Selected)
    CardRimHaloWide.png  the same line with a wider halo (Target, Choice: reads against warm surroundings)
    CardRimEdge.png      the card's own outer edge band, soft on its inner side (lights the edge when the glow is on)

Colour comes from the SpriteRenderer (the highlight preset's glow colour), so these stay white. RGB = alpha, so the
falloff fades in colour as well as opacity, the look approved in the card-look study (Claude/CardLook, look K2).
Card face: 5.54 x 7.58 units, corner radius 0.245 (the CardBasic mesh).
Import: Sprite, pixels per unit 64 (halos) / 160 (edge), mipmaps on, Clamp, no compression.
"""

import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Models", "Materials", "Card")

CARD_W, CARD_H, RADIUS = 5.54, 7.58, 0.245


def signed_distance(w, h, ppu, margin):
    """Signed distance (units) to the card's rounded rect; negative inside. Rows run top to bottom."""
    xs = (np.arange(w) + 0.5) / ppu - (CARD_W * 0.5 + margin)
    ys = (np.arange(h) + 0.5) / ppu - (CARD_H * 0.5 + margin)
    lx, ly = np.meshgrid(xs, ys)
    hx, hy = CARD_W * 0.5 - RADIUS, CARD_H * 0.5 - RADIUS
    qx, qy = np.abs(lx) - hx, np.abs(ly) - hy
    outside = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0))
    inside = np.minimum(np.maximum(qx, qy), 0)
    return outside + inside - RADIUS


def save(alpha, name):
    a = (np.clip(alpha, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(np.dstack([a, a, a, a]), "RGBA").save(os.path.join(OUT, name))
    print(os.path.join(OUT, name), a.shape[1], "x", a.shape[0])


def halo(falloff, strength, name, margin=1.1, ppu=64):
    w = int(np.ceil((CARD_W + margin * 2) * ppu))
    h = int(np.ceil((CARD_H + margin * 2) * ppu))
    sd = signed_distance(w, h, ppu, margin)
    d = np.maximum(sd, 0)
    line = np.exp(-(d * d) / (0.06 * 0.06))
    glow = np.exp(-d / falloff) * strength
    alpha = np.where(sd < -0.02, 0.0, np.clip(line + glow, 0, 1))
    save(alpha, name)


def edge(name, band=0.11, soft=0.06, ppu=160):
    w = int(np.ceil(CARD_W * ppu))
    h = int(np.ceil(CARD_H * ppu))
    sd = signed_distance(w, h, ppu, 0.0)
    alpha = np.where(sd > 0, 0.0, 1.0 - np.clip((-sd - band) / soft, 0, 1))
    save(alpha, name)


if __name__ == "__main__":
    halo(0.26, 0.7, "CardRimHalo.png")
    halo(0.42, 0.85, "CardRimHaloWide.png")
    edge("CardRimEdge.png")
