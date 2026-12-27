"""Colchis: the Field of Ares, ploughed by the bronze bulls and sown with dragon's teeth. Dark furrows sweep round the arena
and along them the harvest is coming up: bronze spear points, breaking the soil in rows. Back edge: the sacred grove, black
oaks, and in front of them, spread on the ground, the Golden Fleece."""
from launchkit import *  # noqa

NAME = 'Colchis'
FLEECE = (41.5, 27.6)


def fleece(b, cx, cy, size, ang):
    """The ram's golden pelt, spread out on the ground: body, four legs, neck and curled horns, all in locks of wool."""
    g, rng = b.g, b.rng
    ca, sa = math.cos(ang), math.sin(ang)
    R = lambda x, y: (cx + (x * ca - y * sa) * size, cy + (x * sa + y * ca) * size)
    half = [(1.25, 0.0), (1.22, 0.2), (1.02, 0.3), (0.86, 0.36), (0.78, 0.62), (0.86, 1.02), (0.66, 1.12), (0.5, 0.95), (0.42, 0.62), (0.1, 0.56), (-0.25, 0.6),
            (-0.5, 0.68), (-0.72, 1.08), (-0.95, 1.12), (-0.98, 0.86), (-0.84, 0.52), (-0.98, 0.26), (-1.22, 0.1), (-1.3, 0.0)]
    pts = half + [(x, -y) for x, y in half[::-1]]
    body = Layer(g)
    body.poly([R(x, y) for x, y in pts])
    bm = body.read()
    dark, light = Layer(g), Layer(g)
    for _ in range(4200):                                           # locks: each a dark comma with a bright crown
        x, y = rng.uniform(-1.4, 1.35), rng.uniform(-1.2, 1.2)
        px, py = R(x, y)
        i, j = int((44 - py) * g.ppu), int((px + 68) * g.ppu)
        if not (0 <= i < g.h and 0 <= j < g.w) or bm[i, j] < 0.5:
            continue
        r = rng.uniform(0.045, 0.078) * size
        an = math.atan2(y, x + 0.1) + ang + rng.normal(0, 0.5)
        dark.ellipse(px, py, r * 1.35, r, 255, an)
        v = int(rng.uniform(110, 255))
        light.ellipse(px, py, r * 1.35, r, 0, an)
        for q in (0.0, 0.5, 1.0):
            light.ellipse(px + math.cos(an + q * 2.4) * r * 0.5, py + math.sin(an + q * 2.4) * r * 0.45 + r * 0.15, r * (0.55 - 0.15 * q), r * (0.4 - 0.1 * q), v, an + q * 2, n=10)
    m = np.maximum(bm, dark.read())
    l = np.clip(blurf(light.read(), 0.05, g) * 1.15, 0, 1)
    rump = 0.6 + 0.4 * np.clip(blurf(m, 0.9, g) * 1.6 - 0.6, 0, 1)                    # rounder in the middle, darker at the edges
    gold = lerp(C(0.17, 0.095, 0.025), C(0.5, 0.345, 0.115), l) * rump[..., None]
    b.put(m, gold, height=(blurf(m, 0.4, g) * 0.5 * m + l * 0.18).astype(F32), shadow=0.85, blur=0.5)
    horn = Layer(g)                                                 # the horns, curling back either side of the head
    for sd in (-1, 1):
        prev = None
        for k in range(40):
            q = k / 39
            r = 0.34 * (1 - 0.72 * q)
            th = 0.5 + q * 5.6
            hx, hy = 1.12 - 0.05 + math.sin(th) * r * 0.9, sd * (0.42 + 0.02 - math.cos(th) * r * 0.75 + 0.05)
            horn.ellipse(*R(hx, hy), 0.075 * size * (1 - 0.65 * q), 0.075 * size * (1 - 0.65 * q), int(150 + 105 * abs(math.sin(q * 30))), n=12)
    hm = horn.read()
    b.put(smoothstep(0.2, 0.5, hm), lerp(C(0.1, 0.075, 0.045), C(0.4, 0.32, 0.2), hm), height=0.55, shadow=0.7, blur=0.2)


