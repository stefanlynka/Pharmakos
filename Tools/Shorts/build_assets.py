"""Builds the shorts' brand images in Tools/Shorts/assets from the key art
(Assets/Resources/Images/Misc/HecatombOnlyTitle.png):

- title.png: the HECATOMB lettering with its own dark sky around it, edges feathered to transparent so it sits on
  darkened gameplay. (Keying the letters out leaves holes: their carved shadow side is as dark as the sky.)
- keyart.png: the whole key art with feathered edges, for end cards.

Rerun if the key art changes:  python Tools/Shorts/build_assets.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "Resources", "Images", "Misc", "HecatombOnlyTitle.png")
OUT = os.path.join(os.path.dirname(__file__), "assets")


def feather(im, edge_x, edge_y, power=1.6):
    """Alpha falls to 0 at the edges over edge_x / edge_y (fractions of the size), with a soft rounded corner."""
    w, h = im.size
    x = np.linspace(0, 1, w)
    y = np.linspace(0, 1, h)
    fx = np.clip(np.minimum(x, 1 - x) / edge_x, 0, 1)
    fy = np.clip(np.minimum(y, 1 - y) / edge_y, 0, 1)
    f = np.outer(fy, fx)
    f = f * f * (3 - 2 * f)
    a = (f ** (1 / power) * 255).astype(np.uint8)
    out = im.convert("RGBA")
    out.putalpha(Image.fromarray(a))
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    art = Image.open(SOURCE).convert("RGB")
    w, h = art.size
    strip = art.crop((int(w * 0.10), 0, int(w * 0.90), int(h * 0.235)))
    # Darken the sky a little toward Kiln Black so the strip reads as a plaque of night, not a red box.
    a = np.asarray(strip).astype(np.float32)
    lum = a.mean(axis=2, keepdims=True)
    keep = np.clip((lum - 60) / 60, 0, 1)
    a = a * (0.55 + 0.45 * keep)
    feather(Image.fromarray(a.astype(np.uint8)), 0.14, 0.32).save(os.path.join(OUT, "title.png"))
    feather(art, 0.08, 0.10).save(os.path.join(OUT, "keyart.png"))
    print("wrote", OUT)


if __name__ == "__main__":
    main()
