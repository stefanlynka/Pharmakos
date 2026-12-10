"""Renders the River Styx flood sounds (StyxFloodVfx, played by StyxHandler when the player crosses the Styx).

Three clips, each started at its own moment so they stay in step if the flood's timing is changed in the inspector:
    FloodSurge  the wave: a roar and low brass rising out of the dark, the crash as it breaks over the altar
                (FLOOD_SURGE_CRASH after its start, where the camera shakes) with a low gong, then heavy churning water
    FloodUnder  under water while the altar is drowned: a muffled, heaving roar, deep rumble, slow bubbles and a
                contrabass tremolo grinding against cellos a semitone up; it starts at the crash and fades by itself
A dread event, so everything sits low: no hiss, spray or drips (they read as dry and small).
    FloodDrain  the water leaving: a deep rush pulled away, gurgling, and the low voice sinking with it
Same rules as the cue sounds (Tools/Audio/build_cue_sounds.py): no voices, CC0 VSCO samples and simple synthesis, the
a larger dark stone room. Water is built from grains of low band-passed noise (surf) rather than one long hiss, so it
moves.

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
LEVELS = {"FloodSurge": -12.5, "FloodUnder": -20.0, "FloodDrain": -16.5}
# (wet, room seconds): a larger dark hall than the cue sounds, so the flood is the biggest thing heard on the map
ROOMS = {"FloodSurge": (0.3, 2.6), "FloodUnder": (0.22, 2.0), "FloodDrain": (0.28, 2.4)}

# FloodUnder runs from the crash to the drain with StyxHandler's default timing (DrainAt 2.16 s - crash 0.5 s), plus the
# fade under the drain. Re-render it if FloodHold, FloodSweepIn or FloodCrashTime change much.
FLOOD_UNDER_SECONDS = 2.4

noise, swell, decay, place = cs.noise, cs.swell, cs.decay, cs.place


def surf(rng, seconds, density, lo=120, hi=1400, length=(0.12, 0.45)):
    """Water moving: many grains of band-passed noise, each with its own band, length, pan and level. Kept low and
    long: short grains high up read as dry scraping, not water. `density(t)` is grains per second at time t."""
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


def swelling(L, inst, midi, seconds, peak, release, vel=100):
    """A sustained low note that swells up to `peak` and dies away over `release` (dread rising out of the dark)."""
    d = L.note(inst, midi, vel)
    d = d[rs.onset(d):]
    n = int(seconds * SR)
    d = np.pad(d, ((0, max(0, n - len(d))), (0, 0)))[:n]
    return d / max(np.abs(d).max(), 1e-6) * swell(seconds, peak, release)


def flood_surge(L, rng):
    c = FLOOD_SURGE_CRASH
    m = rs.Mix(3.4)
    # Rising out of the dark: a deep roar whose band opens only a little as the wave comes on, and the river's low
    # voice swelling under it (contrabass and tuba on D, a trombone a tritone above)
    approach = cs.sweep_filter(noise(rng, c + 0.2), 50, 90, 260, 1300) * swell(c + 0.2, c, 0.2)
    place(m, approach, 0.0, gain=0.6)
    place(m, ds.lowpass(noise(rng, 3.0), 120) * swell(3.0, c, 2.4), 0.0, gain=1.3)
    place(m, swelling(L, "TubaSus", 26, 3.2, c + 0.05, 2.9), 0.0, gain=0.42)
    place(m, swelling(L, "ContrabassSusVB", 38, 3.2, c + 0.05, 2.9), 0.0, gain=0.3)
    place(m, swelling(L, "TromboneSus", 44, 2.6, c + 0.05, 2.2, vel=90), 0.0, gain=0.14)
    # The break: a dark burst with its weight in the drums, a low gong ringing out under it, a long falling sub
    place(m, ds.lowpass(rs.band(noise(rng, 1.8), 90, 4000) * decay(1.8, 0.4, attack=0.03), 2200), c - 0.02, gain=0.8)
    m.add(ds.lowpass(L.file(cs.TIMPANI, -7), 600), c, gain=0.85, dur=1.2, release=0.7)
    m.add(ds.lowpass(L.file(cs.BASS_DRUM, -5), 400), c, gain=0.8, dur=1.0, release=0.6)
    m.add(ds.lowpass(L.file(cs.GONG_FF, -12), 700), c + 0.02, gain=0.55, dur=2.2, release=0.8)
    place(m, ds.sub(2.0, 52, 27, 0.75), c, gain=0.7)
    # A little of the splash's bite at the moment it breaks (the crash only: lasting hiss reads as scraping)
    place(m, rs.band(noise(rng, 0.8), 1500, 5000) * decay(0.8, 0.18, attack=0.01), c, gain=0.16)
    # Heavy water churning after it, settling, with deep bubbles rising through it
    churn = ds.lowpass(surf(rng, 3.4 - c, lambda t: 90 * math.exp(-t / 0.9) + 12), 1600)
    place(m, churn, c - 0.05, gain=0.7)
    place(m, cs.bubbles(rng, 1.8, 26, 80, 320), c + 0.15, gain=0.35)
    return m.buf


def flood_under(L, rng):
    seconds = FLOOD_UNDER_SECONDS
    m = rs.Mix(seconds + 0.6)
    t = cs.secs(int(seconds * SR))
    # A muffled roar that heaves slowly, as heard from under the water, and the deep pressure of it
    heave = (0.7 + 0.3 * np.sin(2 * math.pi * 0.6 * t + 1.1) * np.sin(2 * math.pi * 0.23 * t))[:, None]
    shape = (np.clip(t / 0.3, 0, 1) * np.clip((seconds - t) / 1.0, 0, 1) ** 1.5)[:, None]
    place(m, ds.lowpass(noise(rng, seconds), 260) * heave * shape, 0.0, gain=1.0)
    place(m, ds.lowpass(noise(rng, seconds), 75) * shape, 0.0, gain=1.4)
    # Muffled water overhead and slow low bubbles
    place(m, ds.lowpass(surf(rng, seconds, lambda x: 30, lo=100, hi=700, length=(0.2, 0.6)), 600) * shape, 0.0, gain=0.45)
    place(m, cs.bubbles(rng, seconds, 9, 70, 220, spread=seconds - 0.8), 0.15, gain=0.3)
    # The Styx itself: contrabass tremolo on D grinding against cellos a semitone above, the tuba's D under both
    m.add(ds.lowpass(L.note("ContrabassTrem", 38, 80), 1100), 0.0, gain=0.4, dur=seconds - 0.7, release=0.9)
    m.add(ds.lowpass(L.note("CelloEnsTrem", 39, 70), 1100), 0.05, gain=0.22, dur=seconds - 0.8, release=0.9)
    m.add(ds.lowpass(L.note("TubaSus", 26, 90), 600), 0.0, gain=0.3, dur=seconds - 0.7, release=1.0)
    return m.buf


def flood_drain(L, rng):
    seconds = 2.6
    m = rs.Mix(seconds + 0.8)
    # The water pulled away: a deep rush whose band closes as it goes, the rumble going with it
    rush = cs.sweep_filter(noise(rng, 2.0), 110, 55, 1800, 320) * swell(2.0, 0.25, 1.7)
    place(m, rush, 0.0, gain=0.85)
    place(m, ds.lowpass(noise(rng, 2.2), 110) * swell(2.2, 0.15, 2.0), 0.0, gain=1.1)
    place(m, ds.lowpass(surf(rng, 2.0, lambda x: 70 * math.exp(-x / 0.7) + 6), 1200), 0.0, gain=0.55)
    # Deep gurgling as it pulls through
    place(m, cs.bubbles(rng, 1.4, 18, 80, 300, spread=1.0), 0.2, gain=0.35)
    # The river's low voice sinking away: contrabass and tuba on D falling to nothing
    place(m, swelling(L, "TubaSus", 26, seconds + 0.6, 0.15, seconds + 0.4), 0.0, gain=0.4)
    place(m, swelling(L, "ContrabassSusVB", 38, seconds + 0.6, 0.15, seconds + 0.3), 0.0, gain=0.28)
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
