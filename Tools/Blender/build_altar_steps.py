"""Builds the stepped base (krepis) that stands under the reward altar (RewardAltarSteps.fbx).

The Meshy reward altar's plinth is exactly as wide as its top slab, so from the steep reward cameras only the
top shows and the altar reads as a flat plane. These steps flare out past the slab so their treads, which face up,
show round the altar from above. They wrap the altar's own plinth and the plain bottom of its body; ground and top
stay where they were, so nothing in the areas has to move.

Units and axes are the Meshy altar's native ones (Z up, X across, Y deep, ground at Z0). Exported with the space
transform baked, so the object imports with identity rotation: put it under the RewardAltar root at local (0,0,0),
rotation (0,0,0), scale 1 (a sibling of Model). Symmetric, so the FBX axis flip doesn't matter.

Two materials: Glaze (the steps, RewardAltar_Steps.mat) and Line (a thin terracotta line near each tread's edge, like
a pot's reserved foot line, RewardAltar_StepLine.mat). Unity orders an FBX's submeshes by first face use and the bevel
rebuilds the steps' faces after the lines', so in Unity submesh 0 is the Line (120 tris) and 1 the Glaze.

Usage:
  blender -b --factory-startup --python Tools/Blender/build_altar_steps.py -- <out.fbx> [preview.png]
"""
import sys

import bmesh
import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]
preview_path = argv[1] if len(argv) > 1 else None

Z0 = -0.271          # ground (the altar mesh's lowest point)
SLAB_X, SLAB_Y = 0.947, 0.604   # top slab half extents: the top step must clear these
STEPS = 3
STEP_H = 0.055       # riser height; top step's top lands at Z0 + 3 * 0.055 = -0.106 (the body there is plain)
TREAD = 0.10         # how far each step sticks out past the one above
BEVEL = 0.007        # rounded edges catch the light so the steps read in the dark glaze
LINE_W = 0.014       # terracotta line width
LINE_INSET = 0.02    # line distance from the tread's nosing
LINE_H = 0.0015      # line stands just proud of the tread

bpy.ops.wm.read_factory_settings(use_empty=True)
glaze = bpy.data.materials.new("Glaze")
line = bpy.data.materials.new("Line")


def box(bm, x0, x1, y0, y1, z0, z1, bevel, mat_index):
    geom = bmesh.ops.create_cube(bm, size=1.0)
    verts = geom["verts"]
    for v in verts:
        v.co.x = x0 if v.co.x < 0 else x1
        v.co.y = y0 if v.co.y < 0 else y1
        v.co.z = z0 if v.co.z < 0 else z1
    faces = list({f for v in verts for f in v.link_faces})
    for f in faces:
        f.material_index = mat_index
    # drop the bottom face (never seen)
    bottom = [f for f in faces if f.normal.z < -0.9]
    if bevel > 0:
        edges = list({e for f in faces for e in f.edges})
        top_edges = [e for e in edges if all(v.co.z > z1 - 1e-6 for v in e.verts) or
                     (abs(e.verts[0].co.x - e.verts[1].co.x) < 1e-6 and abs(e.verts[0].co.y - e.verts[1].co.y) < 1e-6)]
        bmesh.ops.bevel(bm, geom=top_edges, offset=bevel, segments=3, profile=0.5, affect='EDGES')
    bm.faces.ensure_lookup_table()
    for f in [f for f in bm.faces if f.is_valid and f.normal.z < -0.9 and abs(f.calc_center_median().z - z0) < 1e-5]:
        bm.faces.remove(f)


bm = bmesh.new()
for i in range(STEPS):
    out = (STEPS - i) * TREAD
    ex, ey = SLAB_X + out, SLAB_Y + out
    z0, z1 = Z0 + i * STEP_H, Z0 + (i + 1) * STEP_H
    box(bm, -ex, ex, -ey, ey, z0 if i == 0 else z0 - 0.01, z1, BEVEL, 0)
for i in range(STEPS):
    out = (STEPS - i) * TREAD
    ex, ey = SLAB_X + out, SLAB_Y + out
    z1 = Z0 + (i + 1) * STEP_H
    a, b = LINE_INSET, LINE_INSET + LINE_W
    zl0, zl1 = z1 - 0.001, z1 + LINE_H
    # four strips forming a ring (corners overlap, which is fine for a flat colour)
    box(bm, -(ex - a), ex - a, ey - b, ey - a, zl0, zl1, 0, 1)
    box(bm, -(ex - a), ex - a, -(ey - a), -(ey - b), zl0, zl1, 0, 1)
    box(bm, ex - b, ex - a, -(ey - b), ey - b, zl0, zl1, 0, 1)
    box(bm, -(ex - a), -(ex - b), -(ey - b), ey - b, zl0, zl1, 0, 1)

me = bpy.data.meshes.new("RewardAltarSteps")
bm.to_mesh(me)
bm.free()
me.materials.append(glaze)
me.materials.append(line)
for p in me.polygons:
    p.use_smooth = False
obj = bpy.data.objects.new("RewardAltarSteps", me)
bpy.context.scene.collection.objects.link(obj)
print("faces", len(me.polygons), "verts", len(me.vertices))

if preview_path:
    import math
    glaze.diffuse_color = (0.03, 0.022, 0.018, 1)
    line.diffuse_color = (0.6, 0.25, 0.14, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.scene.collection.objects.link(cam)
    cam.location = (0, -4.2, 2.4)
    cam.rotation_euler = (math.radians(62), 0, 0)
    bpy.context.scene.camera = cam
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.rotation_euler = (math.radians(35), math.radians(20), 0)
    bpy.context.scene.collection.objects.link(sun)
    bpy.context.scene.render.engine = 'BLENDER_WORKBENCH'
    bpy.context.scene.display.shading.color_type = 'MATERIAL'
    bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = 1200, 800
    bpy.context.scene.render.filepath = preview_path
    bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         path_mode='STRIP')
print("written", out_path)
