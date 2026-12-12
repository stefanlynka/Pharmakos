"""Paints the menu altar's top (the panel inside the key band): HECATOMB incised along the far edge, the clay showing
in the cuts as on incised black-figure pottery, and a thin terracotta line round the card recess.

The first letter is the Throne of Hades drawn as an H (THRONE_H below): two spines for the uprights, an ox skull with
horns on each, the seat as the crossbar and two thin ribs of the backrest above it. The same glyph is the game's
emblem (Tools/MainMenu/throne_emblem.py draws it on its own). The other letters are the key-art logo's strokes, as in
Tools/MainMenu/altar_slab.py.

Writes Assets/MenuTemple/Textures/MenuAltarTop_Albedo.png (RGB + smoothness in A) and MenuAltarTop_Normal.png
(tangent-space, import as a Normal Map). The texture covers the panel exactly: u across (x -PANEL_W/2..PANEL_W/2),
v from the near edge to the far edge (z -PANEL_D/2..PANEL_D/2), in menu units (the altar's world units).

    python Tools/MainMenu/menu_altar_top.py [--preview]
"""
import math
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "MenuTemple", "Textures")
PREVIEW = os.path.join(ROOT, "Claude", "MenuTemple")

# ---------------------------------------------------------------- layout (keep in sync with build_menu_altar_top.py) ---
PANEL_W, PANEL_D = 40.08, 19.99      # the key band's inner line: 2 x 0.8016 x 25 by 2 x 0.4522 x 22.1
RECESS_C = (0.0, -2.0)               # card recess centre (x, z)
RECESS = (6.76, 9.77)                # recess rim size (AltarGroove.Size)
TITLE_Z = 6.2                        # centre line of the letters' cap height
CAP = 4.3                            # cap height
CUT_DEPTH = 0.22                     # V-cut depth at the stroke's centre line (units)
RIM_LINE = (0.12, 0.30)              # terracotta line round the recess: (width, gap from the rim)
PPU = 102.2                          # texels per unit: 4096 x 2043 -> 4096 x 2048

W = 4096
H = 2048

GLAZE = np.array([0.075, 0.070, 0.066], np.float32)       # display values; the material tint fine-tunes
CLAY = np.array([0.69, 0.38, 0.31], np.float32)           # the key band's terracotta
GLAZE_SMOOTH, CLAY_SMOOTH = 0.66, 0.16

rng = np.random.default_rng(31)
xs = (np.arange(W) + 0.5) / W * PANEL_W - PANEL_W / 2
zs = PANEL_D / 2 - (np.arange(H) + 0.5) / H * PANEL_D          # row 0 = far edge (v = 1)
X, Z = np.meshgrid(xs.astype(np.float32), zs.astype(np.float32))


# ---------------------------------------------------------------- strokes ---
def line_intersect(p, d, q, e):
    den = d[0] * e[1] - d[1] * e[0]
    if abs(den) < 1e-9:
        return p
    t = ((q[0] - p[0]) * e[1] - (q[1] - p[1]) * e[0]) / den
    return (p[0] + t * d[0], p[1] + t * d[1])


def norm(v):
    l = math.hypot(*v)
    return (v[0] / l, v[1] / l)


