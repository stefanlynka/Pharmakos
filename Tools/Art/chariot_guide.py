"""Img2img guides of an ancient Greek chariot, because Flux can't draw one (it gives carriages, wagons and pagodas).

    ~/comfyui/comfyui_env/bin/python Tools/Art/chariot_guide.py OUT.png --yaw 35 [--pitch 8] [--zoom 1] [--spokes 4] ...

A light two-wheeled car modelled in code: a D-shaped floor, a front wall that rises to a rail and sweeps down to the open
back, spoked wheels on one axle, a pole curving up to the yoke. x is forward, y left, z up, in metres. Repaint the result
with hecatomb_art.py gen --init OUT.png --denoise 0.5-0.65; let Kontext add the horses.
yaw 0 is a side view facing right; positive yaw turns the front toward the viewer, negative shows the open back.
"""
import argparse
import cv2
import numpy as np

ap = argparse.ArgumentParser()
ap.add_argument("out")
for n, d in (("yaw", 30), ("pitch", 8), ("zoom", 1.0), ("cx", .5), ("cy", .4), ("spokes", 4), ("tilt", 0), ("dist", 6.0)):
    ap.add_argument("--" + n, type=type(d) if n != "spokes" else int, default=d)
ap.add_argument("--body", default="222,170,30")
ap.add_argument("--trim", default="150,95,40")
ap.add_argument("--panel", default="150,40,30", help="colour of the painted band")
ap.add_argument("--sky", default="35,110,110")
ap.add_argument("--light", default="240,190,50")
ap.add_argument("--ground", default="190,160,110")
ap.add_argument("--back", help="a painted 2:3 landscape to stand on, instead of the plain sky and ground (a plain one repaints flat)")
ap.add_argument("--back-crop", type=float, default=0, help="cut this share off the top of --back, to lift its horizon to the wheels")
ap.add_argument("--horses", type=int, default=0, help="1: a horse between two shafts; 2: a pair either side of the pole, under a yoke")
ap.add_argument("--pony", type=float, default=.86, help="the horses' size; Greek chariot horses were small, and the chariot should lead")
ap.add_argument("--coat", default="122,66,36")
ap.add_argument("--hx", type=float, default=1.35, help="where the horses' rumps are, metres ahead of the axle")
ap.add_argument("--mask", help="also write a mask: red the horses, green the chariot. The horses need denoise ~0.52 to look alive, the chariot falls apart above ~0.36")
ap.add_argument("--look", type=float, default=.1, help="the point along the chariot's length that --cx centres")
ap.add_argument("--no-pole", action="store_true", help="leave the pole off, when a painted horse with its own shaft is pasted in")
a = ap.parse_args()
SS = 3
W, H = 512 * SS, 768 * SS
rgb = lambda s: np.array([float(v) for v in s.split(",")])
BODY, TRIM, PANEL = rgb(a.body), rgb(a.trim), rgb(a.panel)
WOOD = np.array([105., 62, 30])
faces = []  # (4x3 points, colour)


def quad(p, c):
    faces.append((np.array(p, float), np.array(c, float)))


PONY = None  # set to a horse's centre line (y) while building it: scales what's built about its feet


def pony(q, y0):
    q = np.array(q, float)
    return np.stack([a.hx + (q[..., 0] - a.hx) * a.pony, y0 + (q[..., 1] - y0) * a.pony, q[..., 2] * a.pony], -1)


def tube(path, r, c, closed=False, n=10):
    path = np.array(path, float)
    if PONY is not None:
        path, r = pony(path, PONY), np.array(r) * a.pony
    m = len(path)
    rings = []
    for i in range(m):
        t = path[(i + 1) % m] - path[i - 1] if closed else path[min(i + 1, m - 1)] - path[max(i - 1, 0)]
        t /= np.linalg.norm(t) + 1e-9
        u = np.cross(t, [0, 0, 1.0]) if abs(t[2]) < .95 else np.cross(t, [0, 1.0, 0])
        u /= np.linalg.norm(u)
        v = np.cross(t, u)
        rr = r[i] if np.ndim(r) else r
        rings.append([path[i] + rr * (np.cos(k) * u + np.sin(k) * v) for k in np.linspace(0, 2 * np.pi, n, endpoint=False)])
    for i in range(m if closed else m - 1):
        A, B = rings[i], rings[(i + 1) % m]
        for k in range(n):
            quad([A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]], c)


# --- the car
FLOOR, HW, BACK, FRONT = .58, .52, -.42, .55


def outline(t):  # t -1..1 along the wall: right back corner, round the front, left back corner
    s = abs(t)
    if s > .55:  # straight sides
        k = (1 - s) / .45
        return np.array([BACK + k * (.1 - BACK), np.sign(t) * HW])
    ang = t / .55 * np.pi / 2
    return np.array([.1 + (FRONT - .1) * np.cos(ang), HW * np.sin(ang)])


