"""Builds the stand the shop's lyre rests on (LyreStand.fbx): a simple music-stand-like stand in the combat pieces'
language, black glaze with thin terracotta rings. A turned column (a small baluster at the foot, a long plain shaft,
a collar under the top) on a low tripod, carrying a shallow curved cradle the lyre's round soundbox sits in. The
cradle's front face carries a thin terracotta line along its outer edge so it reads against the dark loom.

Units are Unity world units (the shop area is unscaled). Z up in Blender, the cradle's arc lies in the XZ plane and its
depth runs along Y; exported with the space transform baked, so it imports upright with identity rotation. Origin is
the floor under the column; the cradle's lowest inner point is at HEIGHT.

Two materials: Glaze (LoomPost.mat) and Line (LyreStandLine.mat, terracotta).

Usage:
  blender -b --factory-startup --python Tools/Blender/build_lyre_stand.py -- <out.fbx> [preview.png]
"""
import math
import sys

import bmesh
import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]
preview_path = argv[1] if len(argv) > 1 else None

HEIGHT = 1.05        # floor to the cradle's lowest inner point (the soundbox's bottom)
CRADLE_R = 0.2       # inner radius: just wider than the lyre's soundbox (~0.19)
CRADLE_T = 0.03      # radial thickness
CRADLE_D = 0.12      # depth (front to back)
CRADLE_A = 44.0      # half the arc, degrees from straight down
LINE_W = 0.007       # terracotta line on the cradle's front
SEGMENTS = 40        # lathe resolution

bpy.ops.wm.read_factory_settings(use_empty=True)
glaze = bpy.data.materials.new("Glaze")
line = bpy.data.materials.new("Line")


def lathe(bm, profile, mat_index=0):
    """Spins (r, z) points round Z into a closed surface of revolution."""
    verts = [bm.verts.new((r, 0.0, z)) for r, z in profile]
    edges = [bm.edges.new((verts[i], verts[i + 1])) for i in range(len(verts) - 1)]
    result = bmesh.ops.spin(bm, geom=verts + edges, axis=(0, 0, 1), cent=(0, 0, 0), angle=2 * math.pi,
                            steps=SEGMENTS, use_duplicate=False)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
    return result


def ring(bm, z, r, h, mat_index):
    """A rounded band (a squashed torus section) at height z."""
    before = set(bm.faces)
    prof = []
    for i in range(9):
        a = -math.pi / 2 + math.pi * i / 8
        prof.append((r + math.cos(a) * h * 0.35 - h * 0.35, z + math.sin(a) * h / 2))
    lathe(bm, [(r - h * 0.5, z - h / 2)] + prof + [(r - h * 0.5, z + h / 2)], mat_index)
    for f in set(bm.faces) - before:
        f.material_index = mat_index


def quad_box(bm, corners, mat_index):
    """Eight corners (bottom four then top four, counter-clockwise) into a closed box."""
    v = [bm.verts.new(c) for c in corners]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    for idx in faces:
        f = bm.faces.new([v[i] for i in idx])
        f.material_index = mat_index


bm = bmesh.new()
H = HEIGHT
top = H - 0.012  # the column runs up into the cradle

# Column: hub, a small baluster, the long shaft, a collar, a neck into the cradle
column = [
    (0.0, 0.035), (0.05, 0.035), (0.052, 0.06), (0.04, 0.085), (0.024, 0.1),
    (0.026, 0.13), (0.038, 0.19), (0.042, 0.23), (0.036, 0.27), (0.022, 0.32), (0.017, 0.36),
    (0.016, H - 0.2), (0.019, H - 0.16), (0.028, H - 0.13), (0.03, H - 0.115), (0.02, H - 0.09),
    (0.016, H - 0.06), (0.022, H - 0.035), (0.026, top), (0.0, top),
]
before = set(bm.faces)
lathe(bm, column, 0)
for f in set(bm.faces) - before:
    f.smooth = True
ring(bm, 0.33, 0.026, 0.018, 1)         # band at the top of the baluster
ring(bm, H - 0.122, 0.035, 0.014, 1)    # collar band under the cradle

