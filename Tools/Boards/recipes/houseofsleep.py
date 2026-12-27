"""The House of Sleep: no doors, so that no hinge can creak, and nothing hard to tread on. The floor is one great indigo
cloth in soft folds, its border worked in dull silver: poppy heads, and stars. Fallen poppy petals. Back edge: curtains, and
more curtains behind them."""
from launchkit import *  # noqa

NAME = 'HouseOfSleep'


def paint(preview=False):
    b = Board(NAME, 341)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('HouseOfSleep_ClothTile', size=20.0, mean=0.1, tint=C(0.98, 0.94, 1.08), calm=0.6, relief=0.05, rolls=0.2)
    b.alb = desaturate(b.alb, 0.2)
    # big folds pushed up round the arena
    wx, wy = n.warp(X, Y, 11.0, 4.5, offset=80)
    d = arena_dist(wx, wy)
    fold = np.sin(d * 2 * math.pi / 5.2 + (n.fbm(X, Y, 18, 3, offset=81) - 0.5) * 9)
    amp = smoothstep(6.0, 16.0, b.ad) * (0.4 + 0.8 * n.fbm(X, Y, 10, 3, offset=82))
    b.alb = b.alb * (1 + fold * amp * 0.6)[..., None]
    b.hgt = (b.hgt + fold * amp * 0.35).astype(F32)
    # the border, embroidered: a band with poppy capsules and stars between two cords
    ring = 4.9
    dd, s, L = ring_ds(X, Y, ring)
    dd = dd + (n.fbm(X, Y, 9, 2, offset=83) - 0.5) * 0.5
    cnt = round(L / 5.6)
    P = L / cnt
    a = (s / P) % 1.0 * P - P / 2
    pod = np.zeros(X.shape, F32)
    pod = np.maximum(pod, smoothstep(1.03, 0.94, np.hypot(a / 0.82, (dd - 0.25) / 0.95)))                                # the capsule
    pod = np.maximum(pod, smoothstep(0.1, 0.04, np.abs(np.abs(a) - 0.0)) * (dd < -0.6) * (dd > -2.0))                      # its stem
    crown = (np.abs(dd - 1.42 - 0.18 * np.cos(a * 9)) < 0.17) & (np.abs(a) < 0.85)
    pod = np.maximum(pod, crown.astype(F32))
    ribs = 0.6 + 0.4 * np.cos(np.arcsin(np.clip(a / 0.82, -1, 1)) * 9)
    b2 = np.abs(a) - P / 2                                                       # the star, halfway between
    r = np.hypot(b2, dd)
    th = np.arctan2(dd, b2)
    star = smoothstep(0.06, -0.06, r - (0.42 + 0.62 * np.abs(np.cos(th * 4)) ** 5))
    cords = np.maximum(1 - smoothstep(0.08, 0.16, np.abs(dd - 2.35)), 1 - smoothstep(0.08, 0.16, np.abs(dd + 2.35)))
    thread = 0.7 + 0.3 * np.sin((X * 0.8 + Y) * 2 * math.pi / 0.17)
    silver = lerp(C(0.24, 0.26, 0.32), C(0.46, 0.49, 0.56), n.fbm(X, Y, 0.7, 3, offset=84)) * thread[..., None]
    w = b.inlay(np.maximum(np.maximum(pod * ribs, star), cords * 0.9), silver, sink=-0.04, wear=0.45)
    # petals
    pt = Layer(g)
    for x, y in scatter_points(rng, 85, (-54, 54, -15, 33), margin_keep(1.0), 1.4):
        a0 = rng.uniform(0, 6.28)
        v = int(rng.uniform(110, 255))
        r0 = rng.uniform(0.32, 0.58)
        pt.poly([(x + math.cos(a0 + t) * r0 * (1 + 0.12 * math.sin(t * 5)), y + math.sin(a0 + t) * r0 * (0.75 + 0.1 * math.cos(t * 4))) for t in np.linspace(0, 5.6, 16)], v)
    pm = pt.read()
    b.put(smoothstep(0.1, 0.3, pm), lerp(C(0.09, 0.008, 0.02), C(0.27, 0.035, 0.05), pm), height=0.05, shadow=0.6, blur=0.2)
    b.foot(34.8, 0.4)
    b.lanes('HouseOfSleep_ClothTile', size=20.0, mean=0.12, tint=C(0.98, 0.94, 1.04), calm=0.75)
    b.lalb = desaturate(b.lalb, 0.4)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 343)
    e.face('Far', 'Curtain_Tile', 39.0, 0.08, tint=C(0.8, 0.9, 1.2), top=14.0, size=9.0, lean=0.0, bulk=1.2, bulk_scale=5.0, disp=0.6, fall=4.0, glow=0.3, floor=0.04)
    c = e.mat('Curtain', 14.0)
    x = -76.0
    while x < 74:
        w = e.rng.uniform(11.0, 17.0)
        ph = e.rng.uniform(0, 6)
        # each hangs in deep folds and is drawn a little to one side
        e.be.relief(c, x, x + w, lambda q: 36.2, lambda q: 14.0,
                    lambda q, h, p=ph: 0.75 * math.sin(q * 2.0 + p + 0.35 * math.sin(h * 0.35 + p)) + 0.3 * math.sin(q * 4.3 + p * 2) + 0.05 * h, step=0.16, h_step=0.6, h0=0.05)
        x += w + e.rng.uniform(0.6, 2.4)
    e.skin(c, 'Curtain_Tile', 0.2, size=8.0, tint=C(0.8, 0.9, 1.25), fall=5.5, glow=0.65, floor=0.06, relief=0.05)
    e.save()
