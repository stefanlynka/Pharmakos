"""Renders a vertical short (1080x1920 MP4, 30 fps, -14 LUFS) from ClipDirector recordings and a JSON spec.

    python Tools/Shorts/make_short.py Tools/Shorts/specs/NAME.json            # full render
    python Tools/Shorts/make_short.py SPEC --preview                          # half size, fast, for checking
    python Tools/Shorts/make_short.py --plan SPEC                             # the timeline, without rendering
    python Tools/Shorts/make_short.py --music TRACK [step]                    # a music track's loudness over time
    python Tools/Shorts/make_short.py --beats TRACK [start] [end]             # tempo, beat times and strongest hits
    python Tools/Shorts/make_short.py --list                                  # every recording and its markers
    python Tools/Shorts/make_short.py --info RECORDING                        # a recording's length and markers
    python Tools/Shorts/make_short.py --sheet RECORDING [every] [start] [end] # contact sheet of a recording

Output goes to Claude/Shorts/<name>/: <name>.mp4, cover.jpg (the hook frame), sheet.jpg (one frame every half
second, for review), post.md (titles, captions, hashtags) and render.txt (loudness, timings, warnings).
The spec format, the take language that records the footage and the whole workflow are in Tools/Shorts/README.md.
"""
import json
import math
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
CLIPS_DIR = os.path.join(ROOT, "Claude", "Clips")
OUT_ROOT = os.path.join(ROOT, "Claude", "Shorts")
MUSIC_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio", "Music")
ASSETS = os.path.join(HERE, "assets")

# ------------------------------------------------------------------------------------------------ house style
# Docs/StyleGuide.md palette and typefaces; numbers from Tools/Shorts/Research.md (section 7).
W, H = 1080, 1920
FPS = 30
BONE = (232, 220, 194)
KILN = (20, 17, 16)
TERRACOTTA = (217, 115, 63)
GOLD = (217, 180, 90)
BLOOD = (158, 27, 34)
CROP = (47, 107, 58)
SCROLL = (46, 92, 138)
COLOURS = {"*": TERRACOTTA, "_": GOLD, "~": BLOOD}  # *word* terracotta, _word_ gold, ~word~ blood red
FONT_CINZEL = os.path.join(ROOT, "Assets", "Fonts", "Cinzel", "Cinzel.ttf")
FONT_ALEGREYA = os.path.join(ROOT, "Assets", "Fonts", "AlegreyaSans", "AlegreyaSans-Bold.ttf")
SAFE = (120, 288, 888, 1248)  # text-safe rectangle on all three platforms (x0, y0, x1, y1)
# "layout": "band" shows the board a little wider and lower, leaving a blurred band at the top for the hook and
# labels (text never covers the enemy row); "full" fills the frame with the board (zoom 1).
LAYOUTS = {
    "full": {},
    "band": {"zoom": 0.8, "y": 0.74, "follow_amount": 0.4},
}
TARGET_LUFS = -14.0
TARGET_TP = -1.5
STYLES = {
    # font, size, default centre y, max width, stroke, line spacing
    "hook": dict(font="cinzel", size=96, y=420, width=768, stroke=8, spacing=1.08, max_lines=3),
    "caption": dict(font="alegreya", size=72, y=1120, width=768, stroke=7, spacing=1.05, max_lines=2),
    "label": dict(font="alegreya", size=56, y=1180, width=720, stroke=6, spacing=1.05),
    "big": dict(font="cinzel", size=130, y=760, width=800, stroke=10, spacing=1.0),
    "cta": dict(font="alegreya", size=64, y=1060, width=768, stroke=6, spacing=1.1),
    "small": dict(font="alegreya", size=48, y=1230, width=768, stroke=5, spacing=1.05),
}
SCRIM_HEIGHT = 520
END_LOGO = {"card": (1000, 760), "overlay": (980, 700)}  # end card logo width and centre y, per style
PORTRAIT = True

# "format": "landscape" in a spec renders a 1920x1080 trailer instead: zoom 1 shows the whole 16:9 game frame,
# text sits inside the 90% title-safe area, and "card" shots (black or still frames with a line of text) are allowed.
LANDSCAPE = dict(
    W=1920, H=1080,
    SAFE=(96, 54, 1824, 1026),
    SCRIM_HEIGHT=300,
    END_LOGO={"card": (1150, 470), "overlay": (1100, 450)},
    STYLES={
        "title": dict(font="cinzel", size=96, y=540, width=1500, stroke=0, spacing=1.12, max_lines=3),
        "hook": dict(font="cinzel", size=78, y=150, width=1500, stroke=7, spacing=1.08, max_lines=2),
        "caption": dict(font="alegreya", size=58, y=930, width=1400, stroke=6, spacing=1.05, max_lines=2),
        "label": dict(font="alegreya", size=48, y=960, width=1300, stroke=5, spacing=1.05),
        "big": dict(font="cinzel", size=150, y=540, width=1600, stroke=10, spacing=1.0),
        "cta": dict(font="alegreya", size=56, y=760, width=1400, stroke=5, spacing=1.1),
        "small": dict(font="alegreya", size=40, y=980, width=1400, stroke=4, spacing=1.05),
        "kicker": dict(font="alegreya", size=40, y=430, width=1400, stroke=0, spacing=1.05),
    },
)


def apply_format(spec):
    """Switch the module's frame size, safe area and text styles to the spec's format (call before any layout)."""
    global W, H, SAFE, STYLES, SCRIM_HEIGHT, END_LOGO, PORTRAIT, _vignette
    if spec.get("format", "portrait") == "landscape":
        W, H, SAFE = LANDSCAPE["W"], LANDSCAPE["H"], LANDSCAPE["SAFE"]
        STYLES, SCRIM_HEIGHT, END_LOGO = LANDSCAPE["STYLES"], LANDSCAPE["SCRIM_HEIGHT"], LANDSCAPE["END_LOGO"]
        PORTRAIT = False
        _vignette = None


def ffmpeg():
    if os.environ.get("FFMPEG"):
        return os.environ["FFMPEG"]
    try:
        import imageio_ffmpeg
        return imageio_ffmpeg.get_ffmpeg_exe()
    except ImportError:
        found = shutil.which("ffmpeg")
        if found:
            return found
        sys.exit("ffmpeg not found: pip install imageio-ffmpeg, or set FFMPEG")


# ------------------------------------------------------------------------------------------------ recordings

