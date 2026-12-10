"""Builds the painted heart sheet for Aphrodite's particles (FollowerElopeAnimation's trail of hearts).

Each heart is the classic two-lobed curve laid down like two quick brush strokes, one per lobe, each curving from the
top of its lobe down into the point: a ragged, slightly uneven painted edge, bristle streaks running along each
stroke, a few dry-brush gaps, and each one a little lopsided so the four don't read as stamps. White with the paint's
value in RGB (bristle streaks a little darker) so particle colours tint them, like PaintDabs. Four hearts in a 2x2 sheet.
    python Tools/VFX/build_paint_hearts.py [--preview <png>]
Output: Assets/VFX/Particles/PaintHearts.png (import: Default, alpha is transparency, Clamp, mipmaps).
Requires numpy and Pillow.
"""
import argparse
import math
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "VFX", "Particles", "PaintHearts.png")
TILE = 128
SS = 3  # supersampling


def smooth_noise(rng, size, cells):
    """Value noise: a coarse random grid, bicubically upsampled."""
    grid = rng.uniform(-1, 1, (cells + 1, cells + 1))
    img = Image.fromarray(((grid + 1) * 127.5).astype(np.uint8), "L").resize((size, size), Image.BICUBIC)
    return np.asarray(img).astype(np.float64) / 127.5 - 1


def heart(seed):
    rng = np.random.default_rng(seed)
    n = TILE * SS
    # Coordinates: x right, y up, the heart about 1.5 wide, centred, a 12% margin so mips don't bleed between tiles
    lin = np.linspace(-1, 1, n)
    x, y = np.meshgrid(lin, -lin)
    x = x / 0.78
    y = (y + 0.08) / 0.78

    lean = rng.uniform(-0.1, 0.1)         # lopsided: one lobe a little bigger
    x = x * (1 + lean * np.sign(x))
    side = np.where(x >= 0, 1.0, -1.0)

    # Shape (signed distance, positive inside): two round lobes and the V running from them into a sharp point
    lobe_r = 0.5
    lobes = lobe_r - np.minimum(np.hypot(x - 0.47, y - 0.32), np.hypot(x + 0.47, y - 0.32))
    tip = np.array([0.0, -0.95])
    # Each half of the V: the line from the tip tangent to that side's lobe; inside is toward the middle
    c = np.array([0.47, 0.32])
    d = c - tip
    dist = np.linalg.norm(d)
    ang = math.atan2(d[1], d[0]) - math.asin(lobe_r / dist)  # the outer tangent
    edge_dir = np.array([math.cos(ang), math.sin(ang)])           # right edge direction, tip -> lobe
    normal = np.array([edge_dir[1], -edge_dir[0]])                # pointing outward (to the right)
    vee = -((np.abs(x) - tip[0]) * normal[0] + (y - tip[1]) * normal[1])
    touch_y = tip[1] + edge_dir[1] * math.sqrt(dist ** 2 - lobe_r ** 2)   # where the V's edges meet the lobes
    vee = np.minimum(vee, touch_y - y)                            # the V ends there; the lobes take over above
    middle = np.minimum(np.minimum(0.47 - np.abs(x), 0.32 - y), y - touch_y + 0.1)   # between the lobes' centres
    inside = np.maximum(np.maximum(lobes, vee), middle)

    # Ragged painted edge: a gentle wobble plus fine tearing
    inside = inside + smooth_noise(rng, n, 7) * 0.025 + smooth_noise(rng, n, 26) * 0.012
    alpha = np.clip(inside / 0.035 + 0.5, 0, 1)

    # Brush direction: each half is one stroke pulled from the top of its lobe down and in to the point, so its
    # bristle streaks run along that diagonal, a little broken up.
    dir_x = side * 0.55 / math.hypot(0.55, 1.0)
    dir_y = 1.0 / math.hypot(0.55, 1.0)
    across = -x * dir_y + y * dir_x
    bristle = np.sin(across * 75 + smooth_noise(rng, n, 9) * 2.5)
    breaks = smooth_noise(rng, n, 24)
    value = 0.84 + 0.10 * bristle * (breaks > -0.1) + 0.06 * smooth_noise(rng, n, 5)

    # Dry-brush: a few thin skips along the streaks near the outer edge
    edge = np.clip(1 - inside / 0.18, 0, 1)
    skips = (bristle > 0.92) & (smooth_noise(rng, n, 16) > 0.35)
    alpha = alpha * np.where(skips, 1 - 0.8 * edge, 1)

    rgb = np.clip(value, 0, 1)
    out = np.dstack([rgb, rgb, rgb, alpha])
    img = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA")
    return img.resize((TILE, TILE), Image.LANCZOS)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", default=None, help="also write the sheet over a dark ground, 4x, for checking")
    args = parser.parse_args()

    sheet = Image.new("RGBA", (TILE * 2, TILE * 2), (255, 255, 255, 0))
    for i in range(4):
        sheet.paste(heart(seed=31 + i * 7), ((i % 2) * TILE, (i // 2) * TILE))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print(OUT)

    if args.preview:
        ground = Image.new("RGBA", sheet.size, (28, 16, 16, 255))
        tint = Image.new("RGBA", sheet.size, (214, 92, 112, 255))
        tinted = Image.composite(tint, Image.new("RGBA", sheet.size, (0, 0, 0, 0)), sheet.split()[3])
        tinted.putalpha(sheet.split()[3])
        r, g, b, a = sheet.split()
        shade = Image.merge("RGB", (r, g, b))
        tinted_rgb = Image.composite(Image.blend(tinted.convert("RGB"), Image.new("RGB", sheet.size, (0, 0, 0)), 0),
                                     Image.new("RGB", sheet.size, (0, 0, 0)), a)
        mult = Image.fromarray((np.asarray(tinted_rgb).astype(np.float64) * np.asarray(shade).astype(np.float64) / 255).astype(np.uint8))
        ground.paste(mult, (0, 0), a)
        ground.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(args.preview)
        print(args.preview)


if __name__ == "__main__":
    main()
