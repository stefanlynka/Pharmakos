"""Age for the cards lying face down on the menu altar, made from the game's card back (left untouched; it is used in
combat):

  MenuCardBack_Worn.png    the card back, handled for years: edges and corners rubbed to the pale card stock, scuffs
                           across the black, the print faded in patches, a little grime. Alpha is smoothness (a
                           semi-gloss print, matte where worn).
  MenuCardBack_Normal.png  paper grain, the scuffs and a dented edge, very slight.
  MenuCardShadow.png       a soft contact shadow under a card (alpha only, white), a little larger than the card.

Written to Assets/MenuTemple/Textures.

    python Tools/MainMenu/menu_card_wear.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Assets", "Resources", "Images", "CardBack", "CardBack_Player.png")
OUT = os.path.join(ROOT, "Assets", "MenuTemple", "Textures")

STOCK = np.array([0.62, 0.55, 0.46], np.float32)    # the card stock under the print
GRIME = np.array([0.22, 0.16, 0.11], np.float32)


def noise(h, w, cells, seed):
    r = np.random.default_rng(seed)
    g = r.random((cells + 2, cells + 2)).astype(np.float32)
    ys = np.linspace(0, cells, h)
    xs = np.linspace(0, cells, w)
    y0, x0 = ys.astype(int), xs.astype(int)
    fy, fx = ys - y0, xs - x0
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    a, b = g[y0][:, x0], g[y0][:, x0 + 1]
    c, d = g[y0 + 1][:, x0], g[y0 + 1][:, x0 + 1]
    top = a + (b - a) * fx[None, :]
    bot = c + (d - c) * fx[None, :]
    return top + (bot - top) * fy[:, None]


def worn_back():
    im = Image.open(SRC).convert("RGB")
    W, H = im.size
    rgb = np.asarray(im, np.float32) / 255
    r = np.random.default_rng(8)

    # distance to the card's edge, in px, and a ragged band of wear along it (wider at the corners)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    edge = np.minimum(np.minimum(xx, W - 1 - xx), np.minimum(yy, H - 1 - yy))
    corner = np.minimum(np.hypot(np.minimum(xx, W - 1 - xx), np.minimum(yy, H - 1 - yy)), 200)
    ragged = noise(H, W, 60, 1) * 10 + noise(H, W, 200, 2) * 5
    band = 6 + ragged + 26 * np.clip(1 - corner / 90, 0, 1)
    edge_wear = np.clip(1 - edge / band, 0, 1) ** 1.4

    # scuffs: soft streaks rubbed across the black, mostly along one direction (cards slide on stone)
    sc = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(sc)
    for _ in range(70):
        x, y = r.uniform(0, W), r.uniform(0, H)
        ang = r.normal(0.35, 0.5)
        L = r.uniform(60, 320)
        for k in range(int(r.integers(1, 6))):
            ox, oy = r.normal(0, 6), r.normal(0, 6)
            d.line([(x + ox, y + oy), (x + ox + math.cos(ang) * L, y + oy + math.sin(ang) * L)],
                   fill=int(r.uniform(40, 140)), width=int(r.integers(1, 3)))
    scuff = np.asarray(sc.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255

    # fine nicks in the edge, and a few pale specks where the print has flaked
    nick = Image.new("L", (W, H), 0)
    dn = ImageDraw.Draw(nick)
    for _ in range(90):
        side = r.integers(0, 4)
        t = r.uniform(0, 1)
        x, y = [(t * W, 0), (W, t * H), (t * W, H), (0, t * H)][side]
        rr = r.uniform(2, 7)
        dn.ellipse([x - rr * 1.6, y - rr, x + rr * 1.6, y + rr], fill=255)
    for _ in range(160):
        x, y = r.uniform(0, W), r.uniform(0, H)
        rr = r.uniform(0.8, 2.6)
        dn.ellipse([x - rr, y - rr, x + rr, y + rr], fill=int(r.uniform(90, 220)))
    flake = np.asarray(nick.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255

    fade = np.clip((noise(H, W, 5, 3) - 0.35) * 1.6, 0, 1) * 0.22
    grime = np.clip((noise(H, W, 7, 4) - 0.5) * 2, 0, 1) * 0.35

    lum = rgb.mean(-1, keepdims=True)
    out = rgb + (lum * 0.85 + 0.04 - rgb) * fade[..., None]                   # faded, toward a dull grey
    out = out * (1 - grime[..., None]) + out * GRIME / 0.22 * grime[..., None] * 0.6
    out = out + (np.array([0.30, 0.27, 0.24], np.float32) - out) * (scuff * 0.45)[..., None]
    wear = np.clip(edge_wear + flake, 0, 1)
    out = out + (STOCK * (0.8 + 0.3 * noise(H, W, 40, 5))[..., None] - out) * wear[..., None]

    smooth = np.clip(0.42 * (1 - 0.6 * scuff) * (1 - wear) * (0.85 + 0.3 * noise(H, W, 20, 6)) + 0.08 * wear, 0, 1)
    rgba = np.concatenate([np.clip(out, 0, 1), smooth[..., None]], -1)
    Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, "MenuCardBack_Worn.png"))

    height = 0.6 * noise(H, W, 300, 7) + 0.25 * noise(H, W, 80, 9) - 0.8 * scuff - 1.5 * wear
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * 1.2
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * 1.2
    n = np.stack([-gx, gy, np.ones_like(gx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8), "RGB").save(
        os.path.join(OUT, "MenuCardBack_Normal.png"))


def shadow():
    # the card fills the middle 1/1.16 of the texture; the shadow spreads past it and is darkest just under it
    S = 256
    im = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(im)
    m = S * (1 - 1 / 1.16) / 2
    d.rounded_rectangle([m + 3, m + 3, S - m - 3, S - m - 3], radius=6, fill=255)
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(7)), np.float32) / 255
    a = np.clip(a * 1.15, 0, 1) ** 1.2
    rgba = np.dstack([np.ones((S, S, 3), np.float32), a])
    Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, "MenuCardShadow.png"))


if __name__ == "__main__":
    worn_back()
    shadow()
    print("wrote MenuCardBack_Worn / _Normal / MenuCardShadow")
