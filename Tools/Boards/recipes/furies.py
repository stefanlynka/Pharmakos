"""The Furies: Alecto, Megaera and Tisiphone, who punish broken faith. The earth is dried blood, cracked into plates, and three
scourges lie round the arena, one for each sister, barbed along their whole length. Back edge: their grove, a wall of thorns."""
from launchkit import *  # noqa

NAME = 'Furies'


def paint(preview=False):
    b = Board(NAME, 331)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Furies_ClayTile', size=13.0, mean=0.1, tint=C(0.95, 0.92, 0.92), calm=0.55, relief=0.16)
    b.alb = desaturate(b.alb, 0.28)
    wet = smoothstep(0.52, 0.72, n.fbm(X, Y, 7.0, 5, offset=71)) * smoothstep(1.0, 7.0, b.ad)
    b.alb = lerp(b.alb, b.alb * C(0.8, 0.36, 0.38), wet * 0.7)
    whips = [
        [(-34, 33), (-40, 28), (-38.5, 18), (-36, 8), (-39.5, -1), (-35, -7), (-26, -7.5), (-17, -5.5), (-12, -8), (-14.5, -11)],
        [(47, -16), (41, -10), (31, -7.5), (22, -9), (13, -5.6), (10.5, -9.0), (14.5, -11.5)],
        [(20, 31.5), (30, 28.5), (37, 25), (37.5, 15), (35.5, 7), (40.5, 1), (46.5, 4.5), (45, 11), (41.5, 9)],
    ]
    body = np.zeros(X.shape, F32)
    dome = np.zeros(X.shape, F32)
    braid = np.zeros(X.shape, F32)
    barbs = Layer(g)
    grips = Layer(g)
    for wp in whips:
        P = smooth_path(wp)
        d, s, L = along(g, P, reach=3.0)
        w = 0.62 * (1 - 0.78 * smoothstep(0.1, 1.0, s / L))
        a = np.abs(d) / w
        m = smoothstep(1.06, 0.9, a)
        body = np.maximum(body, m)
        dome = np.maximum(dome, np.sqrt(np.clip(1 - a * a, 0, 1)) * m * w)
        braid = np.where(m > 0.01, 0.55 + 0.45 * np.cos((s / 0.55 + np.abs(d) / w * 0.6) * 2 * math.pi), braid)
        seg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
        q = 7.0
        while q < L - 0.5:
            i = int(np.searchsorted(seg, q))
            t = P[min(i + 4, len(P) - 1)] - P[max(i - 4, 0)]
            an = math.atan2(t[1], t[0])
            wq = 0.62 * (1 - 0.78 * q / L)
            for sd in (-1, 1):                                        # barbs, raked back
                aa = an + sd * (2.0 + rng.normal(0, 0.15))
                x0, y0 = P[i, 0] + math.cos(an + sd * 1.571) * wq * 0.6, P[i, 1] + math.sin(an + sd * 1.571) * wq * 0.6
                ln = (0.75 + 1.1 * wq) * rng.uniform(0.8, 1.2)
                nx, ny = -math.sin(aa) * 0.14, math.cos(aa) * 0.14
                barbs.poly([(x0 + nx, y0 + ny), (x0 + math.cos(aa) * ln, y0 + math.sin(aa) * ln), (x0 - nx, y0 - ny)])
            q += 1.7
        i = int(np.searchsorted(seg, 5.0))
        grips.line([tuple(p) for p in P[:i:3]], 1.5)
    bm = barbs.read()
    b.put(bm, lerp(C(0.1, 0.075, 0.055), C(0.33, 0.27, 0.2), n.fbm(X, Y, 0.5, 3, offset=72)), height=0.3, shadow=0.7, blur=0.2)
    leather = lerp(C(0.018, 0.012, 0.012), C(0.12, 0.06, 0.05), braid * np.clip(dome * 2.4, 0, 1))
    b.put(body, leather, height=(dome * 0.8).astype(F32), shadow=0.85, blur=0.4)
    gm = grips.read()
    bronze = lerp(C(0.07, 0.045, 0.025), C(0.24, 0.16, 0.08), np.clip(blurf(gm, 0.25, g) * 1.5 - 0.4, 0, 1))
    b.put(gm, bronze * (0.75 + 0.4 * np.cos(X * 5 + Y * 5))[..., None], height=(np.clip(blurf(gm, 0.2, g) * 1.4, 0, 1) * gm * 0.7).astype(F32), shadow=0.8, blur=0.4)
    b.foot(34.6)
    b.lanes('Furies_ClayTile', size=13.0, mean=0.115, tint=C(0.94, 0.98, 0.98), calm=0.68)
    b.lalb = desaturate(b.lalb, 0.42)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 333)
    e.face('Thorns', 'Thorn_Tile', 35.6, 0.15, tint=C(1.25, 0.72, 0.7), top=14.0, size=6.0, lean=0.2, bulk=2.6, bulk_scale=4.0, disp=1.0, foot_wave=2.0, fall=4.5,
           glow=0.7, floor=0.05)
    m = e.mat('Cane', 9.0)
    for _ in range(170):                                          # long canes arching out, with thorns
        x = e.rng.uniform(-68, 68)
        y = 34.9 + e.rng.uniform(-0.4, 1.0) + (0.9 if not clear_of_enemy(x) else 0)
        h, sw = 0.0, 0.0
        lean = e.rng.normal(0, 0.55)
        for k in range(6):
            dh = e.rng.uniform(0.6, 1.1)
            dx = lean * dh + k * 0.12 * np.sign(lean)
            e.be.strand(m, x, y, h, h + dh, 0.17 - k * 0.02, sway=dx)
            e.be.strand(m, x + dx * 0.5, y - 0.02, h + dh * 0.5, h + dh * 0.5 + 0.12, 0.1, sway=e.rng.choice([-0.5, 0.5]))
            x += dx
            h += dh
    e.skin(m, (C(0.1, 0.045, 0.04), C(0.26, 0.12, 0.1)), 0.15, fall=5.5, glow=0.6, floor=0.06)
    e.save()