# Tripod: three low legs from the hub to small round feet
for k in range(3):
    a = math.radians(90 + 120 * k)
    ux, uy = math.cos(a), math.sin(a)
    px, py = -uy, ux
    def at(dist, side, z):
        return (ux * dist + px * side, uy * dist + py * side, z)
    r0, r1 = 0.03, 0.27
    w0, w1 = 0.022, 0.014
    quad_box(bm, [at(r0, -w0, 0.02), at(r1, -w1, 0.012), at(r1, w1, 0.012), at(r0, w0, 0.02),
                  at(r0, -w0, 0.065), at(r1, -w1, 0.032), at(r1, w1, 0.032), at(r0, w0, 0.065)], 0)
    before = set(bm.faces)
    foot = [(0.0, 0.0), (0.022, 0.0), (0.024, 0.012), (0.018, 0.03), (0.0, 0.03)]
    lathe(bm, foot, 0)
    new_verts = {vert for f in set(bm.faces) - before for vert in f.verts}
    for vert in new_verts:
        vert.co.x += ux * r1
        vert.co.y += uy * r1
    for f in set(bm.faces) - before:
        f.smooth = True

# Cradle: an arc of a thick ring under the soundbox
cz = H + CRADLE_R
steps = 24
rows = []
for i in range(steps + 1):
    t = math.radians(-CRADLE_A + 2 * CRADLE_A * i / steps)
    sx, sz = math.sin(t), -math.cos(t)
    ring_verts = []
    for rad in (CRADLE_R, CRADLE_R + CRADLE_T):
        for y in (-CRADLE_D / 2, CRADLE_D / 2):
            ring_verts.append(bm.verts.new((sx * rad, y, cz + sz * rad)))
    rows.append(ring_verts)  # inner-front, inner-back, outer-front, outer-back
for i in range(steps):
    a, b = rows[i], rows[i + 1]
    for idx in [(0, 1), (1, 3), (3, 2), (2, 0)]:  # inner, back, outer, front
        f = bm.faces.new([a[idx[0]], b[idx[0]], b[idx[1]], a[idx[1]]])
        f.smooth = idx in [(0, 1), (3, 2)]
for cap, flip in ((rows[0], False), (rows[-1], True)):
    order = [cap[0], cap[1], cap[3], cap[2]]
    bm.faces.new(order[::-1] if flip else order)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

# The terracotta line along the cradle's outer front edge, just proud of the face
yl = -CRADLE_D / 2 - 0.0015
r_out = CRADLE_R + CRADLE_T - 0.004
r_in = r_out - LINE_W
prev = None
for i in range(steps + 1):
    t = math.radians(-CRADLE_A + 2 * CRADLE_A * i / steps)
    sx, sz = math.sin(t), -math.cos(t)
    cur = (bm.verts.new((sx * r_in, yl, cz + sz * r_in)), bm.verts.new((sx * r_out, yl, cz + sz * r_out)))
    if prev:
        f = bm.faces.new([prev[0], prev[1], cur[1], cur[0]])
        f.material_index = 1
        if f.normal.y > 0:
            f.normal_flip()
    prev = cur

me = bpy.data.meshes.new("LyreStand")
bm.to_mesh(me)
bm.free()
me.materials.append(glaze)
me.materials.append(line)
obj = bpy.data.objects.new("LyreStand", me)
bpy.context.scene.collection.objects.link(obj)
print("faces", len(me.polygons), "verts", len(me.vertices))

if preview_path:
    glaze.diffuse_color = (0.03, 0.022, 0.018, 1)
    line.diffuse_color = (0.6, 0.25, 0.14, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.scene.collection.objects.link(cam)
    cam.location = (0.5, -3.2, 0.9)
    cam.rotation_euler = (math.radians(88), 0, math.radians(9))
    bpy.context.scene.camera = cam
    bpy.context.scene.render.engine = 'BLENDER_WORKBENCH'
    bpy.context.scene.display.shading.color_type = 'MATERIAL'
    bpy.context.scene.display.shading.light = 'STUDIO'
    bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 700, 1000
    bpy.context.scene.render.filepath = preview_path
    bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         path_mode='STRIP')
print("written", out_path)
