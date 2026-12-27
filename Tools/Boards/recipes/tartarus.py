"""Tartarus: the pit. Black iron-stained rock, and worn into it, right round the arena, the groove Sisyphus' boulder has made
going round since the beginning; the boulder waits in it, top left. Chains let into the rock run off into the dark.
Back edge: the wall of the pit, going up and up, with chains hanging down it."""
from launchkit import *  # noqa

NAME = 'Tartarus'
WIDE = 2.3                                                 # half the groove's width
BOULDER = (-38.6, 26.2, 4.0)


def chain(layer, x, y, a, links, rng, size=1.0, bend=0.12):
    for k in range(links):
        a += rng.normal(0, bend)
        x += math.cos(a) * 1.05 * size
        y += math.sin(a) * 1.05 * size
        if k % 2:
            layer.line([(x - math.cos(a) * 0.55 * size, y - math.sin(a) * 0.55 * size), (x + math.cos(a) * 0.55 * size, y + math.sin(a) * 0.55 * size)], 0.24 * size)
        else:
            pts = [(x + math.cos(a) * math.cos(t) * 0.72 * size - math.sin(a) * math.sin(t) * 0.42 * size,
                    y + math.sin(a) * math.cos(t) * 0.72 * size + math.cos(a) * math.sin(t) * 0.42 * size) for t in np.linspace(0, 6.4, 18)]
            layer.line(pts, 0.22 * size)
    return x, y


