"""The Asphodel Fields: where most of the dead go. Colourless grass and thousands of small white flowers, and across it the
trails worn by people walking nowhere, side by side, never meeting. Back edge: the field going on, tall pale stalks of
asphodel standing out of the dark."""
from launchkit import *  # noqa

NAME = 'Asphodel'


def paint(preview=False):
    b = Board(NAME, 311)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Asphodel_FieldTile', size=14.0, mean=0.155, tint=C(0.98, 1.0, 1.08), calm=0.6, relief=0.1)
    b.alb = desaturate(b.alb, 0.35)
    dust = b.surface('Underworld_AshTile', 9.0, 0.125, C(1.0, 1.02, 1.1), offset=16)
    trod = smoothstep(4.0, -2.0, b.ad) * 0.45
    # the trails, all going the same way
    t = np.zeros(X.shape, F32)
    part = np.exp(-(X / 34.0) ** 4)                             # they part round the fight and drift together again beyond it
    for i, (y0, y1) in enumerate(((3.0, -11.5), (7.5, -4.6), (13.0, 26.2), (19.5, 32.0))):
        yy = y0 + (y1 - y0) * part + (n.fbm(X, np.full_like(Y, y0 * 3.1), 15, 3, offset=40 + i) - 0.5) * 8.0
        a = np.abs(Y - yy) + (n.fbm(X, Y, 1.1, 4, offset=47) - 0.5) * 1.1
        t = np.maximum(t, (1 - smoothstep(0.5, 1.5, a)) * (0.45 + 0.4 * n.fbm(X, Y, 3, 3, offset=48)))
    t = t * smoothstep(0.5, 2.5, b.ad)
    b.alb = lerp(b.alb, dust, np.maximum(trod, t * 0.9))
    b.shade(np.clip(blurf(t, 0.25, g) * 1.6 - t, 0, 1) * 0.4)
    b.hgt = (b.hgt - t * 0.18).astype(F32)
    # the flowers: six white petals, thick beside the trails and never on them
    fl, hearts = Layer(g), Layer(g)
    pts = dense_points(rng, 5200, (-60, 60, -18, 38))
    px = ((pts[:, 0] + 68) * g.ppu).astype(int).clip(0, g.w - 1)
    py = ((44 - pts[:, 1]) * g.ppu).astype(int).clip(0, g.h - 1)
    dn = n.fbm(X, Y, 6, 3, offset=50)[py, px]
    ok = (t[py, px] < 0.05) & (b.ad[py, px] > 0.6) & (rng.random(len(pts)) < smoothstep(0.36, 0.6, dn) * 0.95 + 0.05)
    for x, y in pts[ok]:
        r = rng.uniform(0.2, 0.36)
        a0 = rng.uniform(0, 1)
        v = int(rng.uniform(130, 255))
        for k in range(6):
            a = a0 + k * math.pi / 3
            fl.ellipse(x + math.cos(a) * r * 0.62, y + math.sin(a) * r * 0.62, r * 0.55, r * 0.2, v, a, n=8)
        hearts.ellipse(x, y, r * 0.2, r * 0.2, 255, n=8)
    fm = fl.read()
    k = smoothstep(0.08, 0.35, fm)
    b.put(k, C(0.46, 0.45, 0.45) * (0.35 + 0.65 * fm)[..., None], height=0.05, shadow=0.55, blur=0.14)
    b.alb = lerp(b.alb, C(0.2, 0.13, 0.08), hearts.read() * 0.7)
    b.foot(34.8, 0.4)
    b.lanes('Asphodel_FieldTile', size=14.0, mean=0.165, tint=C(1.0, 1.0, 1.06), calm=0.75)
    b.lalb = desaturate(b.lalb, 0.4)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 313)
    e.face('Field', 'Asphodel_FieldTile', 35.8, 0.17, tint=C(0.95, 0.97, 1.08), top=14.0, size=8.0, lean=0.75, bulk=2.0, bulk_scale=8.0, disp=0.4, foot_wave=1.6,
           fall=4.0, glow=0.5, floor=0.05)
    st, fl = e.mat('Stalk', 8.0), e.mat('Flower', 8.0)
    for _ in range(150):
        x = e.rng.uniform(-66, 66)
        y = 35.0 + e.rng.uniform(-0.8, 1.6) + (0.9 if not clear_of_enemy(x) else 0)
        h = e.rng.uniform(2.2, 5.2)
        sw = e.rng.normal(0, 0.3)
        e.be.strand(st, x, y, 0.0, h, 0.09, sway=sw)
        for k in range(int(e.rng.integers(4, 9))):
            q = 1 - k * 0.075
            r = 0.13 + 0.05 * k * 0.5
            e.be.lathe(fl, x + sw * q + e.rng.normal(0, 0.12), y + e.rng.normal(0, 0.1), [(h * q - r, 0.02), (h * q, r), (h * q + r, 0.02)], segments=6, cap=False)
    e.skin(st, (C(0.16, 0.17, 0.14), C(0.28, 0.28, 0.24)), 0.2, fall=6.0, glow=0.5)
    e.skin(fl, (C(0.5, 0.49, 0.5), C(0.7, 0.68, 0.7)), 0.5, fall=7.0, glow=0.55, floor=0.12)
    e.save()
