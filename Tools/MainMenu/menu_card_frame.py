"""Recolours the spell card frame's blue outline to Terracotta for the main-menu cards.

Reads  Assets/Resources/Models/Materials/Card/CardOutlineBlue4.png
Writes Assets/Resources/Content/MainMenu/CardOutlineTerracotta.png
The outline keeps its own brightness profile (glowing core, soft falloff); only the hue changes. The black card
body is untouched. Usage: python Tools/MainMenu/menu_card_frame.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Assets/Resources/Models/Materials/Card/CardOutlineBlue4.png")
DST = os.path.join(ROOT, "Assets/Resources/Content/MainMenu/CardOutlineTerracotta.png")

TERRACOTTA = np.array([0xD9, 0x73, 0x3F]) / 255.0

im = np.asarray(Image.open(SRC).convert("RGBA")).astype(np.float32) / 255.0
rgb, a = im[..., :3], im[..., 3:]
value = rgb.max(-1, keepdims=True)
sat = value - rgb.min(-1, keepdims=True)
# how "outline" a pixel is: the blue is saturated, the body is near-grey black
w = np.clip(sat / 0.25, 0, 1)
# brightness of the outline relative to the brightest blue, mapped onto terracotta (cores go a little toward bone)
peak = np.clip(value / max(1e-4, float(value.max())), 0, 1)
tinted = TERRACOTTA * np.clip(peak * 1.05, 0, 1)
core = np.clip((peak - 0.85) / 0.15, 0, 1)
tinted = tinted * (1 - 0.35 * core) + np.array([0.98, 0.86, 0.70]) * 0.35 * core
out = rgb * (1 - w) + tinted * w
Image.fromarray((np.concatenate([out, a], -1) * 255 + 0.5).astype(np.uint8), "RGBA").save(DST)
print("wrote", DST)
