"""Renders the options-screen slider parts (style guide: Slider) into Assets/Resources/Images/UI/Slider.

Track: a recessed Kiln Black groove with a Fired Clay rim. Fill: fired clay deepening toward terracotta.
Handle: a terracotta disc with a Kiln Black ring (terracotta is touchable). Default mark: a bone tick.
Drawn at 4x and downsampled for clean edges. Run: python Tools/Icons/slider_parts.py
"""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Images", "UI", "Slider")
SS = 4

KILN_BLACK = (20, 17, 16)
GROOVE = (11, 9, 8)
FIRED_CLAY = (138, 63, 30)
TERRACOTTA = (217, 115, 63)
BONE = (232, 220, 194)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish(img, w, h, name):
    img = img.resize((w, h), Image.LANCZOS)
    img.save(os.path.join(OUT, name))
    print("wrote", name, w, h)


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def track():
    w, h = 96, 40
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    r = h * SS // 2
    d.rounded_rectangle([0, 0, w * SS - 1, h * SS - 1], radius=r, fill=FIRED_CLAY + (255,))
    rim = 3 * SS
    groove = Image.new("L", img.size, 0)
    ImageDraw.Draw(groove).rounded_rectangle([rim, rim, w * SS - 1 - rim, h * SS - 1 - rim], radius=r - rim, fill=255)
    # the groove, darker along its top edge so it reads as recessed
    shade = Image.new("RGBA", img.size)
    sd = ImageDraw.Draw(shade)
    for y in range(img.size[1]):
        t = min(1.0, max(0.0, (y - rim) / (8 * SS)))
        sd.line([(0, y), (img.size[0], y)], fill=lerp((0, 0, 0), GROOVE, t) + (255,))
    img.paste(shade, (0, 0), groove)
    finish(img, w, h, "SliderTrack.png")


def fill():
    w, h = 96, 40
    img = canvas(w, h)
    grad = Image.new("RGBA", img.size)
    gd = ImageDraw.Draw(grad)
    for y in range(img.size[1]):
        t = y / (img.size[1] - 1)
        # lighter at the top, fired clay at the bottom
        c = lerp((196, 98, 52), FIRED_CLAY, t)
        gd.line([(0, y), (img.size[0], y)], fill=c + (255,))
    mask = Image.new("L", img.size, 0)
    rim = 3 * SS
    ImageDraw.Draw(mask).rounded_rectangle([rim, rim, w * SS - 1 - rim, h * SS - 1 - rim], radius=h * SS // 2 - rim, fill=255)
    img.paste(grad, (0, 0), mask)
    finish(img, w, h, "SliderFill.png")


def handle():
    s = 96
    img = canvas(s, s)
    d = ImageDraw.Draw(img)
    S = s * SS
    d.ellipse([0, 0, S - 1, S - 1], fill=KILN_BLACK + (255,))
    ring = 7 * SS
    # terracotta face, slightly lighter toward the top-left like the glazed buttons
    face = Image.new("RGBA", img.size)
    fd = ImageDraw.Draw(face)
    for y in range(S):
        t = y / (S - 1)
        fd.line([(0, y), (S, y)], fill=lerp((232, 140, 88), (190, 92, 47), t) + (255,))
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).ellipse([ring, ring, S - 1 - ring, S - 1 - ring], fill=255)
    img.paste(face, (0, 0), mask)
    # a small kiln-black centre pip, like a pottery boss
    pip = 13 * SS
    c = S // 2
    d.ellipse([c - pip, c - pip, c + pip, c + pip], fill=FIRED_CLAY + (255,))
    finish(img, s, s, "SliderHandle.png")


def default_mark():
    w, h = 12, 48
    img = canvas(w, h)
    ImageDraw.Draw(img).rounded_rectangle([0, 0, w * SS - 1, h * SS - 1], radius=w * SS // 2, fill=BONE + (255,))
    finish(img, w, h, "SliderDefaultMark.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    track()
    fill()
    handle()
    default_mark()
