"""Bake the event krater's worn black glaze.

The krater's glaze (submesh 0 of Assets/Events/Krater/Krater.asset, built by Assets/Editor/KraterBuilder.cs) maps
u once round the pot and v along the whole profile by arc length (foot edge, up the outside, over the lip, down the
inside). This paints that map: Kiln Black glaze carrying the wear of a generated tile (Tools/Events/gen/
KraterGlazeWear_src.png: brushed-thin brownish streaks, hairline scratches, specks of clay showing through), plus a
few deliberate marks: the foot's outer edge left as bare clay (reserved, as on Attic pots) and chips along the lip.
Smoothness rides in the alpha (KraterGlaze.mat reads it from the albedo alpha): the glaze shines, worn streaks are
duller, bare clay is matte.

compose_frieze.py uses wear() too, so the black round the figures wears the same way.

    python Tools/Events/krater_glaze.py            # writes Assets/Events/Krater/KraterGlaze.png
"""
import math
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SOURCE = os.path.join(os.path.dirname(__file__), 'gen', 'KraterGlazeWear_src.png')
OUT = os.path.join(ROOT, 'Assets', 'Events', 'Krater', 'KraterGlaze.png')

# Outside profile (height, radius), foot to lip and down the inside: a copy of KraterBuilder.Outside.
PROFILE = [
    (0.000, 0.000), (0.000, 0.255), (0.010, 0.268), (0.028, 0.262), (0.044, 0.225), (0.060, 0.150),
    (0.085, 0.112), (0.120, 0.106), (0.150, 0.130), (0.185, 0.205), (0.220, 0.295), (0.255, 0.365),
    (0.290, 0.412), (0.320, 0.438), (0.333, 0.446), (0.343, 0.437), (0.355, 0.441),
    (0.360, 0.442), (0.420, 0.446), (0.500, 0.450), (0.600, 0.455), (0.700, 0.462), (0.800, 0.472),
    (0.860, 0.482), (0.900, 0.495),
    (0.930, 0.515), (0.955, 0.533), (0.970, 0.540), (0.981, 0.534), (0.984, 0.518), (0.972, 0.498),
    (0.900, 0.474), (0.700, 0.442), (0.500, 0.420), (0.420, 0.390), (0.385, 0.300), (0.375, 0.000),
]

WIDTH, HEIGHT = 2048, 1024
TILE_UNITS = 0.7            # one repeat of the wear tile, in krater units (the krater is 1 unit tall)
KILN = np.array([20, 17, 16], np.float32) / 255.0          # sRGB display values
THIN = np.array([58, 40, 30], np.float32) / 255.0          # glaze brushed thin: warm brown-black
CLAY = np.array([176, 98, 58], np.float32) / 255.0          # bare fired clay, darker than the painted terracotta
SMOOTH_GLAZE, SMOOTH_THIN, SMOOTH_CLAY = 1.0, 0.55, 0.2     # alpha, scaled by the material's Smoothness


def _blur(a, sigma):
    """Gaussian blur of a periodic 2D array (FFT, wraps)."""
    h, w = a.shape
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.rfftfreq(w)[None, :]
    g = np.exp(-2.0 * (math.pi * sigma) ** 2 * (fx ** 2 + fy ** 2))
    return np.fft.irfft2(np.fft.rfft2(a) * g, s=a.shape)


