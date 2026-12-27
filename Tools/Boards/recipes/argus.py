"""Argus Panoptes (boss): Hera's watchman, whose hundred eyes she set in the peacock's tail. A floor of dark teal mosaic,
and round the arena a ring of peacock eyes that never close, every one turned on the fight; more of them, smaller, go off
into the dark. Back edge: Hera's precinct wall, with an eye set in every bay."""
from launchkit import *  # noqa

NAME = 'Argus'


def eye(a, b, r):
    """A peacock eye at local (a, b), radius r: (colour, mask, iris mask). b points away from the arena."""
    e = np.hypot(a, b * 0.86) / r
    barb = 0.5 + 0.5 * np.cos(np.arctan2(a, b) * 26)
    col = np.broadcast_to(C(0.05, 0.12, 0.11), a.shape + (3,)).astype(F32)
    col = lerp(col, C(0.24, 0.2, 0.07), smoothstep(1.0, 0.93, e))                  # bronze rim
    col = lerp(col, C(0.06, 0.2, 0.15), smoothstep(0.8, 0.75, e))                    # green
    col = lerp(col, C(0.05, 0.22, 0.27), smoothstep(0.62, 0.58, e))                  # teal iris
    pupil = np.hypot(a, (b + 0.14 * r) * 0.9) / r
    col = lerp(col, C(0.012, 0.016, 0.05), smoothstep(0.42, 0.34, pupil))
    fringe = (1 - smoothstep(1.0, 1.55, e)) * barb * (e > 1)
    return col, np.maximum(smoothstep(1.03, 0.98, e), fringe * 0.55).astype(F32), (smoothstep(0.62, 0.55, e) * smoothstep(0.34, 0.4, pupil)).astype(F32)


def paint(preview=False):
    b = Board(NAME, 221)
    g, n, X, Y = b.g, b.n, b.X, b.Y
    b.floor('Argus_SlateTile', size=12.0, mean=0.1, tint=C(0.75, 1.0, 1.12), calm=0.55, relief=0.06, rolls=0.15)
    # tesserae: the eyes are drawn at each pebble's centre, so they are really made of stones
    f1, f2, cid, px, py = n.voronoi(X, Y, 0.36, 0.7)
    grout = 1 - smoothstep(0.02, 0.08, f2 - f1)
    iris = np.zeros(X.shape, F32)
    for off, per, r, k in ((5.4, 6.6, 2.5, 1.0), (11.6, 5.6, 1.55, 0.75), (17.0, 6.4, 1.3, 0.5)):
        d, s, L = ring_ds(px, py, off)
        cnt = round(L / per)
        per = L / cnt
        a = (s / per + (0.5 if off > 10 else 0.0)) % 1.0 * per - per / 2
        col, m, ir = eye(a, d, r)
        col = col * (0.6 + 0.36 * cid)[..., None] * (1 - grout * 0.55)[..., None]
        w = b.inlay(m * k, col, sink=0.0, wear=0.3)
        iris = np.maximum(iris, ir * k * w)
    # two thin courses of bronze pebbles tie the big ring together
    d, s, L = ring_ds(px, py, 5.4)
    band = np.maximum(1 - smoothstep(0.12, 0.3, np.abs(d - 3.6)), 1 - smoothstep(0.12, 0.3, np.abs(d + 3.5)))
    b.inlay(band * 0.8, C(0.2, 0.15, 0.07) * (0.7 + 0.6 * cid)[..., None], wear=0.5)
    b.hgt = (b.hgt - grout * 0.03 * smoothstep(1.0, 4.0, b.ad)).astype(F32)
    b.glow(C(0.012, 0.06, 0.07) * iris[..., None])
    b.smooth = b.smooth + 0.08
    b.foot(34.4)
    b.lanes('Argus_SlateTile', size=11.0, mean=0.125, tint=C(0.8, 1.0, 1.1), calm=0.68)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 223)
    from backedge import save_material
    wall = e.mat('Wall', 14.0)
    w = AshlarWall(wall, e.n, e.rng, tile('Judges_StoneTile.png') * C(0.55, 0.8, 0.9), 14.0, course=(1.1, 1.5), width=(2.6, 4.4), slant=0.05,
                   beds=0.05)
    w.mesh(e.be, 35.4, step=0.25, h_step=0.2)
    alb, hgt, em, sm = w.paint(top=4.5, glow=0.45, floor=0.08)
    c = w.canvas
    per = 9.0
    a = (c.X / per) % 1.0 * per - per / 2
    col, m, ir = eye(a, c.Y - 2.6, 1.7)
    fade = falloff(e.n, c.X, c.Y, top=6.0, glow=0.9, floor=0.1, side=(12.0, 62.0))[0]
    alb = lerp(alb, col * 0.7, m * 0.9)
    em = lerp(em, col * fade[..., None] * 1.2, m * 0.9)
    save_material(e.folder, wall, alb, hgt, sm, emission=em)
    e.save()
