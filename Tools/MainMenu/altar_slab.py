"""Generates the main-menu altar slab's textures: the first altar, parent of the ritual altars.

Style (Docs/StyleGuide.md, "oil paintings and painted pottery in a firelit sanctuary"; altar rules in Docs/AltarKit.md):
bone limestone, matte and weathered, soot and old libation stains; a carved border of tongues (a pottery motif; the
Greek key belongs to the UI) with flaking fired-clay pigment and rosettes in the corners; the HECATOMB inscription cut
as a chisel V with pointed ends and gilded; the card groove charred, with dried blood at its lip.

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
    """Returns (relief height -1..1, pigment mask, incised-line depth) for the carved border:
    two incised lines, a band of tongues between them, rosettes in the corner squares."""
    relief = np.zeros((H, W), np.float32)
    pigment = np.zeros((H, W), np.float32)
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
        n = int(round(length / 1.3))
        spacing = length / n
        k = np.clip(np.floor((along - a0) / spacing), 0, n - 1)
        local = (along - a0) - (k + 0.5) * spacing                         # along-band offset from the tongue centre
        hand = (jitter - 0.5) * 0.05                                         # hand-cut irregularity
        half = spacing * 0.40 + hand
        # a tongue: flat at the outer line, rounded toward the inside
        tip = 0.80
        cap_c = tip - half / band
        tt = np.minimum(t, cap_c)
        d_t = np.hypot(local, (t - tt) * band)
        sdf = np.where(t < 0.14, np.maximum(np.abs(local) - half, (0.14 - t) * band), d_t - half)
        tongue = smoothstep(0.03, -0.05, sdf) * mine
        # gently domed face, crisp edge
        dome = np.sqrt(np.clip(-sdf / (half + 1e-6), 0, 1))
        relief += tongue * (0.5 + 0.35 * dome)
        pigment = np.maximum(pigment, mine * (1 - tongue))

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
        pigment[sl] = np.maximum(pigment[sl], sq * (1 - petals) + boss * 0.8)

    return relief, np.clip(pigment, 0, 1), lines


# ---------------------------------------------------------------- the stone ---
def build_top():
    os.makedirs(OUT, exist_ok=True)
    gx, gy = GROOVE_CENTER

    # warp the coordinates a little so the stone's mottling isn't grid-born
    broad = fbm(5, 5, 0.55)
    mid = fbm(22, 4, 0.5)
    fine = fbm(120, 3, 0.55)
    grain = value_noise(900) * 0.55 + value_noise(450) * 0.45
    pits = (value_noise(1100) > 0.986).astype(np.float32)
    pits = blur(pits, 1.0)
    pits = np.clip(pits * 2.5, 0, 1)

    height = (broad - 0.5) * 10 + (mid - 0.5) * 4 + (fine - 0.5) * 2.2 + (grain - 0.5) * 1.2 - pits * 1.6

    # ---- cracks: a few, branching, out in the margins
    crack = np.zeros((H, W), np.float32)
    seeds = [(-27.5, -14.0, 0.6), (26.0, -15.5, 2.3), (-24.0, 13.5, -0.4), (27.5, 9.0, 3.6), (-12.5, -16.5, 1.4),
             (14.0, 14.8, -1.9)]
    for sx, sy, ang in seeds:
        stack = [(sx, sy, ang, 1.0, int(rng.integers(9, 16)))]
        while stack:
            x, y, a, w, steps = stack.pop()
            pts = [(x, y)]
            for _ in range(steps):
                a += rng.normal(0, 0.35)
                step = rng.uniform(0.35, 0.8)
                x += math.cos(a) * step
                y += math.sin(a) * step
                pts.append((x, y))
                if w > 0.6 and rng.random() < 0.12:
                    stack.append((x, y, a + rng.choice([-1, 1]) * rng.uniform(0.6, 1.1), w * 0.6, int(rng.integers(3, 7))))
            incise(crack, pts, (0.05 * w + 0.02) * rng.uniform(0.8, 1.2))
    keep = np.clip((np.abs(Y - LOGO_CENTER_Y) - 2.6) / 1.5, 0, 1)
    keep = np.maximum(keep, smoothstep(16.5, 18.5, np.abs(X)))
    keep *= smoothstep(1.2, 3.0, rect_sdf(gx, gy, GROOVE_RIM[0] / 2, GROOVE_RIM[1] / 2))
    crack *= keep
    height -= crack * 6

    # ---- border
    relief, pigment, lines = border_fields()
    height += relief * 9
    height -= lines * 5

    # ---- inscription
    letters = carve_letters()
    LETTER_DEPTH = 34.0
    # chipped arrises: the cut's edge breaks out a little here and there
    chips = smoothstep(0.78, 0.92, value_noise(420)) * (letters > 0.02) * (letters < 0.35)
    letters = np.clip(letters + chips * 0.12, 0, 1)
    height -= letters * LETTER_DEPTH

    # ---- wear on the slab's own edge (the rounded arris is part of this texture's outer ring)
    edge_in = np.minimum(np.minimum(X - X0, X1 - X), np.minimum(Y - Y0, Y1 - Y))
    edge_wear = smoothstep(0.7, 0.0, edge_in) * (0.5 + 0.5 * fbm(60, 3))

    # ================================================================ colour
    lime_light = np.array([0.50, 0.485, 0.45])
    lime_dark = np.array([0.33, 0.32, 0.30])
    t = np.clip(broad * 1.1 + mid * 0.3 - 0.25, 0, 1)[..., None]
    albedo = lime_dark * (1 - t) + lime_light * t
    albedo *= (0.92 + 0.16 * fine)[..., None]
    albedo *= (0.95 + 0.10 * grain)[..., None]
    albedo *= (1 - 0.12 * pits)[..., None]
    # faint fossil-ish flecks of limestone
    fleck = smoothstep(0.9, 0.97, value_noise(1300)) * 0.06
    albedo += fleck[..., None]

    # grime: old soot settled over the whole top, heavier toward the back and the sides (away from the priest's hands)
    grime = 0.25 + 0.25 * smoothstep(-6, 16, Y) + 0.2 * smoothstep(14, 30, np.abs(X))
    grime *= 0.6 + 0.8 * fbm(10, 4, 0.6)
    soot = np.array([0.10, 0.085, 0.075])
    g01 = np.clip(grime * 0.55, 0, 0.75)[..., None]
    albedo = albedo * (1 - g01) + soot * g01

    # worn paler where hands and offerings touched it: in front of the groove
    worn = np.exp(-((X - gx) / 8.0) ** 2 - ((Y - (gy - 9)) / 5.0) ** 2)
    albedo = albedo * (1 + 0.18 * worn[..., None])

    # cracks, edge wear
    albedo *= (1 - 0.38 * smoothstep(0.0, 0.8, crack))[..., None]
    albedo *= (1 - 0.35 * edge_wear)[..., None]

    # ---- border pigment: fired clay, flaking, and grime in the recesses
    flake = smoothstep(0.38, 0.62, fbm(90, 4, 0.6)) * (0.55 + 0.45 * value_noise(500))
    clay = np.array([0.50, 0.22, 0.12])
    pig = (pigment * flake * 0.85)[..., None]
    recess = np.clip(-relief, 0, 1)[..., None]
    albedo = albedo * (1 - 0.35 * recess)
    albedo = albedo * (1 - pig) + clay * pig
    albedo *= (1 - 0.6 * lines)[..., None]

    # ---- the groove: charred black inside, a soot plume round it, flames lean up the slab
    g = rect_sdf(gx, gy, GROOVE_RIM[0] / 2, GROOVE_RIM[1] / 2, 0.25)
    soot_n = fbm(36, 4, 0.55)
    gw = g + (soot_n - 0.5) * 2.4
    scorch = np.exp(-np.maximum(gw, 0) / 1.1) * (0.35 + 0.7 * fbm(70, 3, 0.6))
    scorch += np.exp(-np.maximum(g, 0) / 0.25) * 0.5
    lick = np.exp(-np.maximum(g, 0) / 3.0) * smoothstep(0.5, 0.78, fbm(12, 3)) * smoothstep(gy, gy + 5, Y)
    scorch = np.clip(scorch + lick * 0.55, 0, 1)
    sc = (scorch * 0.85)[..., None]
    albedo = albedo * (1 - sc) + np.array([0.05, 0.042, 0.036]) * sc

    inside = smoothstep(0.06, -0.10, g)
    ash = smoothstep(0.66, 0.86, value_noise(900) * 0.5 + value_noise(1800) * 0.5) * 0.6
    char = np.array([0.06, 0.054, 0.05]) * (1 - ash[..., None]) + np.array([0.24, 0.22, 0.20]) * ash[..., None]
    ins = (inside * 0.95)[..., None]
    albedo = albedo * (1 - ins) + char * ins

    # ---- dried blood: pooled at the groove's front lip and run toward the priest's edge, soaked into the stone
    blood = np.zeros((H, W), np.float32)
    warp = fbm(80, 4, 0.6)
    lip_y = gy - GROOVE_RIM[1] / 2
    for cx, cy, rx, ry, a in [(0.6, lip_y - 0.55, 1.9, 0.75, 0.9), (-1.6, lip_y - 0.25, 0.9, 0.5, 0.7),
                              (2.6, lip_y + 0.6, 0.45, 0.9, 0.5)]:
        d = np.hypot((X - cx) / rx, (Y - cy) / ry) + (warp - 0.5) * 0.9
        blood = np.maximum(blood, smoothstep(1.0, 0.55, d) * a)
    # two runs down the slab toward the front edge, thinning
    for x0_, wobble, length in [(0.9, 0.25, 9.5), (-1.3, 0.18, 5.0)]:
        pts = []
        x, y = x0_, lip_y - 0.6
        for i in range(40):
            pts.append((x, y))
            y -= length / 40
            x += (rng.random() - 0.5) * wobble
        run = np.zeros((H, W), np.float32)
        for i, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
            hw = 0.16 * (1 - i / 40) + 0.03
            sl = bbox_slices(a[0], a[1], b[0], b[1], hw * 1.6)
            d = seg_dist(X[sl], Y[sl], a, b)
            run[sl] = np.maximum(run[sl], smoothstep(hw, hw * 0.4, d) * (0.85 - 0.5 * i / 40))
        blood = np.maximum(blood, run)
    blood *= (0.55 + 0.45 * fbm(140, 3, 0.6))
    blood *= (1 - inside)
    clot = np.array([0.24, 0.03, 0.03])
    bl = np.clip(blood * 1.05, 0, 0.92)[..., None]
    albedo = albedo * (1 - bl) + clot * bl

    # ---- libation stains: wine and oil, faint, matte
    stain = np.zeros((H, W), np.float32)
    for cx, cy, r in [(-9.5, -6.0, 1.6), (11.0, -3.5, 1.2), (-18.5, 4.0, 2.0), (19.5, -9.5, 1.7), (7.5, 4.5, 0.8),
                      (-6.0, -12.0, 1.0)]:
        d = np.hypot(X - cx, (Y - cy) * 1.2) + (warp - 0.5) * r * 1.3
        stain = np.maximum(stain, smoothstep(r * 0.85, r * 0.5, d) * 0.7)
        stain = np.maximum(stain, smoothstep(0.05, 0.0, np.abs(d - r * 0.8)) * 0.35)   # tide mark
    stain *= 0.5 + 0.5 * fbm(110, 3, 0.6)
    wine = np.array([0.26, 0.12, 0.10])
    st = (stain * 0.35)[..., None]
    albedo = albedo * (1 - st) + wine * st

    # ---- inscription: grime in the cut, gilded with flaking gold leaf
    cut = smoothstep(0.0, 0.25, letters)[..., None]
    albedo = albedo * (1 - 0.35 * cut)
    leaf_keep = value_noise(260) * 0.55 + value_noise(900) * 0.45
    gild = smoothstep(0.03, 0.2, letters) * smoothstep(0.12, 0.2, leaf_keep)
    gold_dark = np.array([0.52, 0.40, 0.17])
    gold_light = np.array([0.80, 0.68, 0.40])
    gt = smoothstep(0.2, 0.9, value_noise(180))[..., None]
    gold = gold_dark * (1 - gt) + gold_light * gt
    gl = gild[..., None]
    albedo = albedo * (1 - gl) + gold * gl

    # deep reads dark: occlusion down the cut, strongest on its centre line, so the letters sit in the stone
    albedo *= (1 - 0.55 * letters ** 1.6)[..., None]

    # ---- cavity: darken recesses a little so carving reads under flat light
    hb = blur(height, 6)
    cavity = np.clip((hb - height) / 10.0, 0, 1)
    albedo *= (1 - 0.35 * cavity)[..., None]

    # ================================================================ normal
    hs = blur(height, 0.8)
    dx = np.zeros_like(hs); dy = np.zeros_like(hs)
    dx[:, 1:-1] = (hs[:, 2:] - hs[:, :-2]) * 0.5
    dy[1:-1, :] = (hs[:-2, :] - hs[2:, :]) * 0.5          # rows run downward, v runs upward
    strength = 1.0
    nx, ny, nz = -dx * strength, -dy * strength, np.ones_like(hs)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / n, ny / n, nz / n], -1) * 0.5 + 0.5

    # ================================================================ mask
    smooth = 0.20 + 0.10 * worn - 0.10 * scorch + 0.05 * (fine - 0.5) + 0.12 * blood * (1 - inside)
    smooth = smooth * (1 - gild) + 0.52 * gild
    metal = 0.22 * gild
    mask = np.zeros((H, W, 4), np.float32)
    mask[..., 0] = metal
    mask[..., 3] = np.clip(smooth, 0.04, 0.6)

    save("AltarSlabTop_Albedo.png", albedo, "RGB")
    save("AltarSlabTop_Normal.png", normal, "RGB")
    save("AltarSlabTop_Mask.png", mask, "RGBA")
    return albedo, normal


def build_side():
    """Tiling limestone for the slab's sides and mouldings (UV'd in world units by the mesh builder)."""
    S = 1024
    shape = (S, S)
    broad = fbm(4, 5, 0.55, shape, True)
    mid = fbm(16, 4, 0.5, shape, True)
    grain = value_noise(256, shape, True) * 0.5 + value_noise(512, shape, True) * 0.5
    pits = np.clip(blur((value_noise(400, shape, True) > 0.96).astype(np.float32), 0.8) * 2.5, 0, 1)
    # faint bedding planes, running horizontally (v = depth down the slab)
    v = (np.arange(S) / S)[:, None]
    strata = 0.5 + 0.5 * np.sin((v * 6 + (broad - 0.5) * 0.6) * math.tau)
    height = (broad - 0.5) * 8 + (mid - 0.5) * 3 + (grain - 0.5) * 1.5 - pits * 3 + strata * 1.2

    lime_light = np.array([0.47, 0.455, 0.42])
    lime_dark = np.array([0.31, 0.30, 0.28])
    t = np.clip(broad * 1.1 + mid * 0.3 - 0.25, 0, 1)[..., None]
    albedo = lime_dark * (1 - t) + lime_light * t
    albedo *= (0.94 + 0.12 * grain)[..., None]
    albedo *= (1 - 0.35 * pits)[..., None]
    albedo *= (0.93 + 0.07 * strata)[..., None]
    grime = (0.35 + 0.35 * fbm(8, 4, 0.6, shape, True))[..., None]
    albedo = albedo * (1 - grime * 0.6) + np.array([0.09, 0.08, 0.07]) * grime * 0.6

    hs = blur(height, 0.8)
    dx = (np.roll(hs, -1, 1) - np.roll(hs, 1, 1)) * 0.5
    dy = (np.roll(hs, 1, 0) - np.roll(hs, -1, 0)) * 0.5
    nx, ny, nz = -dx, -dy, np.ones_like(hs)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / n, ny / n, nz / n], -1) * 0.5 + 0.5
    mask = np.zeros((S, S, 4), np.float32)
    mask[..., 3] = 0.18 + 0.05 * (mid - 0.5)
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
    a, nrm = build_top()
    build_side()
    if "--preview" in sys.argv:
        preview(a, nrm)
