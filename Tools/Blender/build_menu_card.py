"""Builds a playing card with some body (MenuCard3D.fbx) for the cards lying face down on the menu altar: a thin slab
with slightly rounded corners and a faint curl, so it has an edge that catches the light and doesn't sit on the stone
like a sticker.

Size in menu units: CARD_W x CARD_L (the card back texture's aspect), THICK thick, lying flat with its back face up.
Origin at the middle of its underside, so it sits on whatever it's placed on. Axes as the other menu builders: Blender
X across, -Y toward the card's top (Unity +Z), Z up. Exported with the space transform baked.
Materials: CardFace (the back face up, UVs 0..1 with the art upright toward +Z; the underside shares the UVs) and
CardEdge (the edge band, u around the card, v across the thickness).

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_card.py -- <out.fbx>
"""
import math
import sys

import bmesh
import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]

CARD_W, CARD_L = 6.0, 8.44
THICK = 0.05
CORNER = 0.14                   # corner radius
CORNER_STEPS = 5
CURL = 0.05                     # the corners lift this much (a card that has been handled)
GRID = (12, 16)                 # face subdivisions, so the curl bends smoothly

bpy.ops.wm.read_factory_settings(use_empty=True)
face_mat = bpy.data.materials.new("CardFace")
edge_mat = bpy.data.materials.new("CardEdge")
bm = bmesh.new()
uv = bm.loops.layers.uv.new("UVMap")
hw, hl = CARD_W / 2, CARD_L / 2


def curl(x, y):
    # a shallow saddle: the long sides bow up a hair, the corners most
    u, v = x / hw, y / hl
    return CURL * (0.55 * u * u + 0.45 * v * v) * (0.6 + 0.4 * abs(u * v))


def outline():
    """The rounded rectangle, counter-clockwise from the near-right corner's start."""
    pts = []
    cs = [(hw - CORNER, -hl + CORNER, -90), (hw - CORNER, hl - CORNER, 0), (-hw + CORNER, hl - CORNER, 90),
          (-hw + CORNER, -hl + CORNER, 180)]
    for cx, cy, a0 in cs:
        for k in range(CORNER_STEPS + 1):
            a = math.radians(a0 + 90 * k / CORNER_STEPS)
            pts.append((cx + CORNER * math.cos(a), cy + CORNER * math.sin(a)))
    return pts


def face_uv(x, y):
    # Unity negates the FBX's X and Y: mirror both so the art reads upright toward Unity +Z
    return ((-x + hw) / CARD_W, (-y + hl) / CARD_L)


ring = outline()
# the top and bottom faces: a grid clipped to the outline would be fussy; instead fill the outline and subdivide
top = [bm.verts.new((x, y, THICK + curl(x, y))) for x, y in ring]
bot = [bm.verts.new((x, y, curl(x, y))) for x, y in ring]
ft = bm.faces.new(top)
fb = bm.faces.new(bot[::-1])
ft.material_index = fb.material_index = 0
n = len(ring)
per = 0.0
lens = []
for i in range(n):
    x0, y0 = ring[i]
    x1, y1 = ring[(i + 1) % n]
    lens.append(math.hypot(x1 - x0, y1 - y0))
total = sum(lens)
acc = 0.0
for i in range(n):
    j = (i + 1) % n
    f = bm.faces.new([bot[i], bot[j], top[j], top[i]])
    f.material_index = 1
    u0, u1 = acc / total * 8, (acc + lens[i]) / total * 8
    for loop, t in zip(f.loops, [(u0, 0), (u1, 0), (u1, 1), (u0, 1)]):
        loop[uv].uv = t
    acc += lens[i]

# triangulate the caps finely enough to carry the curl: grid-cut them, then lift every vertex onto the curl
bmesh.ops.triangulate(bm, faces=[ft, fb], quad_method='BEAUTY', ngon_method='BEAUTY')
caps = [f for f in bm.faces if f.material_index == 0]
for axis, count, half in ((0, GRID[0], hw), (1, GRID[1], hl)):
    for k in range(1, count):
        c = -half + 2 * half * k / count
        plane_no = (1, 0, 0) if axis == 0 else (0, 1, 0)
        geom = list(set([v for f in caps for v in f.verts] + [e for f in caps for e in f.edges] + caps))
        res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(c, 0, 0) if axis == 0 else (0, c, 0), plane_no=plane_no)
        caps = [f for f in bm.faces if f.material_index == 0]
for v in bm.verts:
    if v.co.z > THICK * 0.5 + CURL * 2 or v.co.z > THICK * 0.5 + curl(v.co.x, v.co.y):
        v.co.z = THICK + curl(v.co.x, v.co.y)
    else:
        v.co.z = curl(v.co.x, v.co.y)
for f in bm.faces:
    if f.material_index == 0:
        for loop in f.loops:
            loop[uv].uv = face_uv(loop.vert.co.x, loop.vert.co.y)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bm.normal_update()

mesh = bpy.data.meshes.new("MenuCard3D")
bm.to_mesh(mesh)
bm.free()
mesh.materials.append(face_mat)
mesh.materials.append(edge_mat)
obj = bpy.data.objects.new("MenuCard3D", mesh)
bpy.context.collection.objects.link(obj)
mesh.set_sharp_from_angle(angle=math.radians(50))
obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         apply_scale_options='FBX_SCALE_ALL')
print("wrote", out_path, len(mesh.polygons), "faces")
