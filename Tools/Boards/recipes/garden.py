"""The Garden of Persephone: laid out when she thought she'd be staying, box hedges in a lattice round a square of lawn, and
left to run wild since. Moss and ivy over the paths, petals, and pomegranates split open where they fell. Back edge: the rose
hedge, taller than a man, with fruit in it."""
from launchkit import *  # noqa

NAME = 'Garden'


def paint(preview=False):
    b = Board(NAME, 391)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Garden_PathTile', size=12.0, mean=0.105, tint=C(1.0, 0.98, 1.0), calm=0.55, relief=0.12)
    # the parterre: two hedges run round the arena with a lattice between them; time has eaten bits of it
    wx, wy = n.warp(X, Y, 4.0, 0.35, offset=131)
    d, s, L = ring_ds(wx, wy, 7.4)
    H = 3.3                                                   # half the band
    cnt = round(L / 8.2)
    P = L / cnt
    tri = np.abs(((s / P) % 1.0) - 0.5) * 4 - 1               # -1..1..-1 along the band
    k = 1 / math.hypot(1, 4 * H / P)
    lat = np.minimum(np.abs(d - tri * H), np.abs(d + tri * H)) * k * (1 + 0) + (np.abs(d) > H + 0.4) * 9
    rails = np.minimum(np.abs(d - H), np.abs(d + H))
    q = np.minimum(rails, lat)
    ragged = (n.fbm(X, Y, 0.9, 4, offset=132) - 0.5) * 0.75
    hw = 0.78
    a = (q + ragged) / hw
    gone = smoothstep(0.6, 0.7, n.fbm(X, Y, 6.0, 4, offset=133))
    m = smoothstep(1.05, 0.85, a) * (1 - gone)
    dome = np.sqrt(np.clip(1 - a * a, 0, 1)) * m
    leaves = b.surface('Hedge_Tile', 4.6, 0.1, C(0.82, 1.02, 0.74), offset=19)
    # overgrowth: the same leaves creeping off the hedges
    creep = smoothstep(0.55, 0.72, n.fbm(X, Y, 3.2, 5, offset=134)) * smoothstep(1.5, 5.0, b.ad)
    b.alb = lerp(b.alb, leaves * 0.75, creep * 0.8)
    b.hgt = (b.hgt + creep * 0.12).astype(F32)
    b.put(m, leaves * (0.28 + 1.05 * dome)[..., None], height=(dome * 0.75 + m * tile_height(leaves, g, 0.2)).astype(F32), shadow=0.85, blur=0.45)
    # petals
    pt = Layer(g)
    for x, y in scatter_points(rng, 210, (-55, 55, -16, 34), margin_keep(0.8), 0.9):
        pt.ellipse(x, y, rng.uniform(0.16, 0.3), rng.uniform(0.12, 0.2), int(rng.uniform(90, 255)), rng.uniform(0, 3.1), n=10)
    pm = pt.read()
    b.put(smoothstep(0.1, 0.3, pm), lerp(C(0.06, 0.008, 0.02), C(0.25, 0.035, 0.065), pm), height=0.03, shadow=0.5, blur=0.12)
    # pomegranates, split
    rind, flesh, seeds = Layer(g), Layer(g), Layer(g)
    for x, y in ((-36.5, 26.5), (-46.0, 19.5), (37.5, 25.0), (45.0, 9.0), (34.6, -7.6), (-34.8, -8.0), (22.5, -13.0), (47.0, 29.0)):
        r = rng.uniform(1.0, 1.35)
        a0 = rng.uniform(0, 6.28)
        rind.ellipse(x, y, r, r * 0.94, 255, a0)
        for t in range(5):                                        # the crown
            aa = a0 + (t - 2) * 0.16
            rind.poly([(x + math.cos(aa - 0.07) * r * 0.9, y + math.sin(aa - 0.07) * r * 0.9), (x + math.cos(aa) * r * 1.45, y + math.sin(aa) * r * 1.45),
                       (x + math.cos(aa + 0.07) * r * 0.9, y + math.sin(aa + 0.07) * r * 0.9)])
        ox, oy = x - math.cos(a0) * r * 0.2, y - math.sin(a0) * r * 0.2
        flesh.poly([(ox + math.cos(t) * r * 0.68 * (1 + 0.16 * math.sin(t * 5 + a0)), oy + math.sin(t) * r * 0.56 * (1 + 0.16 * math.cos(t * 4))) for t in np.linspace(0, 6.28, 26)])
        for _ in range(26):
            t, q_ = rng.uniform(0, 6.28), math.sqrt(rng.uniform(0, 1)) * r * 0.5
            seeds.ellipse(ox + math.cos(t) * q_, oy + math.sin(t) * q_ * 0.85, 0.13, 0.1, int(rng.uniform(150, 255)), t, n=8)
        for _ in range(16):                                      # spilt
            t = a0 + math.pi + rng.normal(0, 0.6)
            q_ = r + rng.exponential(0.7)
            seeds.ellipse(x + math.cos(t) * q_, y + math.sin(t) * q_, 0.13, 0.1, int(rng.uniform(150, 255)), t, n=8)
    rm = rind.read()
    ball = np.clip(blurf(rm, 0.4, g) * 1.7 - 0.45, 0, 1)
    b.put(rm, lerp(C(0.05, 0.012, 0.014), C(0.26, 0.05, 0.045), ball), height=(ball * 0.8 * rm).astype(F32), shadow=0.85, blur=0.4)
    b.put(flesh.read(), C(0.24, 0.17, 0.11), height=-0.15, shadow=0.0)
    sm = seeds.read()
    b.put(smoothstep(0.2, 0.5, sm), lerp(C(0.09, 0.005, 0.015), C(0.4, 0.03, 0.05), sm), height=0.1, shadow=0.5, blur=0.08)
    b.foot(34.8)
    b.lanes('Garden_PathTile', size=12.0, mean=0.13, tint=C(1.0, 0.98, 0.98), calm=0.8)
    b.lalb = desaturate(b.lalb, 0.35)
    b.save(preview)
    back_edge()


def back_edge():
    from backedge import save_material
    e = Edge(NAME, 393)
    e.face('Hedge', 'Hedge_Tile', 35.4, 0.17, tint=C(0.8, 1.02, 0.8), top=14.0, size=6.0, lean=0.16, bulk=2.2, bulk_scale=4.0, disp=0.9, foot_wave=1.4, fall=5.0, glow=0.65,
           floor=0.06)
    f = e.mat('Fruit', 9.0)
    for _ in range(34):
        x = e.rng.uniform(-62, 62)
        h = e.rng.uniform(1.2, 6.5)
        r = e.rng.uniform(0.38, 0.62)
        y = 34.9 + h * 0.16 + (0.7 if not clear_of_enemy(x) else 0)
        e.be.lathe(f, x, y, [(h - r, 0.0), (h - r * 0.7, r * 0.72), (h, r), (h + r * 0.7, r * 0.75), (h + r * 0.95, r * 0.25), (h + r * 1.35, r * 0.4)], segments=14, cap=False)
    e.skin(f, (C(0.22, 0.03, 0.03), C(0.5, 0.11, 0.08)), 0.12, fall=8.0, glow=0.16, floor=0.12)
    e.save()
