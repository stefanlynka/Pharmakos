"""Lightning bolts for the main menu temple's clerestory windows (MenuIntro's Bolts): painted the game's way, a
jagged chain of tapering brush strokes (as the Lightning spell's painted bolt), white at the core with a cold blue
glow round it, on black. Additive: black is nothing.

  WindowBolt_A.png, WindowBolt_B.png   512 x 1024, the bolt running from the top edge to past the bottom, branching.
                                       RGB is the colour, A its strength (for an additive material that multiplies
                                       by alpha).

Written to Assets/MenuTemple/Textures.

    python Tools/MainMenu/window_bolts.py
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "MenuTemple", "Textures")
W, H = 512, 1024
SS = 2                                                    # drawn at twice the size, then reduced (smooth strokes)


def jag(r, a, b, depth, rough):
    """Midpoint displacement between a and b."""
    if depth == 0:
        return [a, b]
    mx, my = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    L = math.hypot(b[0] - a[0], b[1] - a[1])
    nx, ny = -(b[1] - a[1]) / (L + 1e-6), (b[0] - a[0]) / (L + 1e-6)
    off = r.gauss(0, rough * L)
    m = (mx + nx * off, my + ny * off)
    return jag(r, a, m, depth - 1, rough)[:-1] + jag(r, m, b, depth - 1, rough)


def fit(pts, lo, hi):
    """Squeezes a path's sideways wander about its first point so it stays between lo and hi (keeps its jags)."""
    x0 = pts[0][0]
    k = 1.0
    for x, _ in pts:
        if x > hi:
            k = min(k, (hi - x0) / max(1e-6, x - x0))
        elif x < lo:
            k = min(k, (x0 - lo) / max(1e-6, x0 - x))
    return [(x0 + (x - x0) * k, y) for x, y in pts]


def stroke(d, pts, w0, w1, fill):
    """A tapering brush stroke along pts, from width w0 to w1, a little uneven like a bristle edge."""
    n = len(pts)
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = (w0 + (w1 - w0) * t) * (0.85 + 0.3 * math.sin(i * 1.7) ** 2)
        d.line([pts[i], pts[i + 1]], fill=fill, width=max(1, int(w)))
        d.ellipse([pts[i + 1][0] - w / 2, pts[i + 1][1] - w / 2, pts[i + 1][0] + w / 2, pts[i + 1][1] + w / 2],
                  fill=fill)


def bolt(seed):
    r = random.Random(seed)
    w, h = W * SS, H * SS
    core = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(core)
    top = (w * r.uniform(0.35, 0.65), -h * 0.05)
    bottom = (w * r.uniform(0.3, 0.7), h * 1.05)
    main = fit(jag(r, top, bottom, 7, 0.18), w * 0.2, w * 0.8)
    stroke(d, main, 11 * SS, 4 * SS, 255)
    # branches: off the main channel, thinner, fading, leaning outward and down
    for _ in range(r.randint(3, 5)):
        i = r.randint(len(main) // 6, len(main) * 3 // 4)
        a = main[i]
        side = r.choice((-1, 1))
        L = h * r.uniform(0.12, 0.3)
        ang = math.radians(90 + side * r.uniform(25, 55))
        b = (a[0] + math.cos(ang) * L, a[1] + math.sin(ang) * L)
        br = jag(r, a, b, 5, 0.25)
        br = fit(br, w * 0.04, w * 0.96)
        stroke(d, br, 7 * SS, 1.5 * SS, int(r.uniform(170, 230)))
        if r.random() < 0.5:                              # a twig off the branch
            j = r.randint(len(br) // 3, len(br) - 2)
            c = br[j]
            L2 = L * r.uniform(0.3, 0.5)
            ang2 = ang + side * r.uniform(0.2, 0.6)
            twig = jag(r, c, (c[0] + math.cos(ang2) * L2, c[1] + math.sin(ang2) * L2), 4, 0.25)
            stroke(d, twig, 2.5 * SS, 1 * SS, 140)
    core = core.resize((W, H), Image.LANCZOS)
    c = np.asarray(core, np.float32) / 255
    glow = np.asarray(core.filter(ImageFilter.GaussianBlur(10)), np.float32) / 255
    halo = np.asarray(core.filter(ImageFilter.GaussianBlur(34)), np.float32) / 255
    white = np.array([1.0, 1.0, 1.0], np.float32)
    blue = np.array([0.55, 0.68, 1.0], np.float32)
    rgb = white * c[..., None] + blue * np.clip(glow * 1.6, 0, 1)[..., None] * 0.7 + blue * np.clip(halo * 2.2, 0, 1)[..., None] * 0.35
    a = np.clip(np.maximum(c, np.maximum(glow * 1.2, halo * 1.5)), 0, 1)
    rgba = np.concatenate([np.clip(rgb, 0, 1), a[..., None]], -1)
    return Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    bolt(4).save(os.path.join(OUT, "WindowBolt_A.png"))
    bolt(9).save(os.path.join(OUT, "WindowBolt_B.png"))
    print("wrote WindowBolt_A / _B")
