"""The kit behind the launch encounters' boards (recipes/serpent.py ... recipes/hundredhanders.py).

Each of those boards is: one hue, one floor from a generated tile (genkit), ONE signature motif drawn large in the margins
(a serpent lying round the arena, a ring of peacock eyes, Medusa's whirl of scales...), and a back edge. `Board` holds the
steps they share, so a recipe is mostly its motif:

    b = Board('Serpent', 211)
    b.floor('Serpent_GrassTile', size=11, mean=0.12, tint=C(0.95, 1.0, 0.8))
    ...draw the motif on b.alb / b.hgt with b.X, b.Y, b.ad (distance outside the arena)...
    b.lanes('Serpent_GrassTile', size=11, mean=0.15)
    b.save(preview)

Motifs that run round the arena or along a path use `ring` / `along`: (d, s) = distance off the line and distance along it,
so a pattern (scales, a wreath, ruts) can be laid out straight and comes out bent.
"""
import math
import os

import numpy as np

from boardkit import *  # noqa
from boardgen import F32, blurf, lerp, smoothstep, Canvas, Noise
from genkit import (tile, lum, norm_lum, two_scale, tile_height, edge_fade, falloff, RockFace, AshlarWall, boulder,  # noqa
                    patch_mix)

WARM = C(0.92, 1.0, 1.1)       # the combat spots are red-orange: cool hues need this push to still read as cool


def dens(img):
    """Mean brightness of an image, for matching another tile to it."""
    return float(lum(img).mean())


def ring_path(off=5.0, wiggle=0.0, waves=9, corner=3.0, step=0.1, phase=0.0, gap=None):
    """Points of a rounded rectangle running round the arena `off` units outside it, counter-clockwise from the bottom
    left; wiggle/waves make it snake in and out. Returns (N, 2)."""
    x0, x1, y0, y1 = ARENA
    r = corner + off
    cx0, cx1, cy0, cy1 = x0 + corner, x1 - corner, y0 + corner, y1 - corner
    pts, nrm = [], []

    def line(a, b, nn):
        n = max(2, int(math.dist(a, b) / step))
        for i in range(n):
            t = i / n
            pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            nrm.append(nn)

    def arc(cx, cy, a0):
        n = max(2, int(r * math.pi / 2 / step))
        for i in range(n):
            a = a0 + math.pi / 2 * i / n
            pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
            nrm.append((math.cos(a), math.sin(a)))
    line((cx0, cy0 - r), (cx1, cy0 - r), (0, -1))
    arc(cx1, cy0, -math.pi / 2)
    line((cx1 + r, cy0), (cx1 + r, cy1), (1, 0))
    arc(cx1, cy1, 0)
    line((cx1, cy1 + r), (cx0, cy1 + r), (0, 1))
    arc(cx0, cy1, math.pi / 2)
    line((cx0 - r, cy1), (cx0 - r, cy0), (-1, 0))
    arc(cx0, cy0, math.pi)
    P, N = np.array(pts, F32), np.array(nrm, F32)
    if wiggle:
        t = np.arange(len(P)) / len(P) * 2 * math.pi
        P = P + N * (np.sin(t * waves + phase) * wiggle)[:, None]
    return P


def ring_ds(X, Y, off):
    """(d, s, length) for the ring `off` units outside the arena, worked out directly (exact, and usable on any points,
    such as a mosaic's cell centres): d outward from the ring, s counter-clockwise from the bottom left."""
    x0, x1, y0, y1 = ARENA
    k = 3.0
    cx0, cx1, cy0, cy1 = x0 + k, x1 - k, y0 + k, y1 - k
    W, H = cx1 - cx0, cy1 - cy0
    r = k + off
    q = r * math.pi / 2
    dx, dy = X - np.clip(X, cx0, cx1), Y - np.clip(Y, cy0, cy1)
    a = np.arctan2(dy, dx)
    d = np.hypot(dx, dy) - r
    s = np.where(dx == 0, np.where(dy <= 0, X - cx0, W + 2 * q + H + (cx1 - X)), 0.0)
    s = np.where((dx > 0) & (dy < 0), W + r * (a + math.pi / 2), s)
    s = np.where((dx > 0) & (dy == 0), W + q + (Y - cy0), s)
    s = np.where((dx > 0) & (dy > 0), W + q + H + r * a, s)
    s = np.where((dx < 0) & (dy > 0), 2 * W + 2 * q + H + r * (a - math.pi / 2), s)
    s = np.where((dx < 0) & (dy == 0), 2 * W + 3 * q + H + (cy1 - Y), s)
    s = np.where((dx < 0) & (dy < 0), 2 * W + 3 * q + 2 * H + r * (a + math.pi), s)
    return d.astype(F32), s.astype(F32), 2 * W + 2 * H + 4 * q


