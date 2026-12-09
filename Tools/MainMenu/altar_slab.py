"""Generates the main-menu altar slab's textures: the first altar, parent of the ritual altars.

Style (Docs/StyleGuide.md, "oil paintings and painted pottery in a firelit sanctuary"; altar rules in Docs/AltarKit.md):
bone limestone (a generated surface tile, Tools/MainMenu/gen), calm and clean; a carved border of tongues (a pottery
motif; the Greek key belongs to the UI) with fired-clay red in its ground and rosettes in the corners; the HECATOMB
inscription cut as a chisel V with pointed ends and gilded (real metal, lit by the slab's reflection probe); the card
groove charred, with one pool and run of dried blood at its lip. Restraint is the rule: no stacked noise.

Writes into Assets/Resources/Content/MainMenu/AltarSlab/:
  AltarSlabTop_Albedo.png / _Normal.png / _Mask.png   the top face, once across it (non-tiling)
  AltarSlabSide_Albedo.png / _Normal.png / _Mask.png  tiling stone for the sides and mouldings
Mask = URP Lit metallic map: R metallic, A smoothness.

Layout (area-local units, top face = XY, Y runs away from the camera) must match MenuSlabBuilder.cs.
The inscription is traced from the HECATOMB logo (Images/Misc/HecatombOnlyTitle.png) as a stand-in until a vector
master exists: LOGO_STROKES are in that crop's pixel space (crop origin (560, 60), cap line ~57, baseline ~245).

Usage:  python Tools/MainMenu/altar_slab.py [--preview]
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Content", "MainMenu", "AltarSlab")
PREVIEW = os.path.join(ROOT, "Claude", "AltarMenu", "Slab")

# ---------------------------------------------------------------- layout (keep in sync with MenuSlabBuilder.cs) ---
X0, X1 = -31.0, 31.0
Y0, Y1 = -18.5, 17.0
PPU = 64
GROOVE_CENTER = (0.0, 1.04)
GROOVE_RIM = (6.76, 9.77)            # AltarGroove.Size

BAND_IN, BAND_OUT = 1.1, 2.75       # carved border: inset of its outer and inner edge from the slab edge
LOGO_CENTER_Y = 10.35
LOGO_CAP = 4.3                       # cap height in altar units

W, H = int(round((X1 - X0) * PPU)), int(round((Y1 - Y0) * PPU))
rng = np.random.default_rng(23)

xs = X0 + (np.arange(W) + 0.5) / PPU
ys = Y1 - (np.arange(H) + 0.5) / PPU          # row 0 = far edge (v = 1)
X, Y = np.meshgrid(xs.astype(np.float32), ys.astype(np.float32))


# ---------------------------------------------------------------- helpers ---
def value_noise(cells_x, shape=None, wrap=False):
    h, w = shape or (H, W)
    cells_y = max(2, int(round(cells_x * h / w)))
    grid = rng.random((cells_y + 1, cells_x + 1)).astype(np.float32)
    if wrap:
        grid[-1, :] = grid[0, :]
        grid[:, -1] = grid[:, 0]
    return np.asarray(Image.fromarray(grid, mode="F").resize((w, h), Image.BICUBIC), np.float32)


def fbm(cells, octaves, gain=0.5, shape=None, wrap=False):
    total = 0.0
    amp, norm = 1.0, 0.0
    for _ in range(octaves):
        total = total + amp * value_noise(cells, shape, wrap)
        norm += amp
        amp *= gain
        cells *= 2
    return total / norm


def _box(a, r, axis):
    if r < 1:
        return a
    pad = [(0, 0), (0, 0)]
    pad[axis] = (r + 1, r)
    c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis, dtype=np.float64)
    n = a.shape[axis]
    hi = np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=axis)
    lo = np.take(c, np.arange(0, n), axis=axis)
    return ((hi - lo) / (2 * r + 1)).astype(np.float32)


def blur(a, radius):
    """Approximate Gaussian blur (three box passes per axis), float-safe."""
    r = max(1, int(round(radius * 0.9)))
    out = a.astype(np.float32)
    for _ in range(3):
        out = _box(_box(out, r, 0), r, 1)
    return out


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def to_px(x, y):
    return (x - X0) * PPU, (Y1 - y) * PPU


def bbox_slices(x0, y0, x1, y1, pad):
    c0 = max(0, int((min(x0, x1) - pad - X0) * PPU)); c1 = min(W, int((max(x0, x1) + pad - X0) * PPU) + 2)
    r0 = max(0, int((Y1 - max(y0, y1) - pad) * PPU)); r1 = min(H, int((Y1 - min(y0, y1) + pad) * PPU) + 2)
    if c0 >= c1 or r0 >= r1:
        return None
    return slice(r0, r1), slice(c0, c1)


def seg_dist(px, py, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    ll = dx * dx + dy * dy
    t = np.clip(((px - ax) * dx + (py - ay) * dy) / ll, 0, 1) if ll > 0 else 0
    return np.hypot(px - (ax + t * dx), py - (ay + t * dy))


def rect_sdf(cx, cy, hw, hh, r=0.0):
    qx = np.abs(X - cx) - (hw - r)
    qy = np.abs(Y - cy) - (hh - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r


def incise(depth_map, points, half_width, closed=False):
    """Thin V-cut along a polyline (cracks, border lines): depth 1 on the line, 0 at half_width."""
    pts = list(points) + ([points[0]] if closed else [])
    for a, b in zip(pts[:-1], pts[1:]):
        sl = bbox_slices(a[0], a[1], b[0], b[1], half_width * 1.5)
        if sl is None:
            continue
        d = seg_dist(X[sl], Y[sl], a, b)
        depth_map[sl] = np.maximum(depth_map[sl], np.clip(1 - d / half_width, 0, 1))


# ---------------------------------------------------------------- chisel lettering ---
def line_intersect(p, d, q, e):
    """Intersection of lines p + t d and q + s e."""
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
    Each quad: (corners, [(edge_point, edge_dir, counts_for_depth), ...]).
    start_cut / end_cut: direction of the cut line at a free end ('h' horizontal, 'v' vertical, 'p' perpendicular).
    An open end is extended into another stroke and gives no pointed terminal (the strokes' V-cuts merge there)."""
    quads = []
    n = len(points)
    for i in range(n - 1):
        a, b = points[i], points[i + 1]
        d = norm((b[0] - a[0], b[1] - a[1]))
        nrm = (-d[1], d[0])
        left = (a[0] + nrm[0] * half_width, a[1] + nrm[1] * half_width)
        right = (a[0] - nrm[0] * half_width, a[1] - nrm[1] * half_width)

        def end_line(idx, at_start):
            p = points[idx]
            free = (idx == 0) or (idx == n - 1)
            if free:
                cut = start_cut if idx == 0 else end_cut
                cdir = {"h": (1.0, 0.0), "v": (0.0, 1.0), "p": nrm}[cut]
                counts = not (start_open if idx == 0 else end_open)
                return p, cdir, counts
            # mitre: the bisector of the two segment directions at this joint
            prev = norm((points[idx][0] - points[idx - 1][0], points[idx][1] - points[idx - 1][1]))
            nxt = norm((points[idx + 1][0] - points[idx][0], points[idx + 1][1] - points[idx][1]))
            bis = (prev[0] + nxt[0], prev[1] + nxt[1])
            # the mitre line is perpendicular to the average direction
            avg = norm(bis) if math.hypot(*bis) > 1e-6 else prev
            return p, (-avg[1], avg[0]), False

        sp, sdir, scount = end_line(i, True)
        ep, edir, ecount = end_line(i + 1, False)
        c0 = line_intersect(left, d, sp, sdir)
        c1 = line_intersect(left, d, ep, edir)
        c2 = line_intersect(right, d, ep, edir)
        c3 = line_intersect(right, d, sp, sdir)
        edges = [(left, d, True), (right, d, True), (sp, sdir, scount), (ep, edir, ecount)]
        quads.append(([c0, c1, c2, c3], edges))
    return quads


