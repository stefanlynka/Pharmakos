"""Low-poly overworld hex tiles (Resources/Overworld/Hexes/Meshes) from the full-detail Meshy hexes.

The Meshy hexes are ~380K triangles each (Event ~709K) and the map shows ~90 of them, so the overworld drew ~80M
triangles a frame. This keeps one connected mesh (no seams, so no cracks) and decimates only the tile body:
  - protected: the emblem (material slots > 0) and the body inside <keep_radius> x the tile's half-width (the body
    under the emblem, so nothing pokes through it; Event's eye is relief inside the body, so it lives here too);
  - the rest of the body is collapsed until it has about <body_tris> triangles;
  - optional second pass: the protected centre body (not the emblem slots) is thinned to <centre_ratio>.
Collapse decimation with an *inverted* vertex group keeps the group's vertices (measured: 20,354 -> 20,351).
Custom normals are copied back from the original (nearest polygon), which is exact on untouched polygons.

Unity reads Blender's FBX mirrored on Z compared to Meshy's export, so the source is mirrored on its local Z first
(the result's submesh bounds then match the original within ~2 mm).

Usage (Blender 5.1):
  blender -b --factory-startup --python Tools/Blender/hex_lowpoly.py -- <in.fbx> <out.fbx> <ObjectName> <body_tris> <keep_radius> [centre_ratio]
ObjectName must be the original's object name (Combat, Temple, Market, Boss, None for Styx and None, EventHex), so the
Unity mesh sub-asset keeps its name and its fileID. Import settings: keep the original .meta (Scale Factor 1, Use File
Scale, Normals Import, Tangents Calculate Mikktspace, Materials None).
"""
import math
import sys

import bpy
from mathutils import Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst, name = argv[0], argv[1], argv[2]
body_tris, keep_radius = int(argv[3]), float(argv[4])
centre_ratio = float(argv[5]) if len(argv) > 5 else 1.0
loop_mapping = argv[6] if len(argv) > 6 else 'NEAREST_POLYNOR'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
high = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]

high.data.transform(Matrix.Scale(-1, 4, (0, 0, 1)))
high.data.flip_normals()
high.data.update()

coords = [v.co for v in high.data.vertices]
ext = [max(c[i] for c in coords) - min(c[i] for c in coords) for i in range(3)]
thin = ext.index(min(ext))
ax = [i for i in range(3) if i != thin]
mid = [(max(c[i] for c in coords) + min(c[i] for c in coords)) / 2 for i in range(3)]
half = min(ext[ax[0]], ext[ax[1]]) / 2


def in_centre(poly):
    c = poly.center
    return keep_radius > 0 and math.hypot(c[ax[0]] - mid[ax[0]], c[ax[1]] - mid[ax[1]]) < keep_radius * half


def tris(poly):
    return len(poly.vertices) - 2


def open_edges(obj):
    counts = {}
    for p in obj.data.polygons:
        for k in p.edge_keys:
            counts[k] = counts.get(k, 0) + 1
    return sum(1 for n in counts.values() if n == 1)


low = high.copy()
low.data = high.data.copy()
bpy.context.scene.collection.objects.link(low)
bpy.context.view_layer.objects.active = low


def decimate(group_verts, keep_group, target_total):
    """keep_group: the group's verts are kept and the rest collapses; otherwise only the group collapses."""
    total = sum(tris(p) for p in low.data.polygons)
    low.vertex_groups.clear()
    group = low.vertex_groups.new(name="g")
    group.add(list(group_verts), 1.0, 'REPLACE')
    mod = low.modifiers.new("decimate", 'DECIMATE')
    mod.ratio = max(0.0005, min(1.0, target_total / total))
    mod.use_collapse_triangulate = True
    mod.vertex_group = "g"
    mod.invert_vertex_group = keep_group
    bpy.ops.object.modifier_apply(modifier="decimate")
    low.vertex_groups.clear()


# Pass 1: keep emblem + centre, collapse the rest of the body to about body_tris.
protected = set()
protected_tris = 0
for p in low.data.polygons:
    if p.material_index != 0 or in_centre(p):
        protected.update(p.vertices)
        protected_tris += tris(p)
decimate(protected, keep_group=True, target_total=protected_tris + body_tris)

# Pass 2 (optional): thin the centre body, leaving the emblem slots and everything else alone.
if centre_ratio < 1.0:
    centre = set()
    centre_tris = 0
    for p in low.data.polygons:
        if p.material_index == 0 and in_centre(p):
            centre.update(p.vertices)
            centre_tris += tris(p)
    for p in low.data.polygons:  # never let the collapse touch emblem or outer-body verts
        if p.material_index != 0 or not in_centre(p):
            centre.difference_update(p.vertices)
    total = sum(tris(p) for p in low.data.polygons)
    decimate(centre, keep_group=False, target_total=total - centre_tris * (1.0 - centre_ratio))

for polygon in low.data.polygons:
    polygon.use_smooth = True
transfer = low.modifiers.new("normals", 'DATA_TRANSFER')
transfer.object = high
transfer.use_loop_data = True
transfer.data_types_loops = {'CUSTOM_NORMAL'}
transfer.loop_mapping = loop_mapping
bpy.ops.object.modifier_apply(modifier="normals")

per_slot = {}
for p in low.data.polygons:
    per_slot[p.material_index] = per_slot.get(p.material_index, 0) + tris(p)
print(f"{name}: {sum(per_slot.values())} triangles, per slot {per_slot}; protected {protected_tris}; "
      f"open edges original {open_edges(high)}, result {open_edges(low)}")

bpy.data.objects.remove(high)
low.name = name
low.data.name = 'Mesh_0'
bpy.ops.object.select_all(action='DESELECT')
low.select_set(True)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='Z', axis_up='Y',
                         path_mode='STRIP', mesh_smooth_type='OFF')
