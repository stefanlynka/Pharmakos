"""The Serpent (boss): the meadow where she stepped in the way. Long dark grass, pressed flat, and in it the serpent
itself, lying right round the arena with its head almost at its tail: you don't see it at first, then you do.
Back edge: the bank of the meadow, standing grass and thorn, black behind."""
from launchkit import *  # noqa

NAME = 'Serpent'


def paint(preview=False):
    b = Board(NAME, 211)
    g, n, X, Y = b.g, b.n, b.X, b.Y
    b.floor('Serpent_GrassTile', size=13.0, mean=0.125, tint=C(1.0, 1.0, 0.8), calm=0.55, relief=0.1)

    # the body: clockwise from the tail (right side, low) round to the head (right side, higher)
    P = ring_path(off=6.2, wiggle=1.25, waves=11)[::-1]
    k = int(np.argmin(np.hypot(P[:, 0] - 36.5, P[:, 1] - 4.0)))
    P = np.roll(P, -k, 0)
    end = int(np.argmin(np.hypot(P[:, 0] - 37.0, P[:, 1] - 12.5)))
    P = P[:end]
    d, s, L = along(g, P, reach=6.0)
    u = L - s                                         # distance back from the snout
    w = 0.14 + 2.35 * smoothstep(0.0, L * 0.4, s)
    neck = 1.5 + (w - 1.5) * smoothstep(5.0, 13.0, u)
    head = 2.75 * np.sqrt(np.clip(1 - (1 - np.clip(u / 3.9, 0, 1)) ** 2, 0, 1)) * (1 - 0.42 * smoothstep(3.4, 7.0, u))
    w = np.where(u < 13.0, neck, w)
    w = np.where(u < 7.0, np.maximum(head, neck * smoothstep(5.0, 7.0, u)), w).astype(F32)
    grass = lum(b.alb)
    tuft = (grass / max(float(grass.mean()), 1e-4) - 1.0)
    edge = np.abs(d) + np.clip(tuft, -0.5, 1.4) * 0.75
    m = 1 - smoothstep(w - 0.16, w + 0.1, edge)
    t = np.clip(np.abs(d) / np.maximum(w, 0.05), 0, 1)
    dome = np.sqrt(np.clip(1 - t * t, 0, 1))
    scales = sample_tiled(tile('Serpent_ScaleTile.png'), s, d, 4.2)
    scales = norm_lum(desaturate(scales, 0.35) * C(0.98, 1.0, 0.8), 0.105)
    diamonds = smoothstep(-0.12, 0.12, 0.62 - np.abs((s / 4.4) % 1.0 - 0.5) * 1.5 - t * 0.55)
    col = lerp(scales * C(1.25, 1.12, 0.8), scales * 0.5, diamonds)
    side = np.clip(0.75 + 0.5 * d / np.maximum(w, 0.05) * np.where(Y > 10.6, 1.0, -1.0), 0.45, 1.25)
    col = col * (0.25 + 0.85 * dome * side)[..., None]
    b.put(m, col, height=(dome * w * 0.32 * m + (tile_height(scales, g, 0.12) * m)).astype(F32), shadow=0.75, blur=0.7)
    # the eyes: two small dull embers
    eye = np.clip(1 - np.hypot(np.abs(d) - 1.45, (u - 3.0) * 0.8) / 0.4, 0, 1) * (u < 5) * m
    slit = np.clip(1 - np.abs(np.abs(d) - 1.45) / 0.09, 0, 1)
    b.alb = lerp(b.alb, C(0.42, 0.27, 0.05), np.clip(eye * 2, 0, 1) * (1 - slit * 0.9))
    b.glow(C(0.22, 0.13, 0.02) * (eye * (1 - slit * 0.9))[..., None])

    b.foot(34.6)
    b.lanes('Serpent_GrassTile', size=13.0, mean=0.155, tint=C(1.05, 1.0, 0.78), calm=0.62)
    b.save(preview)
    back_edge()


def back_edge():
    e = Edge(NAME, 213)
    e.face('Bank', 'Serpent_GrassTile', 35.4, 0.15, tint=C(1.0, 1.0, 0.8), top=14.0, size=7.0, lean=0.55, bulk=2.4, bulk_scale=7.0,
           disp=0.7, foot_wave=2.0, fall=4.5, glow=0.6)
    # long blades leaning out of the bank
    m = e.mat('Blade', 6.0)
    for _ in range(620):
        x = e.rng.uniform(-70, 70)
        y = 35.0 + e.rng.uniform(-0.8, 1.2) + (0.8 if not clear_of_enemy(x) else 0)
        h = e.rng.uniform(1.2, 4.2)
        e.be.strand(m, x, y, 0.0, h, e.rng.uniform(0.07, 0.16), sway=e.rng.normal(0.3, 0.7))
    e.skin(m, (C(0.1, 0.13, 0.05), C(0.24, 0.25, 0.1)), 0.17, fall=4.5, glow=0.5)
    e.save()
