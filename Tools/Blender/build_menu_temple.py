"""Builds the main menu's temple (MenuTemple.fbx): a Doric temple the intro flies into, the altar in its cella.

Stylised and clean, like the board pieces: plain blocks with soft bevels, fluted columns with entasis, no ruin, no
cracks. It is seen almost only where firelight or the lightning reaches it, so the forms are simple and big.

Layout (metres, Blender axes: X across, Y into the temple from its front edge, Z up, ground at Z 0):
  - krepis of three steps round a stylobate 60 x 102 (top at Z 1.5) and a stair in front of the centre bays;
  - peristyle 10 x 17 Doric columns (17.6 tall), architrave, frieze with triglyphs, cornice, pediments, roof;
  - cella (walls x +-23) with a door 8.5 x 15 in its front wall (Y 12..13.2) and its back wall at Y 89.1..90.3,
    a two-tier interior colonnade along the sides (Y 16.5..49.5), a flat ceiling at Z 25.6;
  - the council at the back of the cella: Hades' plinth and stair, the gods' podium rising toward it (COUNCIL_*),
    on a low dais whose riser carries a trim band; the gods' seats are written to a CSV for Unity;
  - clerestory openings high in the back wall (Z 19..24.2) with a separate Sky plane behind them, which Unity
    flashes for the lightning;
  - a paved plaza round it all.

Objects (each its own mesh): Plaza, Krepis, Peristyle, Entablature, Roof, Cella, Interior, Council, Dais, Ceiling,
Sky.
Material slots: TempleStone, TempleFloor, TempleTrim, TempleDark, TempleSky. UVs are world-space box projections
(one texture repeat = TILE metres), cylindrical on column shafts, along the arc on the dais risers.

Exported with the space transform baked (Y up), so the object imports unrotated. Scale it in Unity (1 m = 12 menu
units, the reward altar's scale).

Usage:
  blender -b --factory-startup --python Tools/Blender/build_menu_temple.py -- <out.fbx> [previewdir|-] [seats.csv]
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out_path = argv[0]
preview_dir = argv[1] if len(argv) > 1 and argv[1] != "-" else None
layout_path = argv[2] if len(argv) > 2 else None   # where to write the council's seats (CSV) for Unity

TILE = 2.4          # metres per texture repeat
BEVEL = 0.05

# ---------------------------------------------------------------- dimensions ---
STYLO_W, STYLO_L, STYLO_Z = 60.0, 102.0, 1.5
STEP_RISE, STEP_TREAD, STEPS = 0.5, 0.7, 3
STAIR_W, STAIR_STEPS = 18.0, 9

COL_D0, COL_D1 = 3.0, 2.4           # shaft bottom / top diameter
COL_SHAFT, ECHINUS, ABACUS = 16.0, 0.9, 0.65
ABACUS_W = 3.7
COL_FRONT, COL_SIDE = 10, 17
COL_X0 = STYLO_W / 2 - COL_D0 / 2 - 0.3     # 28.2
COL_Y0 = COL_D0 / 2 + 0.3                   # 1.8
COL_TOP = STYLO_Z + COL_SHAFT + ECHINUS + ABACUS   # 19.05

ARCH_H, FRIEZE_H, CORNICE_H = 2.2, 2.2, 0.85
PED_H = 7.0

CELLA_X, WALL_T = 23.0, 1.2
CELLA_Y0, CELLA_Y1 = 12.0, 90.3
DOOR_W, DOOR_H = 8.5, 15.0
CELLA_TOP = 25.8
CEILING_Z = 25.6
BEAM_STEP, BEAM_W, BEAM_D = 5.5, 1.0, 0.9   # the ceiling's cross beams

DAIS_RISE = 0.35

# The council: Hades' throne on a high plinth at the back centre, reached by a stair, and the eleven gods on a podium
# that follows a U round it (a half circle toward the back wall, straight sides running forward), each god on its own
# segment, the segments rising toward the throne. Seats are laid out by each statue's width (width / height of the
# Meshy model, measured in Unity); the side with fewer gods spaces them wider so both sides end together.
COUNCIL_C = (0.0, 66.6)        # centre of the seats' half circle
COUNCIL_R = 18.5               # radius of the line the gods sit on
PLINTH_D = 5.0                 # depth of the podium across that line
SEAT_H = 7.2                   # a god's seated height
PLINTH_TOP = (4.8, 0.7)        # podium height beside Hades' plinth, and at the ends
GAP = 0.7                      # space between neighbouring gods (the fuller side)
HADES_PLINTH = (12.0, 7.0, 5.5) # width, depth, height
THRONE_STAIR_W, STAIR_RISE, STAIR_TREAD = 6.0, 0.35, 0.5
CAP_H, CAP_OUT, BAND_H = 0.4, 0.2, 0.6
COUNCIL = {-1: [("Zeus", 0.89), ("Hera", 0.77), ("Athena", 0.61), ("Apollo", 0.74), ("Hermes", 0.74),
                ("Dionysus", 0.70)],
           1: [("Poseidon", 0.65), ("Demeter", 0.69), ("Aphrodite", 0.66), ("Ares", 0.62), ("Hephaestus", 0.73)]}

CLER_Z = (19.0, 24.2)
CLER_OPENINGS, CLER_PIER = 9, 1.5

PLAZA = (-120.0, 120.0, -90.0, 150.0)


# ---------------------------------------------------------------- scene ---
bpy.ops.wm.read_factory_settings(use_empty=True)

MATERIALS = {}
for name, colour in [("TempleStone", (0.55, 0.5, 0.44, 1)), ("TempleFloor", (0.4, 0.36, 0.32, 1)),
                     ("TempleTrim", (0.6, 0.3, 0.18, 1)), ("TempleDark", (0.03, 0.03, 0.03, 1)),
                     ("TempleSky", (0.1, 0.12, 0.16, 1))]:
    m = bpy.data.materials.new(name)
    m.diffuse_color = colour
    MATERIALS[name] = m


class Builder:
    """Collects faces for one object, with a material per face."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.mats = []          # material names in slot order
        self.face_uv_mode = {}  # face -> 'box' | 'set'

    def slot(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def face(self, pts, mat, uvs=None):
        verts = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(verts)
        f.material_index = self.slot(mat)
        if uvs is not None:
            for loop, uv in zip(f.loops, uvs):
                loop[self.uv].uv = uv
            self.face_uv_mode[f] = 'set'
        return f

    def box(self, x0, x1, y0, y1, z0, z1, mat, skip=()):
        p = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
             (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        quads = {"bottom": (0, 3, 2, 1), "top": (4, 5, 6, 7), "front": (0, 1, 5, 4), "back": (2, 3, 7, 6),
                 "left": (3, 0, 4, 7), "right": (1, 2, 6, 5)}
        for key, q in quads.items():
            if key in skip:
                continue
            self.face([p[i] for i in q], mat)

    def finish(self, bevel=BEVEL, smooth_angle=None):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        bm.normal_update()
        # Box-project every face that has no UVs of its own.
        for f in bm.faces:
            if self.face_uv_mode.get(f) == 'set':
                continue
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                co = loop.vert.co
                if ax == 0:
                    u, v = co.y, co.z
                elif ax == 1:
                    u, v = co.x, co.z
                else:
                    u, v = co.x, co.y
                loop[self.uv].uv = (u / TILE, v / TILE)
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        for m in self.mats:
            mesh.materials.append(MATERIALS[m])
        if bevel > 0:
            mod = obj.modifiers.new("Bevel", 'BEVEL')
            mod.width = bevel
            mod.segments = 2
            mod.limit_method = 'ANGLE'
            mod.angle_limit = math.radians(35)
            mod.harden_normals = False
        for poly in mesh.polygons:
            poly.use_smooth = True
        mesh.set_sharp_from_angle(angle=math.radians(smooth_angle or 35))
        return obj


def prism(b, profile, y0, y1, mat):
    """Extrudes a CCW (x, z) profile from y0 to y1, all faces outward."""
    n = len(profile)
    b.face([(p.x, y0, p.y) for p in profile], mat)
    b.face([(p.x, y1, p.y) for p in profile][::-1], mat)
    for i in range(n):
        p, q = profile[i], profile[(i + 1) % n]
        b.face([(p.x, y0, p.y), (p.x, y1, p.y), (q.x, y1, q.y), (q.x, y0, q.y)], mat)


# ---------------------------------------------------------------- column ---
def column(b, x, y, z0, d0, d1, shaft, echinus, abacus, abacus_w, flutes=20, rings=8, mat="TempleStone"):
    """A Doric column: fluted shaft with entasis, echinus, square abacus. Shaft UVs are cylindrical."""
    n = flutes * 2
    prev = None
    circumference = math.pi * d0
    for r_i in range(rings + 1):
        t = r_i / rings
        z = z0 + shaft * t
        # entasis: a slight swell, tapering to the top
        rad = (d0 + (d1 - d0) * t) / 2 + 0.035 * d0 * math.sin(math.pi * t) * (1 - t)
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n
            rr = rad * (1.0 if k % 2 == 0 else 0.935)
            ring.append((x + rr * math.cos(a), y + rr * math.sin(a), z))
        if prev is not None:
            for k in range(n):
                k2 = (k + 1) % n
                u0 = k / n * circumference / TILE
                u1 = (k + 1) / n * circumference / TILE
                v0 = (z - shaft / rings) / TILE
                v1 = z / TILE
                b.face([prev[k], prev[k2], ring[k2], ring[k]], mat,
                       uvs=[(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
        prev = ring
    # necking ring + echinus: a cushion flaring from the shaft top to the abacus
    r_top = d1 / 2
    segs = 4
    m = 24
    z_e = z0 + shaft
    last = None
    for s in range(segs + 1):
        t = s / segs
        rad = r_top + (abacus_w * 0.47 - r_top) * math.sin(t * math.pi / 2) ** 1.4
        zz = z_e + echinus * t
        ring = [(x + rad * math.cos(2 * math.pi * k / m), y + rad * math.sin(2 * math.pi * k / m), zz) for k in range(m)]
        if last is not None:
            for k in range(m):
                k2 = (k + 1) % m
                b.face([last[k], last[k2], ring[k2], ring[k]], mat)
        last = ring
    b.box(x - abacus_w / 2, x + abacus_w / 2, y - abacus_w / 2, y + abacus_w / 2,
          z_e + echinus, z_e + echinus + abacus, mat)


def column_positions():
    pos = []
    xs = [-COL_X0 + i * (2 * COL_X0) / (COL_FRONT - 1) for i in range(COL_FRONT)]
    y1 = STYLO_L - COL_Y0
    ys = [COL_Y0 + j * (y1 - COL_Y0) / (COL_SIDE - 1) for j in range(COL_SIDE)]
    for x in xs:
        pos.append((x, COL_Y0))
        pos.append((x, y1))
    for y in ys[1:-1]:
        pos.append((-COL_X0, y))
        pos.append((COL_X0, y))
    return pos, xs, ys


# ---------------------------------------------------------------- plaza + krepis ---
plaza = Builder("Plaza")
x0, x1, y0, y1 = PLAZA
plaza.face([(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0)], "TempleFloor")
plaza.finish(bevel=0)

krepis = Builder("Krepis")
for s in range(STEPS):
    grow = (STEPS - 1 - s) * STEP_TREAD
    z0, z1 = s * STEP_RISE, (s + 1) * STEP_RISE
    # top of the last step is the stylobate floor: the cella floor sits on it (TempleFloor)
    top_mat = "TempleFloor" if s == STEPS - 1 else "TempleStone"
    kx0, kx1 = -STYLO_W / 2 - grow, STYLO_W / 2 + grow
    ky0, ky1 = -grow, STYLO_L + grow
    krepis.box(kx0, kx1, ky0, ky1, z0, z1, "TempleStone", skip=("bottom", "top"))
    krepis.face([(kx0, ky0, z1), (kx1, ky0, z1), (kx1, ky1, z1), (kx0, ky1, z1)], top_mat)
# a stair up the front, in front of the centre bays
rise = STYLO_Z / STAIR_STEPS
tread = 0.36
front = -(STEPS - 1) * STEP_TREAD
for s in range(STAIR_STEPS):
    z1 = (s + 1) * rise
    yy0 = front - (STAIR_STEPS - s) * tread
    krepis.box(-STAIR_W / 2, STAIR_W / 2, yy0, front + 0.01, s * rise, z1, "TempleStone", skip=("bottom", "back"))
# cheek walls either side of the stair
for sx in (-1, 1):
    cx0 = sx * STAIR_W / 2
    cx1 = sx * (STAIR_W / 2 + 0.9)
    krepis.box(min(cx0, cx1), max(cx0, cx1), front - STAIR_STEPS * tread - 0.3, front + 0.01, 0, STYLO_Z + 0.25,
               "TempleStone", skip=("bottom",))
krepis.finish()

# ---------------------------------------------------------------- peristyle ---
peri = Builder("Peristyle")
positions, xs, ys = column_positions()
for (x, y) in positions:
    column(peri, x, y, STYLO_Z, COL_D0, COL_D1, COL_SHAFT, ECHINUS, ABACUS, ABACUS_W)
peri.finish(bevel=0.02)

# ---------------------------------------------------------------- entablature ---
ent = Builder("Entablature")
half_w = COL_X0 + ABACUS_W / 2
y_front, y_back = COL_Y0 - ABACUS_W / 2, STYLO_L - COL_Y0 + ABACUS_W / 2
depth = ABACUS_W
za, zf, zc = COL_TOP, COL_TOP + ARCH_H, COL_TOP + ARCH_H + FRIEZE_H


def ring_band(b, z0, z1, inset_out, inset_in, mat):
    """A rectangular ring (band of beams) round the peristyle."""
    ox0, ox1 = -half_w - inset_out, half_w + inset_out
    oy0, oy1 = y_front - inset_out, y_back + inset_out
    ix0, ix1 = -half_w + depth - inset_in, half_w - depth + inset_in
    iy0, iy1 = y_front + depth - inset_in, y_back - depth + inset_in
    b.box(ox0, ox1, oy0, iy0, z0, z1, mat)          # front beam
    b.box(ox0, ox1, iy1, oy1, z0, z1, mat)          # back beam
    b.box(ox0, ix0, iy0, iy1, z0, z1, mat)          # left
    b.box(ix1, ox1, iy0, iy1, z0, z1, mat)          # right


ring_band(ent, za, zf, 0.0, 0.0, "TempleStone")                # architrave
ent.box(-half_w - 0.05, half_w + 0.05, y_front - 0.05, y_front + 0.25, zf - 0.22, zf, "TempleStone")   # taenia
ent.box(-half_w - 0.05, half_w + 0.05, y_back - 0.25, y_back + 0.05, zf - 0.22, zf, "TempleStone")
ring_band(ent, zf, zc, -0.08, 0.0, "TempleStone")              # frieze, set back a little
# triglyphs: proud blocks over every column and every mid-span, front and back, with two dark grooves
tri_w = 0.8
spans = [xs[i] for i in range(len(xs))] + [(xs[i] + xs[i + 1]) / 2 for i in range(len(xs) - 1)]
for x in spans:
    for (yy, sgn) in ((y_front - 0.08, -1), (y_back + 0.08, 1)):
        yo = yy + sgn * 0.14
        ent.box(x - tri_w / 2, x + tri_w / 2, min(yy, yo), max(yy, yo), zf + 0.02, zc - 0.02, "TempleStone")
        for g in (-1, 1):
            gx = x + g * tri_w / 6
            ent.box(gx - 0.05, gx + 0.05, min(yo, yo + sgn * 0.03), max(yo, yo + sgn * 0.03), zf + 0.18, zc - 0.12,
                    "TempleDark")
side_spans = [ys[j] for j in range(len(ys))] + [(ys[j] + ys[j + 1]) / 2 for j in range(len(ys) - 1)]
for y in side_spans:
    for (xx, sgn) in ((-half_w + 0.08, -1), (half_w - 0.08, 1)):
        xo = xx + sgn * 0.14
        ent.box(min(xx, xo), max(xx, xo), y - tri_w / 2, y + tri_w / 2, zf + 0.02, zc - 0.02, "TempleStone")
ring_band(ent, zc, zc + CORNICE_H, 0.6, -0.4, "TempleStone")   # cornice, overhanging
# ceiling over the walkway round the cella, at the architrave's underside: a frame round the cella, not across it
# (a single plane cut through the cella at the column tops and hid its upper walls and clerestory)
for (x0_, x1_, y0_, y1_) in ((-half_w, half_w, y_front, CELLA_Y0), (-half_w, half_w, CELLA_Y1, y_back),
                             (-half_w, -CELLA_X, CELLA_Y0, CELLA_Y1), (CELLA_X, half_w, CELLA_Y0, CELLA_Y1)):
    ent.face([(x0_, y0_, za), (x1_, y0_, za), (x1_, y1_, za), (x0_, y1_, za)][::-1], "TempleDark")
ent.finish(bevel=0.03)

# ---------------------------------------------------------------- pediments + roof ---
roof = Builder("Roof")
zr = zc + CORNICE_H
ridge = zr + PED_H
rx = half_w + 0.6
for (yy, sgn) in ((y_front - 0.6, -1), (y_back + 0.6, 1)):
    tymp = yy - sgn * 0.45
    # tympanum (recessed) and the raking cornice above it
    pts = [(-rx + 0.6, tymp, zr), (rx - 0.6, tymp, zr), (0, tymp, ridge - 0.5)]
    roof.face(pts if sgn < 0 else pts[::-1], "TempleStone")
    # raking cornices: sloped beams under the roof's edge, extruded 1 m back from the face
    h = 0.55
    slope = Vector((-rx, ridge - zr)).normalized()
    up = Vector((slope.y, -slope.x))
    a = Vector((rx, zr))
    c = Vector((0.0, ridge))
    right = [a, a + up * h, c + up * h, c]
    for prof in (right, [Vector((-p.x, p.y)) for p in right][::-1]):
        ya, yb2 = (yy, yy + 1.0) if sgn < 0 else (yy - 1.0, yy)
        prism(roof, prof, ya, yb2, "TempleStone")
    # the pediment's floor (the horizontal cornice already covers it)
# the two roof slopes (tiled, dark)
for side in (-1, 1):
    pts = [(side * rx, y_front - 0.6, zr), (0, y_front - 0.6, ridge + 0.55), (0, y_back + 0.6, ridge + 0.55),
           (side * rx, y_back + 0.6, zr)]
    roof.face(pts if side < 0 else pts[::-1], "TempleDark")
roof.finish(bevel=0.02)

# ---------------------------------------------------------------- cella ---
cella = Builder("Cella")
z0 = STYLO_Z
# front wall with the door
cella.box(-CELLA_X, -DOOR_W / 2, CELLA_Y0, CELLA_Y0 + WALL_T, z0, CELLA_TOP, "TempleStone")
cella.box(DOOR_W / 2, CELLA_X, CELLA_Y0, CELLA_Y0 + WALL_T, z0, CELLA_TOP, "TempleStone")
cella.box(-DOOR_W / 2, DOOR_W / 2, CELLA_Y0, CELLA_Y0 + WALL_T, z0 + DOOR_H, CELLA_TOP, "TempleStone")
# door frame: proud jambs and a lintel
for sx in (-1, 1):
    jx0 = sx * DOOR_W / 2
    jx1 = sx * (DOOR_W / 2 + 0.7)
    cella.box(min(jx0, jx1), max(jx0, jx1), CELLA_Y0 - 0.25, CELLA_Y0 + 0.01, z0, z0 + DOOR_H + 0.7, "TempleStone")
cella.box(-DOOR_W / 2 - 0.7, DOOR_W / 2 + 0.7, CELLA_Y0 - 0.25, CELLA_Y0 + 0.01, z0 + DOOR_H, z0 + DOOR_H + 0.7,
          "TempleStone")
cella.box(-DOOR_W / 2 - 1.0, DOOR_W / 2 + 1.0, CELLA_Y0 - 0.4, CELLA_Y0 + 0.01, z0 + DOOR_H + 0.7,
          z0 + DOOR_H + 1.1, "TempleStone")
# side walls
cella.box(-CELLA_X, -CELLA_X + WALL_T, CELLA_Y0 + WALL_T, CELLA_Y1 - WALL_T, z0, CELLA_TOP, "TempleStone")
cella.box(CELLA_X - WALL_T, CELLA_X, CELLA_Y0 + WALL_T, CELLA_Y1 - WALL_T, z0, CELLA_TOP, "TempleStone")
# back wall: solid below the clerestory, openings with piers, solid band above
by0, by1 = CELLA_Y1 - WALL_T, CELLA_Y1
cella.box(-CELLA_X, CELLA_X, by0, by1, z0, CLER_Z[0], "TempleStone")
cella.box(-CELLA_X, CELLA_X, by0, by1, CLER_Z[1], CELLA_TOP, "TempleStone")
inner = CELLA_X - WALL_T
pier = CLER_PIER
open_w = (2 * inner - (CLER_OPENINGS + 1) * pier) / CLER_OPENINGS
x = -inner
for i in range(CLER_OPENINGS + 1):
    px0 = x if i > 0 else -CELLA_X
    px1 = x + pier
    cella.box(px0, px1 if i < CLER_OPENINGS else CELLA_X, by0, by1, CLER_Z[0], CLER_Z[1], "TempleStone")
    x += pier + open_w
# sill and lintel mouldings inside, so the openings read as windows
cella.box(-inner, inner, by0 - 0.3, by0 + 0.01, CLER_Z[0] - 0.35, CLER_Z[0], "TempleStone")
cella.box(-inner, inner, by0 - 0.3, by0 + 0.01, CLER_Z[1], CLER_Z[1] + 0.35, "TempleStone")
# a skirting course at the foot of the inner walls
cella.box(-inner, -inner + 0.25, CELLA_Y0 + WALL_T, by0, z0, z0 + 0.6, "TempleStone")
cella.box(inner - 0.25, inner, CELLA_Y0 + WALL_T, by0, z0, z0 + 0.6, "TempleStone")
cella.box(-inner, inner, by0 - 0.25, by0, z0, z0 + 0.6, "TempleStone")
cella.finish(bevel=0.04)

# ---------------------------------------------------------------- interior colonnade ---
inter = Builder("Interior")
IK = 1.35          # the interior order's size against the first, smaller temple's
lower_d0, lower_d1, lower_shaft = 1.45 * IK, 1.2 * IK, 7.8 * IK
upper_d0, upper_d1, upper_shaft = 1.05 * IK, 0.88 * IK, 4.4 * IK
row_x = 15.0
row_ys = [CELLA_Y0 + 4.5 + 5.5 * i for i in range(7)]     # stops short of the council's podium
lower_top = z0 + lower_shaft + (0.4 + 0.3) * IK
arch_w, arch_h = 0.85 * IK, 0.75 * IK
for x in (-row_x, row_x):
    for y in row_ys:
        column(inter, x, y, z0, lower_d0, lower_d1, lower_shaft, 0.4 * IK, 0.3 * IK, 1.55 * IK, flutes=16, rings=6)
    # architrave over the lower tier, with a gallery floor reaching back to the wall
    sx = 1 if x > 0 else -1
    inter.box(x - arch_w, x + arch_w, row_ys[0] - arch_w, row_ys[-1] + arch_w, lower_top, lower_top + arch_h,
              "TempleStone")
    gx0, gx1 = sorted((x + sx * arch_w, sx * (CELLA_X - WALL_T)))
    inter.box(gx0, gx1, row_ys[0] - arch_w, row_ys[-1] + arch_w, lower_top + arch_h * 0.6, lower_top + arch_h,
              "TempleStone")
    upper_z = lower_top + arch_h
    for y in row_ys:
        column(inter, x, y, upper_z, upper_d0, upper_d1, upper_shaft, 0.3 * IK, 0.22 * IK, 1.15 * IK, flutes=16, rings=4)
    upper_top = upper_z + upper_shaft + (0.3 + 0.22) * IK
    inter.box(x - 0.65 * IK, x + 0.65 * IK, row_ys[0] - 0.65 * IK, row_ys[-1] + 0.65 * IK, upper_top,
              upper_top + 0.55 * IK, "TempleStone")
inter.finish(bevel=0.02)

# ---------------------------------------------------------------- ceiling ---
ceil = Builder("Ceiling")
ceil.face([(-CELLA_X, CELLA_Y0, CEILING_Z), (-CELLA_X, CELLA_Y1, CEILING_Z), (CELLA_X, CELLA_Y1, CEILING_Z),
           (CELLA_X, CELLA_Y0, CEILING_Z)], "TempleDark")
# heavy beams across, so the ceiling has a shape when the flash catches it
for i in range(int((CELLA_Y1 - CELLA_Y0 - BEAM_STEP) / BEAM_STEP) + 1):
    yb = CELLA_Y0 + BEAM_STEP * 0.75 + i * BEAM_STEP
    ceil.box(-CELLA_X + WALL_T, CELLA_X - WALL_T, yb - BEAM_W / 2, yb + BEAM_W / 2, CEILING_Z - BEAM_D, CEILING_Z, "TempleDark",
             skip=("top",))
ceil.finish(bevel=0.02)

# ---------------------------------------------------------------- council ---
QUARTER = math.pi * COUNCIL_R / 2
DAIS_TOP = z0 + DAIS_RISE


def seat_point(side, d, off=0.0):
    """The point d metres along side `side` (-1 / +1) of the seats' line from the back centre, moved `off` metres
    outward (away from the council's middle), and the inward normal there."""
    cx, cy = COUNCIL_C
    if d <= QUARTER:
        th = d / COUNCIL_R
        r = COUNCIL_R + off
        return (cx + side * r * math.sin(th), cy + r * math.cos(th)), (-side * math.sin(th), -math.cos(th))
    return (cx + side * (COUNCIL_R + off), cy - (d - QUARTER)), (-side, 0.0)


def face_toward(b, pts, direction, mat, uvs=None):
    """Adds a face, flipped if needed so its normal points along `direction`."""
    a, b1, c = Vector(pts[0]), Vector(pts[1]), Vector(pts[2])
    if (b1 - a).cross(c - a).dot(Vector(direction)) < 0:
        pts = pts[::-1]
        uvs = uvs[::-1] if uvs else uvs
    return b.face(pts, mat, uvs=uvs)


throne_half = HADES_PLINTH[0] / 2
widths = {s: [r * SEAT_H for (_, r) in gods] for s, gods in COUNCIL.items()}
side_len = max(throne_half + sum(w) + (len(w) + 0.5) * GAP for w in widths.values())
seats = []          # (name, side, d centre, width, top)
segments = []       # (side, d0, d1, top)
d_lo = throne_half + GAP + 1.7
d_hi = side_len - GAP - 1.7
for side, gods in COUNCIL.items():
    w = widths[side]
    gap = (side_len - throne_half - sum(w)) / (len(w) + 0.5)
    d = throne_half + gap
    bounds = [throne_half]
    for i, (name, _) in enumerate(gods):
        dc = d + w[i] / 2
        t = min(1.0, max(0.0, (dc - d_lo) / (d_hi - d_lo)))
        top = PLINTH_TOP[0] + (PLINTH_TOP[1] - PLINTH_TOP[0]) * t
        seats.append((name, side, dc, w[i], top))
        d += w[i] + gap
        bounds.append(d - gap / 2 if i < len(gods) - 1 else side_len)
    for i in range(len(gods)):
        segments.append((side, bounds[i], bounds[i + 1], seats[-len(gods) + i][4]))

council = Builder("Council")


def podium_segment(side, d0, d1, top):
    """One god's block of the podium: stone, a key band under a moulded cap. 1 cm short at each end so neighbours
    don't share faces."""
    d0, d1 = d0 + 0.01, d1 - 0.01
    n = max(2, int(math.ceil((d1 - d0) / 0.4)))
    ds = [d0 + (d1 - d0) * k / n for k in range(n + 1)]
    zb, zband, zcap, zt = DAIS_TOP, DAIS_TOP + top - CAP_H - BAND_H, DAIS_TOP + top - CAP_H, DAIS_TOP + top
    for (half, z_lo, z_hi, banded) in ((PLINTH_D / 2, zb, zcap, True), (PLINTH_D / 2 + CAP_OUT, zcap, zt, False)):
        inner = [seat_point(side, d, -half) for d in ds]
        outer = [seat_point(side, d, half) for d in ds]
        run = 0.0
        for k in range(n):
            (pi0, nrm), (pi1, _) = inner[k], inner[k + 1]
            (po0, _), (po1, _) = outer[k], outer[k + 1]
            seg = math.dist(pi0, pi1)
            # front (toward the middle of the council), with the key band under the cap
            if banded:
                face_toward(council, [(pi0[0], pi0[1], z_lo), (pi1[0], pi1[1], z_lo), (pi1[0], pi1[1], zband),
                                      (pi0[0], pi0[1], zband)], (nrm[0], nrm[1], 0), "TempleStone")
                u0, u1 = run / (BAND_H * 6), (run + seg) / (BAND_H * 6)
                face_toward(council, [(pi0[0], pi0[1], zband), (pi1[0], pi1[1], zband), (pi1[0], pi1[1], z_hi),
                                      (pi0[0], pi0[1], z_hi)], (nrm[0], nrm[1], 0), "TempleTrim",
                            uvs=[(u0, 0), (u1, 0), (u1, 1), (u0, 1)])
            else:
                face_toward(council, [(pi0[0], pi0[1], z_lo), (pi1[0], pi1[1], z_lo), (pi1[0], pi1[1], z_hi),
                                      (pi0[0], pi0[1], z_hi)], (nrm[0], nrm[1], 0), "TempleStone")
            run += seg
            face_toward(council, [(po0[0], po0[1], z_lo), (po1[0], po1[1], z_lo), (po1[0], po1[1], z_hi),
                                  (po0[0], po0[1], z_hi)], (-nrm[0], -nrm[1], 0), "TempleStone")
            face_toward(council, [(pi0[0], pi0[1], z_hi), (pi1[0], pi1[1], z_hi), (po1[0], po1[1], z_hi),
                                  (po0[0], po0[1], z_hi)], (0, 0, 1), "TempleStone")
            face_toward(council, [(pi0[0], pi0[1], z_lo), (pi1[0], pi1[1], z_lo), (po1[0], po1[1], z_lo),
                                  (po0[0], po0[1], z_lo)], (0, 0, -1), "TempleStone")
        # end caps
        for idx, sgn in ((0, -1), (n, 1)):
            (pi, _), (po, _) = inner[idx], outer[idx]
            pa = seat_point(side, ds[idx] + 0.05 * sgn, 0)[0]      # a step along the line, out of this end
            pb = seat_point(side, ds[idx], 0)[0]
            face_toward(council, [(pi[0], pi[1], z_lo), (po[0], po[1], z_lo), (po[0], po[1], z_hi),
                                  (pi[0], pi[1], z_hi)], (pa[0] - pb[0], pa[1] - pb[1], 0), "TempleStone")


for (side, d0, d1, top) in segments:
    podium_segment(side, d0, d1, top)

# Hades' plinth at the back centre, its cap and band like the podium's, and a stair up its front
hx, hy = COUNCIL_C[0], COUNCIL_C[1] + COUNCIL_R
pw, pd, ph = HADES_PLINTH
py0, py1 = hy - pd / 2, hy + pd / 2
council.box(hx - pw / 2, hx + pw / 2, py0, py1, DAIS_TOP, DAIS_TOP + ph - CAP_H - BAND_H, "TempleStone", skip=("bottom",))
council.box(hx - pw / 2, hx + pw / 2, py0 + 0.001, py1, DAIS_TOP + ph - CAP_H - BAND_H, DAIS_TOP + ph - CAP_H,
            "TempleStone", skip=("bottom", "top", "front"))
council.face([(hx - pw / 2, py0, DAIS_TOP + ph - CAP_H - BAND_H), (hx + pw / 2, py0, DAIS_TOP + ph - CAP_H - BAND_H),
              (hx + pw / 2, py0, DAIS_TOP + ph - CAP_H), (hx - pw / 2, py0, DAIS_TOP + ph - CAP_H)], "TempleTrim",
             uvs=[(0, 0), (pw / (BAND_H * 6), 0), (pw / (BAND_H * 6), 1), (0, 1)])
council.box(hx - pw / 2 - CAP_OUT, hx + pw / 2 + CAP_OUT, py0 - CAP_OUT, py1, DAIS_TOP + ph - CAP_H, DAIS_TOP + ph,
            "TempleStone")
steps = int(math.ceil(ph / STAIR_RISE))
rise = ph / steps
for k in range(steps):
    yy0 = py0 - CAP_OUT - (steps - k) * STAIR_TREAD
    council.box(-THRONE_STAIR_W / 2, THRONE_STAIR_W / 2, yy0, py0 - CAP_OUT + 0.01, DAIS_TOP + k * rise, DAIS_TOP + (k + 1) * rise,
                "TempleStone", skip=("bottom", "back"))
# cheek walls either side of the stair, sloping with it
stair_front = py0 - CAP_OUT - steps * STAIR_TREAD
for sx in (-1, 1):
    xa, xb = sorted((sx * THRONE_STAIR_W / 2, sx * (THRONE_STAIR_W / 2 + 0.7)))
    prof = [(stair_front - 0.2, DAIS_TOP), (py0 - CAP_OUT + 0.01, DAIS_TOP), (py0 - CAP_OUT + 0.01, DAIS_TOP + ph + 0.35),
            (stair_front - 0.2, DAIS_TOP + 0.55)]
    for xx, dirx in ((xa, -1), (xb, 1)):
        face_toward(council, [(xx, y, z) for (y, z) in prof], (dirx, 0, 0), "TempleStone")
    for k in range(4):
        (ya, za_), (yb, zb_) = prof[k], prof[(k + 1) % 4]
        mid = ((ya + yb) / 2, (za_ + zb_) / 2)
        cy_, cz_ = sum(p[0] for p in prof) / 4, sum(p[1] for p in prof) / 4
        face_toward(council, [(xa, ya, za_), (xb, ya, za_), (xb, yb, zb_), (xa, yb, zb_)],
                    (0, mid[0] - cy_, mid[1] - cz_), "TempleStone")
council.finish(bevel=0.03, smooth_angle=40)

# ---------------------------------------------------------------- dais under the council ---
# One low step under the whole U, so the podium stands on its own floor: a half disc toward the back wall and
# straight sides forward to the podium's ends.
dais = Builder("Dais")
cx, cy = COUNCIL_C
r = COUNCIL_R + PLINTH_D / 2 + CAP_OUT + 0.3
front = cy - (side_len - QUARTER) - 0.6
seg = 64
zb, zt = z0, DAIS_TOP
arc = [(cx + r * math.cos(math.pi * k / seg), cy + r * math.sin(math.pi * k / seg)) for k in range(seg + 1)]
outline = [(cx + r, front)] + arc + [(cx - r, front)]
centre = (cx, cy, zt)
for k in range(seg):
    a, b2 = arc[k], arc[k + 1]
    dais.face([centre, (a[0], a[1], zt), (b2[0], b2[1], zt)], "TempleFloor")
dais.face([(cx - r, front, zt), (cx + r, front, zt), (cx + r, cy, zt), (cx - r, cy, zt)], "TempleFloor")
length = 0.0
for k in range(len(outline) - 1):
    a, b2 = outline[k], outline[k + 1]
    dl = math.dist(a, b2)
    u0, u1 = length / (DAIS_RISE * 6), (length + dl) / (DAIS_RISE * 6)
    dais.face([(a[0], a[1], zb), (b2[0], b2[1], zb), (b2[0], b2[1], zt), (a[0], a[1], zt)], "TempleTrim",
              uvs=[(u0, 0), (u1, 0), (u1, 1), (u0, 1)])
    length += dl
dais.face([(cx - r, front, zb), (cx + r, front, zb), (cx + r, front, zt), (cx - r, front, zt)], "TempleTrim",
          uvs=[(0, 0), (2 * r / (DAIS_RISE * 6), 0), (2 * r / (DAIS_RISE * 6), 1), (0, 1)])
dais.finish(bevel=0, smooth_angle=50)

# ---------------------------------------------------------------- seats for Unity ---
if layout_path:
    os.makedirs(os.path.dirname(layout_path), exist_ok=True)
    with open(layout_path, "w") as f:
        f.write("# name, x, y, z (top of its podium, metres, Blender axes), facing x, facing y, width\n")
        f.write("Hades,%.4f,%.4f,%.4f,0,-1,%.4f\n" % (hx, hy, DAIS_TOP + ph, pw))
        for (name, side, dc, w, top) in seats:
            (p, nrm) = seat_point(side, dc)
            f.write("%s,%.4f,%.4f,%.4f,%.4f,%.4f,%.4f\n" % (name, p[0], p[1], DAIS_TOP + top, nrm[0], nrm[1], w))
    print("wrote", layout_path)
print("council: side length %.2f, front of the podium at y %.2f" % (side_len, cy - (side_len - QUARTER)))

# ---------------------------------------------------------------- sky behind the clerestory ---
sky = Builder("Sky")
sy = CELLA_Y1 + 0.4
sky.face([(-CELLA_X, sy, CLER_Z[0] - 1), (CELLA_X, sy, CLER_Z[0] - 1), (CELLA_X, sy, CLER_Z[1] + 1),
          (-CELLA_X, sy, CLER_Z[1] + 1)], "TempleSky",
         uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
sky.finish(bevel=0)

# ---------------------------------------------------------------- preview ---
def preview(directory):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 24
    cam_data.clip_end = 1000
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    views = {"outside": ((14, -42, 5), (0, 20, 8)), "door": ((0, 4, 3.2), (0, 40, 4)),
             "cella": ((0, 22, 5.5), (0, 50, 6)), "aerial": ((-70, -50, 60), (0, 35, 5))}
    for name, (eye, target) in views.items():
        cam.location = eye
        d = Vector(target) - Vector(eye)
        cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = directory + "/temple_" + name + ".png"
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


if preview_dir:
    preview(preview_dir)

# ---------------------------------------------------------------- export ---
for o in bpy.data.objects:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out_path, use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE',
                         use_mesh_modifiers=True, bake_space_transform=True, axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL')
print("wrote", out_path)
for o in bpy.data.objects:
    print(o.name, len(o.data.polygons), "faces")
