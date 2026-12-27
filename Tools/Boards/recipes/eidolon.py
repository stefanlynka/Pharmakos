"""The Eidolon (boss): something wearing her face, so the floor is a mirror that lies. Still black water with rings
spreading out from the fight, as if it had just been touched, and thin mist over it. Back edge: pale veils hanging in the dark,
like a tomb's or a bride's."""
from launchkit import *  # noqa

NAME = 'Eidolon'


def paint(preview=False):
    b = Board(NAME, 251)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Eidolon_WaterTile', size=22.0, mean=0.08, tint=C(0.9, 1.0, 1.02), calm=0.8, relief=0.02, rolls=0.0, calm_edge=(12.0, 0.0))
    b.alb = desaturate(b.alb, 0.45)
    wx, wy = n.warp(X, Y, 9.0, 0.9, offset=60)
    d = arena_dist(wx, wy)
    # rings: closer together and stronger near the arena, dying away
    ph = 9.5 * np.log1p(np.clip(d, 0, None) / 4.2)
    crest = np.clip(np.cos(ph * 2 * math.pi / 2.35), 0, 1) ** 5 * smoothstep(0.8, 2.5, d) * (1 - smoothstep(14.0, 32.0, d))
    crest = crest * (0.35 + 0.9 * smoothstep(0.3, 0.7, n.fbm(X, Y, 7, 3, offset=3)))
    trough = np.clip(-np.cos(ph * 2 * math.pi / 2.35), 0, 1) ** 2 * smoothstep(0.8, 2.5, d) * (1 - smoothstep(12.0, 28.0, d))
    b.shade(trough * 0.45)
    b.alb = lerp(b.alb, C(0.2, 0.27, 0.33), crest * 0.8)
    b.hgt = (b.hgt + crest * 0.09).astype(F32)
    # mist lying on the water
    mist = smoothstep(0.48, 0.8, n.fbm(X * 0.6, Y * 1.3, 11, 5, offset=4)) * smoothstep(3.0, 12.0, b.ad)
    b.alb = lerp(b.alb, C(0.15, 0.18, 0.215), mist * 0.6)
    # petals she might have dropped, floating white
    pt = Layer(g)
    for x, y in scatter_points(rng, 34, (-54, 54, -14, 33), margin_keep(2.0), 2.2):
        a = rng.uniform(0, 6.28)
        pt.ellipse(x, y, rng.uniform(0.3, 0.45), rng.uniform(0.18, 0.26), int(rng.uniform(120, 255)), a, n=14)
    pm = pt.read()
    b.put(smoothstep(0.1, 0.35, pm), C(0.3, 0.32, 0.35) * (0.4 + 0.6 * pm)[..., None], height=0.03, shadow=0.5, blur=0.2)
    b.smooth = b.smooth + 0.2
    b.foot(35.0, 0.4)
    b.lanes('Eidolon_WaterTile', size=20.0, mean=0.12, tint=C(0.92, 1.0, 1.02), calm=0.85, relief=0.02, smooth=0.3)
    b.lalb = desaturate(b.lalb, 0.5)
    b.save(preview, side=(34.0, 64.0))
    back_edge()


def back_edge():
    e = Edge(NAME, 253)
    e.face('VeilFar', 'Curtain_Tile', 38.6, 0.12, tint=C(1.2, 1.1, 0.95), top=14.0, size=9.0, lean=0.02, bulk=1.4, bulk_scale=5.0, disp=0.6,
           foot_wave=1.0, fall=5.0, glow=0.35, floor=0.05)
    # nearer veils in strips, gaps of dark between them
    v = e.mat('Veil', 14.0)
    x = -72.0
    while x < 72:
        w = e.rng.uniform(4.0, 8.0)
        seed = e.rng.uniform(0, 50)
        h0 = e.rng.uniform(0.15, 0.9)
        e.be.relief(v, x, x + w, lambda q: 35.7 + 0.5 * math.sin(q * 0.3), lambda q: 14.0,
                    lambda q, h, s_=seed, x_=x, w_=w: 0.42 * math.sin((q + s_) * 2.6 + 0.25 * math.sin(h * 0.7)) + 0.25 * math.sin((q + s_) * 5.1) - 0.05 * h,
                    step=0.15, h_step=0.7, h0=h0)
        x += w + e.rng.uniform(1.5, 6.0)
    e.skin(v, 'Curtain_Tile', 0.3, size=7.0, tint=C(1.6, 1.25, 0.95), fall=6.0, glow=0.6, floor=0.08, relief=0.05)
    e.save()