def height(t):  # the rail: high at the front, sweeping down to the back
    s = abs(t)
    return .86 - .50 * (np.clip((s - .35) / .65, 0, 1) ** 1.3)


KEY = ["11111111", "10000001", "10111101", "10100101", "10001101"]  # one repeat of the key pattern, top row first
ROWS = 26
ts = np.linspace(-1, 1, 8 * 26 + 1)
for i in range(len(ts) - 1):
    p, q = outline(ts[i]), outline(ts[i + 1])
    hp, hq = height(ts[i]), height(ts[i + 1])
    rows = np.linspace(0, 1, ROWS + 1)
    for j in range(ROWS):
        z = lambda h, k: FLOOR + h * rows[k]
        lean = lambda pt, k: pt * (1 + .06 * rows[k])
        col = BODY
        if j in (3, 13, 14, 22):
            col = TRIM
        elif 6 <= j <= 10 and KEY[10 - j][i % 8] == "1":
            col = PANEL
        elif j < 3 or j > 22:
            col = PANEL
        quad([[*lean(p, j), z(hp, j)], [*lean(q, j), z(hq, j)], [*lean(q, j + 1), z(hq, j + 1)], [*lean(p, j + 1), z(hp, j + 1)]], col)
rail = [[*(outline(t) * 1.06), FLOOR + height(t)] for t in ts]
tube(rail, .032, TRIM * 1.25)
tube([[*outline(t), FLOOR] for t in ts], .04, TRIM)
for s in (-1, 1):  # the rail curls back into a handle at each side
    b = np.array(rail[0 if s < 0 else -1])
    tube([b + np.array([-.16 * np.sin(k), 0, .10 - .10 * np.cos(k)]) for k in np.linspace(0, 4.2, 16)], .028, TRIM * 1.25)
for i in range(len(ts) - 1):  # floor boards
    p, q = outline(ts[i]), outline(ts[i + 1])
    quad([[*p, FLOOR], [*q, FLOOR], [q[0], 0, FLOOR], [p[0], 0, FLOOR]], WOOD * 1.3)

# --- axle and wheels
R, AX, WY = .50, -.05, .74
tube([[AX, -WY - .1, R], [AX, WY + .1, R]], .045, WOOD)
for s in (-1, 1):
    c = np.array([AX, s * WY, R])
    ring = lambda r, dy=0: [c + [r * np.cos(k), dy, r * np.sin(k)] for k in np.linspace(0, 2 * np.pi, 56, endpoint=False)]
    tube(ring(R - .035), .042, WOOD * 1.25, closed=True)
    tube(ring(R - .005), .022, TRIM * 1.2, closed=True)
    for k in range(a.spokes):
        ang = 2 * np.pi * k / a.spokes + .35
        d = np.array([np.cos(ang), 0, np.sin(ang)])
        f = np.linspace(.06, R - .04, 9)
        tube([c + d * v for v in f], [.036 - .012 * np.sin((v / R) * np.pi) for v in f], WOOD * 1.4)
    tube([c + [0, -.09, 0], c + [0, .09, 0]], .075, TRIM * 1.2, n=14)
    tube([c + [0, s * .08, 0], c + [0, s * .12, 0]], [.07, .02], TRIM * 1.4, n=14)

# --- pole and yoke (tilt > 0: horses unhitched, the pole resting on the ground)
pole = np.array([[x, 0, .52 + .10 * (x - .3) + .16 * max(0, x - .9) ** 1.5] for x in np.linspace(-.3, 2.7, 30)])
e = pole[-3]
if not a.no_pole and not a.horses:
    tube(pole, .036, WOOD * 1.2)
    tube([[e[0], y, e[2] + .05 + .10 * np.cos(y * 7)] for y in np.linspace(-.6, .6, 24)], .03, TRIM)

# --- horses, in the same space as the chariot, so both head the same way
first_horse = len(faces)
COAT, DARK, LEATHER = rgb(a.coat), np.array([42., 27, 22]), np.array([196., 142, 50])


def limb(rows, y, c, dark_from=99):
    """rows of (x, z, radius[, y offset]) in horse space, resampled into a smooth tube."""
    rows = [(*q, 0.) if len(q) == 3 else q for q in rows]
    k = np.arange(len(rows)); f = np.linspace(0, len(rows) - 1, (len(rows) - 1) * 6 + 1)
    # Catmull-Rom through the rows
    R4 = np.array([rows[0], *rows, rows[-1]], float)
    out = []
    for v in f:
        i = min(int(v), len(rows) - 2); t = v - i; p0, p1, p2, p3 = R4[i:i + 4]
        out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out = np.array(out)
    for i0, i1, col in ((0, len(out), c),) if dark_from >= 99 else ((0, dark_from * 6 + 1, c), (dark_from * 6, len(out), DARK)):
        q = out[i0:i1]
        tube(np.stack([a.hx + q[:, 0], y + q[:, 3], q[:, 1]], 1), np.maximum(q[:, 2], .008), col, n=16)


