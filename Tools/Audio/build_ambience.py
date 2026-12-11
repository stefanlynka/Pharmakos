"""Renders the 3D places' ambient beds (AreaAmbience): seamless, quiet loops built from known parts, so nothing in
them can surprise (no voices, no tones, no hiss; ominous places sit low, see Docs/StyleGuide.md).

    Temple      the warm low tone of a stone hall, a small charcoal fire breathing and ticking in a bowl
    Styx        heavy, slow water lapping a hull and a stone bank, a sub rumble, now and then a hollow knock of the hull
    Market      an oil lamp fluttering, a cloth awning swelling in a night breeze, two crickets far off
    Crossroads  a slow wind over open ground, two torches fluttering and crackling
    Aftermath   embers ticking as they cool, a low slow wind, the stillness after a fight

Each bed is rendered longer than LOOP seconds, its tail crossfaded into its head, and levelled to TARGET_LUFS (gated
integrated, K-weighted) with peaks under PEAK_CEILING. The Ambience bus adds 12 dB and AreaAmbience.Place.Volume trims
each bed.

    python Tools/Audio/build_ambience.py [names...] [--preview] [--generated]
--preview writes a spectrogram of each loop to Claude/AreaIdentity/Audio/<Name>.png. --generated masters the raw
Stable Audio generations kept in Claude/AreaIdentity/Audio/raw (prompts in PROMPTS; they were tried first and set
aside: tonal hums, loud crickets, blips) into Claude/AreaIdentity/Audio/generated for comparison.
Output: Assets/Resources/Audio/Ambience/<Name>.wav
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
from build_ritual_sounds import read_wav, write_wav, SR  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "Claude", "AreaIdentity", "Audio", "raw")
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "Ambience")
PREVIEW = os.path.join(ROOT, "Claude", "AreaIdentity", "Audio")

TARGET_LUFS = -30.0
PEAK_CEILING = 10 ** (-6 / 20)
TRIM_START, TRIM_END = 2.0, 1.5      # generations swell in and tail off
CROSSFADE = 5.0

#            high-pass Hz, low-pass Hz
BEDS = {
    "Temple":     (40, 9000),     # a small charcoal fire in a bronze bowl, the warm low tone of a stone hall
    "Styx":       (30, 3500),     # slow heavy water against a hull and a stone bank, a low cavern rumble
    "Market":     (45, 10000),    # an oil lamp fluttering, a cloth awning in a night breeze, crickets far off
    "Crossroads": (35, 6000),     # low wind over grass and stone, two torches crackling
    "Aftermath":  (35, 6500),     # embers ticking, a slow low wind, the stillness after a fight
}

PROMPTS = {
    "Temple": "Field recording ambience: inside a large ancient stone temple at night. A soft, steady crackle of a small "
              "charcoal fire in a bronze bowl, close but quiet. Deep, warm low room tone of a big stone hall, a very "
              "slow faint low hum. Calm, sacred, still. No voices, no music, no birds, no drips, no hiss, no wind "
              "whistle. Steady, continuous, loopable.",
    "Styx": "Field recording ambience: a dark, slow, deep underground river at night. Heavy, low water lapping slowly "
            "against a wooden boat hull and a stone bank, deep low water movement, a very low distant cavern rumble. "
            "Ominous, still, cold. No voices, no music, no birds, no drips, no hiss, no splashes, no wind whistle. "
            "Steady, continuous, loopable.",
    "Market": "Field recording ambience: an empty ancient marketplace stall late at night. A small oil lamp flame "
              "fluttering softly close by, a gentle warm night breeze moving a heavy cloth awning now and then, soft "
              "distant crickets far away, quiet. Calm, warm, intimate. No voices, no music, no birds, no drips, no "
              "traffic. Steady, continuous, loopable.",
    "Crossroads": "Field recording ambience: a lonely crossroads in open country at night. A low, slow wind over dry "
                  "grass and stone, two burning torches crackling and fluttering softly, a deep still night. "
                  "Mysterious, quiet, a little ominous. No voices, no music, no birds, no dogs, no drips, no hiss. "
                  "Steady, continuous, loopable.",
    "Aftermath": "Field recording ambience: an ancient battlefield just after the fighting, at night. Low smouldering "
                 "embers ticking and crackling softly, a slow low wind, a deep heavy stillness, now and then a faint "
                 "distant low creak of wood settling. Solemn, quiet. No voices, no music, no birds, no metal clanging, "
                 "no drips, no hiss. Steady, continuous, loopable.",
}


def band_limit(x, lo, hi):
    """Gentle (2nd-order-like) high- and low-pass as a magnitude response in the frequency domain."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = 1e-3
    hp = (f / lo) ** 2 / np.sqrt(1 + (f / lo) ** 4)
    lp = 1 / np.sqrt(1 + (f / hi) ** 4)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * (hp * lp)[:, None], n, axis=0)


