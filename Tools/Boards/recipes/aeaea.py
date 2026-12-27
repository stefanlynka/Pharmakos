"""Aeaea: the floor of Circe's house, violet flagstones with thyme and purple flowers in the joints. Someone walked in from the
door and round the hall: bare human feet, then the steps get shorter, and by the time they reach the sty they are trotters.
Back edge: the house of polished stone, its open door, and her roses grown over the walls."""
from launchkit import *  # noqa

NAME = 'Aeaea'
DOOR = -37.0


def paint(preview=False):
    b = Board(NAME, 301)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Judges_StoneTile', size=12.0, mean=0.125, tint=C(0.98, 0.83, 1.16), calm=0.45, relief=0.05, rolls=0.2)
    wx, wy = n.warp(X, Y, 3.0, 0.35, offset=37)
    j, sid, _ = flagstones(n, wx, wy, 7.0, 4.8, gap=0.2, jitter=0.5, offset=12)
    b.alb = b.alb * (0.76 + 0.42 * sid)[..., None]
    b.shade(j * 0.8)
    b.hgt = (b.hgt - j * 0.1).astype(F32)
    # thyme in the joints, spilling over the stones here and there, in flower
    grow = blurf(j, 0.42, g) * 2.8 * smoothstep(0.36, 0.6, n.fbm(X, Y, 4.5, 4, offset=38)) + (n.fbm(X, Y, 0.45, 4, offset=39) - 0.5) * 0.9
    gm = smoothstep(0.34, 0.52, grow) * (0.35 + 0.65 * smoothstep(-1.0, 3.0, b.ad))
    herb = b.surface('Hedge_Tile', 3.0, 0.095, C(0.8, 1.05, 0.85), offset=40)
    herb = desaturate(herb, 0.1)
    b.put(gm, herb, height=(gm * (0.12 + tile_height(herb, g, 0.12))).astype(F32), shadow=0.6, blur=0.2)
    fl = Layer(g)
    pts = dense_points(rng, 9000, (-60, 60, -18, 36))
    px = ((pts[:, 0] + 68) * g.ppu).astype(int).clip(0, g.w - 1)
    py = ((44 - pts[:, 1]) * g.ppu).astype(int).clip(0, g.h - 1)
    for x, y in pts[(gm[py, px] > 0.7) & (rng.random(len(pts)) < 0.55)]:
        fl.ellipse(x, y, rng.uniform(0.09, 0.17), rng.uniform(0.09, 0.15), int(rng.uniform(110, 255)), n=8)
    fm = fl.read()
    b.alb = lerp(b.alb, C(0.31, 0.17, 0.4) * (0.4 + 0.7 * fm)[..., None], smoothstep(0.1, 0.35, fm))
    # wine from the cup, soaked in
    w = Layer(g)
    for x, y, r in ((-43, 27, 2.6), (-40, 24.5, 1.2), (-45.5, 23.5, 0.8)):
        blob(w, rng, x, y, r, 18, 0.45)
    wm = blurf(w.read(), 0.3, g)
    b.alb = lerp(b.alb, b.alb * C(0.6, 0.25, 0.42), wm * 0.8)

    # the walk: door -> down the left side -> across the near side -> up the right, to the far right corner
    P = smooth_path([(DOOR, 34.5), (-36.8, 28), (-36.0, 18), (-36.3, 6), (-34, -4), (-25, -6.6), (-10, -6.2), (8, -6.6), (24, -6.4), (34, -4.2),
                     (37, 4), (36.4, 14), (38, 24), (40, 34)])
    seg = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    total = seg[-1]
    pr = Layer(g)
    s, k = 1.0, 0
    while s < total - 1:
        i = int(np.searchsorted(seg, s))
        t = P[min(i + 6, len(P) - 1)] - P[max(i - 6, 0)]
        an = math.atan2(t[1], t[0])
        q = s / total
        side = (1 if k % 2 else -1)
        off = 0.95 - 0.35 * q
        x, y = P[i, 0] - math.sin(an) * side * off, P[i, 1] + math.cos(an) * side * off
        if q < 0.4:
            footprint(pr, x, y, 2.5, an + side * -0.12)
        elif q < 0.6:                                               # on the way: a short foot, splitting in two
            z = (q - 0.4) / 0.2
            pr.ellipse(x - math.cos(an) * 0.5, y - math.sin(an) * 0.5, 0.42 * (1 - z * 0.5), 0.34 * (1 - z * 0.4), 255, an)
            hoofprint(pr, x + math.cos(an) * 0.35, y + math.sin(an) * 0.35, 1.5 - 0.2 * z, an)
        else:
            hoofprint(pr, x, y, 1.35, an)
        s += 3.3 - 1.9 * smoothstep(0.35, 0.65, np.float32(q))
        k += 1
    pm = pr.read() * smoothstep(0.2, 0.55, n.fbm(X, Y, 0.8, 3, offset=36) + 0.25)
    b.alb = lerp(b.alb, C(0.03, 0.02, 0.028), np.clip(pm * 0.85, 0, 1))
    b.hgt = (b.hgt - pm * 0.05).astype(F32)
    b.foot(34.6)
    b.slab_lanes('Judges_StoneTile', size=12.0, mean=0.145, w=7.5, h=5.0, tint=C(0.98, 0.86, 1.1), calm=0.6)
    b.save(preview)
    back_edge()


