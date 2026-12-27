#!/usr/bin/env python3
"""Turns a painted front view of a seated statue into a mesh for the devotion area.

Six gods with a starting devotion have no sculpted statue in the menu's pantheon (Hestia, the Muse, Hecate, Pan, Artemis,
Prometheus). Each was painted by Flux Kontext over a front render of one that has (Tools/Art/hecatomb_art.py edit), which
keeps the pose, the throne and the base. So the sculpted statue's real depth fits under the painting: this smooths it,
stretches it to the new outline, rounds the edges off and writes a mesh (OBJ, seen from the front only) with the painting
as its texture, plus a glow map of any painted fire.

  python Tools/Devotions/statue_relief.py <painting.png> <source_depth.f32> <Name> [--out Assets/DevotionArea/Statues]

Inputs: the painting is 1024x1024 on black, 96 units wide (the statues are 86.4 tall); the depth is 512x512 float32,
distance from a plane 200 in front of the statue's middle, -1 where it misses. Needs numpy, scipy and Pillow
(~/comfyui/comfyui_env/bin/python has them).
"""
import argparse, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd

SPAN = 96.0          # units across the square
ROUND_PX, ROUND_DEPTH = 16, 7.0   # how the outline turns away from the viewer
SMOOTH_PX = 7        # the source's own arms and props are blurred out of the depth
STEP = 2             # one vertex every STEP depth pixels


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("painting"); ap.add_argument("depth"); ap.add_argument("name")
    ap.add_argument("--out", default="Assets/DevotionArea/Statues")
    ap.add_argument("--gain", type=float, default=1.0, help="brightens the painting")
    ap.add_argument("--dark", type=float, default=0.055, help="how black the ground is; lower it if black glaze gets cut away")
    ap.add_argument("--fill", type=int, default=400, help="holes in the outline up to this many pixels are glaze, bigger ones real gaps")
    ap.add_argument("--solid-below", type=float, default=0.42, help="how far down the picture (0 to 1) gaps start to be shadow")
    a = ap.parse_args()
    rgb = np.asarray(Image.open(a.painting).convert("RGB").resize((1024, 1024), Image.LANCZOS), float) / 255
    lum = rgb.max(2)

    # Outline: everything joined to the statue that isn't the black ground; holes closed.
    mask = nd.binary_closing(nd.gaussian_filter(lum, 1.2) > a.dark, iterations=3)
    lab, n = nd.label(mask)
    sizes = nd.sum(mask, lab, range(1, n + 1))
    mask = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > 1500])
    holes, n = nd.label(~mask)
    big = nd.sum(~mask, holes, range(1, n + 1))
    mask |= np.isin(holes, [i + 1 for i, s in enumerate(big) if s < a.fill])
    # Below the shoulders the throne is behind everything, so a gap there is deep shadow, not a way through.
    low = np.arange(1024)[:, None] > 1024 * a.solid_below
    mask |= nd.binary_fill_holes(nd.binary_closing(np.pad(mask, 20), iterations=9))[20:-20, 20:-20] & low
    m = np.asarray(Image.fromarray((mask * 255).astype("uint8")).resize((512, 512), Image.BOX), float) > 100

    # Depth: the source's, carried out to the new outline, then smoothed inside it.
    t = np.fromfile(a.depth, dtype=np.float32).reshape(512, 512)
    hit = t > 0
    z = np.where(hit, 200 - t, 0)
    # pinholes in the sculpt let the ray through to the back: take the local high value
    z = np.where(hit, nd.percentile_filter(np.where(hit, z, -30), 70, size=5), 0)
    near = nd.distance_transform_edt(~hit, return_distances=False, return_indices=True)
    z = z[tuple(near)]
    wide = nd.binary_dilation(m, iterations=6)
    w = nd.gaussian_filter(wide.astype(float), SMOOTH_PX)
    z = nd.gaussian_filter(np.where(wide, z, 0), SMOOTH_PX) / np.maximum(w, 1e-4)
    d = np.clip(nd.distance_transform_edt(m) / ROUND_PX, 0, 1)
    z -= ROUND_DEPTH * (1 - np.sqrt(np.clip(1 - (1 - d) ** 2, 0, 1)))
    z = nd.gaussian_filter(z, 1.2)

    # Mesh: a grid over the (slightly grown) outline; the texture's alpha cuts the exact edge.
    keep = nd.binary_dilation(m, iterations=3)
    ys, xs = np.arange(0, 512, STEP), np.arange(0, 512, STEP)
    k = keep[np.ix_(ys, xs)]
    zz = z[np.ix_(ys, xs)]
    cell = k[:-1, :-1] | k[1:, :-1] | k[:-1, 1:] | k[1:, 1:]
    used = np.zeros_like(k)
    for dy in (0, 1):
        for dx in (0, 1):
            used[dy:len(ys) - 1 + dy, dx:len(xs) - 1 + dx] |= cell
    idx = np.full(k.shape, -1); idx[used] = np.arange(used.sum()) + 1
    gy, gx = np.nonzero(used)
    X = (xs[gx] + 0.5) / 512 * SPAN - SPAN / 2
    Y = SPAN / 2 - (ys[gy] + 0.5) / 512 * SPAN
    Z = zz[gy, gx]
    dzdy, dzdx = np.gradient(zz, STEP * SPAN / 512)
    N = np.stack([-dzdx[gy, gx], dzdy[gy, gx], np.ones(len(gy))], 1)
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, "God_%s.obj" % a.name), "w") as f:
        f.write("o God_%s\n" % a.name)
        # x is written as painted: Unity's OBJ importer negates it, which is right for a statue that faces +z.
        f.writelines("v %.4f %.4f %.4f\n" % (x, y, q) for x, y, q in zip(X, Y, Z))
        f.writelines("vt %.5f %.5f\n" % ((xs[i] + 0.5) / 512, 1 - (ys[j] + 0.5) / 512) for j, i in zip(gy, gx))
        f.writelines("vn %.4f %.4f %.4f\n" % tuple(q) for q in N)
        for j, i in zip(*np.nonzero(cell)):
            p, q, r, s = idx[j, i], idx[j, i + 1], idx[j + 1, i + 1], idx[j + 1, i]
            f.write("f %d/%d/%d %d/%d/%d %d/%d/%d\nf %d/%d/%d %d/%d/%d %d/%d/%d\n" % ((s,) * 3 + (r,) * 3 + (q,) * 3 + (s,) * 3 + (q,) * 3 + (p,) * 3))

    # Texture: the painting with the outline in its alpha; the ground's black is replaced by the nearest glaze.
    inner = nd.binary_erosion(mask, iterations=2)
    near = nd.distance_transform_edt(~inner, return_distances=False, return_indices=True)
    col = np.clip(np.where(inner[..., None], rgb, rgb[tuple(near)]) * a.gain, 0, 1)
    alpha = np.clip(nd.gaussian_filter(mask.astype(float), 1.0) * 1.6 - 0.3, 0, 1)
    Image.fromarray((np.dstack([col, alpha]) * 255).astype("uint8"), "RGBA").save(os.path.join(a.out, "God_%s_BaseColor.png" % a.name))

    # Painted fire: bright, saturated orange to yellow, brighter than any terracotta line.
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    fire = (r > 0.85) & (r - b > 0.42) & mask
    fire = nd.binary_opening(fire, iterations=2)
    lab, n = nd.label(fire)   # a flame is big and has a yellow heart; rosettes are small and orange trim has none
    ids = range(1, n + 1)
    size, heart = nd.sum(fire, lab, ids), nd.sum(fire & (g > 0.8), lab, ids)
    fire = np.isin(lab, [i for i, q, y in zip(ids, size, heart) if q > 2000 and y > 0.1 * q])
    if fire.any():
        soft = nd.gaussian_filter(nd.binary_dilation(fire, iterations=3).astype(float), 2)[..., None]
        Image.fromarray((np.clip(rgb * soft, 0, 1) * 255).astype("uint8")).save(os.path.join(a.out, "God_%s_Fire.png" % a.name))
    print(a.name, "vertices", int(used.sum()), "triangles", int(cell.sum() * 2), "fire pixels", int(fire.sum()),
          "depth %.1f..%.1f" % (Z.min(), Z.max()))


main()
