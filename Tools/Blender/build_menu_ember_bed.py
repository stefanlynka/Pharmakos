"""Builds the bed of embers in the menu altar's card groove (MenuEmberBed.fbx): a low, uneven layer of glowing ash on
the groove's floor with chunky coals heaped on it, some of them hot through. A card dropped in lands on the coals.

Same frame as MenuAltarTop.fbx (Tools/Blender/build_menu_altar_top.py): origin at the centre of the altar top's
face, Blender X across, -Y toward the far edge (Unity +Z), Z up; place it at the insert's own transform.
Materials, in order: EmberAsh (the glowing bed; its emission map is the glow), Coal (dark lumps glowing at their
foot) and HotCoal (lumps with glowing cracks). UVs: the ash spans the floor 0..1; a coal's u runs round it and its v up
it (0 at its foot), so the coal texture glows from beneath; hot coals are box-projected. Each lump has its own u offset
so no two look alike. Textures: Tools/MainMenu/ember_textures.py.

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_ember_bed.py -- <out.fbx>
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]

# keep in sync with Tools/Blender/build_menu_altar_top.py
RECESS_C = (0.0, -2.0)          # (x, unity z)
RECESS = (6.76, 9.77)
DEPTH = 1.0

INSET = 0.06                    # keep the coals off the walls
ASH_RISE = 0.12                 # the ash bed's mounds
COAL_R = (0.18, 0.52)           # lump radius range (small ones commoner)
COAL_TOP = 0.44                 # nothing rises higher than this above the floor (the card rests here)
COVER = 0.82                    # target share of the floor covered by coals
SPACING = 0.70                  # lumps keep this fraction of their radii apart: below 1 they nestle, leaving
                                # small gaps where the glowing ash shows
HOT_SHARE = 0.22                # share of lumps that glow through
COAL_UV = 1.1                   # coal texture repeats per unit

bpy.ops.wm.read_factory_settings(use_empty=True)
mats = [bpy.data.materials.new(n) for n in ("EmberAsh", "Coal", "HotCoal")]
rnd = random.Random(23)

x0 = RECESS_C[0] - RECESS[0] / 2 + INSET
x1 = RECESS_C[0] + RECESS[0] / 2 - INSET
z0 = RECESS_C[1] - RECESS[1] / 2 + INSET
z1 = RECESS_C[1] + RECESS[1] / 2 - INSET
floor = -DEPTH


def by(z):
    return -z


def noise2(seed, cells):
    r = random.Random(seed)
    g = [[r.random() for _ in range(cells + 2)] for _ in range(cells + 2)]

    def f(u, v):
        x, y = u * cells, v * cells
        i, j = int(x), int(y)
        fx, fy = x - i, y - j
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        a = g[j][i] + (g[j][i + 1] - g[j][i]) * fx
        b = g[j + 1][i] + (g[j + 1][i + 1] - g[j + 1][i]) * fx
        return a + (b - a) * fy
    return f


bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")

# ---- the ash: a grid over the floor, heaped a little toward the middle and in soft mounds
mound = noise2(5, 6)
NX, NZ = 34, 48
grid = []
for j in range(NZ + 1):
    row = []
    for i in range(NX + 1):
        u, v = i / NX, j / NZ
        x, z = x0 + (x1 - x0) * u, z0 + (z1 - z0) * v
        edge = min(u, 1 - u, v, 1 - v)
        h = ASH_RISE * (0.35 + 0.65 * mound(u, v)) * min(1.0, edge / 0.08)
        row.append((bm.verts.new((x, by(z), floor + 0.01 + h)), (u, v)))
    grid.append(row)
for j in range(NZ):
    for i in range(NX):
        q = [grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]]
        f = bm.faces.new([p[0] for p in q])
        f.material_index = 0
        for loop, p in zip(f.loops, q):
            loop[uv].uv = p[1]


def ash_height(x, z):
    u, v = (x - x0) / (x1 - x0), (z - z0) / (z1 - z0)
    u, v = min(max(u, 0), 1), min(max(v, 0), 1)
    edge = min(u, 1 - u, v, 1 - v)
    return floor + 0.01 + ASH_RISE * (0.35 + 0.65 * mound(u, v)) * min(1.0, edge / 0.08)


# ---- the coals: lumps scattered without much overlap until the floor is mostly covered
area = (x1 - x0) * (z1 - z0)
placed = []
covered = 0.0
tries = 0
while covered < COVER * area and tries < 20000:
    tries += 1
    r = COAL_R[0] + (COAL_R[1] - COAL_R[0]) * rnd.random() ** 1.8
    x = rnd.uniform(x0 + r * 0.9, x1 - r * 0.9)
    z = rnd.uniform(z0 + r * 0.9, z1 - r * 0.9)
    if any(math.hypot(x - px, z - pz) < SPACING * (r + pr) for px, pz, pr in placed):
        continue
    placed.append((x, z, r))
    covered += math.pi * r * r * 0.7

hot_bias = noise2(9, 3)
for n, (x, z, r) in enumerate(placed):
    sx, sy = r * rnd.uniform(0.8, 1.2), r * rnd.uniform(0.8, 1.2)
    sz = r * rnd.uniform(0.45, 0.7)
    base = ash_height(x, z)
    cz = base + sz * 0.5
    cz = min(cz, floor + COAL_TOP - sz)                # keep the card's resting height clear
    lump = bmesh.new()
    bmesh.ops.create_icosphere(lump, subdivisions=1, radius=1.0)
    for v in lump.verts:                               # knock it into an angular chunk
        v.co *= rnd.uniform(0.78, 1.12)
    m = (Matrix.Translation((x, by(z), cz)) @ Matrix.Rotation(rnd.uniform(-0.3, 0.3), 4, 'X')
         @ Matrix.Rotation(rnd.uniform(0, math.tau), 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1.0)))
    bmesh.ops.transform(lump, matrix=m, verts=lump.verts)
    hot = rnd.random() < HOT_SHARE * (0.6 + 0.9 * hot_bias((x - x0) / (x1 - x0), (z - z0) / (z1 - z0)))
    off = (rnd.random() * 7, rnd.random() * 7)
    zs = [v.co.z for v in lump.verts]
    zlo, zhi = min(zs), max(zs)
    vmap = {}
    for v in lump.verts:
        vmap[v] = bm.verts.new(v.co)
    for f in lump.faces:
        nf = bm.faces.new([vmap[v] for v in f.verts])
        nf.material_index = 2 if hot else 1
        if hot:
            nrm = f.normal
            ax = max(range(3), key=lambda k: abs(nrm[k]))  # box projection on the face's main axis
            for loop in nf.loops:
                c = loop.vert.co
                a, b = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][ax]
                loop[uv].uv = (a * COAL_UV + off[0], b * COAL_UV + off[1])
        else:
            # u runs round the lump, v up it (0 at its foot): the coal texture glows at the bottom, ashen on top
            us = [(math.atan2(l.vert.co.y - by(z), l.vert.co.x - x) / math.tau) % 1.0 for l in nf.loops]
            if max(us) - min(us) > 0.5:                  # a face across the seam: keep its u's together
                us = [u + 1.0 if u < 0.5 else u for u in us]
            for loop, u in zip(nf.loops, us):
                loop[uv].uv = (u * 2 + off[0], (loop.vert.co.z - zlo) / max(1e-4, zhi - zlo))
    lump.free()

bm.normal_update()
mesh = bpy.data.meshes.new("MenuEmberBed")
bm.to_mesh(mesh)
bm.free()
for m in mats:
    mesh.materials.append(m)
obj = bpy.data.objects.new("MenuEmberBed", mesh)
bpy.context.collection.objects.link(obj)
mesh.set_sharp_from_angle(angle=math.radians(35))
# the FBX lists materials in the order faces first use them: sort faces by material so Unity's submeshes always
# come in the slot order above (EmberAsh, Coal, HotCoal)
bpy.context.view_layer.objects.active = obj
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.sort_elements(type='MATERIAL', elements={'FACE'})
bpy.ops.object.mode_set(mode='OBJECT')

obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         apply_scale_options='FBX_SCALE_ALL')
print("wrote", out_path, len(placed), "coals", len(mesh.polygons), "faces")