def paint(preview=False):
    b = Board(NAME, 281)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    soil = tile('Colchis_SoilTile.png')
    b.alb = np.zeros(X.shape + (3,), F32)
    b.floor('Calydon_StubbleTile', size=9.0, mean=0.1, tint=C(0.8, 0.82, 0.85), calm=0.6, relief=0.05)      # sets calm, base relief
    flat = b.surface('Underworld_AshTile', 9.0, 0.1, C(1.22, 0.98, 0.76))
    PITCH = 2.7
    d = b.ad + (n.fbm(X, Y, 14, 3, offset=30) - 0.5) * 1.2
    fr = (d / PITCH) % 1.0
    ridge = 0.5 - 0.5 * np.cos(fr * 2 * math.pi)
    clod = n.fbm(X, Y, 0.7, 5, offset=31)
    field = smoothstep(0.6, 2.4, d)
    h = ridge * 0.75 + (clod - 0.5) * 0.7
    lit = np.clip(0.42 + 0.62 * h, 0.16, 1.2)
    b.alb = lerp(flat * (0.85 + 0.3 * clod)[..., None], flat * lit[..., None] * 1.25, field)
    b.hgt = (b.hgt * 0.3 + field * h * 0.5).astype(F32)

    # the crop: spear points standing out of the ridges, thicker toward the edges
    sp, mid, mound = Layer(g), Layer(g), Layer(g)
    cx, cy = 0.0, 10.64
    for row in range(1, 9):
        off = PITCH * (row + 0.5) - 0.0
        P = ring_path(off=off - 0.0, step=0.2)
        k = rng.integers(0, 12)
        while k < len(P):
            x, y = P[k]
            k += int(rng.uniform(9, 26))
            if rng.random() < 0.38 or abs(x) > 56 or y > 33 or y < -16:
                continue
            x, y = x + rng.normal(0, 0.12), y + rng.normal(0, 0.12)
            ln = rng.uniform(1.0, 2.3)
            an = math.pi / 2 + rng.normal(0, 0.13) + (x - cx) * -0.004
            ca, sa = math.cos(an), math.sin(an)
            q = lambda t, w: (x + ca * ln * t - sa * w, y + sa * ln * t + ca * w)
            mound.ellipse(x, y - 0.05, 0.62, 0.42)
            sp.poly([q(0, 0.1), q(0.3, 0.24), q(0.62, 0.17), q(1.0, 0), q(0.62, -0.17), q(0.3, -0.24), q(0, -0.1)], int(rng.uniform(140, 255)))
            mid.poly([q(0, 0), q(0.3, 0.24), q(0.62, 0.17), q(1.0, 0)])
    mm = blurf(mound.read(), 0.2, g)
    b.alb = lerp(b.alb, flat * 0.6 * (0.6 + clod)[..., None], np.clip(mm * 1.2, 0, 1) * 0.8)
    b.hgt = (b.hgt + mm * 0.25).astype(F32)
    sm = sp.read()
    k = smoothstep(0.15, 0.4, sm)
    bronze = lerp(C(0.12, 0.09, 0.05), C(0.31, 0.24, 0.13), mid.read() * 0.7 + 0.3 * n.fbm(X, Y, 0.4, 3, offset=33))
    b.put(k, bronze * (0.45 + 0.6 * sm)[..., None], height=0.45, shadow=0.75, blur=0.22)
    fleece(b, *FLEECE, 4.7, math.radians(152))
    b.foot(34.6)
    b.lanes('Underworld_AshTile', size=9.0, mean=0.13, tint=C(1.2, 0.98, 0.78), calm=0.6)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 283)
    e.face('Bank', 'Colchis_SoilTile', 38.8, 0.09, tint=C(0.95, 1.0, 0.9), top=14.0, size=7.0, lean=0.4, bulk=2.0, disp=0.3, fall=3.0, glow=0.25, floor=0.05)
    tr = e.mat('Oak', 16.0)
    xs = [-66, -53, -41, -29, -16, 14, 27, 39, 51, 64]
    for i, x in enumerate(xs):
        x = x + e.rng.uniform(-1.5, 1.5)
        r = e.rng.uniform(1.1, 2.0)
        y = 36.8 + e.rng.uniform(0, 1.2)
        wob = lambda t, h, s_=i * 9.0: 0.82 + 0.36 * e.n.value(np.array([[math.cos(t) * 1.6 + s_]], F32), np.array([[math.sin(t) * 1.6 + h * 0.2 + s_]], F32), 1.0, 61)[0, 0]
        e.be.lathe(tr, x, y, [(0.0, r * 1.5), (0.4, r * 1.2), (1.2, r * 1.03), (6.0, r * 0.95), (16.0, r * 0.85)], segments=20, cap=False, wobble=wob)
    e.skin(tr, 'Bacchanalia_BarkTile', 0.15, size=3.4, tint=C(0.95, 1.0, 0.95), fall=5.0, glow=0.5, floor=0.05, relief=0.2)
    e.save()