def stroke_quads(points, half_width, start_cut, end_cut, start_open=False, end_open=False):
    """A polyline stroke as convex quads with mitred joints.
    half_width is one width for the whole stroke or one per point (a tapering stroke, e.g. a horn).
    Each quad: (corners, [(edge_point, edge_dir, counts_for_depth), ...], half width for its depth)."""
    quads = []
    n = len(points)
    widths = list(half_width) if isinstance(half_width, (list, tuple)) else [half_width] * n

    def side_line(i, sign):
        a, b = points[i], points[i + 1]
        d = norm((b[0] - a[0], b[1] - a[1]))
        nrm = (-d[1] * sign, d[0] * sign)
        pa = (a[0] + nrm[0] * widths[i], a[1] + nrm[1] * widths[i])
        pb = (b[0] + nrm[0] * widths[i + 1], b[1] + nrm[1] * widths[i + 1])
        return pa, norm((pb[0] - pa[0], pb[1] - pa[1]))

    for i in range(n - 1):
        a, b = points[i], points[i + 1]
        d = norm((b[0] - a[0], b[1] - a[1]))
        nrm = (-d[1], d[0])

        def end_line(idx):
            p = points[idx]
            if idx == 0 or idx == n - 1:
                cut = start_cut if idx == 0 else end_cut
                cdir = {"h": (1.0, 0.0), "v": (0.0, 1.0), "p": nrm}[cut]
                counts = not (start_open if idx == 0 else end_open)
                return p, cdir, counts
            prev = norm((points[idx][0] - points[idx - 1][0], points[idx][1] - points[idx - 1][1]))
            nxt = norm((points[idx + 1][0] - points[idx][0], points[idx + 1][1] - points[idx][1]))
            bis = (prev[0] + nxt[0], prev[1] + nxt[1])
            avg = norm(bis) if math.hypot(*bis) > 1e-6 else prev
            return p, (-avg[1], avg[0]), False

        left, dl = side_line(i, 1)
        right, dr = side_line(i, -1)
        sp, sdir, scount = end_line(i)
        ep, edir, ecount = end_line(i + 1)
        c0 = line_intersect(left, dl, sp, sdir)
        c1 = line_intersect(left, dl, ep, edir)
        c2 = line_intersect(right, dr, ep, edir)
        c3 = line_intersect(right, dr, sp, sdir)
        edges = [(left, dl, True), (right, dr, True), (sp, sdir, scount), (ep, edir, ecount)]
        quads.append(([c0, c1, c2, c3], edges, max(widths[i], widths[i + 1])))
    return quads


def arc(cx, cy, rx, ry, a0, a1, n=8):
    return [(cx + rx * math.cos(math.radians(a)), cy - ry * math.sin(math.radians(a)))
            for a in np.linspace(a0, a1, n)]


HW = 19.0          # main strokes (logo px)
HB = 15.0          # bars

# The Throne of Hades as an H, in the logo's pixel space (cap line y 57, baseline y 245; y grows down).
LX, RX = 92.0, 203.0
SEAT_Y = 176.0


def horns(x):
    """An ox's horns growing from the top of a spine: out, then up, narrowing to points (the pair also reads as a
    lyre's arms). Kept clear of each other so the H stays open."""
    out = []
    for side in (-1, 1):
        pts = [(x + side * 4, 88), (x + side * 14, 70), (x + side * 26, 58), (x + side * 34, 44), (x + side * 35, 30),
               (x + side * 30, 17)]
        out.append((pts, [13.0, 10.5, 8.5, 6.5, 4.0, 1.2], "h", "p", True, False))
    return out


THRONE_H = [
    # the uprights: spines from the base up into the horns
    ([(LX, 245), (LX, 80)], HW, "h", "h", False, True),
    ([(RX, 245), (RX, 80)], HW, "h", "h", False, True),
    # the seat: the H's bar, low and heavy
    ([(LX, SEAT_Y), (RX, SEAT_Y)], 17.0, "v", "v", True, True),
] + horns(LX) + horns(RX)
# vertebrae: a few short ticks across each spine
for x in (LX, RX):
    for y in (118, 143, 214):
        THRONE_H.append(([(x - 28, y), (x + 28, y)], 4.5, "p", "p", False, False))