def k_weight(x):
    n = len(x)
    size = 1 << (n - 1).bit_length()
    f = np.fft.rfftfreq(size, 1 / SR)
    z = np.exp(-2j * np.pi * f / SR)

    def biquad(b, a):
        return np.abs((b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z))
    k = biquad((1.53512485958697, -2.69169618940638, 1.19839281085285), (1, -1.69065929318241, 0.73248077421585)) \
        * biquad((1, -2, 1), (1, -1.99004745483398, 0.99007225036621))
    return np.fft.irfft(np.fft.rfft(x, size, axis=0) * k[:, None], size, axis=0)[:n]


def loudness(x):
    """(gated integrated LUFS, loudest 400 ms LUFS), BS.1770 blocks of 400 ms with 75% overlap."""
    y = k_weight(x)
    p = (y ** 2).sum(axis=1)
    w, hop = int(0.4 * SR), int(0.1 * SR)
    e = np.concatenate([[0.0], np.cumsum(p)])
    blocks = np.array([(e[i + w] - e[i]) / w for i in range(0, len(p) - w, hop)])
    lk = -0.691 + 10 * np.log10(np.maximum(blocks, 1e-12))
    gated = blocks[lk > -70]
    rel = -0.691 + 10 * math.log10(gated.mean()) - 10
    gated = blocks[(lk > -70) & (lk > rel)]
    return -0.691 + 10 * math.log10(gated.mean()), lk.max()


def make_loop(x):
    x = x[int(TRIM_START * SR): len(x) - int(TRIM_END * SR)]
    c = int(CROSSFADE * SR)
    t = np.linspace(0, 1, c)[:, None]
    head = x[:c] * np.sin(t * np.pi / 2) + x[-c:] * np.cos(t * np.pi / 2)
    return np.concatenate([head, x[c:-c]])


def spectrogram(x, path, title):
    from PIL import Image, ImageDraw
    mono = x.mean(axis=1)
    size, hop = 2048, 1024
    frames = [np.abs(np.fft.rfft(mono[i:i + size] * np.hanning(size))) for i in range(0, len(mono) - size, hop)]
    s = 20 * np.log10(np.array(frames).T + 1e-9)
    # Log-frequency rows from 20 Hz to 16 kHz
    f = np.fft.rfftfreq(size, 1 / SR)
    rows = np.geomspace(20, 16000, 300)
    idx = np.searchsorted(f, rows)
    s = s[idx][::-1]
    v = np.clip((s - (s.max() - 80)) / 80, 0, 1)
    img = Image.fromarray((v * 255).astype(np.uint8)).resize((1200, 300))
    img = img.convert("RGB")
    d = ImageDraw.Draw(img)
    d.text((6, 4), title, fill=(255, 220, 120))
    img.save(path)


# ------------------------------------------------------------------------------------------ synthesis ---
LOOP = 60.0
RENDER = LOOP + CROSSFADE