def back_edge():
    from backedge import save_material
    e = Edge(NAME, 303)
    wall = e.mat('House', 14.0)
    w = AshlarWall(wall, e.n, e.rng, tile('Judges_StoneTile.png') * C(0.95, 0.85, 1.05), 14.0, course=(1.2, 1.7), width=(3.0, 6.0), slant=0.04, beds=0.04,
                   openings=[(DOOR, 6.0)])
    w.mesh(e.be, 36.4, step=0.25, h_step=0.2)
    alb, hgt, em, sm = w.paint(top=4.5, glow=0.5, floor=0.07)
    # lamplight from inside, low in the doorway
    c = w.canvas
    lamp = w.hole * np.exp(-((c.X - DOOR) / 2.2) ** 2) * (1 - smoothstep(1.0, 7.0, c.Y))
    em = em + C(0.2, 0.11, 0.05) * lamp[..., None]
    save_material(e.folder, wall, alb, hgt, sm, emission=em)
    jamb = e.mat('Jamb', 14.0)
    for sx in (-1, 1):
        e.be.box(jamb, DOOR + sx * 3.6 - 0.6, DOOR + sx * 3.6 + 0.6, 35.9, 37.0, 0, 14.0)
    e.be.box(jamb, DOOR - 4.6, DOOR + 4.6, 35.2, 36.6, 0, 0.45)
    e.skin(jamb, 'Judges_StoneTile', 0.3, size=4.0, tint=C(1.0, 0.93, 1.02), fall=6.0, glow=0.55)
    # roses over the wall, in two banks
    m = e.mat('Roses', 9.0)
    for x0, x1, hh in ((-72, -46, 7.5), (30, 72, 6.5)):
        f = RockFace(m, e.n, tile('Hedge_Tile.png'), 36.0, top=9.0, lean=0.12, bulk=1.6, bulk_scale=3.0, disp=0.7, size=5.0, offset=330)
        top = lambda q, a_=x0, b_=x1, h_=hh: 0.4 + h_ * float(smoothstep(0.0, 7.0, np.float32(min(q - a_, b_ - q)))) * (0.7 + 0.6 * float(e.n.fbm(np.array([[q]], F32), np.array([[1.0]], F32), 5.0, 3, offset=88)[0, 0]))
        e.be.relief(m, x0, x1, lambda q: 35.6 + 0.8 * float(e.n.fbm(np.array([[q]], F32), np.array([[0.0]], F32), 4.0, 3, offset=87)[0, 0]), top, f.depth, step=0.3,
                    h_step=0.3, back=1.2)
    alb, hgt, em, sm = f.paint(alb=norm_lum(f.alb * C(1.0, 0.95, 0.95), 0.17), top=5.5, glow=0.55, floor=0.08)
    save_material(e.folder, m, alb, hgt, sm, emission=em)
    e.save()
