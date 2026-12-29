"""The game's app icon (the .exe, taskbar and Alt-Tab icon), until the commissioned logomark replaces it.

An ox skull in Bone on the black-glaze dish with the clay wave rim: a hecatomb is a hundred oxen, and both shapes are
the Hubris counter's own (Tools/Hubris/make_sprites.py). Small sizes drop the frieze and enlarge the skull, so it still
reads at 16 px. Writes Assets/Icons/AppIcon_<size>.png, one per size Unity asks for on Windows.
  python Tools/Icons/app_icon.py
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "Hubris"))
from make_sprites import bucranium, counter_disc  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "Icons")
SIZES = [1024, 512, 256, 128, 64, 48, 32, 16]
KILN, CLAY, BONE = (20, 17, 16), (217, 115, 63), (232, 220, 194)


def tinted(alpha_img, colour):
    out = Image.new("RGBA", alpha_img.size, colour + (0,))
    out.putalpha(alpha_img.getchannel("A"))
    return out


def crop_to_ink(img):
    return img.crop(img.getchannel("A").getbbox())


def place(base, mark, width, centre_y):
    mark = mark.resize((int(width), int(width * mark.height / mark.width)), Image.LANCZOS)
    at = ((base.width - mark.width) // 2, int(centre_y - mark.height / 2))
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    layer.paste(mark, at)
    return layer


def dish(size):
    """The full version: the dish with its wave rim."""
    s = 1024
    img = crop_to_ink(counter_disc(s)).resize((s, s), Image.LANCZOS)
    skull = place(img, crop_to_ink(tinted(bucranium(1024, 2), BONE)), s * 0.60, s * 0.515)
    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    shadow.putalpha(skull.getchannel("A").filter(ImageFilter.GaussianBlur(16)).point(lambda a: int(a * 0.8)))
    img = Image.alpha_composite(Image.alpha_composite(img, shadow), skull)
    return img.resize((size, size), Image.LANCZOS)


def badge(size):
    """Small sizes: a plain clay ring on black glaze, the skull as big as it goes."""
    s = 1024
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((4, 4, s - 4, s - 4), fill=CLAY + (255,))
    ring = 84 if size > 16 else 64
    d.ellipse((ring, ring, s - ring, s - ring), fill=KILN + (255,))
    skull = place(img, crop_to_ink(tinted(bucranium(1024, 2), BONE)), s * (0.74 if size > 16 else 0.84), s * 0.53)
    return Image.alpha_composite(img, skull).resize((size, size), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    for n in SIZES:
        icon = dish(n) if n >= 128 else badge(n)
        icon.save(os.path.join(OUT, f"AppIcon_{n}.png"))


if __name__ == "__main__":
    main()