def smooth_path(ctrl, step=0.1, closed=False):
    """Catmull-Rom curve through control points."""
    c = [np.array(p, np.float64) for p in ctrl]
    c = [c[-1]] + c + [c[0], c[1]] if closed else [2 * c[0] - c[1]] + c + [2 * c[-1] - c[-2]]
    out = []
    for i in range(1, len(c) - 2):
        p0, p1, p2, p3 = c[i - 1], c[i], c[i + 1], c[i + 2]
        n = max(2, int(np.linalg.norm(p2 - p1) / step))
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                              + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    return np.array(out, F32)


def along(g, path, reach=8.0, scale=2):
    """(d, s, length): signed distance to a path and distance along it for every pixel (d = 99 beyond reach)."""
    from scipy.spatial import cKDTree
    from PIL import Image
    seg = np.linalg.norm(np.diff(path, axis=0), axis=1)
    cum = np.concatenate([[0], np.cumsum(seg)]).astype(F32)
    X, Y = g.X[::scale, ::scale], g.Y[::scale, ::scale]
    dist, idx = cKDTree(path).query(np.stack([X.ravel(), Y.ravel()], 1), distance_upper_bound=reach, workers=2)
    ok = idx < len(path)
    i = np.where(ok, idx, 0)
    tan = np.gradient(path, axis=0)
    tan /= np.maximum(np.linalg.norm(tan, axis=1, keepdims=True), 1e-6)
    dx, dy = X.ravel() - path[i, 0], Y.ravel() - path[i, 1]
    d = np.where(ok, dx * -tan[i, 1] + dy * tan[i, 0], 99.0)
    s = np.where(ok, cum[i] + dx * tan[i, 0] + dy * tan[i, 1], 0.0)
    # past an open path's ends the offset along the tangent counts as distance too
    gap = np.where(ok, np.sqrt(np.maximum(dist ** 2 - d ** 2, 0)), 0)
    d = np.where(gap > 0.5, np.sign(d + 1e-6) * np.maximum(np.abs(d), dist), d)
    up = lambda a: np.kron(a.reshape(X.shape).astype(F32), np.ones((scale, scale), F32))[:g.h, :g.w]
    D, S = up(d), up(s)
    near = np.abs(D) < reach - 0.5
    D = np.where(near, blurf(np.where(near, D, 0), 0.03, g), D)
    return D.astype(F32), S, float(cum[-1])


class Board:
    def __init__(self, name, seed):
        self.name = name
        self.folder = os.path.join(OUT, name)
        self.g, self.lane = new_canvases()
        self.n = Noise(seed)
        self.rng = np.random.default_rng(seed)
        self.X, self.Y = self.g.X, self.g.Y
        self.ad = arena_dist(self.X, self.Y)
        self.em = None
        self.smooth = np.full(self.X.shape, 0.12, F32)

    # -------------------------------------------------------------- ground ---
    def surface(self, t, size, mean, tint=None, offset=11, rot=(0.3, 2.2), single=False):
        t = tile(t + '.png') if isinstance(t, str) else t
        a = sample_tiled(t, self.X, self.Y, size, rot[0]) if single else two_scale(self.n, t, self.X, self.Y, size, offset, rot)
        if tint is not None:
            a = a * tint
        return norm_lum(a, mean)

    def floor(self, t, size, mean, tint=None, calm=0.5, relief=0.1, rolls=0.3, offset=11, rot=(0.3, 2.2), single=False,
              calm_edge=(5.0, -1.0)):
        """The ground from a tile: a target brightness, its texture calmed toward its own colour under the arena."""
        n, X, Y = self.n, self.X, self.Y
        a = self.surface(t, size, mean, tint, offset, rot, single)
        self.calm = smoothstep(calm_edge[0], calm_edge[1], self.ad) * calm
        a = lerp(a, np.broadcast_to(a.reshape(-1, 3).mean(0), a.shape), self.calm)
        big = n.fbm(X, Y, 16, 4, offset=1)
        self.alb = (a * (0.8 + 0.4 * big)[..., None]).astype(F32)
        self.hgt = (big * rolls + tile_height(a, self.g, relief) * (1 - self.calm * 0.7)).astype(F32)

    def mask_ring(self, inner, outer, soft=1.0):
        """1 between two distances outside the arena."""
        return smoothstep(inner - soft, inner + soft, self.ad) * (1 - smoothstep(outer - soft, outer + soft, self.ad))

    def put(self, mask, col, height=0.0, shadow=0.5, blur=0.25):
        """Lays something on the ground: contact shadow, colour, height."""
        self.alb, self.hgt = apply_object(self.g, self.alb, self.hgt, mask, mask * height if np.isscalar(height) else height,
                                          col, shadow=shadow, shadow_blur=blur)

    def inlay(self, mask, col, sink=0.02, wear=0.3):
        """Sets a pattern into the floor (mosaic, inlaid stone), rubbed away here and there."""
        w = mask * (1 - wear * smoothstep(0.45, 0.75, self.n.fbm(self.X, self.Y, 1.6, 4, offset=33)))
        self.alb = lerp(self.alb, col, w)
        self.hgt = (self.hgt - w * sink).astype(F32)
        return w

    def shade(self, amount):
        self.alb = (self.alb * (1 - np.clip(amount, 0, 1))[..., None]).astype(F32)

    def glow(self, col):
        self.em = col if self.em is None else self.em + col

    def foot(self, y, amount=0.5, reach=1.8):
        """Contact shadow where the back edge stands."""
        self.shade(smoothstep(y - reach, y, self.Y) * amount)

    # --------------------------------------------------------------- lanes ---
    def lanes(self, t, size, mean, tint=None, calm=0.5, relief=0.05, rot=0.3, smooth=0.1):
        n, L = self.n, self.lane
        t = tile(t + '.png') if isinstance(t, str) else t
        a = sample_tiled(t, L.WX, L.WY, size, rot)
        if tint is not None:
            a = a * tint
        a = norm_lum(lerp(a, np.broadcast_to(a.reshape(-1, 3).mean(0), a.shape), calm), mean)
        self.lalb = (a * (0.9 + 0.2 * n.fbm(L.WX, L.WY, 7, 3, offset=970))[..., None]).astype(F32)
        self.lhgt = tile_height(self.lalb, L, relief)
        self.lsmooth = np.full(L.WX.shape, smooth, F32)

    def slab_lanes(self, t, size, mean, w=6.0, h=5.0, gap=0.06, **kw):
        """Lanes paved with the tile: long slabs, thin joints."""
        self.lanes(t, size, mean, **kw)
        j, sid, _ = flagstones(self.n, self.lane.WX, self.lane.WY, w, h, gap=gap, offset=40)
        self.lalb = self.lalb * (0.9 + 0.2 * sid)[..., None] * (1 - j * 0.6)[..., None]
        self.lhgt = (self.lhgt - j * 0.05).astype(F32)

    # ---------------------------------------------------------------- save ---
    def save(self, preview=False, side=(30.0, 62.0), cav=0.35):
        a = edge_fade(self.X, self.Y, self.alb, side=side)
        a = a * (1 - cavity(self.hgt, self.g, 0.5, 2.0)[..., None] * cav)
        finish(self.folder, self.name, self.g, a, self.hgt, self.smooth, self.em, self.lane, self.lalb, self.lhgt,
               self.lsmooth, preview=preview)


