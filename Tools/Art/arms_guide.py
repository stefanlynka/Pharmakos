#!/usr/bin/env python3
"""A rough painted guide of one giant with a fan of many arms, for img2img: Flux gives every man two arms, whatever the
prompt says. Usage: arms_guide.py out.png [--pairs 7] [--seed 1] [--boulders]. Repaint it at denoise 0.6-0.8."""
import argparse, math, random
from PIL import Image, ImageDraw, ImageFilter

ap = argparse.ArgumentParser(); ap.add_argument("out"); ap.add_argument("--pairs", type=int, default=7)
ap.add_argument("--seed", type=int, default=1); ap.add_argument("--boulders", action="store_true"); a = ap.parse_args()
R = random.Random(a.seed); S = 768
im = Image.new("RGB", (S, S), (24, 16, 13)); d = ImageDraw.Draw(im)
# ground: dull bronze dabs, with a red glow behind him
for _ in range(1500):
    x, y = R.randrange(S), R.randrange(S); g = max(0, 1 - math.hypot(x - 384, y - 300) / 420)
    c = (int(38 + 120 * g + R.randrange(18)), int(22 + 26 * g + R.randrange(12)), int(16 + 10 * g))
    w, h = R.randrange(14, 44), R.randrange(8, 24); d.rectangle((x - w, y - h, x + w, y + h), fill=c)
im = im.filter(ImageFilter.GaussianBlur(5)); d = ImageDraw.Draw(im)


def limb(p, q, w0, w1, tone):
    n = 26
    for i in range(n + 1):
        t = i / n; x, y = p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t; w = w0 + (w1 - w0) * t + 5 * math.sin(t * math.pi)
        d.ellipse((x - w - 2, y - w - 2, x + w + 2, y + w + 2), fill=(20, 12, 10))
    for i in range(n + 1):
        t = i / n; x, y = p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t; w = w0 + (w1 - w0) * t + 5 * math.sin(t * math.pi)
        d.ellipse((x - w, y - w, x + w, y + w), fill=tone)
        d.ellipse((x - w * .5, y - w * .85, x + w * .4, y - w * .05), fill=tuple(min(255, int(v * 1.45)) for v in tone))


def hand(x, y, ang, tone):
    for k in range(-2, 3):
        b = ang + k * 0.3; d.line((x, y, x + 32 * math.cos(b), y - 32 * math.sin(b)), fill=(20, 12, 10), width=13)
        d.line((x, y, x + 30 * math.cos(b), y - 30 * math.sin(b)), fill=tone, width=9)
    d.ellipse((x - 14, y - 14, x + 14, y + 14), fill=tone)


arms = []
for side in (-1, 1):
    for i in range(a.pairs):
        t = i / (a.pairs - 1); up = math.radians(-38 + 118 * t + R.uniform(-4, 4))
        arms.append((abs(t - .45), side, t, up))
for _, side, t, up in sorted(arms, reverse=True):  # the back arms first
    dim = R.uniform(.62, 1); tone = tuple(int(v * dim) for v in (134, 84, 56))
    s = (384 + side * (74 - 22 * t), 330 - 52 * t); L = R.uniform(128, 150)
    e = (s[0] + side * L * math.cos(up), s[1] - L * math.sin(up)); up2 = up + math.radians(R.uniform(16, 44)); L2 = R.uniform(108, 128)
    h = (e[0] + side * L2 * math.cos(up2), e[1] - L2 * math.sin(up2)); limb(s, e, 25, 18, tone); limb(e, h, 18, 11, tone)
    hand(h[0], h[1], up2 if side > 0 else math.pi - up2, tone)
    if a.boulders and t > .55:
        r = R.randrange(28, 42); d.ellipse((h[0] - r, h[1] - r * 1.7, h[0] + r, h[1] + r * .1), fill=(58, 50, 45)); d.ellipse((h[0] - r * .6, h[1] - r * 1.6, h[0] + r * .3, h[1] - r * .8), fill=(98, 86, 76))
skin = (150, 95, 63)
d.polygon([(290, 262), (478, 262), (494, 330), (446, 520), (322, 520), (274, 330)], fill=(20, 12, 10))
d.polygon([(298, 268), (470, 268), (484, 330), (438, 520), (330, 520), (284, 330)], fill=skin)
for x0 in (-1, 1):  # a broad flat chest
    d.polygon([(384 + x0 * 5, 292), (384 + x0 * 88, 284), (384 + x0 * 84, 334), (384 + x0 * 8, 346)], fill=(163, 105, 70))
for y in (385, 420, 455): d.line((345, y, 423, y), fill=(98, 60, 42), width=5)
d.line((384, 350, 384, 500), fill=(98, 60, 42), width=5)
d.polygon([(318, 505), (450, 505), (505, 768), (263, 768)], fill=(92, 24, 20)); d.rectangle((316, 498, 452, 520), fill=(120, 88, 44))
d.polygon([(358, 200), (410, 200), (426, 272), (342, 272)], fill=(120, 74, 50))
d.ellipse((336, 118, 432, 242), fill=(20, 12, 10)); d.ellipse((342, 124, 426, 236), fill=skin); d.rectangle((346, 160, 422, 180), fill=(26, 15, 12))
d.polygon([(344, 188), (424, 188), (410, 262), (384, 282), (358, 262)], fill=(40, 26, 20)); d.pieslice((334, 108, 434, 210), 180, 360, fill=(36, 24, 19))
im = im.filter(ImageFilter.GaussianBlur(1.6)); px = im.load()
for y in range(S):
    for x in range(S): n = R.randrange(-9, 10); px[x, y] = tuple(max(0, min(255, v + n)) for v in px[x, y])
im.save(a.out)
