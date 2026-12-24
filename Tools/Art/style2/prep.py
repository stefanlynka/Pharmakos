"""Clean a museum photo for training: trim frame/mat borders, stretch luminance contrast, lift saturation a little."""
from PIL import Image, ImageOps, ImageEnhance, ImageChops, ImageStat
def trim(im, tol=28):
    w, h = im.size
    g = im.convert("L")
    def edge_ok(box):
        s = ImageStat.Stat(g.crop(box)); return s.stddev[0] > tol * 0.6
    # walk inward from each side while the strip is flat (frame, mat or black surround)
    l, t, r, b = 0, 0, w, h
    step = max(2, min(w, h) // 200)
    while l < w * 0.15 and not edge_ok((l, t, l + step, b)): l += step
    while r > w * 0.85 and not edge_ok((r - step, t, r, b)): r -= step
    while t < h * 0.15 and not edge_ok((l, t, r, t + step)): t += step
    while b > h * 0.85 and not edge_ok((l, b - step, r, b)): b -= step
    m = int(min(r - l, b - t) * 0.015)  # a little extra to lose frame shadow
    return im.crop((l + m, t + m, r - m, b - m))
def tone(im, cut=0.6, sat=1.18, con=1.04):
    ycc = im.convert("YCbCr"); y, cb, cr = ycc.split()
    y = ImageOps.autocontrast(y, cutoff=cut)
    im = Image.merge("YCbCr", (y, cb, cr)).convert("RGB")
    im = ImageEnhance.Color(im).enhance(sat)
    return ImageEnhance.Contrast(im).enhance(con)
def crop23(im, frac=0.62, cx=0.5, cy=0.45):
    """A portrait 2:3 detail crop covering about `frac` of the shorter fit."""
    w, h = im.size
    ch = min(h, w * 1.5) * frac; cw = ch / 1.5
    x = min(max(cx * w - cw / 2, 0), w - cw); y = min(max(cy * h - ch / 2, 0), h - ch)
    return im.crop((int(x), int(y), int(x + cw), int(y + ch)))