# Letter strokes in logo crop pixels: (points, half width, start cut, end cut, start open, end open)
HW = 19.0          # main strokes
HB = 15.0          # bars
LOGO_STROKES = [
    # H
    ([(106, 57), (106, 245)], HW, "h", "h", False, False),
    ([(211, 57), (211, 245)], HW, "h", "h", False, False),
    ([(106, 146), (211, 146)], HB, "v", "v", True, True),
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
    # O: a diamond (closed loop; start and end meet at the top with a mitre)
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
LOGO_PX_CENTER = ((85 + 1460) / 2.0, 151.0)
LOGO_PX_CAP = 188.0


def logo_to_altar(p):
    s = LOGO_CAP / LOGO_PX_CAP
    return ((p[0] - LOGO_PX_CENTER[0]) * s, LOGO_CENTER_Y - (p[1] - LOGO_PX_CENTER[1]) * s)


def carve_letters():
    """V-cut depth (0..1) of the inscription: inside each stroke quad, the distance to its nearest counted edge
    over the half width. Free ends are pointed like a chisel's; strokes that meet merge their V-cuts (max)."""
    depth = np.zeros((H, W), np.float32)
    s = LOGO_CAP / LOGO_PX_CAP
    for pts, hw_px, sc, ec, so, eo in LOGO_STROKES:
        apts = [logo_to_altar(p) for p in pts]
        hw = hw_px * s
        # a closed loop (the diamond): every joint mitres, so wrap the polyline round by one segment each way
        closed = pts[0] == pts[-1]
        if closed:
            core = apts[:-1]
            ext = [core[-1]] + core + [core[0], core[1]]
            quads = stroke_quads(ext, hw, sc, ec, True, True)[1:-1]
        else:
            quads = stroke_quads(apts, hw, sc, ec, so, eo)
        for corners, edges in quads:
            cx = [c[0] for c in corners]; cy = [c[1] for c in corners]
            sl = bbox_slices(min(cx), min(cy), max(cx), max(cy), 0.02)
            if sl is None:
                continue
            px, py = X[sl], Y[sl]
            inside = np.ones(px.shape, bool)
            dmin = np.full(px.shape, 1e9, np.float32)
            centre = (sum(cx) / 4, sum(cy) / 4)
            for p, d, counts in edges:
                # signed distance to the edge line, positive on the quad's side
                nx, ny = -d[1], d[0]
                sgn = 1.0 if (centre[0] - p[0]) * nx + (centre[1] - p[1]) * ny >= 0 else -1.0
                dist = ((px - p[0]) * nx + (py - p[1]) * ny) * sgn
                inside &= dist >= 0
                if counts:
                    dmin = np.minimum(dmin, dist)
            v = np.where(inside, np.clip(dmin / hw, 0, 1), 0)
            depth[sl] = np.maximum(depth[sl], v)
    return depth


# ---------------------------------------------------------------- the border ---
def border_fields():
    """Returns (relief height -1..1, red pigment, black pigment, incised-line depth) for the carved border: two
    incised lines, a band of tongues between them painted alternately red and black (as on painted Greek mouldings),
    and rosettes in the corner squares (red petals, black boss). The recessed ground stays stone."""
    relief = np.zeros((H, W), np.float32)
    red = np.zeros((H, W), np.float32)
    black = np.zeros((H, W), np.float32)
    lines = np.zeros((H, W), np.float32)

    for inset in (BAND_IN, BAND_OUT):
        incise(lines, [(X0 + inset, Y0 + inset), (X1 - inset, Y0 + inset), (X1 - inset, Y1 - inset), (X0 + inset, Y1 - inset)],
               0.05, True)

    band = BAND_OUT - BAND_IN
    dl, dr, db, dt = X - X0, X1 - X, Y - Y0, Y1 - Y
    inset = np.minimum(np.minimum(dl, dr), np.minimum(db, dt))
    in_band = (inset > BAND_IN + 0.08) & (inset < BAND_OUT - 0.08)
    # corners: both the horizontal and vertical inset inside the band
    hx = np.minimum(dl, dr); hy = np.minimum(db, dt)
    corner = (hx < BAND_OUT) & (hy < BAND_OUT) & (hx > BAND_IN) & (hy > BAND_IN)
    # recessed ground of the band, holding the pigment
    ground = in_band.astype(np.float32)
    relief -= ground * 0.5

    jitter = value_noise(160)
    # tongues along each side: across-band coordinate t (0 at the outer line, 1 at the inner), along-band s
    sides = [
        ("bottom", db, X, X0 + BAND_OUT, X1 - BAND_OUT),
        ("top", dt, X, X0 + BAND_OUT, X1 - BAND_OUT),
        ("left", dl, Y, Y0 + BAND_OUT, Y1 - BAND_OUT),
        ("right", dr, Y, Y0 + BAND_OUT, Y1 - BAND_OUT),
    ]
    for name, dist, along, a0, a1 in sides:
        mine = in_band & ~corner & (dist <= inset + 1e-6)
        t = (dist - BAND_IN) / band
        length = a1 - a0
        n = int(round(length / 0.95))
        spacing = length / n
        k = np.clip(np.floor((along - a0) / spacing), 0, n - 1)
        local = (along - a0) - (k + 0.5) * spacing                         # along-band offset from the tongue centre
        hand = (jitter - 0.5) * 0.05                                         # hand-cut irregularity
        half = spacing * 0.36 + hand
        # a tongue: flat at the outer line, rounded toward the inside
        tip = 0.90
        cap_c = tip - half / band
        tt = np.minimum(t, cap_c)
        d_t = np.hypot(local, (t - tt) * band)
        sdf = np.where(t < 0.14, np.maximum(np.abs(local) - half, (0.14 - t) * band), d_t - half)
        tongue = smoothstep(0.03, -0.05, sdf) * mine
        # gently domed face, crisp edge
        dome = np.sqrt(np.clip(-sdf / (half + 1e-6), 0, 1))
        relief += tongue * (0.5 + 0.35 * dome)
        odd = (k % 2).astype(np.float32)
        paint = smoothstep(0.0, -0.06, sdf) * mine                        # paint stops just short of the carved edge
        red = np.maximum(red, paint * (1 - odd))
        black = np.maximum(black, paint * odd)

    # rosettes in the corner squares
    for cx, cy in [(X0 + (BAND_IN + BAND_OUT) / 2, Y0 + (BAND_IN + BAND_OUT) / 2),
                   (X1 - (BAND_IN + BAND_OUT) / 2, Y0 + (BAND_IN + BAND_OUT) / 2),
                   (X0 + (BAND_IN + BAND_OUT) / 2, Y1 - (BAND_IN + BAND_OUT) / 2),
                   (X1 - (BAND_IN + BAND_OUT) / 2, Y1 - (BAND_IN + BAND_OUT) / 2)]:
        sl = bbox_slices(cx - 1, cy - 1, cx + 1, cy + 1, 0)
        px, py = X[sl] - cx, Y[sl] - cy
        r = np.hypot(px, py)
        th = np.arctan2(py, px)
        R = band * 0.42
        petal_r = R * (0.42 + 0.58 * np.abs(np.cos(4 * th)) ** 0.7)
        petals = smoothstep(0.03, -0.03, r - petal_r)
        boss = smoothstep(0.03, -0.03, r - R * 0.26)
        sq = corner[sl].astype(np.float32)
        relief[sl] += sq * (-0.5 + petals * (0.5 + 0.3 * np.clip(1 - r / R, 0, 1)) + boss * 0.25)
        red[sl] = np.maximum(red[sl], sq * petals * (1 - boss))
        black[sl] = np.maximum(black[sl], sq * boss)

    return relief, np.clip(red, 0, 1), np.clip(black, 0, 1), lines


# ---------------------------------------------------------------- the stone ---
# The stone's surface is a generated limestone tile (Tools/MainMenu/gen, FLUX 2 Pro through MCP for Unity's
# generate_image, the same route as the combat boards' generated tiles). Everything laid over it is drawn clean and
# sparingly: a carved border, the gilded inscription, the charred groove and one pool of dried blood. No noise-built
# grime, pits, flakes or cracks: stacked noise is what made the first version read mottled.
GEN = os.path.join(os.path.dirname(os.path.abspath(__file__)), "gen")
LUM = np.array([0.2126, 0.7152, 0.0722], np.float32)


def load_tile(name, crop=0.15):
    """A generated tile, its outer margin cropped away (the model likes to bevel the edges) and made seamless by
    cross-fading with a half-offset copy of itself near its own edges."""
    img = np.asarray(Image.open(os.path.join(GEN, name)).convert("RGB"), np.float32) / 255.0
    h, w, _ = img.shape
    c = int(min(h, w) * crop)
    img = img[c:h - c, c:w - c]
    h, w, _ = img.shape
    shifted = np.roll(np.roll(img, h // 2, 0), w // 2, 1)
    yy = np.abs(np.arange(h, dtype=np.float32) / (h - 1) - 0.5) * 2
    xx = np.abs(np.arange(w, dtype=np.float32) / (w - 1) - 0.5) * 2
    t = smoothstep(0.5, 1.0, np.maximum(yy[:, None], xx[None, :]))[..., None]
    return img * (1 - t) + shifted * t


def sample_tile(tile, px, py, size, flip=False):
    """Samples a seamless tile over altar coordinates, one repeat every `size` units (bilinear). `flip` turns it
    half round, so two samples can be mixed without crossing the tooling marks."""
    h, w, _ = tile.shape
    if flip:
        px, py = -px, -py
    u = (px / size % 1.0) * w
    v = (-py / size % 1.0) * h
    x0 = np.floor(u).astype(np.int64); y0 = np.floor(v).astype(np.int64)
    fx = (u - x0)[..., None]; fy = (v - y0)[..., None]
    x1 = (x0 + 1) % w; y1 = (y0 + 1) % h
    x0 %= w; y0 %= h
    a = tile[y0, x0] * (1 - fx) + tile[y0, x1] * fx
    b = tile[y1, x0] * (1 - fx) + tile[y1, x1] * fx
    return (a * (1 - fy) + b * fy).astype(np.float32)


def stone(tile, px, py, size, mix, bone, mean, calm=0.25):
    """Limestone from the tile: two samples mixed through a broad field (so no repeat reads), most of the tile's
    colour taken out and replaced by the bone tint, its contrast eased, at a set mean brightness. Returns
    (albedo, luminance detail for the height map)."""
    mix = np.asarray(mix, np.float32)[..., None] if np.ndim(mix) else mix
    s = sample_tile(tile, px, py, size) * (1 - mix) + sample_tile(tile, px + 3.7, py + 1.9, size * 1.37, True) * mix
    lum = s @ LUM
    m = float(lum.mean())
    detail = np.clip((lum - m) / m, -0.16, 0.16)     # outliers (the odd gouge or pit) flattened, the tooling kept
    l = 1 + detail * (1 - calm)
    return (bone[None, None] * (mean * l)[..., None]).astype(np.float32), detail.astype(np.float32)


def normal_from_height(height, wrap=False):
    hs = blur(height, 0.8)
    if wrap:
        dx = (np.roll(hs, -1, 1) - np.roll(hs, 1, 1)) * 0.5
        dy = (np.roll(hs, 1, 0) - np.roll(hs, -1, 0)) * 0.5
    else:
        dx = np.zeros_like(hs); dy = np.zeros_like(hs)
        dx[:, 1:-1] = (hs[:, 2:] - hs[:, :-2]) * 0.5
        dy[1:-1, :] = (hs[:-2, :] - hs[2:, :]) * 0.5          # rows run downward, v runs upward
    nx, ny, nz = -dx, -dy, np.ones_like(hs)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / n, ny / n, nz / n], -1) * 0.5 + 0.5


BONE = np.array([0.98, 0.95, 0.88], np.float32)     # limestone tint; the firelight adds the warmth
GOLD = np.array([0.95, 0.74, 0.40], np.float32)     # metal colour (the menu's reflection probe gives it light)
CLAY = np.array([0.40, 0.155, 0.085], np.float32)   # fired-clay red in the border's ground
KILN = np.array([0.055, 0.045, 0.040], np.float32)   # Kiln Black, the pottery's slip
CHAR = np.array([0.045, 0.040, 0.037], np.float32)
CLOT = np.array([0.20, 0.022, 0.022], np.float32)
TILE = "AltarTop_LimestoneTile.png"


def build_top():
    os.makedirs(OUT, exist_ok=True)
    gx, gy = GROOVE_CENTER
    tile = load_tile(TILE)
    broad = fbm(3, 3, 0.5)                                # only the broadest variation: one or two soft clouds
    albedo, detail = stone(tile, X, Y, 13.0, smoothstep(0.35, 0.65, fbm(4, 2, 0.5)), BONE, 0.34, calm=0.45)
    height = detail * 4.0

    # ---- light falloff baked in a little: the back and the far sides sink toward the dark
    albedo *= (1 - 0.22 * smoothstep(2, 17, Y) - 0.22 * smoothstep(16, 31, np.abs(X)))[..., None]
    albedo *= (0.93 + 0.14 * broad)[..., None]
    # worn smoother and a touch paler where hands and offerings touched it: in front of the groove
    worn = np.exp(-((X - gx) / 7.0) ** 2 - ((Y - (gy - 8.5)) / 4.5) ** 2)
    albedo *= (1 + 0.10 * worn)[..., None]

    # ---- the slab's own edge: the rounded arris is the outer ring of this texture, a little darker and worn
    edge_in = np.minimum(np.minimum(X - X0, X1 - X), np.minimum(Y - Y0, Y1 - Y))
    albedo *= (1 - 0.25 * smoothstep(0.5, 0.0, edge_in))[..., None]

    # ---- border: a recessed band of tongues between two incised lines, fired-clay red in the ground
    relief, red, black, lines = border_fields()
    height += relief * 9 - lines * 5
    recess = np.clip(-relief, 0, 1)[..., None]
    albedo *= 1 - 0.25 * recess
    rub = 0.82 + 0.12 * broad                                     # painted on evenly, rubbed a little thinner here and there
    tex = (1 + 0.15 * detail)[..., None]
    pr = (red * rub)[..., None]
    albedo = albedo * (1 - pr) + CLAY * tex * pr
    pb = (black * rub)[..., None]
    albedo = albedo * (1 - pb) + KILN * tex * pb
    albedo *= (1 - 0.55 * lines)[..., None]

    # ---- the groove: charred inside, a tight soot halo at the rim that climbs a little up the slab (flames lean back)
    g = rect_sdf(gx, gy, GROOVE_RIM[0] / 2, GROOVE_RIM[1] / 2, 0.25)
    up = smoothstep(gy - 3, gy + 6, Y)
    halo = np.exp(-np.maximum(g, 0) / (0.35 + 0.9 * up)) * (0.75 + 0.25 * broad)
    sc = np.clip(halo * 0.85, 0, 0.9)[..., None]
    albedo = albedo * (1 - sc) + CHAR * sc
    inside = smoothstep(0.06, -0.10, g)
    char = CHAR[None, None] * (1 + 0.35 * np.clip(detail, -1, 1))[..., None]
    albedo = albedo * (1 - inside[..., None]) + char * inside[..., None]

    # ---- dried blood: soaked into the stone where it spilled over the groove's front lip. A horizontal slab
    # pools and soaks, it doesn't drip: one stain, its edge wandering (a mid-scale warp), its inside even, the stone
    # showing through.
    lip_y = gy - GROOVE_RIM[1] / 2
    warp = fbm(28, 3, 0.5) - 0.5
    blood = np.zeros((H, W), np.float32)
    for cx, cy, rx, ry in [(0.3, lip_y - 0.2, 2.1, 0.6), (1.6, lip_y - 0.6, 1.0, 0.75), (-1.1, lip_y - 0.25, 1.0, 0.45),
                           (2.3, lip_y - 1.3, 0.35, 0.3)]:
        d = np.hypot((X - cx) / rx, (Y - cy) / ry) + warp * 0.7
        blood = np.maximum(blood, smoothstep(1.0, 0.82, d))
    blood *= 1 - inside
    tide = np.clip(blood - blur(blood, 3), 0, 1) * 2              # darker where it dried at the edge
    bl = (blood * 0.72)[..., None]
    clot = CLOT[None, None] * (1 + 0.25 * np.clip(detail, -1, 1))[..., None] * (1 - 0.4 * np.clip(tide, 0, 1))[..., None]
    albedo = albedo * (1 - bl) + clot * bl

    # ---- inscription: a chisel V-cut, gilded over its whole face, the stone arris left crisp
    letters = carve_letters()
    LETTER_DEPTH = 34.0
    gild = smoothstep(0.02, 0.08, letters)
    height = height * (1 - gild) - letters * LETTER_DEPTH     # gold leaf is smooth: no stone grain under it
    gold = GOLD[None, None] * (0.92 + 0.08 * broad)[..., None]
    albedo = albedo * (1 - gild[..., None]) + gold * gild[..., None]

    # ---- cavity: recesses of the border a little darker so the carving holds under flat light
    hb = blur(height, 6)
    cavity = np.clip((hb - height) / 10.0, 0, 1) * (1 - gild)
    albedo *= (1 - 0.3 * cavity)[..., None]

    normal = normal_from_height(height)

    smooth = 0.22 + 0.08 * worn - 0.12 * np.maximum(halo, inside) + 0.18 * blood
    smooth = smooth * (1 - gild) + 0.62 * gild
    mask = np.zeros((H, W, 4), np.float32)
    mask[..., 0] = gild                                   # real metal: the probe gives it something to reflect
    mask[..., 3] = np.clip(smooth, 0.04, 0.7)

    save("AltarSlabTop_Albedo.png", albedo, "RGB")
    save("AltarSlabTop_Normal.png", normal, "RGB")
    save("AltarSlabTop_Mask.png", mask, "RGBA")
    return albedo, normal, mask


def build_side():
    """Tiling limestone for the slab's sides and mouldings (UV'd in world units by the mesh builder): the same tile,
    a shade darker and calmer than the top."""
    S = 1024
    tile = load_tile(TILE)
    u = (np.arange(S, dtype=np.float32) + 0.5) / S
    px, py = np.meshgrid(u * 5.0, -u * 5.0)
    # sample exactly one repeat over the texture so it still tiles
    albedo, detail = stone(tile, px, py, 5.0, 0.0, BONE * 0.97, 0.27, calm=0.35)
    normal = normal_from_height(detail * 2.0, wrap=True)
    mask = np.zeros((S, S, 4), np.float32)
    mask[..., 3] = 0.2
    save("AltarSlabSide_Albedo.png", albedo, "RGB")
    save("AltarSlabSide_Normal.png", normal, "RGB")
    save("AltarSlabSide_Mask.png", mask, "RGBA")


def save(name, arr, mode):
    arr = np.clip(arr, 0, 1)
    img = Image.fromarray((arr * 255 + 0.5).astype(np.uint8), mode)
    img.save(os.path.join(OUT, name))
    print("wrote", name, img.size)


def preview(albedo, normal):
    """A quick lit check without Unity: a warm light from the priest's side, high up."""
    os.makedirs(PREVIEW, exist_ok=True)
    n = normal * 2 - 1
    L = np.array([0.0, -0.55, 0.83]); L /= np.linalg.norm(L)
    lam = np.clip((n * L).sum(-1), 0, 1)[..., None]
    img = albedo * lam * np.array([1.0, 0.85, 0.68]) * 1.25
    img = np.clip(img, 0, 1) ** (1 / 1.0)
    Image.fromarray((img * 255).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS).save(os.path.join(PREVIEW, "top_preview.png"))
    # close-up of the inscription
    r0, r1 = int((Y1 - (LOGO_CENTER_Y + 3.2)) * PPU), int((Y1 - (LOGO_CENTER_Y - 3.2)) * PPU)
    c0, c1 = int((-17 - X0) * PPU), int((0 - X0) * PPU)
    Image.fromarray((img[r0:r1, c0:c1] * 255).astype(np.uint8)).save(os.path.join(PREVIEW, "letters_preview.png"))
    c0, c1 = int((X0 - X0) * PPU), int((X0 + 9 - X0) * PPU)
    r0, r1 = int((Y1 - (Y0 + 6)) * PPU), H
    Image.fromarray((img[r0:r1, c0:c1] * 255).astype(np.uint8)).save(os.path.join(PREVIEW, "border_preview.png"))
    print("previews in", PREVIEW)


if __name__ == "__main__":
    a, nrm, _ = build_top()
    build_side()
    if "--preview" in sys.argv:
        preview(a, nrm)
