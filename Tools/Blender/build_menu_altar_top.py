"""Builds the menu altar's top insert (MenuAltarTop.fbx): a slab filling the reward altar's panel inside the key band,
with the card recess cut into it. The inscription is in its texture (Tools/MainMenu/menu_altar_top.py).

Units are menu units (the altar's world units). The insert's origin is the centre of its top face; it sits flush with
the key band's top (AltarKeyBand.Top, raised to 0.3256 on the menu altar so the recess has depth above the sculpt's own
panel). Its outer skirt runs down past the sculpt's panel and hides under the band's inner skirt.

Axes: Blender X across, -Y toward the far edge (Unity +Z), Z up. Exported with the space transform baked.
Materials: MenuAltarTop (the top face; UVs span the panel, u across, v near -> far) and MenuAltarRecess (the recess's
walls and floor, the skirt).

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_altar_top.py -- <out.fbx>
"""
import math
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
CHAMFER = 0.07

bpy.ops.wm.read_factory_settings(use_empty=True)
top_mat = bpy.data.materials.new("MenuAltarTop")
recess_mat = bpy.data.materials.new("MenuAltarRecess")

bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")


def by(z):
    """Unity z -> Blender y."""
    return -z


def quad(pts, mat_index, top=False):
    vs = [bm.verts.new(p) for p in pts]
    f = bm.faces.new(vs)
    f.material_index = mat_index
    for loop in f.loops:
        x, y = loop.vert.co.x, loop.vert.co.y
        if top:
            # Unity negates the FBX's X, so Blender x is the panel's -x: mirror u to read left to right
            loop[uv].uv = ((-x + PANEL_W / 2) / PANEL_W, (-y + PANEL_D / 2) / PANEL_D)
        else:
            loop[uv].uv = (x * 0.05, (loop.vert.co.z + y) * 0.05)
    return f


hw, hd = PANEL_W / 2, PANEL_D / 2
rx0, rx1 = RECESS_C[0] - RECESS[0] / 2, RECESS_C[0] + RECESS[0] / 2
rz0, rz1 = RECESS_C[1] - RECESS[1] / 2, RECESS_C[1] + RECESS[1] / 2

# top face round the hole: four bands (CCW seen from above, Blender +Z up)
def top_rect(x0, x1, z0, z1):
    quad([(x0, by(z0), 0), (x1, by(z0), 0), (x1, by(z1), 0), (x0, by(z1), 0)][::-1], 0, top=True)


top_rect(-hw, hw, rz1, hd)        # far band
top_rect(-hw, hw, -hd, rz0)       # near band
top_rect(-hw, rx0, rz0, rz1)      # left
top_rect(rx1, hw, rz0, rz1)       # right

# recess walls (facing into the hole) and floor
c = [(rx0, rz0), (rx1, rz0), (rx1, rz1), (rx0, rz1)]
for i in range(4):
    (ax, az), (bx, bz) = c[i], c[(i + 1) % 4]
    quad([(ax, by(az), 0), (ax, by(az), -DEPTH), (bx, by(bz), -DEPTH), (bx, by(bz), 0)][::-1], 1)
quad([(rx0, by(rz0), -DEPTH), (rx1, by(rz0), -DEPTH), (rx1, by(rz1), -DEPTH), (rx0, by(rz1), -DEPTH)][::-1], 1)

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