LETTERS = [
    # E: an angled epsilon with a long bar
    ([(383, 57), (263, 151), (389, 245)], HW, "h", "h", False, False),
    ([(263, 151), (384, 151)], HB, "v", "v", True, False),
    # C
    ([(536, 57), (416, 151), (542, 245)], HW, "h", "h", False, False),
    # A (legs meet in a flat-topped apex)
    ([(578, 245), (649, 57)], HW, "h", "h", False, False),
    ([(731, 245), (657, 57)], HW, "h", "h", False, False),
    ([(600, 190), (710, 190)], HB, "v", "v", True, True),
    # T
    ([(736, 73), (877, 73)], HB + 2, "v", "v", False, False),
    ([(810, 73), (810, 245)], HW, "h", "h", True, False),
    # O: a diamond (closed loop)
    ([(970, 57), (1067, 151), (972, 245), (873, 151), (970, 57)], HW, "p", "p", True, True),
    # M
    ([(1088, 245), (1124, 57)], HW, "h", "h", False, False),
    ([(1124, 57), (1199, 212)], HW, "h", "h", False, False),
    ([(1199, 212), (1244, 57)], HW, "h", "h", False, False),
    ([(1244, 57), (1286, 245)], HW, "h", "h", False, False),
    # B (angular bowls)
    ([(1340, 57), (1340, 245)], HW, "h", "h", False, False),
    ([(1340, 66), (1418, 66), (1449, 110), (1398, 149), (1340, 149)], HB + 1, "v", "v", True, True),
    ([(1398, 149), (1456, 191), (1426, 236), (1340, 236)], HB + 1, "v", "v", True, True),
]
STROKES = THRONE_H + LETTERS
PX_CENTER = ((55 + 1460) / 2.0, 151.0)
PX_CAP = 188.0


def to_panel(p):
    s = CAP / PX_CAP
    return ((p[0] - PX_CENTER[0]) * s, TITLE_Z - (p[1] - PX_CENTER[1]) * s)


def bbox_slices(x0, z0, x1, z1, pad):
    c0 = int(math.floor((x0 - pad + PANEL_W / 2) / PANEL_W * W))
    c1 = int(math.ceil((x1 + pad + PANEL_W / 2) / PANEL_W * W))
    r0 = int(math.floor((PANEL_D / 2 - z1 - pad) / PANEL_D * H))
    r1 = int(math.ceil((PANEL_D / 2 - z0 + pad) / PANEL_D * H))
    c0, c1 = max(c0, 0), min(c1, W)
    r0, r1 = max(r0, 0), min(r1, H)
    if c0 >= c1 or r0 >= r1:
        return None
    return (slice(r0, r1), slice(c0, c1))


def carve(strokes):
    """V-cut depth (0..1): inside each stroke quad, the distance to its nearest counted edge over the half width."""
    depth = np.zeros((H, W), np.float32)
    s = CAP / PX_CAP
    for pts, hw_px, sc, ec, so, eo in strokes:
        apts = [to_panel(p) for p in pts]
        hw = [w * s for w in hw_px] if isinstance(hw_px, (list, tuple)) else hw_px * s
        closed = pts[0] == pts[-1]
        if closed:
            core = apts[:-1]
            ext = [core[-1]] + core + [core[0], core[1]]
            quads = stroke_quads(ext, hw, sc, ec, True, True)[1:-1]
        else:
            quads = stroke_quads(apts, hw, sc, ec, so, eo)
        for corners, edges, qhw in quads:
            cx = [c[0] for c in corners]
            cz = [c[1] for c in corners]
            sl = bbox_slices(min(cx), min(cz), max(cx), max(cz), 0.02)
            if sl is None:
                continue
            px, pz = X[sl], Z[sl]
            inside = np.ones(px.shape, bool)
            dmin = np.full(px.shape, 1e9, np.float32)
            centre = (sum(cx) / 4, sum(cz) / 4)
            for p, d, counts in edges:
                nx, nz = -d[1], d[0]
                sgn = 1.0 if (centre[0] - p[0]) * nx + (centre[1] - p[1]) * nz >= 0 else -1.0
                dist = ((px - p[0]) * nx + (pz - p[1]) * nz) * sgn
                inside &= dist >= 0
                if counts:
                    dmin = np.minimum(dmin, dist)
            v = np.where(inside, np.clip(dmin / qhw, 0, 1), 0)
            depth[sl] = np.maximum(depth[sl], v)
    return depth


