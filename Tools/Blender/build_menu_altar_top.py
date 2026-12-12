"""Builds the menu altar's top insert (MenuAltarTop.fbx): a slab filling the reward altar's panel inside the key band,
with the card recess cut into it. The inscription is in its texture (Tools/MainMenu/menu_altar_top.py).

Units are menu units (the altar's world units). The insert's origin is the centre of its top face; it sits flush with
the key band's top (AltarKeyBand.Top, raised to 0.3256 on the menu altar so the recess has depth above the sculpt's own
panel). Its outer skirt runs down past the sculpt's panel and hides under the band's inner skirt.

Axes: Blender X across, -Y toward the far edge (Unity +Z), Z up. Exported with the space transform baked.
Materials: MenuAltarTop (the top face; UVs span the panel, u across, v near -> far) and MenuAltarRecess (the recess's
walls and floor, the skirt; wall UVs run along the wall in units * WALL_UV, so a rough stone texture tiles evenly).

The recess is cut by hand, not machined: its rim wanders a little (RIM_JITTER) with a few chips bitten out of it
(RIM_CHIPS), and the walls bulge and dip (WALL_ROUGH) on the way down to a flat floor (the ember bed covers it).

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_altar_top.py -- <out.fbx>
"""
import math
import random
import sys

import bmesh
import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]

# keep in sync with Tools/MainMenu/menu_altar_top.py
PANEL_W, PANEL_D = 40.08, 19.99
RECESS_C = (0.0, -2.0)          # (x, unity z)
RECESS = (6.76, 9.77)
DEPTH = 1.0
SKIRT = 1.3
CHAMFER = 0.035
RIM_STEP = 0.12                 # spacing of the rim's points
RIM_JITTER = 0.035              # how far the rim wanders into the stone
RIM_CHIPS = 16                  # chips bitten out of the rim: (count); each 0.2-0.6 wide, 0.05-0.13 deep
WALL_ROWS = 6
WALL_ROUGH = 0.045              # the walls' bulges and dips
WALL_UV = 0.3                   # wall texture repeats per unit

bpy.ops.wm.read_factory_settings(use_empty=True)
top_mat = bpy.data.materials.new("MenuAltarTop")
recess_mat = bpy.data.materials.new("MenuAltarRecess")

bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
rnd = random.Random(19)


def by(z):
    """Unity z -> Blender y."""
    return -z


def top_uv(x, y):
    # Unity negates the FBX's X, so Blender x is the panel's -x: mirror u to read left to right
    return ((-x + PANEL_W / 2) / PANEL_W, (-y + PANEL_D / 2) / PANEL_D)


def face(vs, mat_index, uvs):
    f = bm.faces.new(vs)
    f.material_index = mat_index
    for loop, t in zip(f.loops, uvs):
        loop[uv].uv = t
    return f


def quad(pts, mat_index, top=False):
    vs = [bm.verts.new(p) for p in pts]
    if top:
        uvs = [top_uv(p[0], p[1]) for p in pts]
    else:
        uvs = [(p[0] * 0.05, (p[2] + p[1]) * 0.05) for p in pts]
    return face(vs, mat_index, uvs)


def smooth_noise(n, cells, seed):
    """n samples of 1D value noise with `cells` cells, wrapping round."""
    r = random.Random(seed)
    g = [r.random() for _ in range(cells)]
    out = []
    for i in range(n):
        t = i / n * cells
        a, f = int(t), t - int(t)
        f = f * f * (3 - 2 * f)
        out.append(g[a % cells] + (g[(a + 1) % cells] - g[a % cells]) * f)
    return out


hw, hd = PANEL_W / 2, PANEL_D / 2
rx0, rx1 = RECESS_C[0] - RECESS[0] / 2, RECESS_C[0] + RECESS[0] / 2
rz0, rz1 = RECESS_C[1] - RECESS[1] / 2, RECESS_C[1] + RECESS[1] / 2

# ---- the rim: the recess rectangle walked round (Unity x, z), each point pushed a little into the stone
corners = [(rx0, rz0), (rx1, rz0), (rx1, rz1), (rx0, rz1)]
rim = []            # (x, z, outward nx, nz, perimeter distance, side, is_corner)
dist = 0.0
for i in range(4):
    (ax, az), (bx, bz) = corners[i], corners[(i + 1) % 4]
    L = math.hypot(bx - ax, bz - az)
    n = max(2, round(L / RIM_STEP))
    tx, tz = (bx - ax) / L, (bz - az) / L
    nx, nz = tz, -tx                                   # walking CCW in x-z, the right-hand normal points out
    for k in range(n):
        f = k / n
        rim.append([ax + (bx - ax) * f, az + (bz - az) * f, nx, nz, dist + L * f, i, k == 0])
    dist += L
