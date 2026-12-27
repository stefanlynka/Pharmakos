"""Elysium: the heroes' meadow, short grass in a gold evening light that comes from nowhere, daisies, and round the arena a
victor's wreath of laurel, laid as if the whole field were the prize. The one kind place below. Back edge: white poplars, the
tree Heracles brought back, on a low marble step."""
from launchkit import *  # noqa

NAME = 'Elysium'


def paint(preview=False):
    b = Board(NAME, 351)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Elysium_MeadowTile', size=13.0, mean=0.125, tint=C(0.98, 1.0, 1.0), calm=0.5, relief=0.1)
    b.alb = desaturate(b.alb, 0.34)
    # the wreath: two branches from the near side, meeting on the far side
    d, s, L = ring_ds(X, Y, 4.6)
    base, vein = Layer(g), Layer(g)
    P = ring_path(off=4.6, step=0.05)
    seg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    total = seg[-1] + 0.05
    start = 27.0                                                      # the bottom middle
    order = []
    for k in range(int(total / 2 / 0.78)):
        order += [(start + k * 0.78, 1, k), (start - k * 0.78, -1, k)]
    berries = Layer(g)
    for q, dr, k in order[::-1]:
        q = q % total
        i = min(int(np.searchsorted(seg, q)), len(P) - 6)
        t = P[(i + 5) % len(P)] - P[i - 5]
        an = math.atan2(t[1], t[0]) + (0 if dr > 0 else math.pi)
        for sd in (-1, 0, 1):
            a = an + sd * rng.uniform(0.45, 0.8) + rng.normal(0, 0.08)
            ln = rng.uniform(2.0, 2.7)
            x, y = P[i, 0] + math.cos(an + 1.57) * sd * 0.18, P[i, 1] + math.sin(an + 1.57) * sd * 0.18
            leaf(vein, x, y, ln, a, 0.19, 0, 0)
            leaf(base, x, y, ln, a, 0.19, 0, int(rng.uniform(125, 255)))
            vein.line([(x, y), (x + math.cos(a) * ln * 0.93, y + math.sin(a) * ln * 0.93)], 0.07)
            # each leaf's lower half is in shade
            nx, ny = -math.sin(a), math.cos(a)
            sg = -1 if ny > 0 else 1
            vein.poly([(x, y), (x + math.cos(a) * ln * 0.5 + nx * sg * ln * 0.18, y + math.sin(a) * ln * 0.5 + ny * sg * ln * 0.18), (x + math.cos(a) * ln, y + math.sin(a) * ln)], 95)
        if k % 5 == 2:
            for _ in range(3):
                berries.ellipse(P[i, 0] + rng.normal(0, 0.5), P[i, 1] + rng.normal(0, 0.5), 0.24, 0.24, int(rng.uniform(150, 255)), n=12)
    lm, vm = base.read(), vein.read()
    m = smoothstep(0.1, 0.35, lm)
    col = lerp(C(0.045, 0.06, 0.028), C(0.24, 0.27, 0.12), lm) * (0.8 + 0.4 * n.fbm(X, Y, 1.0, 3, offset=91))[..., None]
    col = lerp(col, col * 0.45, vm)
    b.put(m, col, height=(blurf(lm, 0.12, g) * 0.35 * m).astype(F32), shadow=0.7, blur=0.35)
    bm = berries.read()
    b.put(smoothstep(0.2, 0.5, bm), C(0.05, 0.03, 0.045) * (0.6 + bm)[..., None], height=0.3, shadow=0.5, blur=0.12)
    # drifts of daisies in the margins
    fl, ye = Layer(g), Layer(g)
    pts = dense_points(rng, 2600, (-60, 60, -18, 36))
    px = ((pts[:, 0] + 68) * g.ppu).astype(int).clip(0, g.w - 1)
    py = ((44 - pts[:, 1]) * g.ppu).astype(int).clip(0, g.h - 1)
    dn = n.fbm(X, Y, 5, 3, offset=92)[py, px]
    ok = (b.ad[py, px] > 7.6) & (rng.random(len(pts)) < smoothstep(0.5, 0.68, dn))
    for x, y in pts[ok]:
        r = rng.uniform(0.2, 0.34)
        for k in range(8):
            a = k * math.pi / 4
            fl.ellipse(x + math.cos(a) * r * 0.62, y + math.sin(a) * r * 0.62, r * 0.45, r * 0.18, int(rng.uniform(170, 255)), a, n=8)
        ye.ellipse(x, y, r * 0.3, r * 0.3, 255, n=8)
    fm = fl.read()
    b.put(smoothstep(0.1, 0.4, fm), C(0.35, 0.34, 0.29) * (0.4 + 0.6 * fm)[..., None], height=0.04, shadow=0.45, blur=0.12)
    b.alb = lerp(b.alb, C(0.3, 0.2, 0.05), ye.read() * 0.8)
    b.foot(34.2, 0.35)
    b.lanes('Elysium_MeadowTile', size=13.0, mean=0.14, tint=C(1.0, 1.0, 1.02), calm=0.68)
    b.lalb = desaturate(b.lalb, 0.38)
    b.save(preview, side=(34.0, 66.0))
    back_edge()


def back_edge():
    import bekit as bk
    e = Edge(NAME, 353)
    mar = e.mat('Marble', 6.0)
    ty, th = bk.steps(e.be, mar, -75, 75, 34.0, 2, 0.45, 0.7)
    e.be.box(mar, -75, 75, ty - 0.01, 36.4, 0, th, sides=False)
    e.skin(mar, 'Judges_StoneTile', 0.3, size=6.0, tint=C(1.08, 1.0, 0.84), fall=3.0, glow=0.35, floor=0.3)
    e.face('Meadow', 'Elysium_MeadowTile', 38.2, 0.14, tint=C(1.0, 1.0, 0.72), top=14.0, size=8.0, lean=0.6, bulk=1.8, disp=0.3, fall=4.5, glow=0.4, floor=0.05)
    t = e.mat('Poplar', 16.0)
    x = -70.0
    i = 0
    while x < 72:
        r = e.rng.uniform(0.75, 1.35)
        wob = lambda q, h, s_=i * 7.0: 0.93 + 0.14 * e.n.value(np.array([[math.cos(q) + s_]], F32), np.array([[math.sin(q) + h * 0.12 + s_]], F32), 1.0, 63)[0, 0]
        e.be.lathe(t, x, 37.4 + e.rng.uniform(-0.3, 1.2), [(0.0, r * 1.4), (0.4, r * 1.12), (1.2, r), (16.0, r * 0.85)], segments=18, cap=False, wobble=wob)
        x += e.rng.uniform(4.5, 10.0)
        i += 1
    e.skin(t, 'Birch_BarkTile', 0.4, size=4.0, tint=C(1.05, 1.0, 0.84), fall=3.6, glow=0.25, floor=0.035, relief=0.08)
    e.save()