def value_noise(cells_x, cells_y, seed):
    r = np.random.default_rng(seed)
    grid = r.random((cells_y + 1, cells_x + 1)).astype(np.float32)
    gx = np.linspace(0, cells_x, W, dtype=np.float32)
    gy = np.linspace(0, cells_y, H, dtype=np.float32)
    x0 = np.floor(gx).astype(int).clip(0, cells_x - 1)
    y0 = np.floor(gy).astype(int).clip(0, cells_y - 1)
    fx = gx - x0
    fy = gy - y0
    fx = fx * fx * (3 - 2 * fx)
    fy = fy * fy * (3 - 2 * fy)
    a = grid[y0][:, x0]
    b = grid[y0][:, x0 + 1]
    c = grid[y0 + 1][:, x0]
    d = grid[y0 + 1][:, x0 + 1]
    top = a + (b - a) * fx[None, :]
    bot = c + (d - c) * fx[None, :]
    return top + (bot - top) * fy[:, None]


def blur(a, k):
    """Box blur three times (close to gaussian), clamped at the edges."""
    for axis in (0, 1):
        for _ in range(3):
            pad = [(0, 0), (0, 0)]
            pad[axis] = (k + 1, k)
            c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis)
            n = a.shape[axis]
            a = (np.take(c, range(2 * k + 1, 2 * k + 1 + n), axis=axis) - np.take(c, range(0, n), axis=axis)) / (2 * k + 1)
    return a


def to_px(x, z):
    return (x + PANEL_W / 2) / PANEL_W * W, (PANEL_D / 2 - z) / PANEL_D * H