def filt(x, lo=None, hi=None, order=2):
    """Band-limit a mono or stereo signal: a smooth high- and/or low-pass magnitude response."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = 1e-3
    g = np.ones_like(f)
    if lo:
        g *= (f / lo) ** order / np.sqrt(1 + (f / lo) ** (2 * order))
    if hi:
        g *= 1 / np.sqrt(1 + (f / hi) ** (2 * order))
    X = np.fft.rfft(x, axis=0)
    return np.fft.irfft(X * (g[:, None] if x.ndim == 2 else g), n, axis=0)


def coloured(rng, n, slope):
    """Noise with power falling `slope` dB per octave (3 = pink, 6 = brown)."""
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1]
    spec = (rng.standard_normal(len(f)) + 1j * rng.standard_normal(len(f))) * (f / 1000) ** (-slope / (20 * math.log10(2)))
    x = np.fft.irfft(spec, n)
    return x / np.sqrt((x ** 2).mean())


def control(rng, n, rate, lo, hi, smooth=True):
    """A slow random control signal: a new value every 1/rate s, eased between, from lo to hi."""
    step = max(1, int(SR / rate))
    pts = rng.uniform(lo, hi, n // step + 3)
    t = np.arange(n) / step
    i = t.astype(int)
    u = t - i
    if smooth:
        u = 0.5 - 0.5 * np.cos(np.pi * u)
    return pts[i] * (1 - u) + pts[i + 1] * u


def rms(x):
    return np.sqrt((x ** 2).mean())


def at(x, db):
    """x scaled so its RMS sits at db dBFS."""
    return x / max(rms(x), 1e-12) * 10 ** (db / 20)


def widen(rng, n, make):
    """A stereo bed from a shared part and a little of an independent one per side, so it isn't a point in the middle."""
    common = make(rng, n)
    return np.stack([0.8 * common + 0.45 * make(rng, n), 0.8 * common + 0.45 * make(rng, n)], axis=1)


def events(rng, n, rate, make, pan=0.6, gain=(0.3, 1.0)):
    """Scatter one-shot events (Poisson, `rate` per second) through a stereo buffer."""
    out = np.zeros((n, 2))
    t = 0.0
    while True:
        t += rng.exponential(1 / rate)
        i = int(t * SR)
        if i >= n:
            return out
        e = make(rng) * rng.uniform(*gain)
        p = rng.uniform(-pan, pan)
        k = min(len(e), n - i)
        out[i:i + k, 0] += e[:k] * math.sqrt(0.5 * (1 - p))
        out[i:i + k, 1] += e[:k] * math.sqrt(0.5 * (1 + p))


def tick(lo, hi, tau):
    """A small crackle: a short noise burst, decaying, in a band."""
    def make(rng):
        n = int(SR * tau * 6)
        e = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * tau))
        return filt(e, rng.uniform(lo * 0.8, lo * 1.25), rng.uniform(hi * 0.7, hi))
    return make


def room(x, seconds, damp_hz, wet):
    """A plain stone room: convolve with decaying, darkened noise."""
    rng = np.random.default_rng(7)
    n = int(seconds * SR)
    ir = rng.standard_normal((n, 2)) * np.exp(-np.arange(n) / (SR * seconds / 6))[:, None]
    ir = filt(ir, None, damp_hz)
    ir /= np.sqrt((ir ** 2).sum(axis=0))
    size = 1 << (len(x) + n).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, size, axis=0) * np.fft.rfft(ir, size, axis=0), size, axis=0)[:len(x)]
    # wrap the tail round so the loop stays seamless after the crossfade
    return x * (1 - wet) + y * wet * rms(x) / max(rms(y), 1e-12)


def fire_breath(rng, n, lo, hi, flutter):
    """The low, breathing roar of a small fire: band noise whose level flutters quickly and drifts slowly."""
    x = filt(rng.standard_normal(n), lo, hi)
    fl = control(rng, n, flutter, 0.55, 1.0) * control(rng, n, 0.25, 0.7, 1.0)
    return x * fl


def bed_temple(rng, n):
    hall = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 30, 220) * control(r, m, 0.07, 0.75, 1.0))
    breath = widen(rng, n, lambda r, m: fire_breath(r, m, 90, 700, 7))
    ticks = events(rng, n, 5.0, tick(700, 3000, 0.003), pan=0.25, gain=(0.2, 0.8))
    pops = events(rng, n, 0.35, tick(400, 1800, 0.01), pan=0.25, gain=(0.5, 0.9))
    dry = at(hall, -30) + at(breath, -33) + at(ticks, -42) + at(pops, -43)
    return filt(room(dry, 1.6, 2500, 0.3), None, 4000)


