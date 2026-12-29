"""The Trials: the labours of Heracles, met from the other side. A trodden arena framed by a great Doric frieze laid in
the ground: carved limestone metopes between triglyphs, one for each labour, as on the temple of Zeus at Olympia. The
beasts stand in worn relief on what is left of the blue the Greeks painted behind them; dust has drifted over the slabs.
They run anticlockwise from the bottom left, in the order he met them; the two panels nobody sees (behind the enemy's
deck and gold) and the two on the left, under the player's altars, are worn blank. Back edge: the wall the beasts are
kept behind, with barred gates.

The figures are black-figure silhouettes (gen_labours.py), carved here: the black swells into relief, the white lines
are cuts in it."""
from launchkit import *  # noqa

NAME = 'Trials'
FOOT_Y = 34.8
INNER = (-32.8, 32.8, -2.6, 23.9)     # the frieze's inner and outer edges (x0, x1, y0, y1)
OUTER = (-41.2, 41.2, -11.0, 32.3)
MOULD = 0.6                           # the plain band along both edges
MW, MH, TW = 6.6, 7.2, 2.6            # metope width and height, triglyph width
STONE = 'Judges_StoneTile'
STONE_TINT = C(1.0, 0.97, 0.92)
LOW, HIGH = -6.8, 28.1                # centre lines of the bottom and top runs
SIDE = 37.0
PANELS = [('Lion', -28.6, LOW), ('Hydra', -19.4, LOW), ('Hind', -10.2, LOW), ('Boar', 10.2, LOW), ('Stables', 19.4, LOW),
          ('Birds', 28.6, LOW), ('Bull', SIDE, 6.05), ('Mares', SIDE, 15.25), ('Belt', 28.6, HIGH), ('Cattle', -10.2, HIGH),
          ('Apples', -19.4, HIGH), ('Cerberus', -28.6, HIGH),
          (None, 10.2, HIGH), (None, 19.4, HIGH), (None, -SIDE, 6.05), (None, -SIDE, 15.25)]
TRIGLYPHS = [(x, y, False) for y in (LOW, HIGH) for x in (-24.0, -14.8, -5.6, 5.6, 14.8, 24.0)] \
    + [(s * SIDE, y, True) for s in (-1, 1) for y in (1.45, 10.65, 19.85)]


def carve(name):
    """A labour's silhouette as (relief 0..1, figure 0..1), trimmed to the figure, white cuts sunk into it."""
    from PIL import Image
    from scipy import ndimage as nd
    im = Image.open(os.path.join(GEN_DIR, 'Labour_%s.png' % name)).convert('L')
    ink = np.asarray(im, F32) < 128
    e = int(ink.shape[0] * 0.03)                                     # drafts sometimes come with a ruled frame
    ink = ink[e:-e, e:-e]
    lab, k = nd.label(ink)
    for i, sl in enumerate(nd.find_objects(lab)):
        if min(sl[0].stop - sl[0].start, sl[1].stop - sl[1].start) < 6 or (lab[sl] == i + 1).sum() < 60:
            ink[sl][lab[sl] == i + 1] = False
    rows, cols = np.where(ink.any(1))[0], np.where(ink.any(0))[0]
    ink = np.pad(ink[rows[0]:rows[-1] + 1, cols[0]:cols[-1] + 1], 12)
    solid = nd.binary_closing(ink, iterations=4)
    cut = nd.binary_dilation(solid & ~ink, iterations=1)
    d = np.minimum(nd.distance_transform_edt(solid) / 34.0, 1.0)
    swell = np.sqrt(1 - (1 - d) ** 2)
    swell = nd.gaussian_filter(swell, 2.0) * (1 - 0.55 * nd.gaussian_filter(cut.astype(F32), 1.4))
    return (swell * solid).astype(F32), nd.gaussian_filter(solid.astype(F32), 1.2), nd.gaussian_filter(cut.astype(F32), 1.2)


GEN_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'gen')


def lay(g, img, cx, cy, w, h, out):
    """Draws an image (row 0 = top) into `out` centred on (cx, cy), as large as fits in w x h."""
    from PIL import Image
    ih, iw = img.shape
    s = min(w / iw, h / ih) * g.ppu
    pw, ph = max(1, int(iw * s)), max(1, int(ih * s))
    px, py = g.px(cx, cy)
    x0, y0 = int(px - pw / 2), int(py - ph / 2)
    small = np.asarray(Image.fromarray(img).resize((pw, ph), Image.LANCZOS), F32)
    out[y0:y0 + ph, x0:x0 + pw] = np.clip(small, 0, 1)


