"""Builds the bed of coals in the menu altar's card groove (MenuGrooveCoals.fbx): a low, slightly lumpy surface that
fills the groove, drawn with the braziers' own coal shader (Pharmakos/BrazierCoals, material MenuGrooveCoals). The
shader paints the coals from the object's x/z and heats them by distance from the object's origin, so the mesh is
centred on its own origin: place the instance at the centre of the groove's floor (MenuAltarTop local (0, -1, -2)).

Blender X across the groove, Y along it, Z up (Unity: x, z, y). A card dropped in lands on the dome's top.

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_groove_coals.py -- <out.fbx>
"""
import sys

import bmesh
import bpy
from mathutils import noise, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]

# keep in sync with Tools/Blender/build_menu_altar_top.py
RECESS = (6.76, 9.77)
OVERLAP = 0.15                  # the bed runs this far into the walls, so no gap shows against their rough faces
EDGE_HEIGHT = 0.30              # above the floor at the walls
DOME = 0.15                     # rise to the middle (the card rests on the top, 0.45 above the floor)
LUMP = 0.035                    # lumpiness, so the coals catch the light unevenly like the braziers'
LUMP_SCALE = 1.6                # lumps per unit
GRID = (48, 68)

bpy.ops.wm.read_factory_settings(use_empty=True)

hx = RECESS[0] / 2 + OVERLAP
hy = RECESS[1] / 2 + OVERLAP
bm = bmesh.new()
rows = []
for j in range(GRID[1] + 1):
    row = []
    y = -hy + 2 * hy * j / GRID[1]
    for i in range(GRID[0] + 1):
        x = -hx + 2 * hx * i / GRID[0]
        kx = min(1.0, abs(x) / (RECESS[0] / 2))
        ky = min(1.0, abs(y) / (RECESS[1] / 2))
        z = EDGE_HEIGHT + DOME * (1 - kx * kx) * (1 - ky * ky)
        z += noise.noise(Vector((x * LUMP_SCALE + 3.1, y * LUMP_SCALE + 7.7, 0.5))) * LUMP
        row.append(bm.verts.new((x, y, z)))
    rows.append(row)
for j in range(GRID[1]):
    for i in range(GRID[0]):
        bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
# counter-clockwise seen from above, so the faces point up (recalc_face_normals flips an open sheet down)

mesh = bpy.data.meshes.new("MenuGrooveCoals")
bm.to_mesh(mesh)
bm.free()
for p in mesh.polygons:
    p.use_smooth = True
obj = bpy.data.objects.new("MenuGrooveCoals", mesh)
bpy.context.scene.collection.objects.link(obj)
mesh.materials.append(bpy.data.materials.new("GrooveCoals"))

obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         apply_scale_options='FBX_SCALE_ALL')
print("wrote", out_path, len(mesh.polygons), "faces")