def lap(rng):
    """One slow lap of heavy water: a swell of low band noise with a soft slosh on top as it breaks."""
    d = rng.uniform(1.6, 3.2)
    n = int(d * SR)
    t = np.arange(n) / n
    env = np.sin(np.pi * t ** 0.7) ** 2
    body = filt(rng.standard_normal(n), 70, rng.uniform(260, 420)) * env
    slosh = filt(rng.standard_normal(n), 300, 1100) * np.exp(-((t - 0.55) / 0.12) ** 2) * 0.35
    return body + slosh


def hull_knock(rng):
    """A hollow wooden knock of a moored hull: a low damped tone with a soft knock on it."""
    n = int(0.9 * SR)
    t = np.arange(n) / SR
    f0 = rng.uniform(85, 120)
    tone = np.sin(2 * np.pi * f0 * t * (1 + 0.04 * np.exp(-t / 0.05))) * np.exp(-t / 0.18)
    knock = filt(rng.standard_normal(n), 200, 900) * np.exp(-t / 0.012) * 0.6
    return tone + knock + 0.5 * np.sin(2 * np.pi * f0 * 2.02 * t) * np.exp(-t / 0.08)


def bed_styx(rng, n):
    sub = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 25, 90) * control(r, m, 0.05, 0.6, 1.0))
    current = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 50, 500) * control(r, m, 0.12, 0.4, 1.0))
    laps = events(rng, n, 0.55, lap, pan=0.7, gain=(0.4, 1.0))
    knocks = events(rng, n, 0.09, hull_knock, pan=0.5, gain=(0.5, 1.0))
    dry = at(sub, -31) + at(current, -35) + at(laps, -32) + at(knocks, -40)
    return room(filt(dry, None, 1600), 2.4, 900, 0.35)


def cricket(pitch, rate):
    """A distant cricket's chirp: three or four quick pulses of a high tone."""
    def make(rng):
        pulses = rng.integers(3, 5)
        gap = 1 / rate
        n = int(SR * (pulses * gap + 0.02))
        t = np.arange(n) / SR
        out = np.zeros(n)
        for k in range(pulses):
            s, e = int(k * gap * SR), int((k * gap + gap * 0.55) * SR)
            w = np.hanning(e - s)
            out[s:e] += np.sin(2 * np.pi * pitch * rng.uniform(0.995, 1.005) * t[s:e]) * w
        return out
    return make


def awning(rng):
    """A heavy cloth awning lifting and settling in a breeze."""
    d = rng.uniform(2.5, 4.5)
    n = int(d * SR)
    t = np.arange(n) / n
    env = np.sin(np.pi * t) ** 3
    flap = control(rng, n, 9, 0.6, 1.0)
    return filt(rng.standard_normal(n), 250, 1600) * env * flap


def bed_market(rng, n):
    air = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 35, 300) * control(r, m, 0.08, 0.6, 1.0))
    lamp = widen(rng, n, lambda r, m: fire_breath(r, m, 120, 600, 9))
    cloth = events(rng, n, 0.12, awning, pan=0.5, gain=(0.5, 1.0))
    c1 = events(rng, n, 1.3, cricket(3900, 38), pan=0.0, gain=(0.6, 1.0))
    c2 = events(rng, n, 0.9, cricket(4400, 31), pan=0.0, gain=(0.6, 1.0))
    m1, m2 = c1.sum(axis=1), c2.sum(axis=1)
    crickets = np.stack([0.75 * m1 + 0.3 * m2, 0.35 * m1 + 0.8 * m2], axis=1)  # one a little left, one right
    crickets = room(filt(crickets, 2500, 6000), 1.2, 4000, 0.6)
    dry = at(air, -31) + at(lamp, -35) + at(cloth, -38) + at(crickets, -47)
    return dry


def wind(rng, n, lo, hi, rate):
    """Wind over open ground: noise through a band that wanders, its level swelling into slow gusts."""
    x = rng.standard_normal(n)
    out = np.zeros(n)
    # three overlapping bands, crossfaded by slow controls, approximate a sweeping filter
    centres = np.geomspace(lo, hi, 3)
    for c in centres:
        out += filt(x, c / 1.6, c * 1.6) * control(rng, n, rate * 1.7, 0.0, 1.0)
    return out * control(rng, n, rate, 0.35, 1.0)


