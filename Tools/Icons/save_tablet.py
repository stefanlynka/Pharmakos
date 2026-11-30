"""Renders the save indicator: a Greek wax tablet (deltos) being written on with a stylus, as an animation.

A Fired Clay wooden frame around dark wax; the writing is Bone capitals scratched into the wax, letter by letter
with no word spaces, as Greek was written (the Iliad's opening line; it can't be read at ~64 px, only seen as
separate letters). A bone stylus with a pointed tip and a flat spatula end (the end used to smooth the wax) writes
the third line, lifts back to the margin and writes the fourth. Lines one and two are already written when the
icon appears.

Frames go to Assets/Resources/Images/Misc/SaveTablet/SaveTablet_NN.png; SaveIcon plays them in order (its Frames
list and Frames Per Second are set in the StatusButtonScreen prefab). A preview strip and an enlarged GIF go to
Claude/SaveIcon. Drawn at 4x and downsampled. Run: python Tools/Icons/save_tablet.py
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Images", "Misc", "SaveTablet")
PREVIEW = os.path.join(ROOT, "Claude", "SaveIcon")

SIZE = 128          # frame size in pixels (the icon shows at 64; mipmaps handle the rest)
SS = 4              # supersampling
U = SIZE * SS / 192.0   # layout is authored on a 192-unit square

FPS = 20
FRAMES = 40         # 2 s, the time SaveIcon stays up

KILN_BLACK = (20, 17, 16)
FIRED_CLAY = (138, 63, 30)
CLAY_DARK = (104, 45, 21)
TERRACOTTA = (217, 115, 63)
WAX = (38, 27, 22)
WAX_SHADE = (24, 17, 14)
BONE = (232, 220, 194)
BONE_SHADE = (190, 172, 140)

OUTLINE = 5.0       # Kiln Black outline width (units), like the game's other small icons

# Tablet (units)
TAB = (6, 60, 166, 186)    # outer box
FRAME = 14                  # wood border width
WAX_BOX = (TAB[0] + FRAME, TAB[1] + FRAME, TAB[2] - FRAME, TAB[3] - FRAME)
LINE_X0 = WAX_BOX[0] + 9
LINE_X1 = WAX_BOX[2] - 9
LINES_Y = [WAX_BOX[1] + 16 + i * 20 for i in range(4)]   # centre of each line of letters
TEXT_W = 2.8                # stroke width of the letters
GLYPH_H = 11.5
GLYPH_W = 6.6
GLYPH_GAP = 5.2

# Stylus: tip at the write head, shaft up and to the right
STYLUS_DIR = (0.47, -0.883)
STYLUS_LEN = 84
STYLUS_W = 8.5


def P(x, y):
    return (x * U, y * U)


def _ring(cx, cy, rx, ry, a0=0, a1=360, n=24):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * k / n)),
             cy + ry * math.sin(math.radians(a0 + (a1 - a0) * k / n))) for k in range(n + 1)]


# Greek capitals as strokes in a unit box (x right, y down); (width factor, strokes)
GLYPHS = {
    "Α": (1.0, [[(0, 1), (0.5, 0), (1, 1)], [(0.24, 0.6), (0.76, 0.6)]]),
    "Δ": (1.0, [[(0, 1), (0.5, 0), (1, 1), (0, 1)]]),
    "Ε": (0.85, [[(1, 0), (0, 0), (0, 1), (1, 1)], [(0, 0.5), (0.75, 0.5)]]),
    "Η": (1.0, [[(0, 0), (0, 1)], [(1, 0), (1, 1)], [(0, 0.5), (1, 0.5)]]),
    "Θ": (1.0, [_ring(0.5, 0.5, 0.5, 0.5), [(0.3, 0.5), (0.7, 0.5)]]),
    "Ι": (0.2, [[(0.5, 0), (0.5, 1)]]),
    "Λ": (1.0, [[(0, 1), (0.5, 0), (1, 1)]]),
    "Μ": (1.2, [[(0, 1), (0, 0), (0.5, 0.65), (1, 0), (1, 1)]]),
    "Ν": (1.0, [[(0, 1), (0, 0), (1, 1), (1, 0)]]),
    "Ο": (1.0, [_ring(0.5, 0.5, 0.5, 0.5)]),
    "Π": (1.0, [[(0, 1), (0, 0), (1, 0), (1, 1)]]),
    "Σ": (0.9, [[(1, 0), (0, 0), (0.55, 0.5), (0, 1), (1, 1)]]),
    "Υ": (1.0, [[(0, 0), (0.5, 0.5), (1, 0)], [(0.5, 0.5), (0.5, 1)]]),
    "Χ": (1.0, [[(0, 0), (1, 1)], [(1, 0), (0, 1)]]),
    "Ω": (1.1, [[(0, 1), (0.3, 1)] + _ring(0.5, 0.48, 0.42, 0.48, 120, 420, 20) + [(0.7, 1), (1, 1)]]),
}

# Iliad 1.1, run on without word spaces
TEXT = ["ΜΗΝΙΝΑΕΙΔΕ", "ΘΕΑΠΗΛΗΙΑ", "ΔΕΩΑΧΙΛΗΟΣ", "ΟΥΛΟΜΕΝΗΝ"]


def make_line(text, base):
    """Letters as (x0, x1, strokes in units), squeezed if the line would run past the margin."""
    widths = [GLYPHS[c][0] * GLYPH_W for c in text]
    total = sum(widths) + GLYPH_GAP * (len(text) - 1)
    k = min(1.0, (LINE_X1 - LINE_X0) / total)
    top = base - GLYPH_H / 2
    letters = []
    x = LINE_X0
    for c, w in zip(text, widths):
        w *= k
        strokes = [[(x + px * w, top + py * GLYPH_H) for px, py in st] for st in GLYPHS[c][1]]
        letters.append((x, x + w, strokes))
        x += w + GLYPH_GAP * k
    return letters


LINES = [make_line(t, y) for t, y in zip(TEXT, LINES_Y)]


def line_end(line):
    return line[-1][1]


def clip_stroke(pts, upto):
    """The part of a polyline left of x = upto (letters are cut into the wax as the stylus passes)."""
    out = []
    for a, b in zip(pts, pts[1:]):
        if a[0] <= upto and b[0] <= upto:
            out.append([a, b])
        elif a[0] <= upto or b[0] <= upto:
            t = (upto - a[0]) / (b[0] - a[0])
            m = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            out.append([a, m] if a[0] <= upto else [m, b])
    return out


def tip_y(line_index, x):
    """The stylus point rides up and down through the letter it is cutting, and sits mid-line between letters."""
    base = LINES_Y[line_index]
    for (a, b, _) in LINES[line_index]:
        if a <= x <= b:
            u = (x - a) / max(b - a, 1e-3)
            return base - GLYPH_H * 0.45 * math.cos(u * math.pi * 2)
    return base


def between_letters(line_index, x):
    return not any(a <= x <= b for (a, b, _) in LINES[line_index])


def head_at(t):
    """For time t in [0, 1): (lines fully written, x reached on the next line, tip x, tip y, lift 0..1)."""
    # 0.00-0.42 write line 3, 0.42-0.52 lift and travel back, 0.52-0.92 write line 4, then rest lifted
    l3_end, l4_end = line_end(LINES[2]), line_end(LINES[3])
    if t < 0.42:
        x = LINE_X0 + (l3_end - LINE_X0) * (t / 0.42)
        return 2, x, x, tip_y(2, x), 0.25 if between_letters(2, x) else 0.0
    if t < 0.52:
        u = (t - 0.42) / 0.10
        s = u * u * (3 - 2 * u)
        x = l3_end + (LINE_X0 - l3_end) * s
        y = LINES_Y[2] + (LINES_Y[3] - LINES_Y[2]) * s
        return 3, LINE_X0, x, y, 0.5 + 0.5 * math.sin(u * math.pi)
    if t < 0.92:
        x = LINE_X0 + (l4_end - LINE_X0) * ((t - 0.52) / 0.40)
        return 3, x, x, tip_y(3, x), 0.25 if between_letters(3, x) else 0.0
    u = min(1.0, (t - 0.92) / 0.05)
    return 4, 0, l4_end, LINES_Y[3], u


def thick_line(d, pts, width, color):
    sp = [P(*p) for p in pts]
    d.line(sp, fill=color, width=max(1, int(round(width * U))), joint="curve")
    r = width * U / 2
    for (x, y) in (sp[0], sp[-1]):
        d.ellipse([x - r, y - r, x + r, y + r], fill=color)


def draw_tablet(img):
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = TAB
    o = OUTLINE
    # outline, then the wood
    d.rounded_rectangle([*P(x0 - o / 2, y0 - o / 2), *P(x1 + o / 2, y1 + o / 2)], radius=9 * U, fill=KILN_BLACK)
    d.rounded_rectangle([*P(x0 + o / 2, y0 + o / 2), *P(x1 - o / 2, y1 - o / 2)], radius=6 * U, fill=FIRED_CLAY)
    # lit top and left edge of the wood, shaded bottom and right
    d.line([P(x0 + 6, y0 + o / 2 + 2.2), P(x1 - 6, y0 + o / 2 + 2.2)], fill=TERRACOTTA, width=int(3.2 * U))
    d.line([P(x0 + o / 2 + 2.2, y0 + 6), P(x0 + o / 2 + 2.2, y1 - 6)], fill=TERRACOTTA, width=int(2.4 * U))
    d.line([P(x0 + 6, y1 - o / 2 - 2), P(x1 - 6, y1 - o / 2 - 2)], fill=CLAY_DARK, width=int(3 * U))
    d.line([P(x1 - o / 2 - 2, y0 + 6), P(x1 - o / 2 - 2, y1 - 6)], fill=CLAY_DARK, width=int(2.4 * U))
    # recessed wax: dark rim, shadow along the top edge
    wx0, wy0, wx1, wy1 = WAX_BOX
    d.rectangle([*P(wx0 - 2.5, wy0 - 2.5), *P(wx1 + 2.5, wy1 + 2.5)], fill=KILN_BLACK)
    d.rectangle([*P(wx0, wy0), *P(wx1, wy1)], fill=WAX)
    d.rectangle([*P(wx0, wy0), *P(wx1, wy0 + 3)], fill=WAX_SHADE)
    d.rectangle([*P(wx0, wy0), *P(wx0 + 2.2, wy1)], fill=WAX_SHADE)


def draw_writing(img, upto_line, upto_x):
    d = ImageDraw.Draw(img)
    for i, line in enumerate(LINES):
        if i > upto_line:
            break
        limit = 1e9 if i < upto_line else upto_x
        for (_, _, strokes) in line:
            for st in strokes:
                for seg in (clip_stroke(st, limit) if limit < 1e8 else [st]):
                    # a dark groove just under each stroke so it reads as cut into the wax
                    thick_line(d, [(x + 0.3, y + 0.9) for x, y in seg], TEXT_W, WAX_SHADE)
                for seg in (clip_stroke(st, limit) if limit < 1e8 else [st]):
                    thick_line(d, seg, TEXT_W, BONE)


def stylus_polys(tx, ty):
    dx, dy = STYLUS_DIR
    nx, ny = -dy, dx                     # normal
    w = STYLUS_W / 2
    tip_len = 15                         # bare metal point
    spat_len = 15                        # flat spatula end
    shaft = [(tx + dx * tip_len, ty + dy * tip_len), (tx + dx * (STYLUS_LEN - spat_len), ty + dy * (STYLUS_LEN - spat_len))]
    a, b = shaft
    shaft_poly = [(a[0] + nx * w, a[1] + ny * w), (b[0] + nx * w, b[1] + ny * w),
                  (b[0] - nx * w, b[1] - ny * w), (a[0] - nx * w, a[1] - ny * w)]
    tip_poly = [(tx, ty), (a[0] + nx * w * 0.8, a[1] + ny * w * 0.8), (a[0] - nx * w * 0.8, a[1] - ny * w * 0.8)]
    ew = w * 1.75
    end = (tx + dx * STYLUS_LEN, ty + dy * STYLUS_LEN)
    spat_poly = [(b[0] + nx * w * 0.7, b[1] + ny * w * 0.7), (end[0] + nx * ew, end[1] + ny * ew),
                 (end[0] - nx * ew, end[1] - ny * ew), (b[0] - nx * w * 0.7, b[1] - ny * w * 0.7)]
    bands = []
    for k in (tip_len + 4, STYLUS_LEN - spat_len - 4):
        c = (tx + dx * k, ty + dy * k)
        bands.append([(c[0] + nx * w, c[1] + ny * w), (c[0] - nx * w, c[1] - ny * w)])
    return shaft_poly, tip_poly, spat_poly, bands, (nx, ny)


def draw_stylus(img, tx, ty, lift):
    # soft shadow on the tablet, further off as the stylus lifts
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    off = 2.5 + 5 * lift
    s_shaft, s_tip, s_spat, _, _ = stylus_polys(tx - off * 0.7, ty + off)
    for poly in (s_shaft, s_tip, s_spat):
        sd.polygon([P(*p) for p in poly], fill=(0, 0, 0, int(120 - 40 * lift)))
    sh = sh.filter(ImageFilter.GaussianBlur(2.2 * U))
    img.alpha_composite(sh)

    lx, ly = tx + 3.5 * lift, ty - 5.0 * lift
    shaft, tip, spat, bands, (nx, ny) = stylus_polys(lx, ly)
    d = ImageDraw.Draw(img)
    o = OUTLINE * U * 1.7    # stroked on the edge and half covered by the fill, so match the tablet's visible width
    for poly in (shaft, tip, spat):
        pts = [P(*p) for p in poly]
        d.polygon(pts, fill=KILN_BLACK)
        d.line(pts + [pts[0]], fill=KILN_BLACK, width=int(o), joint="curve")
        for p in pts:
            d.ellipse([p[0] - o / 2, p[1] - o / 2, p[0] + o / 2, p[1] + o / 2], fill=KILN_BLACK)
    d.polygon([P(*p) for p in tip], fill=BONE_SHADE)
    d.polygon([P(*p) for p in shaft], fill=BONE)
    d.polygon([P(*p) for p in spat], fill=BONE)
    # shaded underside of the shaft
    a, b = shaft[2], shaft[3]
    d.line([P(a[0] + nx * 1.6, a[1] + ny * 1.6), P(b[0] + nx * 1.6, b[1] + ny * 1.6)], fill=BONE_SHADE, width=int(2.6 * U))
    for band in bands:
        d.line([P(*band[0]), P(*band[1])], fill=KILN_BLACK, width=int(2.0 * U))


def frame(t):
    img = Image.new("RGBA", (SIZE * SS, SIZE * SS), (0, 0, 0, 0))
    draw_tablet(img)
    lines_done, upto_x, tx, ty, lift = head_at(t)
    draw_writing(img, lines_done, upto_x)
    draw_stylus(img, tx, ty, lift)
    return img.resize((SIZE, SIZE), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREVIEW, exist_ok=True)
    frames = [frame(i / FRAMES) for i in range(FRAMES)]
    for i, f in enumerate(frames):
        f.save(os.path.join(OUT, "SaveTablet_%02d.png" % i))
    print("wrote", len(frames), "frames to", OUT)

    # previews on the map's near-black ground: every 4th frame at 64 px and 2x, and a GIF at 64 px x3
    bg = (14, 12, 11, 255)
    strip = Image.new("RGBA", (64 * 10, 64 + 128), bg)
    for k, i in enumerate(range(0, FRAMES, 4)):
        small = frames[i].resize((64, 64), Image.LANCZOS)
        strip.alpha_composite(small, (k * 64, 0))
        strip.alpha_composite(frames[i], ((k % 5) * 128, 64) if k < 5 else (0, 0))
    strip.save(os.path.join(PREVIEW, "strip.png"))
    gif = []
    for f in frames:
        g = Image.new("RGBA", (64, 64), bg)
        g.alpha_composite(f.resize((64, 64), Image.LANCZOS))
        gif.append(g.resize((192, 192), Image.NEAREST).convert("RGB"))
    gif[0].save(os.path.join(PREVIEW, "save_tablet_64x3.gif"), save_all=True, append_images=gif[1:],
                duration=1000 // FPS, loop=0)
    big = []
    for f in frames:
        g = Image.new("RGBA", (SIZE, SIZE), bg)
        g.alpha_composite(f)
        big.append(g.resize((SIZE * 3, SIZE * 3), Image.LANCZOS).convert("RGB"))
    big[0].save(os.path.join(PREVIEW, "save_tablet_large.gif"), save_all=True, append_images=big[1:],
                duration=1000 // FPS, loop=0)


if __name__ == "__main__":
    main()