class Recording:
    """A ClipDirector recording: frames with real timestamps, audio, pointer/focus track and markers."""

    def __init__(self, name):
        self.name = name
        self.folder = os.path.join(CLIPS_DIR, name)
        if not os.path.exists(os.path.join(self.folder, "clip.txt")):
            raise SystemExit(f"no finished recording {name} (Claude/Clips/{name}/clip.txt missing)")
        self.info = {}
        with open(os.path.join(self.folder, "clip.txt")) as f:
            for line in f:
                if "=" in line:
                    k, v = line.strip().split("=", 1)
                    self.info[k] = v
        self.width = int(self.info["width"])
        self.height = int(self.info["height"])
        self.flipped = self.info.get("flipped") == "1"
        stamps = []
        with open(os.path.join(self.folder, "times.txt")) as f:
            for line in f:
                p = line.split()
                if len(p) == 2:
                    path = os.path.join(self.folder, "frame_%05d.jpg" % int(p[0]))
                    if os.path.exists(path):
                        stamps.append((float(p[1]), int(p[0]), path))
        stamps.sort()
        self.times = np.array([s[0] for s in stamps])
        self.indices = [s[1] for s in stamps]
        self.paths = [s[2] for s in stamps]
        self.duration = float(self.times[-1]) if len(self.times) else 0.0
        self.markers = []
        mpath = os.path.join(self.folder, "markers.txt")
        if os.path.exists(mpath):
            with open(mpath, encoding="utf-8") as f:
                for line in f:
                    if "\t" in line:
                        t, label = line.rstrip("\n").split("\t", 1)
                        self.markers.append((float(t), label))
        self.track = self._read_track()
        self.audio_offset = float(self.info.get("audio_offset", "0"))
        self._audio = None

    def _read_track(self):
        """Per frame index: pointer (x, y), pressed, focus (x, y) or None, in top-left image pixels."""
        path = os.path.join(self.folder, "track.txt")
        track = {}
        if not os.path.exists(path):
            return track
        with open(path) as f:
            for line in f:
                p = line.split()
                if len(p) < 6:
                    continue
                i = int(p[0])
                px, py, pressed, fx, fy = float(p[1]), float(p[2]), p[3] == "1", float(p[4]), float(p[5])
                focus = None if fx < 0 and fy < 0 else (fx, self.height - fy)
                track[i] = ((px, self.height - py), pressed, focus)
        return track

    def frame_at(self, t):
        """Index into self.paths of the frame nearest real time t."""
        j = int(np.searchsorted(self.times, t))
        if j <= 0:
            return 0
        if j >= len(self.times):
            return len(self.times) - 1
        return j if abs(self.times[j] - t) < abs(self.times[j - 1] - t) else j - 1

    def resolve_time(self, value, base=None):
        """A time in this recording: seconds, '+2.5' after base, '@label' / '@label+0.3' (a marker), 'end'."""
        if isinstance(value, (int, float)):
            return float(value)
        s = str(value).strip()
        if s == "end":
            return self.duration
        if s.startswith("+") and base is not None and not s.startswith("+@"):
            return base + float(s[1:])
        if s.startswith("@"):
            m = re.match(r"^@(.*?)([+-]\d+(?:\.\d+)?)?$", s)
            label, offset = m.group(1).strip(), float(m.group(2) or 0)
            for t, mark in self.markers:
                if mark == "mark:" + label:
                    return t + offset
            for t, mark in self.markers:
                if label.lower() in mark.lower():
                    return t + offset
            raise SystemExit(f"{self.name}: no marker '{label}'. Markers: " + ", ".join(m for _, m in self.markers if m.startswith("mark:")))
        return float(s)

    def audio(self):
        """(samples float32 [n, 2], rate) of the recording's sound, or (None, 48000)."""
        if self._audio is None:
            path = os.path.join(self.folder, "audio.wav")
            self._audio = (read_wav(path), 48000) if os.path.exists(path) else (None, 48000)
        return self._audio


def read_wav(path):
    """Float32 stereo at 48 kHz from any audio file (decoded by ffmpeg)."""
    out = subprocess.run([ffmpeg(), "-v", "error", "-i", path, "-f", "f32le", "-ac", "2", "-ar", "48000", "-"],
                         check=True, stdout=subprocess.PIPE).stdout
    return np.frombuffer(out, dtype=np.float32).reshape(-1, 2).copy()


# ------------------------------------------------------------------------------------------------ timeline

def smooth_path(times, points, tau):
    """Zero-phase exponential smoothing (forward then backward) of 2D points sampled at times."""
    if len(points) == 0:
        return points
    pts = np.array(points, dtype=np.float64)
    out = pts.copy()
    for direction in (1, -1):
        rng = range(1, len(out)) if direction == 1 else range(len(out) - 2, -1, -1)
        for i in rng:
            j = i - direction
            dt = abs(times[i] - times[j])
            a = 1 - math.exp(-dt / tau) if tau > 0 else 1
            out[i] = out[j] + (out[i] - out[j]) * a
    return out