def wear_layers(rim_out):
    """Age on the glaze, the pottery's way (as on the loom's bars): nothing grimy. Returns masks 0..1:
    rub     browner, matte glaze where hands have worked it: the near edge and round the groove
    soot    dark, dead-matte scorching round the groove, uneven, fading out over ~2 units
    bare    bare clay: chips at the groove's rim and fine specks, more toward the panel's edges
    scratch fine pale scratches
    dent    small dips for the normal map (the chips and specks)"""
    from PIL import ImageDraw
    r = np.random.default_rng(77)
    blot = value_noise(22, 11, 41)
    blot2 = value_noise(70, 35, 42)
    edge = np.minimum(PANEL_W / 2 - np.abs(X), PANEL_D / 2 - np.abs(Z))             # distance to the panel's edge
    near_edge = np.clip(1 - (Z + PANEL_D / 2) / 5.0, 0, 1) ** 1.5                   # the side the player stands at
    round_groove = np.clip(1 - np.maximum(rim_out, 0) / 3.2, 0, 1) ** 1.6
    rub = np.clip((0.55 * near_edge + 0.65 * round_groove) * (0.35 + 0.9 * blot) + 0.25 * (blot2 - 0.45), 0, 1)
    rub *= rim_out > 0

    ragged = value_noise(160, 80, 43)
    soot = np.clip(1 - np.maximum(rim_out, 0) / (1.0 + 1.6 * ragged), 0, 1) ** 1.3
    soot *= np.clip(0.55 + 0.8 * value_noise(48, 24, 44), 0, 1)
    soot *= rim_out > 0

    # chips and specks, drawn at the texture's resolution
    img = Image.new("L", (W, H), 0)
    dent = Image.new("L", (W, H), 0)
    d, dd = ImageDraw.Draw(img), ImageDraw.Draw(dent)
    sx = W / PANEL_W                                                               # px per unit
    rx, rz = RECESS[0] / 2, RECESS[1] / 2
    perim = 2 * (RECESS[0] + RECESS[1])
    for _ in range(70):                                                            # chips bitten out of the rim
        t = r.uniform(0, perim)
        if t < RECESS[0]:
            x, z, nx, nz = RECESS_C[0] - rx + t, RECESS_C[1] - rz, 0, -1
        elif t < RECESS[0] + RECESS[1]:
            x, z, nx, nz = RECESS_C[0] + rx, RECESS_C[1] - rz + (t - RECESS[0]), 1, 0
        elif t < 2 * RECESS[0] + RECESS[1]:
            x, z, nx, nz = RECESS_C[0] + rx - (t - RECESS[0] - RECESS[1]), RECESS_C[1] + rz, 0, 1
        else:
            x, z, nx, nz = RECESS_C[0] - rx, RECESS_C[1] + rz - (t - 2 * RECESS[0] - RECESS[1]), -1, 0
        size = r.uniform(0.04, 0.16) * (1.8 if r.random() < 0.1 else 1.0)
        pts = []
        for k in range(9):                                                         # a lopsided blob on the edge
            a = k / 9 * 2 * math.pi
            rr = size * r.uniform(0.55, 1.0)
            px, pz = x + math.cos(a) * rr * (1.6 if nx == 0 else 1), z + math.sin(a) * rr * (1.6 if nz == 0 else 1)
            pts.append(to_px(px, pz))
        d.polygon(pts, fill=170)
        dd.polygon(pts, fill=255)
    for _ in range(900):                                                           # specks, crowding the edges
        x, z = r.uniform(-PANEL_W / 2, PANEL_W / 2), r.uniform(-PANEL_D / 2, PANEL_D / 2)
        e = min(PANEL_W / 2 - abs(x), PANEL_D / 2 - abs(z))
        if r.random() > 0.05 + 0.95 * math.exp(-e / 1.2):
            continue
        rr = r.uniform(0.012, 0.045) * sx
        cx, cz = to_px(x, z)
        d.ellipse([cx - rr, cz - rr * r.uniform(0.6, 1), cx + rr, cz + rr], fill=int(r.uniform(90, 200)))
        dd.ellipse([cx - rr, cz - rr, cx + rr, cz + rr], fill=160)
    bare = blur(np.asarray(img, np.float32) / 255, 1)
    dents = blur(np.asarray(dent, np.float32) / 255, 2)

    sc = Image.new("L", (W, H), 0)
    ds = ImageDraw.Draw(sc)
    for _ in range(260):                                                           # fine scratches, some in clusters
        x, z = r.uniform(-PANEL_W / 2, PANEL_W / 2), r.uniform(-PANEL_D / 2, PANEL_D / 2)
        ang = r.uniform(0, math.pi) if r.random() < 0.6 else r.normal(0, 0.25)      # many run across the slab
        n = 1 if r.random() < 0.7 else r.integers(2, 5)
        for k in range(n):
            L = r.uniform(0.3, 2.4)
            ox, oz = r.normal(0, 0.08), r.normal(0, 0.08)
            x0, z0 = x + ox, z + oz
            x1, z1 = x0 + math.cos(ang) * L, z0 + math.sin(ang) * L
            ds.line([to_px(x0, z0), to_px(x1, z1)], fill=int(r.uniform(90, 200)), width=1)
    scratch = np.asarray(sc, np.float32) / 255
    return rub, soot, bare, scratch, dents