# ------------------------------------------------------------- back edges ---
class Edge:
    """The 3D piece along the far edge (backedge.BackEdge) with the materials' painting folded in."""

    def __init__(self, name, seed):
        from backedge import BackEdge
        self.name = name
        self.folder = os.path.join(OUT, name)
        self.n = Noise(seed)
        self.rng = np.random.default_rng(seed)
        self.be = BackEdge(name)

    def mat(self, name, tex_h=14.0, self_light=0.0):
        from backedge import Material
        return self.be.material(Material(name, tex_h=tex_h, self_light=self_light))

    def face(self, name, t, y, mean, tint=None, top=14.0, size=6.0, lean=0.35, bulk=1.6, bulk_scale=6.0, disp=0.5,
             foot_wave=0.8, recesses=(), fall=4.5, glow=0.6, floor=0.08, offset=300, step=0.3, extra=None):
        """A wall of anything (rock, thorns, wheat, cloth) from one tile, pushed into relief by its own light and dark."""
        from backedge import save_material
        m = self.mat(name, top)
        f = RockFace(m, self.n, tile(t + '.png'), y, top=top, lean=lean, bulk=bulk, bulk_scale=bulk_scale, disp=disp, size=size,
                     offset=offset, foot_wave=foot_wave, recesses=recesses)
        f.mesh(self.be, step=step, h_step=step)
        a = norm_lum(f.alb * tint if tint is not None else f.alb, mean)
        if extra is not None:
            a = extra(f.canvas, a)
        save_material(self.folder, m, *self._order(f.paint(alb=a, top=fall, glow=glow, floor=floor)))
        return m

    @staticmethod
    def _order(p):
        alb, hgt, em, sm = p
        return alb, hgt, sm, em

    def skin(self, m, t, mean, size=3.0, tint=None, fall=5.0, glow=0.55, floor=0.12, relief=0.15, rot=0.0, extra=None):
        """Paints a material built from primitives (columns, posts, stones) with a tile (a name, an array or a colour pair)."""
        from backedge import save_material
        c = m.elev_canvas()
        n = self.n
        if isinstance(t, str):
            a = sample_tiled(tile(t + '.png'), c.X, c.Y, size, rot)
        else:
            a = lerp(t[0], t[1], np.clip(n.fbm(c.X, c.Y, 0.8, 5, offset=71) * 1.4 - 0.2, 0, 1))
        a = norm_lum(a * tint if tint is not None else a, mean)
        if extra is not None:
            a = extra(c, a)
        em, am = falloff(n, c.X, c.Y, top=fall, glow=glow, floor=floor)
        save_material(self.folder, m, (a * am[..., None]).astype(F32), tile_height(a, c, relief),
                      np.full(c.X.shape, 0.12, F32), emission=(a * em[..., None]).astype(F32))

    def save(self):
        self.be.save(self.folder)


def clear_of_enemy(x, margin=0.0):
    """True where something may stand forward of the far edge: off the enemy's portrait and its gold."""
    return not (-11 - margin < x < 32 + margin)
