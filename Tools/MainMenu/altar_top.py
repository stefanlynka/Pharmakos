"""Generates the main-menu altar top: one non-tiling texture set for the slab's upper face.

Writes into Assets/Resources/Content/MainMenu/:
  AltarTop_Albedo.png   soot-darkened limestone, the HECATOMB inscription V-cut and gilded with flaking ochre,
                        a scorch ring round the card groove, old libation stains
  AltarTop_Normal.png   tangent-space normal (OpenGL / Unity convention) from the same height field
  AltarTop_Mask.png     URP Lit metallic map: R = metallic (0), A = smoothness

The texture covers the slab top exactly (see MenuAltarMeshBuilder.cs, which uses the same layout):
  slab X in [-SLAB_W/2, SLAB_W/2], Y in [SLAB_Y0, SLAB_Y0 + SLAB_H] (altar-local units, Y up the slab)
  groove centred at GROOVE_CENTER, inner size GROOVE_SIZE
Change those numbers together with the mesh builder's.

Usage:  python Tools/MainMenu/altar_top.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Content", "MainMenu")

# ---------------------------------------------------------------- layout (keep in sync with MenuAltarMeshBuilder) ---
SLAB_W, SLAB_H = 51.2, 32.0
SLAB_Y0 = -17.0
PPU = 60                       # texture pixels per altar unit
GROOVE_CENTER = (0.0, -1.5)
GROOVE_SIZE = (5.9, 8.1)

LOGO_CENTER = (0.0, 9.6)
LOGO_CAP = 4.0                 # cap height of the inscription in altar units
STROKE = 0.21                  # V-cut width as a fraction of cap height
LETTER_DEPTH = 9.0             # carve depth in height-field units (pixels)

W, H = int(SLAB_W * PPU), int(SLAB_H * PPU)
rng = np.random.default_rng(11)

# Altar units at each pixel centre
xs = (np.arange(W) + 0.5) / PPU - SLAB_W / 2
ys = SLAB_Y0 + SLAB_H - (np.arange(H) + 0.5) / PPU          # row 0 = far (top) edge
X, Y = np.meshgrid(xs, ys)


# ---------------------------------------------------------------- noise ---
def value_noise(cells_x, seed_scale=1.0):
    cells_y = max(2, int(round(cells_x * H / W)))
    grid = rng.random((cells_y + 1, cells_x + 1)).astype(np.float32)
    img = Image.fromarray(grid, mode="F").resize((W, H), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32)


def fbm(base_cells, octaves, gain=0.5):
    total = np.zeros((H, W), np.float32)
    amp, norm, cells = 1.0, 0.0, base_cells
    for _ in range(octaves):
        total += amp * value_noise(cells)
        norm += amp
        amp *= gain
        cells *= 2
    return total / norm


def box_blur(a):
    """3x3 box blur with edge clamping (PIL can't blur float images)."""
    p = np.pad(a, 1, mode="edge")
    return sum(p[r:r + a.shape[0], c:c + a.shape[1]] for r in range(3) for c in range(3)) / 9.0


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- distance helpers ---
def seg_distance(p0, p1, pad):
    """Distance (altar units) from every pixel to segment p0-p1, computed only inside its padded bounding box."""
    x0, x1 = min(p0[0], p1[0]) - pad, max(p0[0], p1[0]) + pad
    y0, y1 = min(p0[1], p1[1]) - pad, max(p0[1], p1[1]) + pad
    c0 = max(0, int((x0 + SLAB_W / 2) * PPU)); c1 = min(W, int((x1 + SLAB_W / 2) * PPU) + 1)
    r0 = max(0, int((SLAB_Y0 + SLAB_H - y1) * PPU)); r1 = min(H, int((SLAB_Y0 + SLAB_H - y0) * PPU) + 1)
    if c0 >= c1 or r0 >= r1:
        return None
    px, py = X[r0:r1, c0:c1], Y[r0:r1, c0:c1]
    ax, ay = p0
    bx, by = p1
    dx, dy = bx - ax, by - ay
    ll = dx * dx + dy * dy
    t = np.clip(((px - ax) * dx + (py - ay) * dy) / ll, 0, 1) if ll > 0 else 0
    d = np.hypot(px - (ax + t * dx), py - (ay + t * dy))
    return (slice(r0, r1), slice(c0, c1)), d


def carve_polyline(depth_map, points, half_width, closed=False, wobble=None):
    """V-cut: depth 1 on the stroke's centre line falling to 0 at half_width."""
    pts = list(points) + ([points[0]] if closed else [])
    for a, b in zip(pts[:-1], pts[1:]):
        res = seg_distance(a, b, half_width * 1.5)
        if res is None:
            continue
        sl, d = res
        hw = half_width if wobble is None else half_width * (1 + 0.12 * (wobble[sl] - 0.5))
        v = np.clip(1 - d / hw, 0, 1)
        depth_map[sl] = np.maximum(depth_map[sl], v)


def rect_sdf(cx, cy, hw, hh, r=0.0):
    qx = np.abs(X - cx) - (hw - r)
    qy = np.abs(Y - cy) - (hh - r)
    outside = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0))
    inside = np.minimum(np.maximum(qx, qy), 0)
    return outside + inside - r


