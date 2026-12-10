"""Renders the River Styx flood sounds (StyxFloodVfx, played by StyxHandler when the player crosses the Styx).

Three clips, each started at its own moment so they stay in step if the flood's timing is changed in the inspector:
    FloodSurge  the wave: a roar rising out of the dark, the crash as it breaks over the altar (FloodSurgeCrash after
                its start, where the camera shakes), then churning surf and bubbles settling
    FloodUnder  under water while the altar is drowned: a muffled, slowly heaving roar, deep rumble, low bubbles and a
                faint contrabass tremolo; it starts at the crash and fades by itself
    FloodDrain  the water leaving: a rush that falls away, gurgling, then the last trickles and drips
Same rules as the cue sounds (Tools/Audio/build_cue_sounds.py): no voices, CC0 VSCO samples and simple synthesis, the
same small dark stone room. Water is built from many short grains of band-passed noise (surf) rather than one long
hiss, so it moves.

    python Tools/Audio/build_flood_sounds.py [--only FloodSurge ...] [--preview <folder>] [--seed N]
Output: Assets/Resources/Audio/SFX/Styx/<Id>.wav (44.1 kHz, 16-bit stereo). Requires numpy (and Pillow for --preview).
"""
import argparse
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ritual_sounds as rs  # noqa: E402
import build_death_sounds as ds  # noqa: E402
import build_cue_sounds as cs  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Styx")

# Seconds into FloodSurge where the wave breaks, as the crest covers the middle of the altar: StyxHandler.FloodCrashTime
# (the camera shakes and FloodUnder starts then)
FLOOD_SURGE_CRASH = 0.5

# Loudness of each clip's loudest 0.4 s (LUFS, K-weighted: raw RMS rates the broadband rush and the low bed very
# differently from how they're heard). The crash is the loudest moment, the drowned bed sits well under it.
LEVELS = {"FloodSurge": -12.5, "FloodUnder": -21.0, "FloodDrain": -16.0}
# (wet, room seconds) for the stone room
ROOMS = {"FloodSurge": (0.22, 2.0), "FloodUnder": (0.18, 1.6), "FloodDrain": (0.2, 1.8)}

noise, swell, decay, place = cs.noise, cs.swell, cs.decay, cs.place


def surf(rng, seconds, density, lo=350, hi=6000, length=(0.03, 0.22)):
    """Water moving: many short grains of band-passed noise, each with its own band, length, pan and level.
    `density(t)` is grains per second at time t."""
    out = np.zeros((int(seconds * SR), 2))
    t = 0.0
    while t < seconds:
        rate = max(density(t), 1e-3)
        t += rng.exponential(1.0 / rate)
        if t >= seconds:
            break
        n = int(rng.uniform(*length) * SR)
        centre = math.exp(rng.uniform(math.log(lo), math.log(hi)))
        grain = rs.band(noise(rng, n / SR), centre / 1.8, centre * 1.8)
        n = len(grain)
        env = np.hanning(n) ** rng.uniform(0.6, 1.4)
        pan = rng.uniform(-0.8, 0.8)
        grain = grain * env[:, None] * np.array([1 - pan * 0.6, 1 + pan * 0.6]) * rng.uniform(0.3, 1.0)
        i = int(t * SR)
        m = min(n, len(out) - i)
        out[i:i + m] += grain[:m]
    return out


def drips(rng, seconds, count, start, lo=1400, hi=3200):
    """The last of the water: sparse high drips (a plink that falls a little), thinning out."""
    out = np.zeros((int(seconds * SR), 2))
    for _ in range(count):
        at = start + (seconds - start - 0.2) * rng.uniform(0, 1) ** 1.6
        f = rng.uniform(lo, hi)
        d = cs.chirp(0.09, f, f * rng.uniform(0.75, 0.9), rng.uniform(0.012, 0.025), curve=0.02)
        pan = rng.uniform(-0.6, 0.6)
        d = d * np.array([1 - pan, 1 + pan]) * 0.5 * rng.uniform(0.3, 0.9)
        i = int(at * SR)
        n = min(len(d), len(out) - i)
        out[i:i + n] += d[:n]
    return out


def flood_surge(L, rng):
    c = FLOOD_SURGE_CRASH
    m = rs.Mix(2.6)
    # Rising out of the dark: a low roar whose band opens as the wave comes on
    approach = cs.sweep_filter(noise(rng, c + 0.15), 90, 180, 400, 3200) * swell(c + 0.15, c, 0.15)
    place(m, approach, 0.0, gain=0.55)
    place(m, ds.lowpass(noise(rng, 2.4), 140) * swell(2.4, c, 1.8), 0.0, gain=1.1)
    # The break: a broad burst, the weight of it in the drums, spray hissing off the top
    place(m, rs.band(noise(rng, 1.6), 160, 9000) * decay(1.6, 0.32, attack=0.025), c - 0.02, gain=0.75)
    m.add(ds.lowpass(L.file(cs.TIMPANI, -4), 700), c, gain=0.75, dur=1.0, release=0.5)
    m.add(ds.lowpass(L.file(cs.BASS_DRUM, -3), 500), c, gain=0.7, dur=0.9, release=0.4)
    place(m, ds.sub(1.2, 55, 32, 0.4), c, gain=0.7)
    place(m, rs.band(noise(rng, 1.1), 3000, 12000) * decay(1.1, 0.22, attack=0.01), c, gain=0.28)
    # Churning surf after it, settling, with bubbles rising through it
    churn = surf(rng, 2.6 - c, lambda t: 260 * math.exp(-t / 0.7) + 25, lo=300, hi=5000)
    place(m, churn, c - 0.05, gain=0.55)
    place(m, cs.bubbles(rng, 1.6, 40, 180, 1100), c + 0.1, gain=0.35)
    return m.buf