def bed_crossroads(rng, n):
    gusts = widen(rng, n, lambda r, m: wind(r, m, 160, 700, 0.09))
    low = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 28, 120) * control(r, m, 0.05, 0.6, 1.0))
    torch_l = fire_breath(rng, n, 110, 650, 8)
    torch_r = fire_breath(rng, n, 120, 700, 7)
    torches = np.stack([torch_l * 0.85 + torch_r * 0.3, torch_r * 0.85 + torch_l * 0.3], axis=1)
    ticks = events(rng, n, 2.5, tick(800, 3500, 0.003), pan=0.8, gain=(0.15, 1.0))
    dry = at(gusts, -33) + at(low, -33) + at(torches, -36) + at(ticks, -43)
    return filt(dry, None, 3500)


def bed_aftermath(rng, n):
    gusts = widen(rng, n, lambda r, m: wind(r, m, 110, 420, 0.06))
    low = widen(rng, n, lambda r, m: filt(coloured(r, m, 6), 25, 100) * control(r, m, 0.04, 0.6, 1.0))
    embers = events(rng, n, 2.2, tick(600, 2600, 0.004), pan=0.8, gain=(0.1, 1.0))
    settle = events(rng, n, 0.12, tick(150, 700, 0.03), pan=0.6, gain=(0.5, 1.0))
    smoulder = widen(rng, n, lambda r, m: fire_breath(r, m, 80, 400, 3))
    dry = at(gusts, -33) + at(low, -32) + at(embers, -43) + at(settle, -42) + at(smoulder, -39)
    return filt(dry, None, 3000)


SYNTHS = {"Temple": bed_temple, "Styx": bed_styx, "Market": bed_market, "Crossroads": bed_crossroads,
          "Aftermath": bed_aftermath}
SEEDS = {"Temple": 11, "Styx": 23, "Market": 37, "Crossroads": 41, "Aftermath": 53}


def loop_tail_into_head(x):
    c = int(CROSSFADE * SR)
    t = np.linspace(0, 1, c)[:, None]
    head = x[:c] * np.sin(t * np.pi / 2) + x[-c:] * np.cos(t * np.pi / 2)
    return np.concatenate([head, x[c:-c]])


def master(x):
    integrated, _ = loudness(x)
    x = x * 10 ** ((TARGET_LUFS - integrated) / 20)
    peak = np.abs(x).max()
    if peak > PEAK_CEILING:
        x *= PEAK_CEILING / peak
    return x


def report(name, x):
    integrated, loudest = loudness(x)
    hf = filt(x, 4000, None, 4)
    hf_share = 10 * math.log10((hf ** 2).sum() / (x ** 2).sum())
    print(f"{name:11s} {len(x) / SR:5.1f} s  {integrated:6.1f} LUFS  loudest 400 ms {loudest:6.1f}  "
          f"peak {20 * math.log10(np.abs(x).max()):6.1f} dBFS  above 4 kHz {hf_share:6.1f} dB")


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    preview = "--preview" in sys.argv
    generated = "--generated" in sys.argv
    out_dir = os.path.join(PREVIEW, "generated") if generated else OUT
    os.makedirs(out_dir, exist_ok=True)
    for name in args or list(BEDS):
        if generated:
            lo, hi = BEDS[name]
            x = read_wav(os.path.join(RAW, f"Amb_{name}_raw.wav"))
            x = make_loop(band_limit(x - x.mean(axis=0), lo, hi))
        else:
            rng = np.random.default_rng(SEEDS[name])
            x = SYNTHS[name](rng, int(RENDER * SR))
            x = loop_tail_into_head(filt(x, 25, None))
        x = master(x)
        write_wav(os.path.join(out_dir, f"{name}.wav"), x)
        report(name, x)
        if preview:
            os.makedirs(PREVIEW, exist_ok=True)
            suffix = "_generated" if generated else ""
            spectrogram(x, os.path.join(PREVIEW, f"{name}{suffix}.png"), f"{name}  20 Hz - 16 kHz (log), 80 dB range")


if __name__ == "__main__":
    main()
