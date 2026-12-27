"""The Gorgons: Medusa's floor. The real ones, from Athens to Rome, set her head in the middle of a whirl of scales, light and
dark triangles spinning out until the eye can't hold them; here the fight stands where her face would be. Grey-green stone,
cracked and turned to dust in places. Back edge: a ruined colonnade, some columns broken off short, a rock face behind."""
from launchkit import *  # noqa

NAME = 'Gorgons'


def paint(preview=False):
    b = Board(NAME, 291)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Gorgons_StoneTile', size=13.0, mean=0.12, tint=C(0.9, 1.06, 0.95), calm=0.5, relief=0.06, rolls=0.15)
    d, s, L = ring_ds(X, Y, 0.0)
    N = 58
    dd = np.clip(d, 0, None)
    v = 11.0 * np.log1p(dd / 13.0)
    u = s / L * N + v * 0.5
    row = np.floor(v)
    fv = v - row
    tri = np.abs((u % 1.0) - 0.5) * 2                               # 0 at a scale's middle, 1 at its sides
    edge = (1 - fv) - tri
    m = smoothstep(-0.05, 0.05, edge)
    joint = 1 - smoothstep(0.02, 0.1, np.abs(edge))
    course = 1 - smoothstep(0.0, 0.06, np.minimum(fv, 1 - fv))
    on = smoothstep(1.2, 2.2, d) * (1 - smoothstep(26.0, 40.0, d))
    pale = b.surface('Gorgons_StoneTile', 6.0, 0.175, C(1.0, 1.06, 0.9), offset=17)
    dark = b.surface('Gorgons_StoneTile', 7.0, 0.05, C(0.75, 1.1, 1.0), offset=18)
    cid = n.cellhash(np.floor(u).astype(np.int64), row.astype(np.int64), 2)
    col = lerp(dark, pale, m) * (0.78 + 0.45 * cid)[..., None]
    col = lerp(col, C(0.02, 0.026, 0.022), np.maximum(joint, course) * 0.65)
    # broken away: bare crumbled stone shows through
    gone = smoothstep(0.6, 0.68, n.fbm(X, Y, 5.0, 5, offset=34) + 0.1 * smoothstep(10.0, 30.0, d))
    w = on * (1 - gone * 0.9)
    b.alb = lerp(b.alb, col, w)
    b.hgt = (b.hgt - np.maximum(joint, course) * w * 0.05 + m * w * 0.03 - gone * on * 0.12).astype(F32)
    crack = smoothstep(0.88, 0.95, n.ridged(X, Y, 6.0, 4, offset=35)) * smoothstep(-2.0, 4.0, d)
    b.alb = lerp(b.alb, C(0.012, 0.015, 0.013), crack * 0.8)
    b.hgt = (b.hgt - crack * 0.12).astype(F32)
    b.foot(34.4)
    b.lanes('Gorgons_StoneTile', size=12.0, mean=0.145, tint=C(0.92, 1.05, 0.94), calm=0.62)
    b.save(preview, side=(32.0, 64.0))
    back_edge()


def back_edge():
    e = Edge(NAME, 293)
    e.face('Rock', 'Caves_RockTile', 39.2, 0.13, tint=C(0.9, 1.1, 0.95), top=14.0, size=7.0, lean=0.25, bulk=2.2, disp=0.6, fall=3.5, glow=0.35, floor=0.05)
    col = e.mat('Column', 16.0)
    e.be.box(col, -75, 75, 34.6, 40.0, 0, 0.55)
    full = 16.0
    for i, x in enumerate((-66, -56, -46, -36, -26, -14.5, 14.5, 26, 36, 46, 56, 66)):
        broken = i in (1, 3, 8, 10)
        hh = {1: 3.4, 3: 1.7, 8: 2.4, 10: 4.2}.get(i, full)
        r = 1.35
        y = 36.6
        e.be.lathe(col, x, y, [(0.55, r * 1.25), (0.95, r * 1.25), (1.0, r * 1.02), (hh * 0.6 + 0.5, r * 0.98), (hh + 0.55, r * 0.93)], segments=24, flutes=16,
                   flute_depth=0.08, wobble=(lambda t, h, i_=i: 1 + (0.12 * math.sin(3 * t + i_) if h > 2.2 else 0)) if broken else None)
    for x, y, r, h in ((-41.5, 34.9, 1.3, 1.5), (-51.0, 34.6, 1.0, 1.0), (41.0, 34.9, 1.4, 1.5), (52.0, 34.7, 1.0, 1.1)):
        boulder(e.be, col, e.n, x, y, r, h, seed=x)
    e.skin(col, 'Gorgons_StoneTile', 0.25, size=4.5, tint=C(1.0, 1.05, 0.92), fall=5.0, glow=0.55, floor=0.08)
    e.save()
