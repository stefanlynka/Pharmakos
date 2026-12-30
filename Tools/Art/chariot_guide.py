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


def tube(path, r, c, closed=False, n=10):
    path = np.array(path, float)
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
if not a.no_pole:
    tube(pole, .036, WOOD * 1.2)
    tube([[e[0], y, e[2] + .05 + .10 * np.cos(y * 7)] for y in np.linspace(-.6, .6, 24)], .03, TRIM)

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
    p = p - [.1, 0, .62]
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
shade = shade * rng.uniform(.93, 1.07, len(shade)) ** (1 if a.back else 0)
for i in np.argsort(-v[..., 2].mean(1)):
    cv2.fillConvexPoly(img, np.round(P[i]).astype(np.int32), np.clip(cols[i] * shade[i], 0, 255).tolist(), cv2.LINE_AA)
img = cv2.resize(np.clip(img, 0, 255).astype(np.uint8), (512, 768), interpolation=cv2.INTER_AREA)
cv2.imwrite(a.out, img[..., ::-1])
