"""The River of Fire: Phlegethon, which burns without a sound. Cold black crust underfoot; on both sides and along the far edge
the river itself, slow, mostly skinned over, bright only where the skin splits. Kept low and away from the cards. Back edge: a
basalt wall with fire coming down it in threads."""
from launchkit import *  # noqa

NAME = 'Phlegethon'


def paint(preview=False):
    b = Board(NAME, 371)
    g, n, rng, X, Y = b.g, b.n, b.rng, b.X, b.Y
    b.floor('Phlegethon_CrustTile', size=12.0, mean=0.085, tint=C(0.98, 0.95, 0.98), calm=0.62, relief=0.13, rolls=0.4)
    lava = tile('Lava_Tile.png')
    left = smooth_path([(-62, 50), (-49, 36), (-41.5, 27), (-39.0, 16), (-41.5, 5), (-38.5, -5), (-44, -15), (-50, -28)])
    right = smooth_path([(64, 50), (50, 37), (42.5, 28.5), (39.5, 17), (42, 6), (39.0, -4), (44, -14), (48, -28)])
    d1, s1, _ = along(g, left, reach=9.0)
    d2, s2, _ = along(g, right, reach=9.0)
    use1 = np.abs(d1) < np.abs(d2)
    d, s = np.where(use1, d1, d2), np.where(use1, s1, s2 + 77)
    wd = 2.5 + (n.fbm(X, Y, 6, 3, offset=111) - 0.5) * 2.2
    a = np.abs(d + (n.fbm(X, Y, 2.0, 4, offset=112) - 0.5) * 1.6) / wd
    far = smoothstep(32.6, 34.0, Y + (n.fbm(X, Y, 5, 4, offset=113) - 0.5) * 4.0)
    riv = np.maximum(smoothstep(1.05, 0.9, a), far)
    heat = np.maximum(np.clip(1 - a, 0, 1), far * 0.8)
    flow = sample_tiled(lava, d * 1.0, s, 7.5)
    fire = smoothstep(0.32, 0.75, lum(flow))
    fire = fire * smoothstep(0.35, 0.6, n.fbm(X, Y, 3.0, 4, offset=114) + heat * 0.35)
    skin = b.alb * 0.45
    hot = lerp(C(0.34, 0.05, 0.012), C(0.62, 0.24, 0.05), fire)
    b.alb = lerp(b.alb, lerp(skin, hot, fire), riv)
    b.hgt = (b.hgt - riv * 0.35 + riv * (1 - fire) * 0.1).astype(F32)
    side = 1 - 0.45 * smoothstep(38.0, 58.0, np.abs(X))
    # warmth on the banks, and hairline cracks reaching toward the arena
    bank = np.clip(blurf((riv * fire).astype(F32), 1.1, g) * 1.5, 0, 1) * (1 - riv)
    crack = smoothstep(0.87, 0.95, n.ridged(X, Y, 5.0, 4, offset=115)) * smoothstep(1.5, 7.0, b.ad) * (1 - riv)
    near = np.clip(1 - np.abs(d) / 9.0, 0, 1)
    b.alb = lerp(b.alb, C(0.01, 0.008, 0.008), crack * 0.8)
    em = hot * (riv * fire * 0.55 * side)[..., None]
    em = em + C(0.075, 0.016, 0.004) * (bank * side)[..., None]
    em = em + C(0.3, 0.07, 0.015) * (crack * near ** 1.5 * side)[..., None]
    b.glow(em.astype(F32))
    b.foot(35.4, 0.0)
    b.lanes('Phlegethon_CrustTile', size=12.0, mean=0.11, tint=C(1.0, 0.96, 0.97), calm=0.8)
    b.save(preview)
    back_edge()


def back_edge():
    from backedge import save_material
    e = Edge(NAME, 373)
    m = e.mat('Basalt', 16.0)
    f = RockFace(m, e.n, tile('Underworld_BasaltTile.png'), 36.0, top=16.0, lean=0.18, bulk=2.6, bulk_scale=6.0, disp=0.8, size=7.0, offset=320, foot_wave=1.8)
    f.mesh(e.be, step=0.3, h_step=0.3)
    c = f.canvas
    alb, hgt, em, sm = f.paint(alb=norm_lum(desaturate(f.alb, 0.6), 0.15), top=4.0, glow=0.35, floor=0.05)
    n = e.n
    thr = np.zeros(c.X.shape, F32)
    for x0 in (-52, -44.5, -33, -23.5, 18, 31, 41.5, 49):
        xx = x0 + (n.fbm(np.full_like(c.X, x0), c.Y, 2.2, 4, offset=117) - 0.5) * 2.6
        w = 0.16 + 0.3 * n.fbm(np.full_like(c.X, x0 * 2), c.Y, 1.4, 3, offset=118) + 0.3 * (1 - smoothstep(0, 1.6, c.Y))
        thr = np.maximum(thr, 1 - smoothstep(w * 0.55, w, np.abs(c.X - xx)))
    k = thr * (0.12 + 0.88 * (1 - smoothstep(1.0, 7.0, c.Y)))
    glow = C(0.55, 0.17, 0.035) * k[..., None] + C(0.1, 0.022, 0.006) * (np.clip(blurf(thr, 0.7, c) * 1.6, 0, 1) * (1 - smoothstep(0.0, 6.0, c.Y)))[..., None]
    foot = C(0.14, 0.035, 0.008) * ((1 - smoothstep(0.0, 1.6, c.Y)) * (0.4 + 0.6 * n.fbm(c.X, c.Y, 2.0, 3, offset=119)))[..., None]
    fade = (1 - smoothstep(25.0, 62.0, np.abs(c.X)) * 0.8)[..., None]
    save_material(e.folder, m, alb, hgt, sm, emission=(em + (glow + foot) * fade).astype(F32))
    e.save()