# ---------------------------------------------------------------- the inscription ---
# Letter strokes traced from the HECATOMB logo (logo pixel space: cap top ~57, baseline ~245, centre x 765).
LOGO_STROKES = [
    # H
    ([(100, 58), (100, 245)], False), ([(215, 58), (215, 245)], False), ([(100, 151), (215, 151)], False),
    # E (an angled epsilon with a middle bar)
    ([(385, 58), (268, 151), (385, 245)], False), ([(268, 151), (352, 151)], False),
    # C
    ([(540, 58), (420, 151), (540, 245)], False),
    # A
    ([(578, 245), (645, 56), (712, 245)], False), ([(603, 185), (688, 185)], False),
    # T
    ([(733, 68), (882, 68)], False), ([(808, 68), (808, 245)], False),
    # O (a diamond)
    ([(970, 56), (1066, 151), (970, 245), (874, 151)], True),
    # M
    ([(1094, 245), (1124, 58), (1190, 198), (1256, 58), (1288, 245)], False),
    # B (angular bowls)
    ([(1342, 58), (1342, 245)], False),
    ([(1342, 58), (1414, 58), (1440, 96), (1398, 142), (1342, 142)], False),
    ([(1398, 142), (1450, 182), (1442, 245), (1342, 245)], False),
]
LOGO_PX_CENTER = (775.0, 151.0)
LOGO_PX_CAP = 189.0


def logo_to_altar(p):
    s = LOGO_CAP / LOGO_PX_CAP
    return (LOGO_CENTER[0] + (p[0] - LOGO_PX_CENTER[0]) * s, LOGO_CENTER[1] - (p[1] - LOGO_PX_CENTER[1]) * s)


