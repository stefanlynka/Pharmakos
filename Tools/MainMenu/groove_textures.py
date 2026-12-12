"""Textures for the menu altar's card groove: its rough, scorched walls and the bed of embers in it.

  MenuGrooveWall_Albedo.png / _Normal.png   the cut walls (tiling): the altar's body showing through the glaze, clay
                                            burnt dark by the fire, chisel marks running along the wall, pitting.
                                            Alpha is smoothness (dead matte).
  MenuEmbers_Ash.png / _AshGlow.png         the ash bed on the floor (spans the floor once): grey ash and char;
                                            the glow map lights the cracks between cells and a few hot spots.
  MenuEmbers_Coal.png / _CoalGlow.png       coal, mapped by height (v up the lump): near black, a dull sheen (alpha),
                                            grey ash on top; the glow map lights its foot from the bed beneath.
  MenuEmbers_HotCoal.png / _HotGlow.png     a coal glowing through (tiling): an ashen crust over a net of hot cracks.

Glow maps are greyscale-coloured emission maps; the materials' emission colour sets the strength, and EmberGlow
breathes it. Written to Assets/MenuTemple/Textures.

    python Tools/MainMenu/groove_textures.py
"""
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "MenuTemple", "Textures")


def wrap_noise(size, cells, seed, aspect=(1, 1)):
    """Tiling value noise, size (h, w), `cells` cells across (times aspect per axis)."""
    h, w = size
    cy, cx = cells * aspect[0], cells * aspect[1]
    r = np.random.default_rng(seed)
    g = r.random((cy, cx)).astype(np.float32)
    ys = np.arange(h) / h * cy
    xs = np.arange(w) / w * cx
    y0, x0 = np.floor(ys).astype(int), np.floor(xs).astype(int)
    fy, fx = ys - y0, xs - x0
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    y1, x1 = (y0 + 1) % cy, (x0 + 1) % cx
    y0, x0 = y0 % cy, x0 % cx
    a = g[y0][:, x0]
    b = g[y0][:, x1]
    c = g[y1][:, x0]
    d = g[y1][:, x1]
    top = a + (b - a) * fx[None, :]
    bot = c + (d - c) * fx[None, :]
    return top + (bot - top) * fy[:, None]


def fbm(size, cells, seed, octaves=4):
    out = np.zeros(size, np.float32)
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        out += amp * wrap_noise(size, cells * 2 ** o, seed + o)
        tot += amp
        amp *= 0.5
    return out / tot


def voronoi_edges(size, n, seed, tile=True):
    """Distance to the nearest cell border (F2 - F1), in pixels, and the cell index of each pixel."""
    h, w = size
    r = np.random.default_rng(seed)
    gap = 0.6 * np.sqrt(h * w / n)                           # keep seeds apart: close pairs make bright fans
    keep = []
    while len(keep) < n:
        p = r.random(2) * np.array([h, w])
        ok = True
        for q in keep:
            dy, dx = abs(p[0] - q[0]), abs(p[1] - q[1])
            if tile:
                dy, dx = min(dy, h - dy), min(dx, w - dx)
            if dy * dy + dx * dx < gap * gap:
                ok = False
                break
        if ok:
            keep.append(p)
    pts = np.array(keep)
    if tile:
        offs = [(dy, dx) for dy in (-h, 0, h) for dx in (-w, 0, w)]
        pts = np.concatenate([pts + np.array(o) for o in offs])
    f1 = np.full(size, 1e9, np.float32)
    f2 = np.full(size, 1e9, np.float32)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    for p in pts:
        d = np.hypot(yy - p[0], xx - p[1])
        nf2 = np.minimum(f2, np.maximum(f1, d))
        f1 = np.minimum(f1, d)
        f2 = nf2
    return f2 - f1


def normal_from_height(height, strength):
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * strength
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * strength
    n = np.stack([-gx, gy, np.ones_like(gx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return (n * 0.5 + 0.5)


def save_rgba(rgb, alpha, name):
    a = np.concatenate([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)[..., None]], -1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name))


def save_rgb(rgb, name):
    Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, name))


def wall():
    S = (512, 512)
    # chisel marks: short strokes running along the wall (u), stacked down it
    r = np.random.default_rng(3)
    chisel = np.zeros(S, np.float32)
    yy, xx = np.mgrid[0:S[0], 0:S[1]].astype(np.float32)
    for _ in range(140):
        cy, cx = r.random() * S[0], r.random() * S[1]
        L, wd = r.uniform(40, 140), r.uniform(5, 12)
        ang = r.normal(0, 0.18)
        dy = ((yy - cy + S[0] / 2) % S[0]) - S[0] / 2
        dx = ((xx - cx + S[1] / 2) % S[1]) - S[1] / 2
        along = dx * np.cos(ang) + dy * np.sin(ang)
        across = -dx * np.sin(ang) + dy * np.cos(ang)
        m = np.clip(1 - np.abs(along) / (L / 2), 0, 1) ** 0.5 * np.clip(1 - (across / wd) ** 2, 0, 1)
        chisel = np.maximum(chisel, m * r.uniform(0.5, 1.0))
    pits = np.clip((wrap_noise(S, 64, 5) - 0.78) * 5, 0, 1)
    height = 0.55 * fbm(S, 6, 7) + 0.5 * (1 - chisel) * 0.6 - 0.35 * pits
    soot = fbm(S, 4, 11)
    clay = np.array([0.24, 0.115, 0.08], np.float32)       # burnt terracotta
    char = np.array([0.045, 0.035, 0.03], np.float32)       # soot
    k = np.clip(0.35 + 0.9 * (soot - 0.5) + 0.25 * (fbm(S, 16, 13) - 0.5), 0, 1)
    rgb = char + (clay - char) * k[..., None] * (0.75 + 0.25 * chisel[..., None])
    rgb *= (0.85 + 0.3 * fbm(S, 32, 17))[..., None]
    save_rgba(rgb, 0.12 + 0.08 * soot, "MenuGrooveWall_Albedo.png")
    save_rgb(normal_from_height(height, 6.0), "MenuGrooveWall_Normal.png")