def paint(preview=False):
    b = Board(NAME, 321)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Tartarus_PitTile', size=13.0, mean=0.1, tint=C(0.92, 0.86, 0.86), calm=0.5, relief=0.14, rolls=0.5)
    rust = smoothstep(0.5, 0.75, n.fbm(X, Y, 5.0, 5, offset=61)) * smoothstep(1.0, 6.0, b.ad)
    b.alb = lerp(b.alb, b.alb * C(1.4, 0.78, 0.6), rust * 0.6)
    # the groove
    d, s, L = along(g, ring_path(off=7.6, wiggle=0.5, waves=5), reach=9.0)
    a = np.abs(d + (n.fbm(X, Y, 3.5, 4, offset=62) - 0.5) * 0.8) / WIDE
    bowl = np.clip(1 - a * a, 0, 1)
    m = smoothstep(1.05, 0.92, a)
    polish = lerp(C(0.075, 0.068, 0.066), C(0.165, 0.15, 0.147), n.fbm(s * 0.12, d * 3.0, 1.0, 4, offset=63))
    gy, gx = np.gradient(blurf(b.ad, 0.6, g))
    k = np.hypot(gx, gy) + 1e-6
    away = (-gy * 0.85 - gx * 0.35) / k                         # how far this side of the ring faces the light, top left
    lit = np.clip(0.62 - d / WIDE * away * 0.75, 0.08, 1.5) * (0.55 + 0.45 * np.abs(a))
    b.alb = lerp(b.alb, polish * lit[..., None], m * 0.9)
    b.hgt = (b.hgt * (1 - m * 0.6) - np.sqrt(bowl) * m * 0.75).astype(F32)
    lip = (1 - smoothstep(0.0, 0.16, np.abs(a - 1.04)))
    b.alb = b.alb * (1 + lip * 0.5)[..., None]
    grit = [(x, y, rng.uniform(0.12, 0.42)) for x, y in scatter_points(rng, 170, (-56, 56, -16, 34), margin_keep(3.0), 1.0)]
    rm, rh, rc = rocks(g, n, rng, grit, base=C(0.035, 0.03, 0.03), light=C(0.13, 0.115, 0.112))
    b.alb, b.hgt = apply_object(g, b.alb, b.hgt, rm, rh * 0.4, rc, shadow=0.5, shadow_blur=0.12)
    # chains and the rings they're bolted to
    ch = Layer(g)
    for x, y, an, k, sz in ((52, 30, math.pi * 1.12, 15, 1.25), (54, 3, math.pi * 0.93, 12, 1.25), (-52, -7, 0.35, 11, 1.25), (-14, 33, math.pi * 1.45, 6, 1.1),
                            (30, -15, math.pi * 0.75, 9, 1.1)):
        ex, ey = chain(ch, x, y, an, k, rng, sz)
        pts = [(ex + math.cos(t) * 1.1, ey + math.sin(t) * 1.1) for t in np.linspace(0, 6.4, 24)]
        ch.line(pts, 0.36)
    cm = ch.read()
    dome = np.clip(blurf(cm, 0.05, g) * 1.4, 0, 1) * cm
    iron = lerp(C(0.03, 0.026, 0.026), C(0.2, 0.15, 0.125), dome) * (0.7 + 0.6 * n.fbm(X, Y, 0.6, 3, offset=64))[..., None]
    b.put(cm, iron, height=(dome * 0.45).astype(F32), shadow=0.75, blur=0.28)
    # the boulder, waiting: a painted dome, chipped and polished, lit from the top left
    bx, by, br = BOULDER
    wx, wy = n.warp(X, Y, 3.0, 0.5, offset=65)
    rr = np.hypot((wx - bx), (wy - by) * 1.06) / (br * (1 + 0.12 * (n.fbm(X * 0 + np.arctan2(Y - by, X - bx) * 1.6, Y * 0 + 3, 1.0, 3, offset=66) - 0.5)))
    bm = smoothstep(1.02, 0.97, rr)
    b.shade(np.clip(blurf(smoothstep(1.08, 0.9, np.hypot(X - bx - 0.9, Y - by + 1.3) / br), 0.7, g), 0, 1) * 0.8 * (1 - bm))
    b.hgt = (b.hgt * (1 - bm)).astype(F32)
    z = np.sqrt(np.clip(1 - rr * rr, 0, 1))
    chip = n.fbm(wx, wy, 1.3, 5, offset=67)
    face = np.clip(z * 0.62 + (-(X - bx) * 0.32 + (Y - by) * 0.42) / br, 0.05, 1.2) * (0.55 + 0.9 * chip)
    crack = smoothstep(0.86, 0.96, n.ridged(wx, wy, 2.6, 3, offset=68))
    skin = b.surface('Tartarus_PitTile', 6.0, 0.17, C(1.0, 0.95, 0.93), offset=17)
    stone = lerp(skin * 0.18, skin * 1.75, np.clip(face, 0, 1)) * (1 - 0.6 * crack)[..., None]
    b.put(bm, stone, height=(z * 1.6 * bm).astype(F32), shadow=0.0)
    b.foot(34.6)
    b.lanes('Tartarus_PitTile', size=13.0, mean=0.125, tint=C(0.95, 0.88, 0.86), calm=0.66)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 323)
    e.face('Pit', 'Tartarus_PitTile', 35.4, 0.16, tint=C(1.05, 0.85, 0.8), top=16.0, size=7.0, lean=0.12, bulk=3.0, bulk_scale=6.0, disp=0.9, foot_wave=1.6, fall=4.5,
           glow=0.6, floor=0.05)
    ch = e.mat('Chain', 16.0)
    for x in (-58, -47, -31, -20, 13, 25, 35, 46, 57):
        x = x + e.rng.uniform(-2, 2)
        h0 = e.rng.uniform(0.6, 3.5)
        k = 0
        h = h0
        while h < 14:
            w = 0.42 if k % 2 == 0 else 0.13
            e.be.box(ch, x - w, x - w + 0.17, 34.9, 35.07, h, h + 1.0)
            if k % 2 == 0:
                e.be.box(ch, x + w - 0.17, x + w, 34.9, 35.07, h, h + 1.0)
                e.be.box(ch, x - w, x + w, 34.9, 35.07, h - 0.05, h + 0.12)
                e.be.box(ch, x - w, x + w, 34.9, 35.07, h + 0.88, h + 1.05)
            h += 0.92
            k += 1
    e.skin(ch, (C(0.1, 0.075, 0.065), C(0.27, 0.19, 0.155)), 0.2, fall=6.0, glow=0.55, floor=0.06)
    e.save()