def build():
    os.makedirs(OUT, exist_ok=True)

    # ---- stone body: broad mottling, fine grain, pits
    broad = fbm(6, 5, 0.55)
    mid = fbm(24, 4, 0.5)
    grain = value_noise(700) * 0.5 + value_noise(350) * 0.5
    pits = (value_noise(900) > 0.955).astype(np.float32)
    pits = np.asarray(Image.fromarray(pits * 255).convert("L").filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255

    height = (broad - 0.5) * 18 + (mid - 0.5) * 6 + (grain - 0.5) * 2.0 - pits * 4

    # cracks: a few meandering incised lines
    crack = np.zeros((H, W), np.float32)
    for _ in range(7):
        x, y = rng.uniform(-SLAB_W / 2, SLAB_W / 2), rng.uniform(SLAB_Y0, SLAB_Y0 + SLAB_H)
        ang = rng.uniform(0, math.tau)
        pts = [(x, y)]
        for _ in range(int(rng.integers(6, 14))):
            ang += rng.normal(0, 0.45)
            x += math.cos(ang) * rng.uniform(0.4, 1.1)
            y += math.sin(ang) * rng.uniform(0.4, 1.1)
            pts.append((x, y))
        carve_polyline(crack, pts, rng.uniform(0.025, 0.05))
    # keep cracks out of the inscription band and the groove so they don't read as part of either
    keep_out = np.minimum(np.abs(Y - LOGO_CENTER[1]) / 3.2, 1) * smoothstep(1.0, 3.0, rect_sdf(*GROOVE_CENTER, GROOVE_SIZE[0] / 2, GROOVE_SIZE[1] / 2))
    crack *= keep_out
    height -= crack * 5

    # ---- carved border: two incised lines round the slab, and a frame line round the groove
    border = np.zeros((H, W), np.float32)
    wob = value_noise(300)
    for inset in (1.0, 1.45):
        hw, hh = SLAB_W / 2 - inset, SLAB_H / 2 - inset
        cy = SLAB_Y0 + SLAB_H / 2
        carve_polyline(border, [(-hw, cy - hh), (hw, cy - hh), (hw, cy + hh), (-hw, cy + hh)], 0.07, True, wob)
    gx, gy = GROOVE_CENTER
    height -= border * 4

    # ---- the inscription
    letters = np.zeros((H, W), np.float32)
    half = STROKE * LOGO_CAP / 2
    for pts, closed in LOGO_STROKES:
        carve_polyline(letters, [logo_to_altar(p) for p in pts], half, closed, wob)
    # chipped edges: erode the cut a little where noise says so
    chips = value_noise(500)
    letters = np.clip(letters + (chips > 0.85) * (letters > 0.15) * 0.08, 0, 1)
    height -= letters * LETTER_DEPTH

    # ---- colour
    stone_light = np.array([0.47, 0.44, 0.39])     # soot-darkened limestone (lit by the scene, so kept mid-dark)
    stone_dark = np.array([0.27, 0.255, 0.235])
    t = np.clip(broad * 0.9 + mid * 0.35 - 0.12, 0, 1)[..., None]
    albedo = stone_dark * (1 - t) + stone_light * t
    albedo *= (0.9 + 0.2 * mid)[..., None]
    albedo *= (0.94 + 0.12 * grain)[..., None]
    albedo *= (1 - 0.45 * pits)[..., None]
    albedo *= (1 - 0.55 * crack)[..., None]
    albedo *= (1 - 0.45 * border)[..., None]

    # worn, slightly paler stone where priests have stood: in front of the groove
    worn = np.exp(-((X - gx) / 9.0) ** 2 - ((Y - (SLAB_Y0 + 4.5)) / 4.5) ** 2)
    albedo = albedo * (1 + 0.10 * worn[..., None])

    # scorch: soot round the groove from every card burned in it
    g = rect_sdf(gx, gy, GROOVE_SIZE[0] / 2, GROOVE_SIZE[1] / 2, 0.3)
    soot_noise = fbm(40, 4, 0.55)
    gw = g + (soot_noise - 0.5) * 2.2
    scorch = np.exp(-np.maximum(gw, 0) / 1.3) * (0.35 + 0.75 * fbm(70, 3, 0.6))
    scorch += np.exp(-np.maximum(g, 0) / 0.3) * 0.45            # darkest right at the rim
    # licks of soot rising up the slab (flames lean away from the priest)
    lick = np.exp(-np.maximum(g, 0) / 3.5) * smoothstep(0.55, 0.8, fbm(14, 3)) * smoothstep(gy - 1, gy + 4, Y)
    scorch = np.clip(scorch + lick * 0.6, 0, 1)
    soot = np.array([0.06, 0.05, 0.045])
    albedo = albedo * (1 - 0.8 * scorch[..., None]) + soot * 0.8 * scorch[..., None]

    # the groove itself (its floor and walls sample this area): charred black with grey ash flecks
    inside = smoothstep(0.08, -0.12, g)
    ash = smoothstep(0.62, 0.8, value_noise(260) * 0.6 + value_noise(700) * 0.4)
    char = np.array([0.075, 0.068, 0.062]) * (1 - ash[..., None]) + np.array([0.22, 0.21, 0.19]) * ash[..., None]
    albedo = albedo * (1 - 0.92 * inside[..., None]) + char * 0.92 * inside[..., None]

    # libation stains: a few dark wine-blood blots and runs, matte and low saturation
    stain = np.zeros((H, W), np.float32)
    stain_warp = fbm(90, 4, 0.6)
    for cx, cy, r in [(-4.6, -3.8, 1.4), (4.9, 1.2, 1.0), (-11.0, 3.0, 1.8), (12.5, -7.5, 1.5), (-2.0, 4.5, 0.7)]:
        d = np.hypot((X - cx) * 1.0, (Y - cy) * 1.25) + (stain_warp - 0.5) * r * 1.4
        edge = r * 0.8
        stain = np.maximum(stain, smoothstep(edge, edge * 0.6, d) * 0.8)
    stain *= (0.45 + 0.55 * fbm(120, 3, 0.6))
    wine = np.array([0.20, 0.07, 0.06])
    albedo = albedo * (1 - 0.4 * stain[..., None]) + wine * 0.4 * stain[..., None]

    # inscription: grime in the cut, with flaking ochre-gold pigment left in the deepest part
    cut = smoothstep(0.02, 0.5, letters)[..., None]
    albedo = albedo * (1 - 0.55 * cut)
    gild_keep = (value_noise(220) * 0.6 + value_noise(800) * 0.4)
    gild = smoothstep(0.55, 0.9, letters) * smoothstep(0.4, 0.6, gild_keep)
    gold = np.array([0.56, 0.44, 0.24])           # Votive Gold, aged and matte
    albedo = albedo * (1 - 0.6 * gild[..., None]) + gold * 0.6 * gild[..., None]

    # bake the carving's light: the menu camera and key light always sit in front of the altar, so the cut's far
    # wall (facing the priest) catches light and its near wall falls into shadow. Mostly on carved detail.
    hs = box_blur(box_blur(height.astype(np.float32)))
    gxh = np.zeros_like(hs); gyh = np.zeros_like(hs)
    gxh[:, 1:-1] = (hs[:, 2:] - hs[:, :-2]) * 0.5
    gyh[1:-1, :] = (hs[:-2, :] - hs[2:, :]) * 0.5             # d(height)/d(y up the slab)
    # a surface rising toward the far edge faces the priest: lit; falling away: shaded
    facing = np.clip(gyh * 0.9 + gxh * 0.15, -1, 1)
    carved = np.clip(letters * 1.5 + border + crack, 0, 1)
    albedo *= np.clip(1 + facing * (0.3 + 1.2 * carved), 0.25, 2.0)[..., None]

    # top edge fades darker (the far end of the altar sits outside the light anyway)
    albedo *= (1 - 0.25 * smoothstep(SLAB_Y0 + SLAB_H - 6, SLAB_Y0 + SLAB_H, Y))[..., None]

    # ---- normal map from height (height in pixel units, so slopes are per pixel)
    hb = box_blur(height.astype(np.float32))
    strength = 0.9
    dx = np.zeros_like(hb); dy = np.zeros_like(hb)
    dx[:, 1:-1] = (hb[:, 2:] - hb[:, :-2]) * 0.5
    dy[1:-1, :] = (hb[:-2, :] - hb[2:, :]) * 0.5       # rows run downward, v runs upward
    nx, ny, nz = -dx * strength, -dy * strength, np.ones_like(hb)
    n = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / n, ny / n, nz / n], -1) * 0.5 + 0.5

    # ---- mask: matte stone, a touch smoother where worn, rougher in soot
    smooth = 0.22 + 0.10 * worn - 0.12 * scorch - 0.08 * letters + 0.04 * (grain - 0.5)
    smooth += 0.06 * gild
    mask = np.zeros((H, W, 4), np.float32)
    mask[..., 3] = np.clip(smooth, 0.03, 0.4)

    def save(name, arr, mode):
        arr = np.clip(arr, 0, 1)
        img = Image.fromarray((arr * 255 + 0.5).astype(np.uint8), mode)
        img.save(os.path.join(OUT, name))
        print("wrote", name, img.size)

    save("AltarTop_Albedo.png", albedo, "RGB")
    save("AltarTop_Normal.png", normal, "RGB")
    save("AltarTop_Mask.png", mask, "RGBA")


if __name__ == "__main__":
    build()
