"""Low-poly overworld hex tiles (Resources/Overworld/Hexes/Meshes) from the full-detail Meshy hexes.

The Meshy hexes are ~380K triangles each (Event ~709K) and the map shows ~90 of them, so the overworld drew ~80M
triangles a frame. This keeps one connected mesh (no seams, so no cracks) and decimates only part of the body:
  - protected: the emblem (material slots > 0) and the recessed flat top out to <keep_radius> x the tile's
    half-width (0.64 reaches the meander border). The Meshy colour texture is mapped unevenly across the top, so
    big triangles there shift the texture per triangle and show as soft wedges; kept at full detail the top is only
    ~17K triangles. Event's eye relief lives here too. Only the top side counts; the unseen underside decimates.
  - the rest (meander border, sides, underside) is collapsed until it has about <body_tris> triangles;
  - optional second pass: the protected top body (not the emblem slots) is thinned to <centre_ratio> (wedges return).
Collapse decimation with an *inverted* vertex group keeps the group's vertices (measured: 20,354 -> 20,351).
Custom normals are copied back from the original, which is exact on untouched polygons.
Shipped settings: body_tris 15000, keep_radius 0.64, centre_ratio 1; NEAREST_POLYNOR for the emblem tiles,
POLYINTERP_NEAREST for None and Event.

Unity reads Blender's FBX mirrored on Z compared to Meshy's export, so the source is mirrored on its local Z first
(the result's submesh bounds then match the original within ~2 mm).

Usage (Blender 5.1):
  blender -b --factory-startup --python Tools/Blender/hex_lowpoly.py -- <in.fbx> <out.fbx> <ObjectName> <body_tris> <keep_radius> [centre_ratio] [loop_mapping] [transfer|weighted]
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
# 'transfer': every corner normal copied from the original. 'weighted': the decimated body uses its own
# face-area-weighted normals (sharp above 30 degrees) and only the protected part gets the original's normals;
# copying the original's slightly noisy normals onto big triangles smears them into visible bands.
normal_mode = argv[7] if len(argv) > 7 else 'transfer'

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
# The top is the detailed side of the thin axis (the underside is a plain flat face).
hi_end = max(c[thin] for c in coords)
lo_end = min(c[thin] for c in coords)
near_hi = sum(1 for c in coords if c[thin] > hi_end - 0.05)
near_lo = sum(1 for c in coords if c[thin] < lo_end + 0.05)
top_sign = 1 if near_hi >= near_lo else -1
top_end = hi_end if top_sign > 0 else lo_end
TOP_DEPTH = 0.06  # the recessed flat top sits ~0.016 below the rim; Event's eye relief is within this too


def in_centre(poly):
    """Inside the protected disc and on the top side (the underside is never seen, so it's decimated)."""
    c = poly.center
    if keep_radius <= 0 or (top_end - c[thin]) * top_sign > TOP_DEPTH:
        return False
    return math.hypot(c[ax[0]] - mid[ax[0]], c[ax[1]] - mid[ax[1]]) < keep_radius * half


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
transfer_group = None
if normal_mode == 'weighted':
    low.data.set_sharp_from_angle(angle=math.radians(30))
    weighted = low.modifiers.new("weighted", 'WEIGHTED_NORMAL')
    weighted.mode = 'FACE_AREA'
    weighted.keep_sharp = True
    weighted.weight = 50
    bpy.ops.object.modifier_apply(modifier="weighted")
    # Only the protected part (emblem slots + kept centre) takes the original's normals.
    keep = set()
    for p in low.data.polygons:
        if p.material_index != 0 or in_centre(p):
            keep.update(p.vertices)
    low.vertex_groups.clear()
    g = low.vertex_groups.new(name="keep")
    g.add(list(keep), 1.0, 'REPLACE')
    transfer_group = "keep" if keep else None
if normal_mode == 'transfer' or transfer_group:
    transfer = low.modifiers.new("normals", 'DATA_TRANSFER')
    transfer.object = high
    transfer.use_loop_data = True
    transfer.data_types_loops = {'CUSTOM_NORMAL'}
    transfer.loop_mapping = loop_mapping
    if transfer_group:
        transfer.vertex_group = transfer_group
    bpy.ops.object.modifier_apply(modifier="normals")
low.vertex_groups.clear()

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
