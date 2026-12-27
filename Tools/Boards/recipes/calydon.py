"""Calydon: the harvest the boar got to first. Straw stubble, and through it one great ploughed scar where it charged round
the field, black earth thrown up on both sides, its prints in the bottom. Back edge: the wheat still standing, and the hole
the boar came through."""
from launchkit import *  # noqa

NAME = 'Calydon'
HOLE = -37.0


def paint(preview=False):
    b = Board(NAME, 271)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Calydon_StubbleTile', size=12.0, mean=0.14, tint=C(0.95, 1.02, 0.82), calm=0.5, relief=0.12)
    soil = b.surface('Colchis_SoilTile', 7.0, 0.075, C(1.0, 0.98, 0.9), offset=15, rot=(0.9, 2.6))
    worn = 0.12 + 0.4 * smoothstep(6.0, -2.0, b.ad)
    f = n.fbm(X, Y, 5.0, 4, offset=21)
    b.alb = lerp(b.alb, soil * 1.5, smoothstep(1 - worn - 0.12, 1 - worn + 0.12, f) * 0.6)

    # the charge: in through the wheat, round the arena, and out over the near edge
    P = smooth_path([(HOLE, 46), (HOLE - 1, 35), (-39, 25), (-37.5, 12), (-38.5, 0), (-33, -8.5), (-18, -9.5), (0, -7.0), (18, -8.6),
                     (32, -8.0), (38, 1), (37, 13), (40.5, 24), (52, 30), (70, 28)])
    d, s, L = along(g, P, reach=9.0)
    rough = (n.fbm(X, Y, 1.4, 4, offset=23) - 0.5)
    a = np.abs(d + (n.fbm(X, Y, 4.0, 3, offset=24) - 0.5) * 3.6)
    width = 0.7 + 0.75 * n.fbm(s * 0.2, np.zeros_like(s), 1.0, 3, offset=26)
    trench = 1 - smoothstep(1.3, 2.3, a / width + rough * 3.4)
    spoil = smoothstep(1.5, 2.4, a / width + rough * 2.0) * (1 - smoothstep(2.6, 5.2, a / width + rough * 6.5))
    drag = 0.6 + 0.4 * n.fbm(s * 0.25, d * 2.2, 1.0, 4, offset=25)
    b.alb = lerp(b.alb, soil * 0.95 * drag[..., None], trench * 0.9)
    b.alb = lerp(b.alb, soil * (1.1 + rough)[..., None], spoil * 0.85)
    b.hgt = (b.hgt - trench * 0.45 + spoil * (0.3 + rough * 0.6)).astype(F32)
    # tusk lines down both sides of it
    tusk = np.maximum(1 - smoothstep(0.08, 0.22, np.abs(d - 1.15 + rough * 0.5)), 1 - smoothstep(0.08, 0.22, np.abs(d + 1.2 + rough * 0.5)))
    tusk = tusk * smoothstep(0.42, 0.6, n.fbm(s * 0.35, d, 1.0, 3, offset=27))       # gouges, not rails
    b.shade(tusk * trench * 0.6)
    b.hgt = (b.hgt - tusk * trench * 0.2).astype(F32)
    pr = Layer(g)
    for i in range(20, len(P) - 20, 34):
        t = P[i + 5] - P[i - 5]
        an = math.atan2(t[1], t[0])
        side = 0.62 if (i // 34) % 2 else -0.62
        hoofprint(pr, P[i, 0] - math.sin(an) * side, P[i, 1] + math.cos(an) * side, 1.35, an)
    pm = blurf(pr.read(), 0.06, g)
    b.shade(pm * 0.65)
    b.hgt = (b.hgt - pm * 0.25).astype(F32)
    b.foot(34.8)
    b.lanes('Calydon_StubbleTile', size=12.0, mean=0.15, tint=C(0.95, 1.02, 0.88), calm=0.62)
    b.lalb = desaturate(b.lalb, 0.15)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 273)
    e.face('Wheat', 'Wheat_Tile', 35.4, 0.26, tint=C(1.0, 1.0, 0.72), top=14.0, size=6.5, lean=0.28, bulk=1.2, bulk_scale=5.0, disp=0.7,
           foot_wave=1.2, recesses=[(HOLE, 0.0, 4.4, 6.5, 6.0)], fall=5.5, glow=0.65)
    m = e.mat('Stalk', 8.0)
    for _ in range(460):
        x = e.rng.uniform(-68, 68)
        if abs(x - HOLE) < 4.0:
            continue
        y = 35.0 + e.rng.uniform(-0.7, 0.5) + (0.6 if not clear_of_enemy(x) else 0)
        e.be.strand(m, x, y, 0.0, e.rng.uniform(2.5, 6.0), e.rng.uniform(0.07, 0.13), sway=e.rng.normal(0.0, 0.5))
    e.skin(m, (C(0.24, 0.2, 0.09), C(0.45, 0.38, 0.18)), 0.27, fall=6.0, glow=0.55)
    e.save()
