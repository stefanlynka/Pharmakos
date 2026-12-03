"""Builds the painted dab sheet for small particles (dust, soot, ash, sparks) from the painted water strokes.

Particles were soft round dots from a stock pack; the style guide (Docs/StyleGuide.md, "Effects (VFX)", rule 1) wants
every visible mark painted. Each dab is one painted stroke squashed along its length to a short mark (so both ends
stay painted), white with the stroke's own alpha and a little bristle value in RGB, so particle colours tint it. Four dabs in a
2x2 sheet; ParticleBurstVfx picks one at random per particle and rotates it.
    python Tools/VFX/build_paint_dabs.py
Output: Assets/VFX/Particles/PaintDabs.png (import: Default, alpha is transparency, Clamp, mipmaps).
Requires numpy and Pillow.
"""
import glob
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "Resources", "Images", "Particles", "Water")
OUT = os.path.join(ROOT, "Assets", "VFX", "Particles", "PaintDabs.png")
TILE = 128
PICKS = [1, 3, 5, 7]  # which strokes (by sorted index) become dabs


def dab(path):
    im = np.asarray(Image.open(path).convert("RGBA")).astype(np.float64) / 255.0
    alpha = im[..., 3]
    rows = np.where(alpha.max(axis=1) > 0.1)[0]
    cols = np.where(alpha.max(axis=0) > 0.1)[0]
    top, bottom, left, right = rows[0], rows[-1], cols[0], cols[-1]
    crop = im[top:bottom + 1, left:right + 1]
    value = crop[..., 2]  # the water strokes carry their painted value in blue
    lo, hi = np.percentile(value[crop[..., 3] > 0.1], [5, 99])
    value = np.clip((value - lo) / max(hi - lo, 1e-3), 0, 1)
    rgb = 0.72 + 0.28 * value  # mostly white, with the bristle streaks a little darker
    out = np.dstack([rgb, rgb, rgb, crop[..., 3]])
    tile = Image.fromarray((out * 255).astype(np.uint8), "RGBA")
    # Squash to at most 1.3 times as long as it is wide: a dab, not a stroke
    if tile.height > tile.width * 1.3:
        tile = tile.resize((tile.width, int(tile.width * 1.3)), Image.LANCZOS)
    # Fit inside the tile with a margin so mips don't bleed between dabs
    tile.thumbnail((TILE - 12, TILE - 12), Image.LANCZOS)
    canvas = Image.new("RGBA", (TILE, TILE), (255, 255, 255, 0))
    canvas.paste(tile, ((TILE - tile.width) // 2, (TILE - tile.height) // 2))
    return canvas


def main():
    strokes = sorted(glob.glob(os.path.join(SOURCE, "*.png")))
    sheet = Image.new("RGBA", (TILE * 2, TILE * 2), (255, 255, 255, 0))
    for i, pick in enumerate(PICKS):
        sheet.paste(dab(strokes[pick % len(strokes)]), ((i % 2) * TILE, (i // 2) * TILE))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
