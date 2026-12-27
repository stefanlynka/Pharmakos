"""The Crossroads: three roads come in out of the night and meet where you're standing. Rutted blue-grey earth, black grass on the
verges, and the suppers left out for Hecate, a ring of small stones where the roads part. Beside them her wheel,
drawn in ash. Back edge: bare trees."""
from launchkit import *  # noqa

NAME = 'Crossroads'
WHEEL = (-39.5, 26.5, 6.6)


def paint(preview=False):
    b = Board(NAME, 381)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Cyclops_DirtTile', size=12.0, mean=0.18, tint=C(0.8, 0.95, 1.2), calm=0.55, relief=0.08)
    b.alb = desaturate(b.alb, 0.55) * C(0.86, 0.98, 1.2)
    grass_ = b.surface('Serpent_GrassTile', 9.0, 0.055, C(0.6, 0.95, 1.05), offset=16)
    grass_ = desaturate(grass_, 0.1)
    roads = [smooth_path([(-74, -11), (-58, -5.5), (-44, 0.5), (-34, 5), (-20, 9), (0, 10.6)]),
             smooth_path([(74, -15), (58, -9), (45, -3.5), (35, 2), (20, 8), (0, 10.6)]),
             smooth_path([(47, 48), (43.5, 38), (39, 29.5), (31, 22), (18, 14), (0, 10.6)])]
    road = np.zeros(X.shape, F32)
    ruts = np.zeros(X.shape, F32)
    ridge = np.zeros(X.shape, F32)
    ragged = (n.fbm(X, Y, 2.2, 5, offset=121) - 0.5) * 2.6
    for i, P in enumerate(roads):
        d, s, L = along(g, P, reach=9.0)
        a = np.abs(d + (n.fbm(X, Y, 7, 3, offset=122 + i) - 0.5) * 1.6)
        road = np.maximum(road, 1 - smoothstep(4.0, 5.0, a + ragged))
        for k, off in enumerate((-1.75, 1.75, -0.6, 2.9)):
            e = np.abs(d - off + (n.fbm(s * 0.3, np.full_like(s, off * 7 + i), 2.2, 4, offset=126) - 0.5) * 3.0)
            ruts = np.maximum(ruts, (1 - smoothstep(0.1, 0.6, e)) * (0.8 if k < 2 else 0.4) * smoothstep(0.3, 0.55, n.fbm(s * 0.2, d * 0.5 + off, 1.0, 3, offset=127)))
            ridge = np.maximum(ridge, (1 - smoothstep(0.0, 0.25, np.abs(e - 0.55))) * (1.0 if k < 2 else 0.5))
    yard = 1 - smoothstep(1.5, 3.4, b.ad + ragged * 1.2)
    road = np.maximum(road, yard)
    out = smoothstep(0.6, 2.4, b.ad)
    verge = 1 - road
    b.alb = lerp(b.alb, grass_, verge * 0.95)
    b.hgt = (b.hgt + verge * (0.3 + tile_height(grass_, g, 0.25))).astype(F32)
    b.alb = b.alb * (1 - 0.38 * smoothstep(5.0, 0.5, b.ad))[..., None]
    b.shade(ruts * road * out * 0.5)
    b.alb = b.alb * (1 + ridge * road * out * 0.12)[..., None]
    b.hgt = (b.hgt + (ridge * 0.1 - ruts * 0.28) * road * out).astype(F32)
    # hoof prints down the middle of each road
    pr = Layer(g)
    for P in roads:
        for i in range(30, len(P) - 250, 21):
            t = P[i + 4] - P[i - 4]
            hoofprint(pr, P[i, 0] + rng.normal(0, 0.9), P[i, 1] + rng.normal(0, 0.9), 0.7, math.atan2(t[1], t[0]))
    b.shade(blurf(pr.read(), 0.05, g) * 0.45 * out)
    # Hecate's supper: rings of white stones in the forks, with something left in the middle
    st = []
    bowls = Layer(g)
    for cx, cy, r in ((42.0, 12.5, 2.7), (0, -11, 0.0)):
        if r == 0:
            continue
        for k in range(13):
            a = k / 13 * 2 * math.pi + rng.normal(0, 0.05)
            st.append((cx + math.cos(a) * r + rng.normal(0, 0.1), cy + math.sin(a) * r + rng.normal(0, 0.1), rng.uniform(0.3, 0.48)))
        bowls.ellipse(cx, cy, 0.95, 0.95)
    rm, rh, rc = rocks(g, n, rng, st, base=C(0.1, 0.115, 0.135), light=C(0.3, 0.335, 0.37))
    b.alb, b.hgt = apply_object(g, b.alb, b.hgt, rm, rh * 0.6, rc, shadow=0.7, shadow_blur=0.2)
    bm = bowls.read()
    inner = np.clip(blurf(bm, 0.22, g) * 2 - 1, 0, 1)
    b.put(bm, lerp(C(0.13, 0.085, 0.06), C(0.02, 0.018, 0.02), inner), height=(bm * 0.35 - inner * 0.3).astype(F32), shadow=0.7, blur=0.2)
    # Hecate's wheel, drawn on the grass in ash: two rings, the serpent going round it three times, a star at the hub
    cx, cy, r0 = WHEEL
    dx, dy = X - cx, Y - cy
    r = np.hypot(dx, dy) / r0 + (n.fbm(X, Y, 1.6, 3, offset=128) - 0.5) * 0.05
    th = np.arctan2(dy, dx) + math.pi / 6
    w = 0.036
    ln = np.maximum(1 - smoothstep(w, w * 1.7, np.abs(r - 1.0)), 1 - smoothstep(w * 0.6, w * 1.2, np.abs(r - 0.87)))
    lobe = np.abs(np.cos(th * 1.5)) ** 0.8
    for k, amp in ((0.8, 0.46), (0.62, 0.36)):
        ln = np.maximum(ln, (1 - smoothstep(w * 0.8, w * 1.6, np.abs(r - (k - amp * (1 - lobe))) * 0.75)) * (r < 0.86))
    star = 0.1 + 0.15 * np.abs(np.cos(th * 3)) ** 6
    ln = np.maximum(ln, smoothstep(0.02, -0.02, r - star))
    dust = 0.45 + 0.75 * smoothstep(0.3, 0.6, n.fbm(X, Y, 0.35, 4, offset=129))
    ash = np.clip(ln * dust, 0, 1) * (0.55 + 0.45 * smoothstep(0.35, 0.55, n.fbm(X, Y, 3.0, 3, offset=130)))
    b.alb = lerp(b.alb, C(0.4, 0.44, 0.47), ash * 0.85)
    b.alb = lerp(b.alb, C(0.2, 0.22, 0.24), np.clip(blurf(ln, 0.35, g), 0, 1) * 0.22)
    b.foot(34.8)
    b.lanes('Cyclops_DirtTile', size=12.0, mean=0.15, tint=C(0.82, 0.95, 1.16), calm=0.66)
    b.lalb = desaturate(b.lalb, 0.6) * C(0.9, 0.98, 1.14)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 383)
    e.face('Bank', 'Serpent_GrassTile', 36.4, 0.1, tint=C(0.62, 0.95, 1.2), top=14.0, size=7.0, lean=0.7, bulk=2.2, bulk_scale=7.0, disp=0.6, foot_wave=1.8, fall=4.0, glow=0.5,
           floor=0.04)
    t = e.mat('Tree', 16.0)
    for i, x0 in enumerate((-62, -51, -24, -15, 15, 28, 37, 47, 58)):
        r = e.rng.uniform(0.5, 1.0)
        y0 = 36.6 + e.rng.uniform(0, 1.6)
        wob = lambda q, z, s_=i * 7.0: 0.8 + 0.4 * e.n.value(np.array([[math.cos(q) * 1.5 + s_]], F32), np.array([[math.sin(q) * 1.5 + z * 0.3 + s_]], F32), 1.0, 63)[0, 0]
        e.be.lathe(t, x0, y0, [(0.0, r * 1.7), (0.5, r * 1.15), (3.0, r * 0.9), (16.0, r * 0.6)], segments=14, cap=False, wobble=wob)
        for k in range(7):                                       # bare branches
            z = e.rng.uniform(1.8, 7.0)
            dr = e.rng.choice([-1, 1])
            px, w = x0, 0.3 * r + 0.08
            for q in range(4):
                dx = dr * e.rng.uniform(0.5, 1.2)
                dz = e.rng.uniform(0.35, 1.0)
                e.be.strand(t, px, y0 - r * 0.7, z, z + dz, max(w, 0.06), sway=dx)
                px, z, w = px + dx, z + dz, w * 0.7
    e.skin(t, 'Bacchanalia_BarkTile', 0.16, size=3.2, tint=C(0.72, 0.95, 1.2), fall=6.0, glow=0.55, floor=0.05, relief=0.15)
    e.save()