def rect_in(X, Y, cx, cy, w, h):
    """Distance inside a w x h rectangle (positive inside)."""
    return np.minimum(w / 2 - np.abs(X - cx), h / 2 - np.abs(Y - cy)).astype(F32)


def paint(preview=False):
    b = Board(NAME, 83)
    g, n, X, Y = b.g, b.n, b.X, b.Y
    b.floor('Trials_SandTile', size=11.0, mean=0.115, tint=C(0.96, 1.0, 1.0), calm=0.6, relief=0.06, rolls=0.2)
    sand = b.alb.copy()

    out_d, in_d = sd_box(X, Y, OUTER), sd_box(X, Y, INNER)
    band = np.minimum(-out_d, in_d)                                   # > 0 on the frieze: distance in from its edges
    frieze = smoothstep(-0.03, 0.05, band)
    stone = b.surface(STONE, 9.0, 0.145, STONE_TINT)
    h = np.full(X.shape, 0.3, F32)
    joint = np.zeros(X.shape, F32)
    tone = np.ones(X.shape, F32)
    blue = np.zeros(X.shape, F32)
    relief, fig, cuts = (np.zeros(X.shape, F32) for _ in range(3))

    # mouldings: a plain fillet along both edges with a groove under it
    groove = np.exp(-((band - MOULD) / 0.09) ** 2)
    h += smoothstep(0.0, 0.18, band) * 0.12 - smoothstep(MOULD - 0.05, MOULD + 0.1, band) * 0.12 - groove * 0.1

    for i, (name, cx, cy) in enumerate(PANELS):
        r = rect_in(X, Y, cx, cy, MW, MH)
        inside = smoothstep(0.1, 0.28, r)                              # the sunk field inside a narrow border
        h -= inside * 0.2
        joint = np.maximum(joint, np.exp(-(r / 0.05) ** 2))
        tone = np.where(r > 0, 0.92 + 0.16 * ((i * 0.618) % 1), tone)
        blue = np.maximum(blue, inside * (0.35 if name is None else 1.0))
        if name:
            for a, dst in zip(carve(name), (relief, fig, cuts)):
                lay(g, a, cx, cy, MW - 1.0, MH - 1.0, dst)
    for cx, cy, turned in TRIGLYPHS:
        r = rect_in(X, Y, cx, cy, MH if turned else TW, TW if turned else MH)
        a = (Y - cy) if turned else (X - cx)
        on = smoothstep(0.0, 0.08, r)
        vee = np.maximum(0, 1 - np.abs(np.abs(a) - TW * 0.17) / 0.24) + np.maximum(0, 1 - np.abs(np.abs(a) - TW * 0.5) / 0.2)
        h += on * (0.12 - np.clip(vee, 0, 1) * 0.26)
        joint = np.maximum(joint, np.exp(-(r / 0.05) ** 2))
        tone = tone * (1 - on * np.clip(vee, 0, 1) * 0.35)
    for sx in (-1, 1):                                                  # corner blocks: a round shield boss
        for cy in (LOW, HIGH):
            r = rect_in(X, Y, sx * SIDE, cy, MH, MH)
            q = np.hypot(X - sx * SIDE, Y - cy)
            joint = np.maximum(joint, np.exp(-(r / 0.05) ** 2))
            h += np.exp(-((q - 2.9) / 0.2) ** 2) * 0.14 + 0.3 * np.sqrt(np.clip(1 - (q / 2.4) ** 2, 0, 1)) - (q < 2.7) * 0.08

    # wear: chipped edges, a few cracks right through, faces rubbed low
    rub = n.fbm(X, Y, 3.2, 4, offset=61)
    crack = 1 - smoothstep(0.0, 0.035, np.abs(n.fbm(X, Y, 9, 4, offset=62) - 0.5))
    crack = crack * smoothstep(0.52, 0.62, n.fbm(X, Y, 13, 2, offset=63))
    chip = smoothstep(0.6, 0.74, n.fbm(X, Y, 0.9, 4, offset=64)) * (1 - smoothstep(0.1, 0.7, np.minimum(band, 9)))
    worn = 0.6 + 0.4 * smoothstep(0.7, 0.45, rub)
    h += relief * 0.55 * worn - joint * 0.12 - crack * 0.12 - chip * 0.25

    pig = blue * (1 - fig) * (0.45 + 0.55 * smoothstep(0.68, 0.4, n.fbm(X, Y, 1.5, 5, offset=65)))
    col = stone * tone[..., None]
    col = lerp(col, C(0.036, 0.088, 0.142) * (0.7 + 0.6 * n.fbm(X, Y, 0.7, 4, offset=66))[..., None], pig * 0.85)
    col = lerp(col, stone * 1.4, fig * (0.6 + 0.4 * relief))
    col = col * (1 - np.clip(cuts * 0.55 + joint * 0.55 + crack * 0.45 + groove * 0.4 + chip * 0.25, 0, 0.8))[..., None]
    # a little shape painted in (the scene's light is nearly overhead): lit from the upper left, dark in the corners
    nr = normals(blurf(h, 0.03, g), g, 1.0)
    form = np.clip(1 + (nr @ C(-0.45, 0.6, 0.0)) * 0.55, 0.5, 1.4) * (1 - cavity(h, g, 0.35, 2.4) * 0.5)
    col = col * form[..., None]
    # the light pool sits on the player's half: the far run and the right-hand side get a lift to read as far in
    far = smoothstep(10.0, 27.0, Y) * 0.55 + smoothstep(31.0, 38.0, X) * smoothstep(-4.0, 3.0, Y) * 0.25
    col = col * (1 + far)[..., None]

    # dust drifted over the slabs, deepest along their edges
    drift = n.fbm(X, Y, 6.5, 5, offset=67) + (1 - smoothstep(0.0, 2.2, band)) * 0.12 - relief * 0.12
    dust = smoothstep(0.6, 0.72, drift)
    cover = frieze * (1 - dust * 0.88)
    sh = blurf(frieze, 0.4, g)
    b.alb = sand * (1 - np.clip(sh * 1.3 - frieze, 0, 1) * 0.55)[..., None]
    b.alb = lerp(b.alb, col, cover)
    b.hgt = (b.hgt + h * cover).astype(F32)
    # beyond the frieze the ground is rougher and darker
    b.shade(smoothstep(0.2, 6.0, out_d) * 0.35)
    b.foot(FOOT_Y)
    b.lanes('Trials_SandTile', size=11.0, mean=0.145, tint=C(0.96, 1.0, 1.0), calm=0.6)
    b.save(preview, cav=0.2)
    back_edge()