perim = dist
N = len(rim)
wander = smooth_noise(N, 40, 3)
fine = smooth_noise(N, 160, 4)
push = [RIM_JITTER * (0.7 * wander[i] + 0.3 * fine[i]) for i in range(N)]
for _ in range(RIM_CHIPS):
    c = rnd.uniform(0, perim)
    w = rnd.uniform(0.2, 0.6)
    d = rnd.uniform(0.05, 0.13)
    for i, p in enumerate(rim):
        t = abs(p[4] - c)
        t = min(t, perim - t)
        if t < w:
            push[i] += d * (1 - (t / w) ** 2) ** 1.5
rim_pts = []
for i, p in enumerate(rim):
    x, z, nx, nz = p[0], p[1], p[2], p[3]
    if p[6]:                                           # a corner: push along both sides' normals
        pnx, pnz = rim[i - 1][2], rim[i - 1][3]
        nx, nz = nx + pnx, nz + pnz
    rim_pts.append((x + nx * push[i], z + nz * push[i]))

# ---- top face round the hole: four regions, each an outer panel edge fanned to its side of the rim
outer = [(-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)]   # matches corners[] order: near-left, near-right, far-right, far-left
side_start = [next(i for i, p in enumerate(rim) if p[5] == s) for s in range(4)]
for s in range(4):
    i0 = side_start[s]
    i1 = side_start[(s + 1) % 4] if s < 3 else N
    idx = list(range(i0, i1)) + [i1 % N]
    ring = [(rim_pts[i][0], rim_pts[i][1]) for i in idx]
    ox0, oz0 = outer[s]
    ox1, oz1 = outer[(s + 1) % 4]
    poly = ring[::-1] + [(ox0, oz0), (ox1, oz1)]           # rim side (end to start) then the panel edge (start to end)
    pts = [(x, by(z), 0.0) for x, z in poly]
    vs = [bm.verts.new(p) for p in pts]
    f = face(vs, 0, [top_uv(p[0], p[1]) for p in pts])
    f.normal_update()
    if f.normal.z < 0:
        f.normal_flip()
    bmesh.ops.triangulate(bm, faces=[f], quad_method='BEAUTY', ngon_method='BEAUTY')

# ---- walls: rows from the rim down to the floor's straight rectangle, bulging and dipping on the way
rows = []
bulge = [smooth_noise(N, 28, 10 + r) for r in range(WALL_ROWS + 1)]
for r in range(WALL_ROWS + 1):
    f = r / WALL_ROWS
    row = []
    for i, p in enumerate(rim):
        x0, z0 = rim_pts[i]
        x1, z1 = p[0], p[1]                            # the floor's edge: the plain rectangle
        x, z = x0 + (x1 - x0) * f, z0 + (z1 - z0) * f
        if 0 < r < WALL_ROWS:
            b = WALL_ROUGH * (bulge[r][i] - 0.4) * math.sin(math.pi * f) * 1.6
            nx, nz = p[2], p[3]
            if p[6]:
                nx, nz = nx + rim[i - 1][2], nz + rim[i - 1][3]
            x, z = x + nx * b, z + nz * b
        row.append(bm.verts.new((x, by(z), -DEPTH * f)))
    rows.append(row)
for r in range(WALL_ROWS):
    for i in range(N):
        j = (i + 1) % N
        u0, u1 = rim[i][4] * WALL_UV, (rim[i][4] + math.hypot(rim_pts[j][0] - rim_pts[i][0], rim_pts[j][1] - rim_pts[i][1])) * WALL_UV
        v0, v1 = -DEPTH * r / WALL_ROWS * WALL_UV, -DEPTH * (r + 1) / WALL_ROWS * WALL_UV
        face([rows[r][i], rows[r][j], rows[r + 1][j], rows[r + 1][i]], 1, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
# floor: one n-gon on the bottom row (no T-junctions), triangulated
fl = face(rows[-1][:], 1, [(v.co.x * WALL_UV, v.co.y * WALL_UV) for v in rows[-1]])
bmesh.ops.triangulate(bm, faces=[fl], quad_method='BEAUTY', ngon_method='BEAUTY')

# outer skirt (facing out)
o = [(-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)]
for i in range(4):
    (ax, az), (bx, bz) = o[i], o[(i + 1) % 4]
    quad([(ax, by(az), 0), (bx, by(bz), 0), (bx, by(bz), -SKIRT), (ax, by(az), -SKIRT)][::-1], 1)

bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.normal_update()
# the top must face up
up = sum(f.normal.z for f in bm.faces if f.material_index == 0)
if up < 0:
    bmesh.ops.reverse_faces(bm, faces=bm.faces)

mesh = bpy.data.meshes.new("MenuAltarTop")
bm.to_mesh(mesh)
bm.free()
obj = bpy.data.objects.new("MenuAltarTop", mesh)
bpy.context.collection.objects.link(obj)
mesh.materials.append(top_mat)
mesh.materials.append(recess_mat)
mod = obj.modifiers.new("Bevel", 'BEVEL')
mod.width = CHAMFER
mod.segments = 2
mod.limit_method = 'ANGLE'
mod.angle_limit = math.radians(60)
mesh.set_sharp_from_angle(angle=math.radians(40))

obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         use_mesh_modifiers=True, bake_space_transform=True, axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL')
print("wrote", out_path, len(mesh.polygons), "faces")