def horse(y, phase, coat):
    limb([(-.06, 1.10, .05), (0, 1.12, .17), (.18, 1.14, .245), (.45, 1.08, .245), (.75, 1.05, .25), (1.0, 1.08, .24), (1.18, 1.08, .16), (1.24, 1.08, .05)], y, coat)
    limb([(.98, 1.12, .20), (1.16, 1.34, .16), (1.32, 1.56, .115), (1.45, 1.72, .085)], y, coat)  # neck
    limb([(1.40, 1.76, .05), (1.48, 1.74, .092), (1.60, 1.63, .092), (1.74, 1.47, .062), (1.83, 1.36, .055), (1.86, 1.32, .02)], y, coat)  # head
    for e in (-1, 1):
        limb([(1.44, 1.80, .03, e * .05), (1.45, 1.88, .024, e * .06), (1.47, 1.95, .004, e * .06)], y, coat)
        tube([[a.hx + 1.59, y + e * .083, 1.685], [a.hx + 1.60, y + e * .095, 1.68]], .016, DARK * .4)
    for k in np.linspace(0, 1, 15):  # mane, blown back
        x, z = .98 + .46 * k, 1.36 + .46 * k
        limb([(x, z, .03), (x - .12, z + .03, .028, .03 * np.sin(k * 20)), (x - .27, z - .03 + .03 * np.sin(k * 9), .006, .05 * np.sin(k * 14))], y, DARK)
    limb([(-.04, 1.22, .035), (-.18, 1.24, .06), (-.38, 1.10, .075), (-.52, .88, .05), (-.60, .70, .008)], y, DARK)  # tail
    front = [[(1.02, 1.12, .05), (1.04, 1.00, .13), (1.24, .84, .085), (1.44, .74, .055), (1.58, .52, .036), (1.66, .40, .042), (1.72, .35, .05)],
             [(1.02, 1.12, .05), (1.04, .98, .12), (1.20, .80, .08), (1.33, .68, .055), (1.16, .50, .036), (1.05, .48, .042), (.98, .52, .05)]]
    hind = [[(.13, 1.16, .05), (.14, 1.05, .185), (.26, .80, .125), (.06, .52, .06), (-.08, .24, .038), (-.05, .10, .042), (.0, .04, .055)],
            [(.13, 1.16, .05), (.14, 1.04, .17), (.34, .78, .115), (.22, .48, .058), (.36, .24, .038), (.45, .12, .042), (.52, .06, .055)]]
    for legs in (front, hind):
        for e, leg in zip((-1, 1), legs if phase else legs[::-1]):
            limb(leg, y + e * .12, coat, dark_from=3)


def strap(points, r=.016, c=None):
    tube(points, r, LEATHER if c is None else c, n=8)


def hoop(x, z, rz, ry, y, tiltx=0., r=.02):  # a band round the body or neck
    strap([[a.hx + x + tiltx * np.sin(k), y + ry * np.cos(k), z + rz * np.sin(k)] for k in np.linspace(0, 2 * np.pi, 30)], r)


if a.horses:
    ys = [0.] if a.horses == 1 else [.40, -.40]
    for k, y in enumerate(ys):
        PONY = y
        horse(y, k % 2 == 0, COAT * (1.0 if y <= 0 else .8))
        hoop(.92, 1.08, .262, .262, y)                    # girth
        hoop(1.12, 1.24, .20, .19, y, tiltx=-.10, r=.026)  # collar
        hoop(1.71, 1.50, .075, .072, y, tiltx=.05, r=.010)  # noseband
        for e in (-1, 1):  # cheek strap, and the rein back to the chariot's rail
            strap([[a.hx + 1.48, y + e * .09, 1.80], [a.hx + 1.60, y + e * .095, 1.62], [a.hx + 1.73, y + e * .07, 1.50]], .010)
        PONY = None
        for e in (-1, 1):
            bit, hand = pony([a.hx + 1.73, y + e * .075, 1.50], y), np.array([.60, e * .10, 1.46])
            strap([bit + (hand - bit) * t - [0, 0, .08 * np.sin(np.pi * t)] for t in np.linspace(0, 1, 20)], .009, DARK * 1.4)
    if a.horses == 1:  # two shafts, from the car's floor along the horse's sides to the collar
        for e in (-1, 1):
            tube([[.30, e * .34, .56], [.75, e * .37, .62], *pony([[a.hx + .3, e * .34, .92], [a.hx + .92, e * .29, 1.06], [a.hx + 1.22, e * .25, 1.16]], 0)], [.036, .036, .033, .03, .024], WOOD * 1.35)
    else:
        tube([[-.2, 0, .52], [.6, 0, .55], *pony([[a.hx, 0, .80], [a.hx + .6, 0, 1.10], [a.hx + 1.15, 0, 1.44]], 0)], .036, WOOD * 1.3)
        tube([pony([a.hx + 1.06, y, 1.47 + .05 * np.cos(y * 7.8 + np.pi)], 0) for y in np.linspace(-.72, .72, 30)], .036, TRIM * 1.2)

