"""Textures for the menu altar's card groove: its rough, scorched walls. (The coals in it are the braziers'
shader, Pharmakos/BrazierCoals: see Tools/Blender/build_menu_groove_coals.py.)

  MenuGrooveWall_Albedo.png / _Normal.png   the cut walls (tiling): the altar's body showing through the glaze, clay
                                            burnt dark by the fire, chisel marks running along the wall, pitting.
                                            Alpha is smoothness (dead matte).

Written to Assets/MenuTemple/Textures.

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


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    wall()
    print("wrote groove textures to", OUT)