GATES = ((-52.0, 6.0), (-34.0, 6.0), (-13.5, 5.0), (9.0, 5.0), (33.0, 6.0), (52.0, 6.0))


def back_edge():
    """The wall the beasts are kept behind: big pale blocks, and barred gates with only darkness (and once, eyes) inside."""
    from backedge import save_material
    import glob
    e = Edge(NAME, 871)
    for old in glob.glob(os.path.join(e.folder, 'BE_*')):              # the terraces' textures and materials
        if not any(k in os.path.basename(old) for k in ('BE_Wall', 'BE_Bars')):
            os.remove(old)
    wall = e.mat('Wall', 14.0)
    w = AshlarWall(wall, e.n, e.rng, tile(STONE + '.png') * STONE_TINT, 14.0, course=(1.1, 1.6), width=(2.4, 4.6), slant=0.1, beds=0.08,
                   openings=GATES)
    w.alb = norm_lum(w.alb, 0.2)
    w.mesh(e.be, FOOT_Y, step=0.25, h_step=0.2)
    alb, hgt, em, sm = w.paint(top=4.6, glow=0.6, floor=0.08, side=(14.0, 62.0))
    save_material(e.folder, wall, alb, hgt, sm, emission=em)
    bars = e.mat('Bars', 14.0)
    for x, wd in GATES:
        k = int(wd / 0.95)
        for i in range(k):
            e.be.lathe(bars, x - wd / 2 + wd * (i + 0.5) / k, FOOT_Y + 0.25, [(0.0, 0.17), (14.0, 0.17)], segments=8, cap=False)
        for hh in (0.55, 2.3):
            e.be.box(bars, x - wd / 2, x + wd / 2, FOOT_Y + 0.02, FOOT_Y + 0.2, hh, hh + 0.3)
    e.skin(bars, (C(0.10, 0.085, 0.06), C(0.2, 0.17, 0.11)), 0.17, fall=4.6, glow=0.6, floor=0.06)
    e.save()


if __name__ == '__main__':
    paint(True)
