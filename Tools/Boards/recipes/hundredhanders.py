"""The Hundred-Handers: Cottus, Briareus and Gyges, who hold the gates of Tartarus. Slabs for giants, and all round the arena the
marks of their hands, pressed into the rock as if it were clay, every one of them reaching in. Back edge: the bronze wall Poseidon
built, plate on plate, with rivets the size of shields."""
from launchkit import *  # noqa

NAME = 'HundredHanders'


def hand(layer, x, y, size, ang, right, spread, v=255):
    """A handprint pointing along ang."""
    ca, sa = math.cos(ang), math.sin(ang)
    fl = 1 if right else -1

    def R(a, b):
        b = b * fl
        return x + (a * ca - b * sa) * size, y + (a * sa + b * ca) * size
    # the palm: four pads, narrow at the heel and broad at the knuckles
    layer.poly([R(-0.36, -0.13), R(-0.2, -0.25), R(0.08, -0.3), R(0.27, -0.29), R(0.33, -0.1), R(0.33, 0.1), R(0.26, 0.27), R(0.02, 0.27), R(-0.22, 0.22), R(-0.37, 0.1)], v)
    for a, w, r1, r2 in ((-0.24, 0.0, 0.17, 0.2), (0.14, 0.0, 0.2, 0.29), (-0.02, 0.13, 0.27, 0.15)):
        cx, cy = R(a, w)
        layer.ellipse(cx, cy, r1 * size, r2 * size, v, ang)
    for base, lean, ln, w in ((-0.225, -0.17, 0.47, 0.066), (-0.075, -0.05, 0.56, 0.07), (0.075, 0.06, 0.52, 0.068), (0.215, 0.19, 0.4, 0.058)):
        a = lean * spread
        x0, y0 = 0.27, base
        layer.line([R(x0, y0), R(x0 + math.cos(a) * ln, y0 + math.sin(a) * ln)], w * size * 1.7, v)
        for q in (0.2, 0.55, 0.88):                             # the joints and the pad
            cx, cy = R(x0 + math.cos(a) * ln * q, y0 + math.sin(a) * ln * q)
            layer.ellipse(cx, cy, 0.1 * size, w * size, v, ang + a * fl)
        cx, cy = R(x0 + math.cos(a) * ln, y0 + math.sin(a) * ln)
        layer.ellipse(cx, cy, 0.07 * size, w * size * 0.9, v, ang + a * fl)
    a = -0.72 * (0.75 + 0.25 * spread)
    layer.line([R(-0.14, -0.16), R(-0.14 + math.cos(a) * 0.46, -0.16 + math.sin(a) * 0.46)], 0.15 * size, v)
    tx, ty = R(-0.14 + math.cos(a) * 0.48, -0.16 + math.sin(a) * 0.48)
    layer.ellipse(tx, ty, 0.12 * size, 0.082 * size, v, ang + a * fl)


def paint(preview=False):
    b = Board(NAME, 401)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('HundredHanders_SlabTile', size=16.0, mean=0.12, tint=C(1.05, 1.0, 0.94), calm=0.45, relief=0.08, rolls=0.0, single=True, rot=(0.0, 0.0))
    b.alb = desaturate(b.alb, 0.35)
    j, sid, _ = flagstones(n, X, Y - 1.2, 21.0, 13.0, gap=0.22, jitter=0.4, offset=7)
    b.alb = b.alb * (0.85 + 0.25 * sid)[..., None] * (1 - j * 0.75)[..., None]
    b.hgt = (b.hgt - j * 0.2).astype(F32)
    press = np.zeros(X.shape, F32)
    # two rings of hands reaching for the arena, big ones and bigger ones behind
    for off, gap, size in ((19.5, 14.0, 11.0), (7.6, 9.6, 8.6)):
        L = Layer(g)
        P = ring_path(off=off)
        i = rng.integers(0, 20)
        k = 0
        while i < len(P):
            t = P[(i + 5) % len(P)] - P[i - 5]
            an = math.atan2(t[1], t[0]) + math.pi / 2
            sz = size * rng.uniform(0.92, 1.06)
            hand(L, P[i, 0] + rng.normal(0, 0.4), P[i, 1] + rng.normal(0, 0.4), sz, an + rng.normal(0, 0.16), k % 2 == 0, rng.uniform(1.0, 1.7))
            i += int(gap / 0.1 * rng.uniform(0.95, 1.08))
            k += 1
        press = np.maximum(press, L.read() * (1.0 if size < 9 else 0.75))
    press = press * smoothstep(0.2, 1.2, b.ad)
    soft = blurf(press, 0.16, g)
    deep = np.clip(blurf(press, 0.5, g) * 1.5 - 0.45, 0, 1) * press
    lip = np.clip(blurf(press, 0.3, g) * 1.7 - press, 0, 1) * (1 - press)
    b.shade(soft * 0.24 + deep * 0.34)
    b.alb = b.alb * (1 + lip * 0.75)[..., None]
    whorl = 0.5 + 0.5 * np.sin(np.hypot(X % 1.9 - 0.95, Y % 1.9 - 0.95) * 26)
    b.shade(whorl * press * 0.12)
    b.hgt = (b.hgt * (1 - press * 0.5) - soft * 0.3 - deep * 0.35 + lip * 0.16).astype(F32)
    b.foot(34.6)
    b.slab_lanes('HundredHanders_SlabTile', size=14.0, mean=0.14, w=20.0, h=10.0, gap=0.1, tint=C(1.04, 1.0, 0.95), calm=0.7, rot=0.0)
    b.lalb = desaturate(b.lalb, 0.35)
    b.save(preview, side=(34.0, 64.0))
    back_edge()


def back_edge():
    e = Edge(NAME, 403)
    p = e.mat('Plate', 16.0)
    r = e.mat('Rivet', 16.0)
    y0 = 35.0
    x = -75.0
    i = 0
    while x < 75:
        w = e.rng.uniform(8.0, 11.0)
        back = 0.0 if i % 2 else 0.7
        e.be.box(p, x + 0.06, x + w - 0.06, y0 + back, y0 + 3, 0, 16.0, batter=0.04)
        for h0 in (0.0, 4.4, 9.0):                              # straps across, riveted
            e.be.box(p, x, x + w, y0 + back - 0.35 + h0 * 0.04, y0 + 2, h0 + 0.15, h0 + 1.25, batter=0.04)
            for q in np.linspace(0.12, 0.88, 4):
                cx = x + w * q
                ry = y0 + back - 0.35 + (h0 + 0.7) * 0.04
                for a in range(8):                             # a domed head standing off the strap
                    pass
                e.be.lathe(r, cx, ry, [(h0 + 0.3, 0.0), (h0 + 0.42, 0.28), (h0 + 0.7, 0.42), (h0 + 0.98, 0.28), (h0 + 1.1, 0.0)], segments=12, cap=False)
        x += w
        i += 1
    e.skin(p, 'HundredHanders_BronzeTile', 0.2, size=6.5, tint=C(1.0, 0.95, 0.85), fall=5.0, glow=0.6, floor=0.07, relief=0.12)
    e.skin(r, (C(0.13, 0.11, 0.075), C(0.3, 0.25, 0.17)), 0.17, fall=6.0, glow=0.28, floor=0.08)
    e.save()
