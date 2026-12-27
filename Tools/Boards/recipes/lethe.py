"""The River Lethe: the fight is on a gravel bar in the middle of the river that takes your name. Pale pebbles, and milky green
water sliding past on both sides without a sound. Back edge: the far bank, reeds and hanging willow."""
from launchkit import *  # noqa

NAME = 'Lethe'


def paint(preview=False):
    b = Board(NAME, 361)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Lethe_PebbleTile', size=10.0, mean=0.14, tint=C(0.86, 1.02, 1.0), calm=0.6, relief=0.14, rolls=0.2)
    # the shore: a long lens round the arena, open water beyond
    lens = np.hypot(np.clip(np.abs(X) - 26, 0, None) / 1.25, (Y - 10.6) / 1.0) - 14.5
    shore = lens + (n.fbm(X, Y, 8, 4, offset=101) - 0.5) * 5.0
    dep = np.clip(shore / 7.0, 0, 1)
    wat = smoothstep(-0.15, 0.25, shore)
    wetb = smoothstep(-2.2, 0.0, shore) * (1 - wat)
    b.shade(wetb * 0.4)
    # the current runs left to right and parts round the bar
    flow, line = 0, 0
    k = smoothstep(-7.0, 7.0, Y - 10.6 + (n.fbm(X, Y, 6, 3, offset=108) - 0.5) * 8)      # the two arms join beyond the ends of the bar
    for sg, w in ((-1, 1 - k), (1, k)):
        fx, fy = n.warp(X, sg * shore, 7.0, 1.5, offset=102)
        flow = flow + w * n.fbm(fx * 0.14, fy * 0.75, 1.0, 5, offset=103)
        line = line + w * smoothstep(0.62, 0.8, n.ridged(fx * 0.1, fy * 0.5, 1.0, 3, offset=104))
    water = lerp(C(0.026, 0.072, 0.072), C(0.095, 0.2, 0.19), smoothstep(0.25, 0.8, flow))
    water = lerp(water, C(0.2, 0.31, 0.29), line * 0.5 * (0.4 + 0.6 * dep))
    under = b.alb * C(0.55, 0.8, 0.75)
    b.alb = lerp(b.alb, lerp(under, water, 0.35 + 0.65 * smoothstep(0.0, 0.8, dep)), wat)
    rip = (1 - smoothstep(0.0, 0.18, np.abs(shore - 0.45 - 0.35 * n.fbm(X, Y, 1.5, 3, offset=105)))) * 0.55 \
        + (1 - smoothstep(0.0, 0.12, np.abs(shore - 1.7 - 0.9 * n.fbm(X, Y, 2.0, 3, offset=106)))) * 0.3
    b.alb = lerp(b.alb, C(0.3, 0.36, 0.33), rip)
    b.hgt = (b.hgt * (1 - wat * 0.85) - wat * 0.3 + wat * flow * 0.08).astype(F32)
    # mist
    mist = smoothstep(0.5, 0.85, n.fbm(X * 0.4, Y * 1.2, 9, 4, offset=107)) * wat
    b.alb = lerp(b.alb, C(0.2, 0.25, 0.235), mist * 0.4)
    b.smooth = b.smooth + wat * 0.2
    b.foot(34.8, 0.45)
    b.lanes('Lethe_PebbleTile', size=9.0, mean=0.16, tint=C(0.88, 1.02, 0.99), calm=0.76, relief=0.05)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 363)
    e.face('Bank', 'Reed_Tile', 36.0, 0.18, tint=C(0.85, 1.0, 0.95), top=14.0, size=7.0, lean=0.18, bulk=2.2, bulk_scale=5.0, disp=0.7, foot_wave=2.2, fall=5.0, glow=0.55,
           floor=0.05)
    m = e.mat('Reed', 9.0)
    for _ in range(420):
        x = e.rng.uniform(-68, 68)
        y = 34.9 + e.rng.uniform(-1.0, 1.0) + (1.0 if not clear_of_enemy(x) else 0)
        e.be.strand(m, x, y, 0.0, e.rng.uniform(2.0, 7.0), e.rng.uniform(0.07, 0.15), sway=e.rng.normal(0.25, 0.6))
    e.skin(m, (C(0.14, 0.18, 0.14), C(0.36, 0.42, 0.34)), 0.24, fall=6.0, glow=0.5, floor=0.06)
    e.save()