def _tileable(img, blend=0.25):
    h, w = img.shape[:2]
    shifted = np.roll(np.roll(img, h // 2, 0), w // 2, 1)
    yy = np.abs(np.arange(h, dtype=np.float32) / (h - 1) - 0.5) * 2
    xx = np.abs(np.arange(w, dtype=np.float32) / (w - 1) - 0.5) * 2
    edge = np.maximum(yy[:, None], xx[None, :])
    t = np.clip((edge - (1 - blend * 2)) / (blend * 2), 0, 1)
    t = t * t * (3 - 2 * t)
    if img.ndim == 3:
        t = t[..., None]
    return img * (1 - t) + shifted * t


_cache = {}


def wear_tile():
    """(thin, speck): two tileable 0..1 maps from the source tile with its lighting taken out. thin = where the glaze
    is brushed thin (soft brownish streaks), speck = where clay shows through (small bright flecks)."""
    if 'tile' in _cache:
        return _cache['tile']
    a = np.asarray(Image.open(SOURCE).convert('RGB'), np.float32) / 255.0
    lum = a @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    lum = _tileable(lum)
    low = _blur(lum, 48.0) + 1e-3
    ratio = lum / low                                   # the tile's own detail, its baked shine and vignette gone
    thin = np.clip((ratio - 1.05) / 0.9, 0, 1)
    thin = _blur(thin, 1.2)
    speck = np.clip((ratio - 2.6) / 1.2, 0, 1)
    _cache['tile'] = (thin.astype(np.float32), speck.astype(np.float32))
    return _cache['tile']


def sample(tile, x, y):
    """Bilinear sample of a tileable map at pixel coordinates (wrapping)."""
    h, w = tile.shape
    x0 = np.floor(x).astype(np.int64)
    y0 = np.floor(y).astype(np.int64)
    fx, fy = x - x0, y - y0
    x0 %= w
    y0 %= h
    x1, y1 = (x0 + 1) % w, (y0 + 1) % h
    return (tile[y0, x0] * (1 - fx) * (1 - fy) + tile[y0, x1] * fx * (1 - fy)
            + tile[y1, x0] * (1 - fx) * fy + tile[y1, x1] * fx * fy)


def shade(thin, speck, clay=None):
    """Colour (sRGB 0..1, h x w x 3) and smoothness (0..1) of glaze given wear maps; clay (0..1) = bare clay."""
    t = (thin * 0.75)[..., None]
    col = KILN * (1 - t) + THIN * t
    smooth = SMOOTH_GLAZE + (SMOOTH_THIN - SMOOTH_GLAZE) * thin
    bare = speck if clay is None else np.maximum(speck, clay)
    col = col * (1 - bare[..., None]) + CLAY * bare[..., None]
    smooth = smooth * (1 - bare) + SMOOTH_CLAY * bare
    return col, smooth


def wear(rgb, units_per_pixel, black_mask):
    """Wears the black of an sRGB image (0..255 floats, h x w x 3) in place where black_mask (0..1) is set, with the
    tile repeating every TILE_UNITS; returns the smoothness map (0..1) for the whole image (black glaze shines, the
    rest is matte terracotta)."""
    thin, speck = wear_tile()
    h, w = rgb.shape[:2]
    tile_px = thin.shape[1] * units_per_pixel / TILE_UNITS
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    # Offset so the frieze doesn't share the body's exact pattern.
    th = sample(thin, xs * tile_px + 311, ys * tile_px + 177)
    sp = sample(speck, xs * tile_px + 311, ys * tile_px + 177) * 0.6
    col, smooth = shade(th, sp)
    m = black_mask[..., None]
    rgb[:] = rgb * (1 - m) + col * 255.0 * m
    return smooth * black_mask + 0.3 * (1 - black_mask)


def _noise1d(n, octaves, seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(n, np.float32)
    for o in range(octaves):
        k = 4 * 2 ** o
        pts = rng.uniform(-1, 1, k + 1)
        pts[-1] = pts[0]
        x = np.linspace(0, k, n, endpoint=False)
        i = np.floor(x).astype(int)
        f = x - i
        f = f * f * (3 - 2 * f)
        out += (pts[i] * (1 - f) + pts[i + 1] * f) / 2 ** o
    return out


def main():
    thin, speck = wear_tile()
    # Arc length of every profile point, normalised like the mesh's v.
    pts = np.array(PROFILE, np.float32)
    seg = np.linalg.norm(np.diff(pts, axis=0), axis=1)
    along = np.concatenate([[0], np.cumsum(seg)])
    length = float(along[-1])
    v_at = along / length

    # Texel (u, v) -> surface position: x along the circumference (at the local radius), y along the profile.
    us = (np.arange(WIDTH, dtype=np.float32) + 0.5) / WIDTH
    vs = (np.arange(HEIGHT, dtype=np.float32) + 0.5) / HEIGHT
    radius = np.interp(vs, v_at, pts[:, 1])
    radius = np.maximum(radius, 0.12)                      # the foot's underside shrinks to nothing: don't pinch
    U, V = np.meshgrid(us, vs)
    tile_w = thin.shape[1]
    # Round the pot the tile repeats a whole number of times at the bowl so u = 0 and 1 meet.
    repeats = max(1, round(2 * math.pi * 0.45 / TILE_UNITS))
    x = U * repeats * tile_w
    y = (V * length / TILE_UNITS) * tile_w
    # Narrower rings squeeze the tile a little; keep it, it reads like the potter's wheel tightening.
    th = sample(thin, x, y)
    sp = sample(speck, x, y)

    # --- deliberate marks
    clay = np.zeros_like(th)
    # The foot's outer edge (profile points 1..3) is bare clay, its upper boundary a little uneven.
    foot_top = v_at[3] + (_noise1d(WIDTH, 3, 5) * 0.004)[None, :]
    foot_bottom = v_at[1] - 0.002
    clay = np.maximum(clay, ((V > foot_bottom) & (V < foot_top)).astype(np.float32))
    # Chips round the lip (points 26..29, the rim's crown): small irregular nicks where the glaze flaked off.
    rng = np.random.default_rng(23)
    lip0, lip1 = v_at[26], v_at[29]
    lip_mid, lip_half = (lip0 + lip1) / 2, (lip1 - lip0) / 2
    wobble = _noise1d(WIDTH, 4, 11)[None, :]
    for _ in range(16):
        cu = rng.uniform(0, 1)
        half_w = rng.uniform(0.0007, 0.0028)
        reach = rng.uniform(0.25, 0.6) * lip_half
        du = np.abs(((U - cu + 0.5) % 1.0) - 0.5) / half_w
        dv = np.abs(V - lip_mid - rng.uniform(-0.4, 0.4) * lip_half) / reach
        d = du ** 2 + dv ** 2 + wobble * 0.25
        clay = np.maximum(clay, np.clip((1.0 - d) * 4.0, 0, 1) * 0.75)
    # The rim's crown rubs thin all the way round; the inside is less glossy (never polished).
    crown = np.clip(1 - np.abs(V - v_at[28]) / 0.006, 0, 1)
    th = np.maximum(th, crown * 0.6)
    inside = V > v_at[29]
    th = np.where(inside, np.maximum(th, 0.15), th)
    # Fewer flecks on the inside and the stem (they'd read as dirt there).
    sp = np.where(inside, sp * 0.3, sp)

    col, smooth = shade(th, sp, clay)
    rgba = np.concatenate([col, smooth[..., None]], axis=2)
    # Row 0 of the image is the top of the texture: v = 1.
    rgba = rgba[::-1]
    Image.fromarray(np.clip(rgba * 255 + 0.5, 0, 255).astype(np.uint8), 'RGBA').save(OUT)
    print('wrote', OUT, '%dx%d' % (WIDTH, HEIGHT), 'tile repeats round the bowl:', repeats,
          'profile length %.3f' % length)


if __name__ == '__main__':
    main()