pts = np.array([f[0] for f in faces])
cols = np.array([f[1] for f in faces])
if a.tilt:
    th = np.radians(a.tilt)
    q = pts - [AX, 0, R]
    x, z = q[..., 0] * np.cos(th) + q[..., 2] * np.sin(th), -q[..., 0] * np.sin(th) + q[..., 2] * np.cos(th)
    pts = np.stack([x + AX, q[..., 1], z + R], -1)

yaw, pit = np.radians(a.yaw), np.radians(a.pitch)


def view(p):
    """World -> (right, up, depth). At yaw 0 the camera stands on the right side (-y), the chariot faces picture right."""
    p = p - [a.look, 0, .62]
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    r = x * np.cos(yaw) + y * np.sin(yaw)
    d = -x * np.sin(yaw) + y * np.cos(yaw)
    return np.stack([r, z * np.cos(pit) + d * np.sin(pit), d * np.cos(pit) - z * np.sin(pit)], -1)


def project(v):
    f = 215 * SS * a.zoom * a.dist / (a.dist + v[..., 2])
    return np.stack([a.cx * W + v[..., 0] * f, a.cy * H - v[..., 1] * f], -1)


# --- picture: a loose sky and ground, a cast shadow, then the faces from far to near
rng = np.random.default_rng(4)
img = np.zeros((H, W, 3), np.float32)


def noise(sx, sy):
    n = sum(cv2.resize(rng.random((max(2, sy * k), max(2, sx * k))).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC) / k for k in (1, 2, 4))
    return (n - n.min()) / (n.max() - n.min())


hz = int(project(view(np.array([[0., 60, 0]])))[0, 1])
sky = np.clip((noise(3, 5) - .45) * 5, 0, 1)[..., None]
img[:] = rgb(a.sky) * (1 - sky) + rgb(a.light) * sky
g = noise(4, 14)[..., None]
img[hz:] = (rgb(a.ground) * (.65 + .55 * g))[hz:]
if a.back:
    back = cv2.imread(a.back)[..., ::-1]
    bh, bw = back.shape[:2]
    side = round(bw * a.back_crop / 2)
    back = back[round(bh * a.back_crop):, side:bw - side]
    img = cv2.resize(back, (W, H), interpolation=cv2.INTER_CUBIC).astype(np.float32)
L = np.array([.45, -.62, .75]); L /= np.linalg.norm(L)
sh = pts - (pts[..., 2:3] / L[2]) * L
mask = np.zeros((H, W), np.uint8)
for p in project(view(sh)):
    cv2.fillConvexPoly(mask, np.round(p).astype(np.int32), 255)
mask = cv2.GaussianBlur(mask, (0, 0), 4 * SS)[..., None] / 255.
img = img * (1 - mask * .62) + np.array([50., 38, 45]) * mask * .3
nrm = np.cross(pts[:, 1] - pts[:, 0], pts[:, 3] - pts[:, 0])
nrm /= np.linalg.norm(nrm, axis=1, keepdims=True) + 1e-9
v = view(pts)
# turn every face toward the camera, so the inside of the wall is shaded from the side we see
camdir = np.array([np.sin(yaw) * np.cos(pit), -np.cos(yaw) * np.cos(pit), np.sin(pit)])
nrm *= np.sign(nrm @ camdir)[:, None] + 1e-9
shade = .38 + .85 * np.clip(nrm @ L, 0, 1)
P = project(v)
if a.mask:
    hm = np.zeros((H, W, 3), np.uint8)
    for i, p in enumerate(P):  # red: the horses and harness; green: the chariot
        cv2.fillConvexPoly(hm, np.round(p).astype(np.int32), (0, 0, 255) if i >= first_horse else (0, 255, 0))
    cv2.imwrite(a.mask, cv2.resize(hm, (512, 768), interpolation=cv2.INTER_AREA))
shade = shade * rng.uniform(.93, 1.07, len(shade)) ** (1 if a.back else 0)
for i in np.argsort(-v[..., 2].mean(1)):
    cv2.fillConvexPoly(img, np.round(P[i]).astype(np.int32), np.clip(cols[i] * shade[i], 0, 255).tolist(), cv2.LINE_AA)
img = cv2.resize(np.clip(img, 0, 255).astype(np.uint8), (512, 768), interpolation=cv2.INTER_AREA)
cv2.imwrite(a.out, img[..., ::-1])
