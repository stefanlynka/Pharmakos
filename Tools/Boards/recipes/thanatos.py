"""Thanatos (boss): Death's own floor, dark marble the colour of a bruise, and carved into it his wings, spread to both
sides so the whole fight takes place between them. Back edge: a street of tombs, pale grave stones standing before the dark,
as outside the walls of Athens."""
from launchkit import *  # noqa

NAME = 'Thanatos'


def wing(side, fill, lines, rng):
    """One wing, shoulder at the arena's upper corner, fanning out and down: three rows of feathers, longest last."""
    sx, sy = side * 29.0, 24.5
    rows = [(14, 25.0, 31.0, 1.35, (-0.05, 1.42)), (12, 16.5, 20.0, 1.25, (0.02, 1.36)), (10, 9.5, 11.5, 1.1, (0.08, 1.3))]
    for count, l0, l1, hw, (a0, a1) in rows:
        for k in range(count):
            t = k / (count - 1)
            ang = a0 + (a1 - a0) * t                              # 0 = straight out, pi/2 = straight down
            ln = l0 + (l1 - l0) * math.sin(t * math.pi * 0.85)
            pts_l, pts_r, mid = [], [], []
            for i in range(17):
                q = i / 16
                bend = ang + 0.32 * q * q
                x, y = sx + side * math.cos(bend) * ln * q, sy - math.sin(bend) * ln * q
                px, py = side * math.sin(bend), math.cos(bend)
                w = hw * (0.35 + 0.65 * smoothstep(0.0, 0.35, np.float32(q))) * math.sqrt(max(0.0, 1 - max(0.0, (q - 0.82) / 0.18) ** 2))
                pts_l.append((x + px * w, y + py * w))
                pts_r.append((x - px * w, y - py * w))
                mid.append((x, y))
            fill.poly(pts_l + pts_r[::-1], int(rng.uniform(150, 255)))
            lines.poly(pts_l + pts_r[::-1], 0)                      # what lies on top hides the lines beneath
            lines.line(pts_l + pts_r[::-1] + [pts_l[0]], 0.16)
            lines.line(mid, 0.11, 200)
            for i in range(3, 16):                                       # barbs
                for a, o in ((pts_l[i], 1), (pts_r[i], 1)):
                    lines.line([mid[i - 1], (mid[i][0] * 0.25 + a[0] * 0.75, mid[i][1] * 0.25 + a[1] * 0.75)], 0.045, 110)


def paint(preview=False):
    b = Board(NAME, 241)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Thanatos_SlabTile', size=16.0, mean=0.085, tint=C(0.92, 0.9, 1.15), calm=0.4, relief=0.04, rolls=0.12)
    j, sid, _ = flagstones(n, X, Y, 9.0, 6.0, gap=0.08, offset=9)
    b.alb = b.alb * (0.85 + 0.25 * sid)[..., None] * (1 - j * 0.55)[..., None]
    b.hgt = (b.hgt - j * 0.05).astype(F32)
    fill, lines = Layer(g), Layer(g)
    for side in (-1, 1):
        wing(side, fill, lines, rng)
    f, l = fill.read(), lines.read()
    keep = smoothstep(0.5, 2.0, b.ad)
    m = np.clip(f * 4, 0, 1) * keep
    l = l * keep * m
    tone = n.fbm(X, Y, 2.5, 4, offset=7)
    col = norm_lum(b.surface('Thanatos_SlabTile', 7.0, 0.15, C(0.95, 0.92, 1.1)), 0.27) * (0.35 + 0.75 * f)[..., None] * (0.7 + 0.6 * tone)[..., None]
    worn = 1 - 0.45 * smoothstep(0.55, 0.78, n.fbm(X, Y, 4.0, 4, offset=8))
    b.alb = lerp(b.alb, col, m * 0.9 * worn)
    b.alb = lerp(b.alb, C(0.015, 0.014, 0.02), l * 0.8 * worn)
    b.hgt = (b.hgt + blurf(m, 0.15, g) * 0.12 + f * m * 0.06 - l * 0.1).astype(F32)
    # soot where torches were put out against the stone
    so = Layer(g)
    for x, y in scatter_points(rng, 9, (-54, 54, -14, 32), margin_keep(3.0), 11.0):
        blob(so, rng, x, y, rng.uniform(0.7, 1.3), 14, 0.4)
    b.shade(blurf(so.read(), 0.5, g) * 0.75)
    b.foot(34.4)
    b.slab_lanes('Thanatos_SlabTile', size=14.0, mean=0.115, w=9.0, h=5.0, tint=C(0.94, 0.92, 1.1), calm=0.55)
    b.save(preview, side=(36.0, 66.0))
    back_edge()


def back_edge():
    e = Edge(NAME, 243)
    st = e.mat('Stele', 10.0)
    e.face('Dark', 'Thanatos_SlabTile', 38.6, 0.09, tint=C(0.9, 0.9, 1.15), top=14.0, size=8.0, lean=0.1, bulk=0.8, disp=0.2, fall=3.5, glow=0.25,
           floor=0.05)
    x = -70.0
    while x < 72:
        w = e.rng.uniform(1.5, 2.5)
        h = e.rng.uniform(4.0, 6.5)
        y = 35.4 + e.rng.uniform(0, 1.4)
        e.be.box(st, x - w - 0.35, x + w + 0.35, y - 0.35, y + 1.0, 0, 0.6)
        e.be.box(st, x - w, x + w, y, y + 0.7, 0.6, h, batter=0.03)
        e.be.box(st, x - w - 0.3, x + w + 0.3, y - 0.2, y + 0.8, h, h + 0.45)                    # moulding
        e.be.box(st, x - w * 0.55, x + w * 0.55, y - 0.1, y + 0.7, h + 0.45, h + 0.95)
        x += w * 2 + e.rng.uniform(1.6, 4.4)

    def carve(c, a):                                                   # a sunk panel with lines of names
        rows = (np.abs((c.Y * 1.9) % 1.0 - 0.5) < 0.13) & (c.Y > 1.5) & (c.Y < 4.2)
        return a * (1 - rows * 0.5 * (e.n.fbm(c.X * 3, c.Y, 0.5, 2, offset=81) > 0.42))[..., None]
    e.skin(st, 'Judges_StoneTile', 0.3, size=4.0, tint=C(0.96, 0.95, 1.05), fall=5.5, glow=0.6, floor=0.1, extra=carve)
    e.save()
