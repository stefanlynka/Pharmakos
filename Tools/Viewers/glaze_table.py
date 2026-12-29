"""Paints the table the card viewers lay their cards on (deck viewer, Status, Library, play history, draw pile): the
combat pieces' worn black glaze, with a painted wave band down each side. It replaced a grey woven mat (2026-12).

The sheet is 140 x 70 units (the viewers' Carpet mesh) and repeats down the scroll, so everything on it wraps
vertically: the glaze's edges are blended over, and the band holds a whole number of waves.

Writes Assets/Resources/Models/Textures/ViewerGlaze.png. Material: Assets/Resources/Models/Materials/ViewerGlaze.mat.

Usage: python Tools/Viewers/glaze_table.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
GLAZE = ROOT / "Assets/Resources/Models/Textures/BoardGlaze/PortraitFrame_Glaze.png"
WAVE = ROOT / "Assets/MeshyImports/RewardAltar/RewardAltar_WaveBand.png"
OUT = ROOT / "Assets/Resources/Models/Textures/ViewerGlaze.png"

W, H = 2800, 1400                   # 20 px per unit
UNITS = 140.0
GLAZE_COLOUR = (35, 29, 25)         # mean of the glaze, a warm black light enough to show the cards' own black
CONTRAST = 0.55                     # how much of the glaze tile's own variation stays
CHIPS = 0.12                        # how strongly bare clay shows in the chips
BAND_CENTRE = 0.172                 # of the width, from either side
WAVES = 20                          # down the sheet; sets the band's width (a wave is 8 x 9)
CLAY = (138, 63, 30)                # Fired Clay: the band stays behind the cards
CLAY_OPACITY = 0.72


def wrap_tile(im, size, blend):
    """The tile at size x size, its edges crossfaded so it repeats both ways."""
    a = np.asarray(im.resize((size + blend, size + blend), Image.LANCZOS)).astype(float)
    ramp = np.linspace(0, 1, blend)[:, None, None]
    a[:blend] = a[:blend] * ramp + a[size:] * (1 - ramp)
    a = a[:size]
    ramp = ramp.transpose(1, 0, 2)
    a[:, :blend] = a[:, :blend] * ramp + a[:, size:] * (1 - ramp)
    return a[:, :size]


def main():
    tile = wrap_tile(Image.open(GLAZE).convert("RGB"), H // 2, 90)
    glaze = np.tile(tile, (2, 4, 1))[:H, :W]
    lum = glaze.mean(2, keepdims=True)
    warm = np.clip((glaze[..., :1] - glaze[..., 2:] - 14) / 60, 0, 1)      # the chips, where clay shows
    out = np.array(GLAZE_COLOUR) * (1 + CONTRAST * np.clip(lum / lum.mean() - 1, -0.7, 0.7))
    out = out * (1 - warm * CHIPS) + np.array(CLAY) * warm * CHIPS

    # The band: the altar's wave tile turned to run down the sheet, clay painted, its black left as glaze
    period = H / WAVES
    width = int(round(period * 9 / 8))
    wave = Image.open(WAVE).convert("RGB").resize((int(round(period * 4)), width * 4), Image.LANCZOS)
    strip = np.asarray(wave).astype(float)
    strip = np.tile(strip, (1, WAVES, 1))
    strip = np.asarray(Image.fromarray(strip.astype(np.uint8)).resize((H, width), Image.LANCZOS)).astype(float)
    clay = np.clip((strip[..., 0] - 14) / 160, 0, 1).T[:, ::-1]            # rail side toward the cards
    worn = 1 - 0.5 * np.clip(1.15 - lum[..., 0] / lum.mean(), 0, 1)        # thin where the glaze tile is dark
    x0 = int(W * BAND_CENTRE - width / 2)
    for x, piece in ((x0, clay), (W - x0 - width, clay[:, ::-1])):
        a = (piece * CLAY_OPACITY * worn[:, x:x + width])[..., None]
        out[:, x:x + width] = out[:, x:x + width] * (1 - a) + np.array(CLAY) * a

    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(OUT)
    print(OUT, "band", round(width / W * UNITS, 2), "units")


main()