def ease(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


class Shot:
    def __init__(self, spec, index, defaults):
        self.spec = {**defaults, **spec}
        self.index = index
        if "card" in spec:
            # A title card: no recording, `card` seconds of Kiln Black (texts go on it with "shot": N).
            # "still": {"clip": REC, "at": t, "dim": 0.25, "blur": 6} shows a darkened frame behind it instead.
            self.rec = None
            self.speed, self.ramps = 1.0, []
            n = max(1, int(round(float(spec["card"]) * FPS)))
            self.source_times = np.zeros(n)
            self.duration = n / FPS
            self.t_in, self.t_out = 0.0, self.duration
            self.zooms = np.ones(n)
            self.focus = np.zeros((n, 2))
            self.shake = np.zeros((n, 2))
            self.still = None
            if spec.get("still"):
                st = spec["still"]
                self.still = dict(st, rec=Recording(st["clip"]))
            return
        self.rec = Recording(self.spec["clip"])
        r = self.rec
        self.t_in = r.resolve_time(self.spec.get("in", 0))
        self.t_out = r.resolve_time(self.spec.get("out", "end"), base=self.t_in)
        if self.t_out > r.duration:
            self.t_out = r.duration
        if self.t_out <= self.t_in:
            raise SystemExit(f"shot {index} ({r.name}): out {self.t_out:.2f} is not after in {self.t_in:.2f}")
        self.speed = float(self.spec.get("speed", 1.0))
        # Speed ramps: [{"from": t, "to": t, "speed": s}] in recording time (or @markers).
        self.ramps = []
        for ramp in self.spec.get("ramps", []):
            a = r.resolve_time(ramp["from"])
            b = r.resolve_time(ramp["to"], base=a)
            self.ramps.append((a, b, float(ramp["speed"])))
        self.source_times = self._source_times()
        self.duration = len(self.source_times) / FPS
        self._camera()

    def out_time(self, value):
        """Seconds into this shot's output for a number (already shot seconds) or a recording time
        given as '@marker[+-off]' / 'rec:12.3' (mapped through speed changes)."""
        if isinstance(value, (int, float)):
            return float(value)
        s = str(value).strip()
        if s == "end":
            return self.duration
        if (s.startswith("@") or s.startswith("rec:")) and self.rec is not None:
            t = self.rec.resolve_time(s[4:] if s.startswith("rec:") else s)
            j = int(np.searchsorted(self.source_times, t))
            return min(j, len(self.source_times) - 1) / FPS
        return float(s)

    def speed_at(self, t):
        for a, b, s in self.ramps:
            if a <= t < b:
                return s
        return self.speed

    def _source_times(self):
        times = []
        t = self.t_in
        while t < self.t_out - 1e-6:
            times.append(t)
            t += self.speed_at(t) / FPS
        # "hold": seconds frozen on the shot's last frame (a "guess what happens" pause before the next shot pays it off).
        self.hold_from = len(times)
        if float(self.spec.get("hold", 0)) > 0 and times:
            times += [times[-1]] * int(round(float(self.spec["hold"]) * FPS))
        return np.array(times)

    def _camera(self):
        """Per output frame: zoom and the source point the frame is centred on (top-left pixels)."""
        r, spec = self.rec, self.spec
        n = len(self.source_times)
        zoom = float(spec.get("zoom", 1.0))
        focus = spec.get("focus", "track")
        tau = float(spec.get("follow", 0.45))
        # The focus path: the take's focus target where it set one, else the pointer, smoothed.
        frame_ids = [r.indices[r.frame_at(t)] for t in self.source_times]
        raw = []
        for fid in frame_ids:
            entry = r.track.get(fid)
            if entry is None:
                raw.append((r.width / 2, r.height / 2))
            elif focus == "pointer" or entry[2] is None:
                raw.append(entry[0])
            else:
                raw.append(entry[2])
        if isinstance(focus, (list, tuple)):
            path = np.tile([focus[0] * r.width, focus[1] * r.height], (n, 1)).astype(np.float64)
        elif focus == "center":
            path = np.tile([r.width / 2, r.height / 2], (n, 1)).astype(np.float64)
        else:
            # Pull the followed point toward the board's middle so the frame doesn't swing to every corner.
            bias = float(spec.get("follow_amount", 0.75))
            centre = np.array(spec.get("follow_center", [0.5, 0.45])) * [r.width, r.height]
            path = smooth_path(self.source_times, [centre + (np.array(p) - centre) * bias for p in raw], tau)
        zooms = np.full(n, zoom)
        # Keyframes: [{"at": shot seconds (output), "zoom": z, "focus": [x, y], "ease": seconds}]
        for key in spec.get("keys", []):
            at = self.out_time(key["at"])
            span = float(key.get("ease", 0.5))
            for i in range(n):
                t = i / FPS
                if t < at:
                    continue
                w = ease((t - at) / span) if span > 0 else 1.0
                if "zoom" in key:
                    zooms[i] = zooms[i] * (1 - w) + float(key["zoom"]) * w
                if "focus" in key:
                    target = np.array(key["focus"]) * [r.width, r.height]
                    path[i] = path[i] * (1 - w) + target * w
        # Punches: short zoom bumps at shot seconds, for hits.
        for p in spec.get("punch", []):
            at, amount, length = (p, 0.08, 0.28) if not isinstance(p, dict) else (p["at"], p.get("amount", 0.08), p.get("length", 0.28))
            at = self.out_time(at)
            for i in range(n):
                x = (i / FPS - at) / length
                if 0 <= x <= 1:
                    zooms[i] *= 1 + amount * math.sin(math.pi * x) * (1 - x) * 2.2
        self.zooms = zooms
        self.focus = path
        # Shakes: [{"at": s, "length": s, "amount": px}] (output pixels)
        self.shake = np.zeros((n, 2))
        rng = np.random.default_rng(self.index + 7)
        for s in spec.get("shake", []):
            at, length, amount = (s, 0.3, 14) if not isinstance(s, dict) else (s["at"], s.get("length", 0.3), s.get("amount", 14))
            at = self.out_time(at)
            for i in range(n):
                x = (i / FPS - at) / length
                if 0 <= x <= 1:
                    self.shake[i] = rng.normal(0, amount * (1 - x), 2)


class Timeline:
    def __init__(self, spec):
        self.spec = spec
        defaults = {**LAYOUTS.get(spec.get("layout", "full"), {}), **spec.get("shot_defaults", {})}
        self.shots = [Shot(s, i, defaults) for i, s in enumerate(spec["shots"])]
        self.starts = []
        t = 0.0
        for shot in self.shots:
            self.starts.append(t)
            t += shot.duration
        self.duration = t
        self.frames = int(round(t * FPS))

    def locate(self, frame):
        """(shot, frame within shot) for an output frame."""
        for shot, start in zip(reversed(self.shots), reversed(self.starts)):
            local = frame - int(round(start * FPS))
            if local >= 0:
                return shot, min(local, len(shot.source_times) - 1)
        return self.shots[0], 0


# ------------------------------------------------------------------------------------------------ text

_font_cache = {}


def font(kind, size):
    key = (kind, size)
    if key not in _font_cache:
        if kind == "cinzel":
            f = ImageFont.truetype(FONT_CINZEL, size)
            try:
                f.set_variation_by_name("Bold")
            except Exception:
                pass
        else:
            f = ImageFont.truetype(FONT_ALEGREYA, size)
        _font_cache[key] = f
    return _font_cache[key]


def parse_markup(text):
    """Words with colours: *terracotta*, _gold_, ~blood~. Returns lines of [(word, colour)]."""
    lines = []
    for raw_line in text.split("\n"):
        words = []
        colour = None
        for token in raw_line.split(" "):
            if token == "":
                continue
            c = colour
            for mark, col in COLOURS.items():
                if token.startswith(mark):
                    token = token[1:]
                    c = colour = col
                    break
            closing = False
            for mark in COLOURS:
                if token.endswith(mark) or token.rstrip(".,!?:;").endswith(mark):
                    stripped = token.rstrip(".,!?:;")
                    punct = token[len(stripped):]
                    token = stripped[:-1] + punct
                    closing = True
                    break
            words.append((token, c or BONE))
            if closing:
                colour = None
        lines.append(words)
    return lines


def wrap(lines, f, max_width):
    out = []
    space = f.getlength(" ")
    for words in lines:
        line, width = [], 0
        for word, col in words:
            w = f.getlength(word)
            if line and width + space + w > max_width:
                out.append(line)
                line, width = [], 0
            line.append((word, col))
            width += (space if len(line) > 1 else 0) + w
        out.append(line)
    return out


def render_text(text, style, words_visible=None, colour=None):
    """An RGBA image of styled text (stroke + soft shadow), and the per-word boxes for word animations."""
    st = STYLES[style] if isinstance(style, str) else style
    size = st["size"]
    f = font(st["font"], size)
    lines = wrap(parse_markup(text), f, st["width"])
    # Long text shrinks (down to 70%) rather than wrap past the style's line limit.
    while len(lines) > st.get("max_lines", 99) and size > st["size"] * 0.7:
        size = int(size * 0.93)
        f = font(st["font"], size)
        lines = wrap(parse_markup(text), f, st["width"])
    asc, desc = f.getmetrics()
    line_h = int((asc + desc) * st["spacing"])
    space = f.getlength(" ")
    widths = [sum(f.getlength(w) for w, _ in line) + space * max(0, len(line) - 1) for line in lines]
    pad = st["stroke"] + 24
    img_w = int(max(widths + [1]) + pad * 2)
    img_h = int(line_h * len(lines) + pad * 2)
    text_layer = Image.new("RGBA", (img_w, img_h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(text_layer)
    count = 0
    for li, line in enumerate(lines):
        x = pad + (img_w - 2 * pad - widths[li]) / 2
        y = pad + li * line_h
        for word, col in line:
            if words_visible is None or count < words_visible:
                draw.text((x, y), word, font=f, fill=(colour or col) + (255,), stroke_width=st["stroke"],
                          stroke_fill=KILN + (255,))
            x += f.getlength(word) + space
            count += 1
    # Soft shadow: the text's alpha, blurred, offset down.
    alpha = text_layer.getchannel("A")
    shadow = Image.new("RGBA", text_layer.size, (0, 0, 0, 0))
    shadow.putalpha(alpha.filter(ImageFilter.GaussianBlur(12)).point(lambda v: int(v * 0.6)))
    out = Image.new("RGBA", text_layer.size, (0, 0, 0, 0))
    out.alpha_composite(shadow, (0, 5))
    out.alpha_composite(text_layer)
    return out, count


def word_count(text):
    return sum(len(line) for line in parse_markup(text))


# ------------------------------------------------------------------------------------------------ frame rendering

class Renderer:
    """Builds output frames. One per worker process; caches text images and brand art."""

    def __init__(self, spec, timeline_info, scale=1.0):
        self.spec = spec
        self.scale = scale
        self.w, self.h = int(W * scale) // 2 * 2, int(H * scale) // 2 * 2
        self.info = timeline_info
        self.text_cache = {}
        self.art = {}

    def brand(self, name):
        if name not in self.art:
            self.art[name] = Image.open(os.path.join(ASSETS, name)).convert("RGBA")
        return self.art[name]

    def background(self, src, mode, dim):
        if mode == "black":
            return Image.new("RGB", (W, H), KILN)
        # Blurred, darkened cover of the frame itself (cheap: blur small, scale up).
        small = src.resize((src.width // 16, src.height // 16), Image.BILINEAR)
        sw, sh = small.size
        s = max(W / sw, H / sh) / 12
        cover = small.resize((max(1, int(sw * s)), max(1, int(sh * s))), Image.BILINEAR)
        cover = cover.filter(ImageFilter.GaussianBlur(3))
        cw, ch = cover.size
        cover = cover.crop(((cw - W // 12) // 2, (ch - H // 12) // 2, (cw - W // 12) // 2 + W // 12, (ch - H // 12) // 2 + H // 12))
        bg = cover.resize((W, H), Image.BICUBIC)
        return Image.eval(bg, lambda v: int(v * dim))

    def place(self, shot, local):
        """The gameplay frame for one output frame, laid on the canvas by the shot's camera."""
        if shot.rec is None:
            return self.card_background(shot)
        rec = shot.rec
        t = shot.source_times[local]
        j = rec.frame_at(t)
        src = Image.open(rec.paths[j]).convert("RGB")
        if rec.flipped:
            src = src.transpose(Image.FLIP_TOP_BOTTOM)
        # Slow motion: blend the two frames around t so it doesn't stutter.
        if shot.speed_at(t) < 0.75 and 0 < j < len(rec.times) - 1:
            k = j + 1 if rec.times[j] < t else j - 1
            span = abs(rec.times[k] - rec.times[j])
            wgt = min(1.0, abs(t - rec.times[j]) / span) if span > 0 else 0
            if wgt > 0.15:
                other = Image.open(rec.paths[k]).convert("RGB")
                if rec.flipped:
                    other = other.transpose(Image.FLIP_TOP_BOTTOM)
                src = Image.blend(src, other, wgt)
        sw, sh = src.size
        # zoom 1: the recording's full height fills the canvas (a 9:16 slice of the 16:9 game); above 1 closer;
        # below 1 wider, with the blurred fill above and below (1 / 3.16 shows the whole 16:9 frame).
        zoom = float(shot.zooms[local])
        scale = H / sh * zoom
        view_w, view_h = W / scale, H / scale
        fx, fy = shot.focus[local]
        # Centre the view on the focus, kept inside the frame where the view is smaller than the frame.
        y_pos = float(shot.spec.get("y", 0.5))
        if view_w <= sw:
            x0 = min(max(fx - view_w / 2, 0), sw - view_w)
        else:
            x0 = (sw - view_w) / 2
        if view_h <= sh:
            y0 = min(max(fy - view_h * y_pos, 0), sh - view_h)
        else:
            y0 = sh / 2 - view_h * y_pos
        dx, dy = shot.shake[local] / scale
        x0, y0 = x0 + dx, y0 + dy
        canvas = self.background(src, shot.spec.get("background", "blur"), float(shot.spec.get("background_dim", 0.32)))
        # The part of the view that has picture in it.
        ix0, iy0 = max(x0, 0), max(y0, 0)
        ix1, iy1 = min(x0 + view_w, sw), min(y0 + view_h, sh)
        if ix1 > ix0 and iy1 > iy0:
            ox, oy = (ix0 - x0) * scale, (iy0 - y0) * scale
            out_w, out_h = int(round((ix1 - ix0) * scale)), int(round((iy1 - iy0) * scale))
            region = src.resize((out_w, out_h), Image.LANCZOS, box=(ix0, iy0, ix1, iy1), reducing_gap=2.0)
            if view_h > sh:
                # Soft edge where the board meets the blurred fill.
                mask = Image.new("L", region.size, 255)
                fade = max(2, int(out_h * 0.04))
                md = ImageDraw.Draw(mask)
                for k in range(fade):
                    v = int(255 * ease(k / fade))
                    md.line([(0, k), (out_w, k)], fill=v)
                    md.line([(0, out_h - 1 - k), (out_w, out_h - 1 - k)], fill=v)
                canvas.paste(region, (int(round(ox)), int(round(oy))), mask)
            else:
                canvas.paste(region, (int(round(ox)), int(round(oy))))
        return canvas

    def card_background(self, shot):
        key = ("card", shot.index)
        if key not in self.art:
            st = shot.still
            if not st:
                self.art[key] = Image.new("RGB", (W, H), KILN)
            else:
                rec = st["rec"]
                src = Image.open(rec.paths[rec.frame_at(rec.resolve_time(st.get("at", 0)))]).convert("RGB")
                if rec.flipped:
                    src = src.transpose(Image.FLIP_TOP_BOTTOM)
                src = src.resize((W, H), Image.LANCZOS)
                if st.get("blur", 6) > 0:
                    src = src.filter(ImageFilter.GaussianBlur(float(st.get("blur", 6))))
                dim = float(st.get("dim", 0.25))
                self.art[key] = Image.eval(src, lambda v: int(v * dim))
        return self.art[key].copy()

    def text_image(self, item, words):
        key = (item["text"], item.get("style", "caption"), words, tuple(item.get("colour", ())) or None)
        if key not in self.text_cache:
            self.text_cache[key] = render_text(item["text"], item.get("style", "caption"), words,
                                               tuple(item["colour"]) if item.get("colour") else None)[0]
        return self.text_cache[key]

    def scrim(self, canvas, cy, height, strength):
        """A soft dark band behind text over busy gameplay (no hard box: the style guide forbids blurred boxes, this is a gradient)."""
        key = ("scrim", int(height), round(strength, 2))
        if key not in self.text_cache:
            y = np.linspace(-1, 1, int(height))
            a = (np.clip(1 - np.abs(y), 0, 1) ** 0.8 * strength * 255).astype(np.uint8)
            band = np.zeros((len(y), W, 4), np.uint8)
            band[..., :3] = KILN
            band[..., 3] = a[:, None]
            self.text_cache[key] = Image.fromarray(band, "RGBA")
        img = self.text_cache[key]
        canvas.alpha_composite(img, (0, int(cy - img.height / 2)))

    def draw_texts(self, canvas, t):
        for item in self.info["texts"]:
            start, end = item["at"], item["until"]
            if not (start <= t < end):
                continue
            if item.get("scrim", item.get("style") == "hook"):
                fade = min(1.0, (t - start) / 0.15 if not item.get("frame0") else 1.0, (end - t) / 0.12)
                cy0 = item.get("y", STYLES.get(item.get("style", "caption"), STYLES["caption"])["y"])
                self.scrim(canvas, cy0, SCRIM_HEIGHT, 0.55 * fade)
            anim = item.get("anim", "pop")
            words = None
            if anim == "words":
                n = item["_words"]
                per = item.get("per_word", min(0.32, (end - start - 0.4) / max(n, 1)))
                words = min(n, int((t - start) / per) + 1)
            img = self.text_image(item, words)
            local, remain = t - start, end - t
            alpha, s, dy = 1.0, 1.0, 0.0
            if anim == "pop":
                x = min(1.0, local / 0.16)
                s = 0.82 + 0.18 * (1 - (1 - x) ** 3) + 0.05 * math.sin(math.pi * x)
                alpha = min(1.0, local / 0.08)
            elif anim in ("fade", "words"):
                alpha = min(1.0, local / 0.2) if anim == "fade" else min(1.0, local / 0.08)
            elif anim == "slide":
                x = min(1.0, local / 0.22)
                dy = 40 * (1 - ease(x))
                alpha = ease(x)
            if item.get("frame0") and start == 0:
                alpha, s, dy = 1.0, 1.0, 0.0  # the hook is fully visible on frame 0
            alpha *= min(1.0, remain / 0.12) if item.get("fade_out", True) else 1.0
            if s != 1.0:
                img = img.resize((max(1, int(img.width * s)), max(1, int(img.height * s))), Image.BICUBIC)
            if alpha < 1.0:
                img = img.copy()
                img.putalpha(img.getchannel("A").point(lambda v: int(v * alpha)))
            cx = item.get("x", (SAFE[0] + SAFE[2]) / 2)
            cy = item.get("y", STYLES.get(item.get("style", "caption"), STYLES["caption"])["y"]) + dy
            canvas.alpha_composite(img, (int(cx - img.width / 2), int(cy - img.height / 2)))

    def draw_end(self, canvas, t):
        end = self.info.get("end")
        if not end or t < end["start"]:
            return canvas
        local = t - end["start"]
        k = ease(local / 0.35)
        style = end.get("style", "overlay")
        # The gameplay goes soft and dark behind the brand, so hovers and popups don't compete with it.
        blur = float(end.get("blur", 10)) * k
        if blur > 0.5:
            small = canvas.resize((W // 4, H // 4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(blur / 4))
            canvas = Image.blend(canvas, small.resize((W, H), Image.BILINEAR), min(1.0, k * 1.2))
        dim = Image.new("RGBA", canvas.size, KILN + (int(255 * k * float(end.get("dim", 0.6 if style == "overlay" else 0.92))),))
        canvas.alpha_composite(dim)
        if end.get("image") == "none":
            # The picture already carries the logo (the menu altar): only the lines, from lines_y.
            y = float(end.get("lines_y", H * 0.82))
            return self.draw_end_lines(canvas, end, local, y)
        art = self.brand(end.get("image") or ("keyart.png" if style == "card" else "title.png"))
        width, default_y = END_LOGO["card" if style == "card" else "overlay"]
        width = int(end.get("logo_width", width))
        a = art.resize((width, int(art.height * width / art.width)), Image.LANCZOS)
        s = 0.94 + 0.06 * ease(local / float(end.get("logo_grow", 0.5)))
        a = a.resize((int(a.width * s), int(a.height * s)), Image.LANCZOS)
        a.putalpha(a.getchannel("A").point(lambda v: int(v * k)))
        cy = end.get("logo_y", default_y)
        canvas.alpha_composite(a, (int(W / 2 - a.width / 2), int(cy - a.height / 2)))
        return self.draw_end_lines(canvas, end, local, cy + a.height / 2 + 70)

    def draw_end_lines(self, canvas, end, local, y):
        for i, (line, st) in enumerate(end["_lines"]):
            appear = 0.25 + 0.18 * i
            if local < appear:
                break
            img = self.text_image({"text": line, "style": st}, None)
            x = min(1.0, (local - appear) / 0.25)
            img = img.copy()
            img.putalpha(img.getchannel("A").point(lambda v: int(v * ease(x))))
            canvas.alpha_composite(img, (int(W / 2 - img.width / 2), int(y + 20 * (1 - ease(x)))))
            y += img.height - 18
        return canvas

    def frame(self, timeline_frame):
        shot_index, local, t = timeline_frame
        shot = self.info["shots"][shot_index]
        canvas = self.place(shot, local).convert("RGBA")
        # Transitions into this shot.
        trans = shot.spec.get("transition", "cut")
        start_frame = local
        if trans == "flash" and start_frame < 5:
            flash = Image.new("RGBA", canvas.size, BONE + (int(255 * (1 - start_frame / 5) * 0.85),))
            canvas.alpha_composite(flash)
        elif trans in ("fade", "black"):
            span = max(1, int(round(float(shot.spec.get("fade_in", 8 / FPS)) * FPS)))
            if start_frame < span:
                canvas.alpha_composite(Image.new("RGBA", canvas.size, KILN + (int(255 * (1 - ease(start_frame / span))),)))
        # "fade_out": seconds dipping to black at the shot's end (for a beat of darkness before a card or the logo).
        fade_out = float(shot.spec.get("fade_out", 0))
        if fade_out > 0:
            left = (len(shot.source_times) - 1 - local) / FPS
            if left < fade_out:
                canvas.alpha_composite(Image.new("RGBA", canvas.size, KILN + (int(255 * ease(1 - left / fade_out)),)))
        if shot.rec is not None and local >= getattr(shot, "hold_from", 1 << 30) and shot.spec.get("hold_dim", 0.35) > 0:
            k = min(1.0, (local - shot.hold_from + 1) / 4) * float(shot.spec.get("hold_dim", 0.35))
            grey = canvas.convert("L").convert("RGBA")
            canvas = Image.blend(canvas, grey, k * 0.8)
            canvas.alpha_composite(Image.new("RGBA", canvas.size, KILN + (int(255 * k * 0.6),)))
        if shot.spec.get("grade", True):
            canvas = vignette(canvas)
        self.draw_texts(canvas, t)
        canvas = self.draw_end(canvas, t)
        out = canvas.convert("RGB")
        if (self.w, self.h) != (W, H):
            out = out.resize((self.w, self.h), Image.BILINEAR)
        return out.tobytes()


_vignette = None


def vignette(canvas):
    global _vignette
    if _vignette is None:
        y, x = np.mgrid[0:H, 0:W]
        d = np.sqrt(((x - W / 2) / (W * 0.62)) ** 2 + ((y - H / 2) / (H * 0.62)) ** 2)
        a = np.clip((d - 0.65) / 0.6, 0, 1) ** 1.5 * 0.55
        layer = np.zeros((H, W, 4), np.uint8)
        layer[..., :3] = KILN
        layer[..., 3] = (a * 255).astype(np.uint8)
        _vignette = Image.fromarray(layer, "RGBA")
    canvas.alpha_composite(_vignette)
    return canvas


# Worker process state.
_worker = None


def _init_worker(spec, scale):
    global _worker
    apply_format(spec)
    timeline = Timeline(spec)
    _worker = Renderer(spec, layout(spec, timeline), scale)


def _render(job):
    return _worker.frame(job)


def layout(spec, timeline):
    """Timeline facts the renderer needs: shots, texts with resolved times, the end card."""
    texts = []
    for item in spec.get("texts", []):
        item = dict(item)
        # "shot": N makes at/until relative to that shot (numbers are its output seconds, "@marker" its recording's markers).
        if "shot" in item:
            shot = timeline.shots[int(item["shot"])]
            base = timeline.starts[int(item["shot"])]
            item["at"] = base + shot.out_time(item.get("at", 0))
            if "until" in item:
                item["until"] = base + shot.out_time(item["until"])
        item["at"] = float(item.get("at", 0))
        if "until" not in item:
            item["until"] = item["at"] + float(item.get("for", max(1.2, 0.3 * word_count(item["text"]) + 0.6)))
        item["until"] = min(float(item["until"]), timeline.duration)
        item["_words"] = word_count(item["text"])
        # Keep the block inside the safe zone: a hook that wraps to three lines moves down instead of under the UI.
        st = STYLES.get(item.get("style", "caption"), STYLES["caption"])
        img, _ = render_text(item["text"], item.get("style", "caption"))
        half = (img.height - 2 * (st["stroke"] + 24)) / 2
        cy = float(item.get("y", st["y"]))
        item["y"] = min(max(cy, SAFE[1] + half), SAFE[3] - half)
        if item["at"] == 0:
            item.setdefault("frame0", True)
        texts.append(item)
    end = spec.get("end")
    if end:
        end = dict(end)
        end["start"] = timeline.duration - float(end.get("duration", 3.0))
        lines = []
        for line in end.get("lines", ["Wishlist on Steam"]):
            if isinstance(line, str):
                lines.append((line, "cta"))
            else:
                lines.append((line["text"], line.get("style", "cta")))
        end["_lines"] = lines
    return {"shots": timeline.shots, "texts": texts, "end": end}


# ------------------------------------------------------------------------------------------------ audio

def build_audio(spec, timeline, warnings):
    rate = 48000
    n = int(math.ceil(timeline.duration * rate))
    game = np.zeros((n, 2), np.float32)
    game_db = float(spec.get("game_audio_db", 0.0))
    for shot, start in zip(timeline.shots, timeline.starts):
        if shot.rec is None or not shot.spec.get("audio", True):
            continue
        samples, _ = shot.rec.audio()
        if samples is None:
            warnings.append(f"{shot.rec.name}: no audio.wav (recorded before audio capture?)")
            continue
        count = int(round(shot.duration * rate))
        out_t = np.arange(count) / rate
        # Map output time to recording time through the shot's frame times (speed and ramps included).
        frame_t = np.arange(len(shot.source_times)) / FPS
        src_t = np.interp(out_t, frame_t, shot.source_times, right=shot.source_times[-1] + shot.speed / FPS)
        if 0 < shot.hold_from < len(shot.source_times):
            hs = shot.hold_from / FPS  # during a freeze the recording's sound runs on (then fades), not one repeated sample
            late = out_t >= hs
            src_t[late] = shot.source_times[shot.hold_from - 1] + (out_t[late] - hs)
        pos = (src_t - shot.rec.audio_offset) * rate
        idx = np.arange(len(samples))
        seg = np.stack([np.interp(pos, idx, samples[:, c], left=0, right=0) for c in range(2)], axis=1)
        seg *= 10 ** ((game_db + float(shot.spec.get("audio_db", 0))) / 20)
        if shot.hold_from < len(shot.source_times):
            # A frozen frame has no sound of its own: let the game sound ring out over 0.25 s, then silence.
            h = int(shot.hold_from / FPS * rate)
            tail = min(len(seg) - h, int(0.25 * rate))
            if tail > 0:
                seg[h:h + tail] *= np.linspace(1, 0, tail)[:, None]
            seg[h + max(tail, 0):] = 0
        fade = min(len(seg) // 2, int(0.012 * rate))  # no clicks at cuts
        ramp = np.linspace(0, 1, fade)[:, None]
        seg[:fade] *= ramp
        seg[-fade:] *= ramp[::-1]
        a = int(round(start * rate))
        b = min(n, a + len(seg))
        game[a:b] += seg[: b - a]

    music = np.zeros_like(game)
    m = spec.get("music")
    if m:
        # "music" is one track ({"track", "start"}) or an edit of several pieces laid end to end:
        # "segments": [{"track", "start", "at": output seconds, "length", "xfade": seconds}] (later pieces crossfade in).
        segments = m.get("segments") or [dict(m, at=0)]
        cache = {}
        for k, sg in enumerate(segments):
            path = sg.get("file") or os.path.join(MUSIC_DIR, sg.get("track", m.get("track")) + ".mp3")
            if path not in cache:
                cache[path] = read_wav(path)
            track = cache[path]
            at = int(float(sg.get("at", 0)) * rate)
            a = int(float(sg.get("start", 0)) * rate)
            length = int(float(sg["length"]) * rate) if "length" in sg else n - at
            piece = track[a: a + max(0, min(length, n - at))].copy()
            xf = int(float(sg.get("xfade", 0.0 if k == 0 else 0.25)) * rate)
            if xf > 0 and len(piece) > xf:
                piece[:xf] *= np.linspace(0, 1, xf)[:, None]
            nxt = segments[k + 1] if k + 1 < len(segments) else None
            xo = int(float(sg.get("fade_out", 0)) * rate)
            if nxt is not None:
                xo = int(float(nxt.get("xfade", 0.25)) * rate)
            if xo > 0:
                if xo > 0 and len(piece) > xo:
                    piece[-xo:] *= np.linspace(1, 0, xo)[:, None]
            music[at: at + len(piece)] += piece
        # "db" is the music's average level relative to the game sound's (tracks differ by 15 dB, so a raw
        # gain would need retuning per track); "gain_db" instead applies a raw gain.
        def rms_db(x):
            x = x[np.abs(x).max(axis=1) > 1e-4] if len(x) else x
            return 20 * math.log10(max(1e-6, float(np.sqrt(np.mean(x ** 2))))) if len(x) else -60.0
        if "gain_db" in m:
            music *= 10 ** (float(m["gain_db"]) / 20)
        else:
            ref = rms_db(game) if np.abs(game).max() > 1e-4 else -30.0
            music *= 10 ** ((ref + float(m.get("db", -3)) - rms_db(music)) / 20)
        fin, fout = float(m.get("fade_in", 0.0)), float(m.get("fade_out", 1.2))
        if fin > 0:
            k = int(fin * rate)
            music[:k] *= np.linspace(0, 1, k)[:, None]
        if fout > 0:
            k = min(n, int(fout * rate))
            music[n - k:] *= np.linspace(1, 0, k)[:, None]
        # Duck under loud game moments (a slow sidechain on the game sound's level).
        duck = float(m.get("duck_db", 5))
        if duck > 0 and np.abs(game).max() > 0:
            win = int(0.05 * rate)
            level = np.sqrt(np.convolve((game ** 2).mean(axis=1), np.ones(win) / win, mode="same"))
            ref = np.percentile(level[level > 0], 90) if (level > 0).any() else 1
            amount = np.clip(level / max(ref, 1e-6), 0, 1)
            # Attack fast, release slow.
            env = np.zeros_like(amount)
            v = 0.0
            att, rel = 1 - math.exp(-1 / (0.03 * rate)), 1 - math.exp(-1 / (0.4 * rate))
            for i in range(0, len(amount), 64):
                target = amount[i]
                v += (target - v) * (1 - (1 - (att if target > v else rel)) ** 64)
                env[i: i + 64] = v
            music *= (10 ** (-duck * env / 20))[:, None]
    for s in spec.get("sfx", []):
        clip = read_wav(os.path.join(ROOT, s["file"]))
        clip *= 10 ** (float(s.get("db", 0)) / 20)
        a = int(float(s["at"]) * rate)
        b = min(n, a + len(clip))
        if a < n:
            game[a:b] += clip[: b - a]
    return game + music, rate


def measure_loudness(path):
    probe = subprocess.run([ffmpeg(), "-hide_banner", "-i", path, "-af", "loudnorm=print_format=json", "-f", "null", "-"],
                           stderr=subprocess.PIPE, text=True).stderr
    stats = json.loads(probe[probe.rindex("{"): probe.rindex("}") + 1])
    return float(stats["input_i"]), float(stats["input_tp"]), float(stats["input_lra"])


def master_audio(mix, rate, path, warnings):
    """Writes the mix at -14 LUFS integrated with true peaks under -1.5 dBTP.

    Game sound is all transients (hits, deaths), so plain normalisation stops at the peak ceiling several dB short of
    -14. Instead: gain to the target, then a lookahead limiter at the ceiling, re-measured and corrected twice."""
    raw = path + ".raw.wav"
    write_wav(raw, mix, rate)
    ff = ffmpeg()
    loud, tp, lra = measure_loudness(raw)
    if loud < -60:
        warnings.append("the mix is silent")
        shutil.copyfile(raw, path)
        os.remove(raw)
        return {"output_i": loud, "output_tp": tp, "output_lra": lra, "input_i": loud}
    first = loud
    gain = TARGET_LUFS - loud
    ceiling = 10 ** ((TARGET_TP - 0.4) / 20)  # sample-peak limiter, a little under the true-peak target
    for _ in range(3):
        af = (f"volume={gain:.2f}dB,alimiter=limit={ceiling:.4f}:level_in=1:level_out=1:level=0:attack=4:release=80:asc=1:"
              f"asc_level=0.6,aresample=192000,alimiter=limit={ceiling:.4f}:level=0:attack=1:release=40,aresample={rate}")
        subprocess.run([ff, "-hide_banner", "-v", "error", "-y", "-i", raw, "-af", af, "-c:a", "pcm_f32le", path], check=True)
        loud, tp, lra = measure_loudness(path)
        if abs(loud - TARGET_LUFS) < 0.3:
            break
        gain += TARGET_LUFS - loud
    if tp > TARGET_TP + 0.3:
        warnings.append(f"true peak {tp:.1f} dBTP is over {TARGET_TP}")
    if gain > 24:
        warnings.append(f"the mix needed {gain:.0f} dB of gain: is the recording's sound very quiet?")
    os.remove(raw)
    return {"output_i": round(loud, 2), "output_tp": round(tp, 2), "output_lra": round(lra, 2), "input_i": round(first, 2),
            "gain_db": round(gain, 1)}


def write_wav(path, samples, rate):
    data = np.clip(samples, -4, 4).astype("<f4").tobytes()
    with open(path, "wb") as f:
        f.write(b"RIFF")
        f.write((36 + len(data)).to_bytes(4, "little"))
        f.write(b"WAVEfmt ")
        f.write((16).to_bytes(4, "little"))
        f.write((3).to_bytes(2, "little"))
        f.write((2).to_bytes(2, "little"))
        f.write(rate.to_bytes(4, "little"))
        f.write((rate * 8).to_bytes(4, "little"))
        f.write((8).to_bytes(2, "little"))
        f.write((32).to_bytes(2, "little"))
        f.write(b"data")
        f.write(len(data).to_bytes(4, "little"))
        f.write(data)


# ------------------------------------------------------------------------------------------------ outputs

def load_spec(path):
    with open(path, encoding="utf-8") as f:
        text = f.read()
    text = re.sub(r"^\s*//.*$", "", text, flags=re.M)  # // comment lines allowed
    spec = json.loads(text)
    spec.setdefault("name", os.path.splitext(os.path.basename(path))[0])
    return spec


def check_text_safety(spec, layout_info, warnings):
    for item in layout_info["texts"]:
        img, _ = render_text(item["text"], item.get("style", "caption"))
        cx = item.get("x", (SAFE[0] + SAFE[2]) / 2)
        cy = item.get("y", STYLES.get(item.get("style", "caption"), STYLES["caption"])["y"])
        pad = STYLES.get(item.get("style", "caption"), STYLES["caption"])["stroke"] + 24
        x0, x1 = cx - img.width / 2 + pad, cx + img.width / 2 - pad
        y0, y1 = cy - img.height / 2 + pad, cy + img.height / 2 - pad
        if x0 < SAFE[0] - 2 or x1 > SAFE[2] + 2 or y0 < SAFE[1] - 2 or y1 > SAFE[3] + 2:
            warnings.append(f"text '{item['text'][:30]}' leaves the safe zone: x {x0:.0f}-{x1:.0f}, y {y0:.0f}-{y1:.0f} "
                            f"(safe x {SAFE[0]}-{SAFE[2]}, y {SAFE[1]}-{SAFE[3]})")
        if item["until"] - item["at"] < 0.9:
            warnings.append(f"text '{item['text'][:30]}' is on screen only {item['until'] - item['at']:.1f}s")


def contact_sheet(frames_dir, count, out_path, every_frames, label_fps=FPS):
    thumbs = []
    for i in range(0, count, every_frames):
        p = os.path.join(frames_dir, "%05d.jpg" % i)
        if os.path.exists(p):
            thumbs.append((i, Image.open(p)))
    if not thumbs:
        return
    tw, th = (216, 384) if PORTRAIT else (384, 216)
    cols = 8 if PORTRAIT else 6
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * tw, rows * (th + 22)), (12, 10, 10))
    d = ImageDraw.Draw(sheet)
    for k, (i, im) in enumerate(thumbs):
        x, y = (k % cols) * tw, (k // cols) * (th + 22)
        sheet.paste(im.resize((tw, th), Image.BILINEAR), (x, y + 22))
        d.text((x + 4, y + 4), f"{i / label_fps:.1f}s", fill=(230, 200, 160))
    sheet.save(out_path, quality=85)


def write_post(spec, folder, duration):
    post = spec.get("post", {})
    lines = [f"# {spec['name']}", "", f"Length {duration:.1f} s, {W}x{H}, {FPS} fps, {TARGET_LUFS} LUFS.", ""]
    if post:
        if post.get("title"):
            lines += ["## Title (YouTube Shorts)", "", post["title"], ""]
        if post.get("caption"):
            tags = " ".join("#" + t.lstrip("#") for t in post.get("hashtags", []))
            lines += ["## Caption (TikTok / Reels)", "", post["caption"] + ("\n\n" + tags if tags else ""), ""]
        if post.get("hashtags"):
            lines += ["## Hashtags (Instagram: use 5 at most)", "", " ".join("#" + t.lstrip("#") for t in post["hashtags"][:5]), ""]
        if post.get("notes"):
            lines += ["## Notes", "", post["notes"], ""]
    with open(os.path.join(folder, "post.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))


def ensure_assets():
    """The brand images are generated from the key art and git-ignored: build them once, before the workers start."""
    if not all(os.path.exists(os.path.join(ASSETS, n)) for n in ("title.png", "keyart.png")):
        sys.path.insert(0, HERE)
        import build_assets
        build_assets.main()


def render(spec_path, preview=False, workers=None):
    t0 = time.time()
    ensure_assets()
    spec = load_spec(spec_path)
    apply_format(spec)
    name = spec["name"]
    folder = os.path.join(OUT_ROOT, name)
    os.makedirs(folder, exist_ok=True)
    timeline = Timeline(spec)
    info = layout(spec, timeline)
    warnings = []
    if PORTRAIT and timeline.duration > 59:
        warnings.append(f"{timeline.duration:.1f}s is over 59 s (Shorts with a Content ID claim over 60 s are blocked)")
    check_text_safety(spec, info, warnings)
    for shot in timeline.shots:
        if shot.rec is None:
            continue
        if shot.rec.width < 2000 and (PORTRAIT or shot.zooms.max() > 1.15):
            warnings.append(f"{shot.rec.name} was recorded at {shot.rec.width}x{shot.rec.height}; record at 3840x2160 (GameViewSize.Set) for a sharp crop")
        up = shot.zooms.max() * H / shot.rec.height
        if up > 1.75:
            warnings.append(f"shot {shot.index} ({shot.rec.name}) upscales the recording {up:.2f}x at zoom {shot.zooms.max():.2f}: soft")

    scale = 0.5 if preview else 1.0
    jobs = []
    for f in range(timeline.frames):
        shot, local = timeline.locate(f)
        jobs.append((shot.index, local, f / FPS))
    ff = ffmpeg()
    out_w, out_h = int(W * scale) // 2 * 2, int(H * scale) // 2 * 2
    video_path = os.path.join(folder, name + ".video.mp4")
    frames_dir = os.path.join(folder, "frames")
    shutil.rmtree(frames_dir, ignore_errors=True)
    os.makedirs(frames_dir)
    crf = "23" if preview else "17"
    encoder = subprocess.Popen(
        [ff, "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{out_w}x{out_h}", "-r", str(FPS),
         "-i", "-", "-c:v", "libx264", "-preset", "medium" if not preview else "veryfast", "-profile:v", "high",
         "-crf", crf, "-maxrate", "16M", "-bufsize", "32M", "-g", str(FPS // 2), "-bf", "2", "-pix_fmt", "yuv420p",
         "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", video_path],
        stdin=subprocess.PIPE)
    workers = workers or max(2, min(10, (os.cpu_count() or 4) - 2))
    sheet_every = FPS // 2
    with ProcessPoolExecutor(max_workers=workers, initializer=_init_worker, initargs=(spec, scale)) as pool:
        for i, data in enumerate(pool.map(_render, jobs, chunksize=4)):
            encoder.stdin.write(data)
            if i % sheet_every == 0 or i == 0:
                Image.frombytes("RGB", (out_w, out_h), data).save(os.path.join(frames_dir, "%05d.jpg" % i), quality=90)
    encoder.stdin.close()
    encoder.wait()

    mix, rate = build_audio(spec, timeline, warnings)
    audio_path = os.path.join(folder, name + ".audio.wav")
    loud = master_audio(mix, rate, audio_path, warnings)
    final = os.path.join(folder, name + ("_preview" if preview else "") + ".mp4")
    subprocess.run([ff, "-y", "-v", "error", "-i", video_path, "-i", audio_path, "-map", "0:v", "-map", "1:a",
                    "-c:v", "copy", "-c:a", "aac", "-b:a", "320k", "-ar", "48000", "-shortest", "-movflags", "+faststart",
                    final], check=True)
    os.remove(video_path)
    os.remove(audio_path)

    shutil.copyfile(os.path.join(frames_dir, "00000.jpg"), os.path.join(folder, "cover.jpg"))
    contact_sheet(frames_dir, timeline.frames, os.path.join(folder, "sheet.jpg"), sheet_every)
    write_post(spec, folder, timeline.duration)
    report = [f"{name}: {timeline.duration:.2f}s, {timeline.frames} frames, {len(timeline.shots)} shots, "
              f"rendered in {time.time() - t0:.0f}s",
              f"loudness: {loud.get('output_i', '?')} LUFS integrated, {loud.get('output_tp', '?')} dBTP, "
              f"LRA {loud.get('output_lra', '?')} (input {loud.get('input_i', '?')} LUFS)",
              "shots: " + "; ".join(f"{s.rec.name if s.rec else 'card'} {s.t_in:.2f}-{s.t_out:.2f} ({s.duration:.1f}s at "
                                    f"{timeline.starts[i]:.1f}s)" for i, s in enumerate(timeline.shots))]
    report += ["warning: " + w for w in warnings]
    with open(os.path.join(folder, "render.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(report) + "\n")
    print("\n".join(report))
    print(final)
    return final


# ------------------------------------------------------------------------------------------------ CLI

def plan(spec_path):
    """The timeline a spec makes, without rendering: shots, texts and the end card in output seconds."""
    spec = load_spec(spec_path)
    apply_format(spec)
    timeline = Timeline(spec)
    lay = layout(spec, timeline)
    warnings = []
    check_text_safety(spec, lay, warnings)
    print(f"{spec['name']}: {timeline.duration:.2f}s")
    for i, shot in enumerate(timeline.shots):
        print(f"  {timeline.starts[i]:6.2f}-{timeline.starts[i] + shot.duration:6.2f}  shot {i}: {shot.rec.name if shot.rec else 'card'} "
              f"{shot.t_in:.2f}-{shot.t_out:.2f} x{shot.speed:g} zoom {shot.zooms.min():.2f}-{shot.zooms.max():.2f}")
    for item in lay["texts"]:
        print(f"  {item['at']:6.2f}-{item['until']:6.2f}  {item.get('style', 'caption')}: {item['text']}")
    if lay["end"]:
        print(f"  {lay['end']['start']:6.2f}-{timeline.duration:6.2f}  end: " + " / ".join(t for t, _ in lay["end"]["_lines"]))
    for w in warnings:
        print("  warning: " + w)


def music_map(track, step=2.0):
    """A music track's loudness over time (dB RMS per step), to pick a start where it has energy."""
    path = track if os.path.exists(track) else os.path.join(MUSIC_DIR, track + ".mp3")
    a = read_wav(path).mean(axis=1)
    n = int(step * 48000)
    print(f"{os.path.basename(path)}: {len(a) / 48000:.0f}s")
    peak = None
    rows = []
    for i in range(0, len(a) - n, n):
        db = 20 * math.log10(max(1e-6, float(np.sqrt(np.mean(a[i:i + n] ** 2)))))
        rows.append((i / 48000, db))
        peak = db if peak is None else max(peak, db)
    for t, db in rows:
        print(f"  {t:6.1f}s {db:6.1f} dB " + "#" * max(0, int((db - peak + 30) / 1.0)))


def beats(track, start=0.0, end=None):
    """Tempo and beat times of a music track (onset-flux autocorrelation), plus its strongest hits, for cutting on the beat."""
    path = track if os.path.exists(track) else os.path.join(MUSIC_DIR, track + ".mp3")
    a = read_wav(path).mean(axis=1)
    rate, hop = 48000, 480  # 100 envelope frames a second
    a = a[int(start * rate): int(end * rate) if end else None]
    win = 2048
    frames = (len(a) - win) // hop
    if frames < 200:
        raise SystemExit("too short")
    idx = np.arange(win)[None, :] + hop * np.arange(frames)[:, None]
    spec = np.abs(np.fft.rfft(a[idx] * np.hanning(win), axis=1))
    spec = np.log1p(spec * 10)
    flux = np.maximum(0, np.diff(spec, axis=0)).sum(axis=1)
    flux = (flux - flux.mean()) / (flux.std() + 1e-9)
    # Tempo: autocorrelation peak between 60 and 180 BPM.
    ac = np.correlate(flux, flux, mode="full")[len(flux) - 1:]
    lags = np.arange(len(ac))
    lo, hi = int(100 * 60 / 180), int(100 * 60 / 60)
    lag = lo + int(np.argmax(ac[lo:hi] * (1 - 0.15 * np.abs(np.log2(lags[lo:hi] / 50.0)))))
    bpm = 6000.0 / lag
    # Phase: the offset whose comb over the whole excerpt collects the most flux.
    scores = [flux[o::lag].sum() for o in range(lag)]
    phase = int(np.argmax(scores))
    beat_frames = np.arange(phase, len(flux), lag)
    print(f"{os.path.basename(path)} {start:.1f}-{(end or len(a) / rate + start):.1f}s: ~{bpm:.1f} BPM (beat {lag / 100:.2f}s)")
    strong = sorted(range(len(flux)), key=lambda i: -flux[i])
    picked = []
    for i in strong:
        if all(abs(i - j) > 40 for j in picked):
            picked.append(i)
        if len(picked) >= 16:
            break
    print("  beats: " + " ".join(f"{start + (b + 1) * hop / rate:.2f}" for b in beat_frames))
    print("  strongest hits: " + " ".join(f"{start + (i + 1) * hop / rate:.2f}" for i in sorted(picked)))


def recordings():
    """Every finished recording with its length and markers."""
    for name in sorted(os.listdir(CLIPS_DIR)):
        if os.path.exists(os.path.join(CLIPS_DIR, name, "clip.txt")):
            try:
                info(name)
            except Exception as e:  # a half-written or old recording
                print(f"{name}: unreadable ({e})")


def info(name):
    r = Recording(name)
    print(f"{name}: {r.duration:.2f}s, {len(r.paths)} frames ({len(r.paths) / max(r.duration, 0.01):.1f} fps), "
          f"{r.width}x{r.height}, audio offset {r.audio_offset:.3f}s, gaps {r.info.get('audio_gaps', '?')}")
    for t, label in r.markers:
        if label.startswith("mark:"):
            print(f"  {t:7.2f}  @{label[5:]}")


def sheet(name, every=0.5, start=0.0, end=None):
    """Contact sheet of a raw recording, with each thumbnail's time, to pick in/out points."""
    r = Recording(name)
    picks = []
    t = start
    while t <= (end if end is not None else r.duration):
        picks.append((t, r.paths[r.frame_at(t)]))
        t += every
    cols, tw = 6, 400
    th = tw * r.height // r.width
    rows = (len(picks) + cols - 1) // cols
    out = Image.new("RGB", (cols * tw, rows * (th + 20)), (16, 14, 14))
    d = ImageDraw.Draw(out)
    marks = [(mt, ml[5:]) for mt, ml in r.markers if ml.startswith("mark:")]
    for k, (t, p) in enumerate(picks):
        im = Image.open(p).convert("RGB")
        if r.flipped:
            im = im.transpose(Image.FLIP_TOP_BOTTOM)
        x, y = (k % cols) * tw, (k // cols) * (th + 20)
        out.paste(im.resize((tw, th), Image.BILINEAR), (x, y + 20))
        near = [ml for mt, ml in marks if t - every / 2 <= mt < t + every / 2]
        d.text((x + 4, y + 3), f"{t:.1f}s " + (" @" + ", @".join(near) if near else ""), fill=(230, 200, 160))
    path = os.path.join(CLIPS_DIR, f"{name}_sheet.jpg")
    out.save(path, quality=85)
    print(path)


def main(argv):
    if not argv:
        print(__doc__)
        return
    if argv[0] == "--info":
        for name in argv[1:]:
            info(name)
        return
    if argv[0] == "--plan":
        plan(argv[1])
        return
    if argv[0] == "--music":
        music_map(argv[1], *(float(a) for a in argv[2:]))
        return
    if argv[0] == "--beats":
        beats(argv[1], *(float(a) for a in argv[2:]))
        return
    if argv[0] == "--list":
        recordings()
        return
    if argv[0] == "--sheet":
        nums = [float(a) for a in argv[2:]]
        sheet(argv[1], *(nums or [0.5]))
        return
    render(argv[0], preview="--preview" in argv)


if __name__ == "__main__":
    main(sys.argv[1:])