def flood_under(L, rng):
    seconds = 4.2
    m = rs.Mix(seconds + 0.6)
    t = cs.secs(int(seconds * SR))
    # A muffled roar that heaves slowly, as heard from under the water
    heave = (0.7 + 0.3 * np.sin(2 * math.pi * 0.45 * t + 1.1) * np.sin(2 * math.pi * 0.17 * t))[:, None]
    shape = (np.clip(t / 0.35, 0, 1) * np.clip((seconds - t) / 1.6, 0, 1) ** 1.5)[:, None]
    place(m, ds.lowpass(noise(rng, seconds), 380) * heave * shape, 0.0, gain=1.0)
    place(m, ds.lowpass(noise(rng, seconds), 90) * shape, 0.0, gain=1.2)
    # Muffled surf overhead and low bubbles drifting up
    place(m, ds.lowpass(surf(rng, seconds, lambda x: 40, lo=200, hi=1400, length=(0.08, 0.35)), 900) * shape, 0.0, gain=0.45)
    place(m, cs.bubbles(rng, seconds, 16, 140, 420, spread=seconds - 1.0), 0.2, gain=0.3)
    # The Styx itself: a low contrabass tremolo on D, felt more than heard (its harmonics carry it on small speakers)
    m.add(ds.lowpass(L.note("ContrabassTrem", 38, 70), 1200), 0.1, gain=0.32, dur=seconds - 0.6, release=1.2)
    return m.buf


def flood_drain(L, rng):
    seconds = 2.6
    m = rs.Mix(seconds + 0.4)
    # The rush away: the band closing as it goes, the low end draining out first
    rush = cs.sweep_filter(noise(rng, 1.8), 450, 140, 5200, 900) * swell(1.8, 0.22, 1.5)
    place(m, rush, 0.0, gain=0.8)
    place(m, ds.lowpass(noise(rng, 1.2), 160) * swell(1.2, 0.1, 1.0), 0.0, gain=0.7)
    place(m, surf(rng, 1.9, lambda x: 180 * math.exp(-x / 0.6) + 8, lo=500, hi=6000), 0.0, gain=0.5)
    # Gurgling as it pulls through, then the last drips
    place(m, cs.bubbles(rng, 1.4, 34, 300, 1000, spread=1.1), 0.25, gain=0.38)
    place(m, drips(rng, seconds, 11, 1.0), 0.0, gain=0.4)
    return m.buf


SOUNDS = {"FloodSurge": flood_surge, "FloodUnder": flood_under, "FloodDrain": flood_drain}


def finish(dry, name):
    """The cue sounds' small dark room, a fade at the tail, levelled by loudness (LEVELS), peaks under -1 dBFS."""
    wet, room = ROOMS[name]
    ir = rs.temple_ir(room, seed=13, decay=0.55)
    rev = rs.convolve(dry, ir)
    out = np.zeros_like(rev)
    out[:len(dry)] += dry
    out += rev * wet * 2.2
    out = rs.highpass(out, 35.0)
    env = np.abs(out).max(axis=1)
    last = len(env) - 1 - int(np.argmax(env[::-1] > env.max() * 0.003))
    out = out[:min(len(out), last + int(0.05 * SR))]
    fade = min(int(0.25 * SR), len(out) // 4)
    out[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2
    head = int(0.003 * SR)
    out[:head] *= np.linspace(0, 1, head)[:, None]

    gain = min(10 ** ((LEVELS[name] - cs.k_loudness(out)) / 20), rs.PEAK_CEILING / np.abs(out).max())
    return out * gain


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--samples", default=rs.DEFAULT_SAMPLES)
    parser.add_argument("--only", nargs="*")
    parser.add_argument("--preview")
    parser.add_argument("--seed", type=int, default=11)
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    L = rs.Library(args.samples)
    names = args.only or list(SOUNDS)
    for name in names:
        rng = np.random.default_rng(args.seed + sum(map(ord, name)))
        path = os.path.join(args.out, name + ".wav")
        rs.write_wav(path, finish(SOUNDS[name](L, rng), name))
        buf = rs.read_wav(path)
        print("%-12s %.2fs  peak %.1f dBFS  %.1f LUFS" % (name, len(buf) / SR, 20 * math.log10(np.abs(buf).max()),
                                                        cs.k_loudness(buf)))
    if args.preview:
        cs.write_preview(args.preview, names, args.out)


if __name__ == "__main__":
    main()
