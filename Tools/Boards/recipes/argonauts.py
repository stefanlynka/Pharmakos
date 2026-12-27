"""The Argonauts: the fight is on the deck of the Argo. Weathered planks run the length of the board, the gunwales curve in
toward bow and stern, the oars reach out over black water, and at the far edge the Clashing Rocks stand on either side."""
from launchkit import *  # noqa

NAME = 'Argonauts'


def hull(X):
    """(bottom, top) of the deck at x."""
    t = np.clip(np.abs(X) / 66.0, 0, 1) ** 2.6
    return -6.4 + 13.9 * t, 29.6 - 12.2 * t


def grain():
    """One clean plank cut out of the tile and mirrored up, so the only seams on the deck are the ones drawn below."""
    t = tile('Argonauts_WoodTile.png')
    s = t[int(t.shape[0] * 0.40):int(t.shape[0] * 0.62)]
    return np.concatenate([s, s[::-1], s, s[::-1]])


def paint(preview=False):
    b = Board(NAME, 261)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor(grain(), size=15.0, mean=0.15, tint=C(0.98, 1.0, 0.98), calm=0.4, relief=0.08, rolls=0.05, rot=(0.0, 0.0))
    # real planks over the tile, each its own tone, with pegs
    p = Y / 2.1
    pid = np.floor(p).astype(np.int64)
    xs = X + n.cellhash(pid, pid * 5, 0) * 40
    bid = np.floor(xs / 23.0).astype(np.int64)
    seam = np.minimum(np.minimum(p % 1.0, 1 - p % 1.0) * 2.1, np.minimum(xs % 23.0, 23.0 - xs % 23.0))
    sm = 1 - smoothstep(0.03, 0.12, seam)
    b.alb = b.alb * (0.78 + 0.42 * n.cellhash(pid * 3 + bid, bid + pid, 2))[..., None]
    b.alb = lerp(b.alb, C(0.018, 0.016, 0.015), sm * 0.8)
    b.hgt = (b.hgt - sm * 0.08).astype(F32)
    ex = np.minimum(xs % 23.0, 23.0 - xs % 23.0)
    peg = smoothstep(0.16, 0.1, np.hypot(ex - 0.6, (np.abs((p % 1.0) - 0.5) - 0.25) * 2.1))
    b.alb = lerp(b.alb, C(0.03, 0.026, 0.022), peg * 0.8)

    lo, hi = hull(X)
    out = np.maximum(lo - Y, Y - hi)                              # > 0 overboard
    # the sea: black-green swell with torn foam along the hull
    sw = n.fbm(X * 0.55 + 3, Y * 1.3, 4.5, 5, offset=20)
    ridge = n.ridged(X * 0.5, Y * 1.2, 5.0, 4, offset=21)
    sea = lerp(C(0.008, 0.02, 0.026), C(0.035, 0.075, 0.085), sw)
    foam = smoothstep(0.72, 0.9, ridge) * 0.35 + smoothstep(2.6, 0.2, out + (n.fbm(X, Y, 1.2, 4, offset=22) - 0.5) * 2.6) * 0.7
    sea = lerp(sea, C(0.2, 0.25, 0.25), np.clip(foam, 0, 1) * smoothstep(0.3, 0.6, n.fbm(X, Y, 0.5, 4, offset=23)))
    over = smoothstep(-0.05, 0.1, out)
    b.alb = lerp(b.alb, sea, over)
    b.hgt = (b.hgt * (1 - over) + over * (sw * 0.5 - 1.0)).astype(F32)
    # the oars, shipped out over the water
    ol, bl = Layer(g), Layer(g)
    for x in np.arange(-46, 47, 5.75):
        l0, h0 = hull(np.float32(x))
        for y0, dr in ((float(l0), -1), (float(h0), 1)):
            a = math.radians(90 * dr + rng.normal(0, 3) - x * 0.25 * dr)
            ca, sa = math.cos(a), math.sin(a)
            ol.line([(x, y0 - sa * 0.8), (x + ca * 9.5, y0 + sa * 9.5)], 0.32)
            bl.poly([(x + ca * 8.6 - sa * 0.3, y0 + sa * 8.6 + ca * 0.3), (x + ca * 13 - sa * 0.62, y0 + sa * 13 + ca * 0.62),
                     (x + ca * 13 + sa * 0.62, y0 + sa * 13 - ca * 0.62), (x + ca * 8.6 + sa * 0.3, y0 + sa * 8.6 - ca * 0.3)])
    om = np.maximum(ol.read(), bl.read())
    b.put(om, C(0.17, 0.135, 0.095) * (0.6 + 0.6 * n.fbm(X, Y, 0.7, 3, offset=24))[..., None], height=0.5, shadow=0.6, blur=0.4)
    # the gunwale: a heavy rounded rail, painted ochre-red once, with thole pins
    rail = np.abs(out + 0.55)
    rm = 1 - smoothstep(0.72, 0.84, rail)
    dome = np.sqrt(np.clip(1 - (rail / 0.84) ** 2, 0, 1))
    wood = norm_lum(sample_tiled(tile('Wood_BoardTile.png'), X, Y, 7.0), 0.15)
    paint_ = smoothstep(0.42, 0.62, n.fbm(X, Y, 1.4, 4, offset=25))
    rc = lerp(wood, wood * C(1.0, 0.62, 0.42), paint_ * 0.7) * (0.45 + 0.75 * dome)[..., None]
    b.put(rm, rc, height=(dome * 0.55 * rm).astype(F32), shadow=0.65, blur=0.6)
    pins = Layer(g)
    for x in np.arange(-43.1, 44, 5.75):
        l0, h0 = hull(np.float32(x))
        pins.ellipse(x, float(l0) + 0.5, 0.3, 0.3)
        pins.ellipse(x, float(h0) - 0.5, 0.3, 0.3)
    b.put(pins.read(), C(0.05, 0.042, 0.035), height=0.6, shadow=0.4, blur=0.15)
    # coiled ropes
    rp = Layer(g)
    for x, y, r in ((-39.5, 26.0, 2.3), (41.0, 1.5, 2.1), (40.0, 25.5, 1.7)):
        pts = [(x + math.cos(t) * r * (0.25 + 0.75 * t / 25.1), y + math.sin(t) * r * (0.25 + 0.75 * t / 25.1)) for t in np.arange(0, 25.1, 0.18)]
        rp.line(pts, 0.3)
    rpm = rp.read()
    twist = 0.65 + 0.35 * np.sin((X + Y) * 9.0)
    b.put(rpm, C(0.24, 0.2, 0.145) * twist[..., None], height=(np.clip(blurf(rpm, 0.07, g) * 1.4, 0, 1) * rpm * 0.25).astype(F32), shadow=0.6, blur=0.2)
    b.foot(36.5, 0.5)
    b.lanes(grain(), size=15.0, mean=0.17, tint=C(1.0, 1.0, 0.96), calm=0.5, rot=0.0)
    ly = b.lane.WY / 2.1
    lsm = 1 - smoothstep(0.03, 0.1, np.minimum(ly % 1.0, 1 - ly % 1.0) * 2.1)
    lp = np.floor(ly).astype(np.int64)
    b.lalb = lerp(b.lalb * (0.88 + 0.22 * n.cellhash(lp, lp * 3, 2))[..., None], C(0.03, 0.026, 0.022), lsm * 0.6)
    b.lhgt = (b.lhgt - lsm * 0.05).astype(F32)
    b.save(preview)
    back_edge()


def back_edge():
    """The Clashing Rocks: one great face to either side, and between them only the dark sea."""
    from backedge import save_material
    e = Edge(NAME, 263)
    m = e.mat('Rocks', 16.0)
    foot = lambda x: 36.6 + 9.0 * float(smoothstep(23.0, 9.0, np.float32(abs(x + 4.0))))
    f = RockFace(m, e.n, tile('Cliffs_RockTile.png'), foot, top=16.0, lean=0.22, bulk=3.0, bulk_scale=6.0, disp=0.8, size=7.0, offset=310, foot_wave=2.0)
    f.mesh(e.be, step=0.3, h_step=0.3)
    foam = lambda c, a: lerp(a, C(0.2, 0.25, 0.25), (1 - smoothstep(0.15, 0.7, c.Y + (e.n.fbm(c.X, c.Y, 0.7, 3, offset=9) - 0.5))) * 0.6)
    alb, hgt, em, sm = f.paint(alb=foam(f.canvas, norm_lum(f.alb * C(0.85, 1.0, 1.05), 0.24)), top=4.0, glow=0.45, floor=0.05, side=(16.0, 60.0))
    save_material(e.folder, m, alb, hgt, sm, emission=em)
    e.save()