def ash():
    S = (1024, 704)                                          # the floor's aspect (9.6 x 6.6)
    edges = voronoi_edges(S, 45, 21, tile=False)
    crack = np.clip(1 - edges / 6.0, 0, 1) ** 2
    hot = np.clip((fbm(S, 3, 23) - 0.42) * 2.4, 0, 1)        # a few hot patches; the rest has cooled to ash
    yy, xx = np.mgrid[0:S[0], 0:S[1]].astype(np.float32)
    wall = np.minimum(np.minimum(xx, S[1] - 1 - xx), np.minimum(yy, S[0] - 1 - yy)) / (0.18 * S[1])
    cool = np.clip(wall, 0, 1) ** 0.8                        # cooler toward the walls
    flecks = np.clip((wrap_noise(S, 90, 25) - 0.75) * 4, 0, 1)
    glow = np.clip((0.2 + (0.75 * crack + 0.45 * hot ** 2 + 0.25 * flecks) * (0.35 + 0.65 * hot)) * cool, 0, 1)
    grey = np.array([0.24, 0.225, 0.215], np.float32)
    charc = np.array([0.05, 0.045, 0.04], np.float32)
    mott = fbm(S, 12, 27)
    rgb = charc + (grey - charc) * np.clip(mott * 1.2 - 0.15, 0, 1)[..., None]
    rgb = rgb * (1 - 0.6 * crack[..., None])
    save_rgba(rgb, np.full(S, 0.08, np.float32), "MenuEmbers_Ash.png")
    save_rgb(ember_colour(glow), "MenuEmbers_AshGlow.png")


def ember_colour(g):
    """Glow ramp: deep red at the faint end, orange, then a little yellow at the hottest."""
    red = np.array([0.55, 0.06, 0.02], np.float32)
    orange = np.array([1.0, 0.36, 0.06], np.float32)
    yellow = np.array([1.0, 0.72, 0.30], np.float32)
    g = g[..., None]
    lo = red + (orange - red) * np.clip(g * 1.6, 0, 1)
    out = lo + (yellow - lo) * np.clip((g - 0.7) / 0.3, 0, 1)
    return out * np.clip(g * 1.4, 0, 1)


def coal():
    """Coal, mapped by height (v = 0 at the lump's foot, 1 on top; u round it): black, a dull sheen, grey ash settled
    on top, and lit from beneath by the bed: its lower part glows, ragged, fading up the side."""
    S = (512, 512)
    v = 1 - (np.arange(S[0]) + 0.5)[:, None] / S[0] * np.ones((1, S[1]), np.float32)   # image row 0 is v = 1
    ragged = fbm(S, 6, 37)
    dust = np.clip((fbm(S, 8, 31) - 0.62 + 0.45 * v) * 2.2, 0, 1)                     # ash settles on top
    rgb = np.array([0.02, 0.018, 0.017], np.float32)[None, None, :] * (0.8 + 0.4 * fbm(S, 24, 33))[..., None]
    rgb = rgb + (np.array([0.11, 0.10, 0.095], np.float32) - rgb) * dust[..., None] * 0.6
    sheen = 0.3 * (1 - dust) * (0.7 + 0.6 * wrap_noise(S, 20, 35))
    save_rgba(rgb, sheen, "MenuEmbers_Coal.png")
    foot = np.clip(1 - v / (0.3 + 0.3 * ragged), 0, 1) ** 1.4
    seams = np.clip(1 - voronoi_edges(S, 14, 39) / 6.0, 0, 1) ** 2 * np.clip(1 - v / 0.7, 0, 1)
    save_rgb(ember_colour(np.clip(0.85 * foot + 0.4 * seams * (0.4 + ragged), 0, 1)), "MenuEmbers_CoalGlow.png")


def hot_coal():
    S = (512, 512)
    edges = voronoi_edges(S, 28, 41)
    crack = np.clip(1 - edges / 13.0, 0, 1) ** 2.2
    heat = np.clip(0.35 + 0.9 * (fbm(S, 4, 43) - 0.5), 0, 1)
    crust = np.array([0.11, 0.10, 0.095], np.float32)[None, None, :] * (0.7 + 0.6 * fbm(S, 16, 45))[..., None]
    rgb = crust * (1 - 0.5 * crack[..., None])
    glow = np.clip(crack * (0.35 + 0.45 * heat) + 0.42 * heat * (0.5 + 0.5 * fbm(S, 12, 47)), 0, 1)
    save_rgba(rgb, np.full(S, 0.1, np.float32), "MenuEmbers_HotCoal.png")
    save_rgb(ember_colour(glow), "MenuEmbers_HotGlow.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    wall()
    ash()
    coal()
    hot_coal()
    print("wrote groove textures to", OUT)
