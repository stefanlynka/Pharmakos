"""The Judges (boss): Minos, Rhadamanthus and Aeacus. The court is a balance: the line between the two rows is its beam,
and a great pan is set in the floor at either end, white voting pebbles in one and black in the other. A double course of
black and white pebbles runs round the arena, the votes of everyone who came before. Cold grey stone.
Back edge: three empty high seats on a dais before a dark wall."""
from launchkit import *  # noqa

NAME = 'Judges'
MID = 10.64


def paint(preview=False):
    b = Board(NAME, 231)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Judges_StoneTile', size=14.0, mean=0.125, tint=C(0.86, 0.95, 1.08), calm=0.45, relief=0.05, rolls=0.15)
    j, sid, _ = flagstones(n, X, Y - MID, 8.0, 8.0, gap=0.09, stagger=0.0, jitter=0.0, offset=5)
    b.alb = b.alb * (0.86 + 0.24 * sid)[..., None] * (1 - j * 0.6)[..., None]
    b.hgt = (b.hgt - j * 0.06).astype(F32)
    bone, black = C(0.36, 0.36, 0.33), C(0.022, 0.024, 0.028)

    # the votes round the arena
    for off, flip in ((4.0, 0), (5.35, 1)):
        d, s, L = ring_ds(X, Y, off)
        cnt = round(L / 1.35)
        i = np.floor(s / L * cnt).astype(np.int64)
        a = (s / L * cnt) % 1.0 * L / cnt - L / cnt / 2
        h = n.cellhash(i, i * 3 + flip, 2)
        jx, jy = (n.cellhash(i, i + 7, 1) - 0.5) * 0.2, (n.cellhash(i, i + 11, 1) - 0.5) * 0.25
        r = np.hypot(a - jx, (d - jy) * 1.15)
        m = smoothstep(0.52, 0.44, r) * (n.cellhash(i, i + 23, 0) > 0.06)          # a few have come loose
        white = (h > 0.5).astype(F32)
        col = lerp(black, bone, white) * (0.75 + 0.5 * n.cellhash(i, i + 31, 0))[..., None]
        col = col * (0.6 + 0.5 * np.clip(1 - r / 0.5, 0, 1))[..., None]
        b.put(m, col, height=np.clip(1 - (r / 0.5) ** 2, 0, 1).astype(F32) * 0.12 * m, shadow=0.5, blur=0.15)

    # the balance: a bronze beam along the gap, and the two pans
    bronze = lerp(C(0.26, 0.19, 0.095), C(0.48, 0.36, 0.18), n.fbm(X, Y, 0.8, 4, offset=6))
    beam = (1 - smoothstep(0.1, 0.17, np.abs(Y - MID))) * smoothstep(45.0, 44.0, np.abs(X)) * smoothstep(26.0, 33.0, np.abs(X))
    b.inlay(beam, bronze, wear=0.2)
    for side in (-1, 1):
        cx = side * 45.2
        r = np.hypot(X - cx, Y - MID)
        rings = np.maximum(1 - smoothstep(0.22, 0.34, np.abs(r - 8.4)), 1 - smoothstep(0.08, 0.16, np.abs(r - 7.5)))
        b.shade(smoothstep(8.4, 7.6, r) * 0.2)
        b.hgt = (b.hgt - smoothstep(8.4, 4.0, r) * 0.35).astype(F32)
        b.inlay(rings, bronze, wear=0.25)
        pile = Layer(g)
        sh = Layer(g)
        for _ in range(230):
            q, t = abs(rng.normal(0, 3.0)), rng.uniform(0, 6.28)
            if q > 6.6:
                continue
            pile.ellipse(cx + math.cos(t) * q, MID + math.sin(t) * q, rng.uniform(0.36, 0.55), rng.uniform(0.3, 0.42), int(rng.uniform(120, 255)),
                         rng.uniform(0, 3.1), n=14)
        pm = pile.read()
        mk = smoothstep(0.2, 0.45, pm)
        base = bone if side < 0 else black * 1.6
        b.put(mk, base * (0.35 + 0.85 * pm)[..., None], height=(blurf(pm, 0.08, g) * 0.25 * mk).astype(F32), shadow=0.6, blur=0.2)

    b.foot(34.2)
    b.slab_lanes('Judges_StoneTile', size=12.0, mean=0.15, w=10.0, h=5.0, tint=C(0.88, 0.96, 1.06), calm=0.6)
    b.save(preview, side=(34.0, 64.0))
    back_edge()


def back_edge():
    import bekit as bk
    e = Edge(NAME, 233)
    stone = e.mat('Stone', 16.0)
    seat = e.mat('Seat', 16.0)
    ty, th = bk.steps(e.be, stone, -75, 75, 34.2, 2, 0.5, 0.8)
    e.be.box(stone, -75, 75, ty - 0.01, 41.5, 0, th, sides=False)
    e.be.box(stone, -75, 75, 40.4, 42.5, th, 16.0, sides=False)
    for x in (-38.0, 0.0, 38.0):
        e.be.box(seat, x - 3.0, x + 3.0, 36.4, 40.4, th, th + 1.5)                       # the seat
        e.be.box(seat, x - 3.4, x - 2.3, 36.2, 40.4, th, th + 2.9)                       # its arms
        e.be.box(seat, x + 2.3, x + 3.4, 36.2, 40.4, th, th + 2.9)
        e.be.box(seat, x - 3.4, x + 3.4, 39.2, 40.4, th, 15.0)                             # the high back
        e.be.box(seat, x - 4.0, x + 4.0, 35.8, 36.5, th, th + 0.45)                      # footstool
    for x in (-62, -50, -26, -13, 13, 26, 50, 62):
        bk.doric_column(e.be, stone, x, 39.0, th, 15.0, 0.95)
    e.skin(stone, 'Judges_StoneTile', 0.2, size=5.0, tint=C(0.8, 0.95, 1.1), fall=4.0, glow=0.4, floor=0.07)
    e.skin(seat, 'Judges_StoneTile', 0.32, size=4.0, tint=C(0.95, 0.97, 1.0), fall=6.0, glow=0.55, floor=0.1)
    e.save()