def main():
    preview = "--preview" in sys.argv
    os.makedirs(OUT, exist_ok=True)

    cut = carve(STROKES)                                   # 0..1, 1 on the centre line
    letters = cut > 0

    # recess rim line (terracotta), drawn on the top surface just outside the hole
    rx, rz = RECESS[0] / 2, RECESS[1] / 2
    dx = np.abs(X - RECESS_C[0]) - rx
    dz = np.abs(Z - RECESS_C[1]) - rz
    outside = np.maximum(dx, dz)                          # Chebyshev distance outside the rim (rounded corners off)
    w, gap = RIM_LINE
    rim_line = np.clip(1 - np.abs(outside - (gap + w / 2)) / (w / 2), 0, 1) ** 0.5

    # glaze: very slight value drift and fine brushing across, like the altar's own glaze
    drift = value_noise(10, 5, 3) - 0.5
    brush = value_noise(900, 6, 4) - 0.5
    glaze = GLAZE[None, None, :] * (1 + 0.10 * drift[..., None] + 0.05 * brush[..., None])

    # clay in the cuts: darker toward the bottom of the V (it sits in its own shadow)
    clay = CLAY[None, None, :] * (1 - 0.25 * cut[..., None])
    clay_mask = np.clip(cut * 6, 0, 1)[..., None]           # sharp edge, a hair of antialiasing
    colour = glaze * (1 - clay_mask) + clay * clay_mask
    colour = colour * (1 - rim_line[..., None]) + CLAY[None, None, :] * rim_line[..., None]

    smooth = GLAZE_SMOOTH * (1 + 0.06 * drift) * (1 - clay_mask[..., 0]) + CLAY_SMOOTH * clay_mask[..., 0]
    smooth = smooth * (1 - rim_line) + CLAY_SMOOTH * rim_line

    # age: rubbed and matte where worked, scorched round the groove, chipped at its rim, specked and scratched
    rub, soot, bare, scratch, dents = wear_layers(outside)
    glaze_area = 1 - clay_mask[..., 0]
    BROWN = np.array([0.19, 0.135, 0.10], np.float32)
    SOOT = np.array([0.035, 0.03, 0.028], np.float32)
    colour = colour + (BROWN - colour) * (0.55 * rub * glaze_area)[..., None]
    colour = colour + (CLAY[None, None, :] * 0.55 - colour) * (0.6 * scratch * glaze_area)[..., None] * 0.35
    ash = np.clip(0.35 * (value_noise(120, 60, 45) - 0.3), 0, 0.25)                 # dust and ash settled in the cuts
    colour = colour * (1 - (ash * clay_mask[..., 0])[..., None])
    colour = colour + (CLAY[None, None, :] * 0.78 - colour) * bare[..., None]
    colour = colour + (SOOT - colour) * (0.85 * soot)[..., None]
    smooth = smooth * (0.78 - 0.45 * rub) * (1 - 0.85 * soot) * (1 - 0.6 * scratch)
    smooth = smooth * (1 - bare) + CLAY_SMOOTH * 0.6 * bare
    smooth = smooth * (0.8 + 0.35 * value_noise(30, 15, 46))

    # height -> normal: the cut goes down CUT_DEPTH at its centre line; chips and specks dip, the glaze undulates
    height = -cut * CUT_DEPTH
    height = height - 0.05 * dents + 0.006 * (value_noise(90, 45, 47) - 0.5) + 0.0025 * (value_noise(400, 200, 48) - 0.5)
    texel = PANEL_W / W
    gx = np.gradient(height, axis=1) / texel
    gz = -np.gradient(height, axis=0) / texel                # rows run far -> near, so flip to +z
    n = np.stack([-gx, -gz, np.ones_like(gx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    normal = n * 0.5 + 0.5

    albedo = np.concatenate([np.clip(colour, 0, 1), np.clip(smooth, 0, 1)[..., None]], -1)
    Image.fromarray((albedo * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, "MenuAltarTop_Albedo.png"))
    Image.fromarray((normal * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, "MenuAltarTop_Normal.png"))
    print("wrote MenuAltarTop_Albedo.png / _Normal.png", W, H, "letters cover", round(float(letters.mean()) * 100, 2), "%")

    if preview:
        os.makedirs(PREVIEW, exist_ok=True)
        light = np.clip(0.35 + 0.9 * (n[..., 0] * -0.4 + n[..., 1] * 0.6 + n[..., 2] * 0.7), 0, 2)
        shaded = np.clip(colour * light[..., None] * 2.2, 0, 1)
        Image.fromarray((shaded * 255).astype(np.uint8)).resize((2048, 1024), Image.LANCZOS).save(
            os.path.join(PREVIEW, "altar_top_preview.png"))


if __name__ == "__main__":
    main()
