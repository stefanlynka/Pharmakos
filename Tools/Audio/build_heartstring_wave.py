"""Renders the heartstring wave's rush (HeartstringWaveVfx): the low, golden body of sound under the heartstring strum
as the wave of gold rolls out from the portrait and off the screen.

It belongs to the strum, so it's in its key (the strum is C4 E4 G4; this is C and G below it) and keeps out of its way:
soft while the strings are plucked, everything low, no crash and no hiss.
    rush    low noise whose band opens as the front runs out and closes as it leaves; narrow at first (the portrait),
            wide by the time it reaches the edges of the screen
    gold    cellos, contrabass and a warm horn swelling on C and G with it
    weight  a short low bloom as the string breaks

    uv run --with numpy python Tools/Audio/build_heartstring_wave.py [--out <folder>] [--seed N]
Output: Assets/Resources/Audio/SFX/HeartstringWave.wav (44.1 kHz, 16-bit stereo). Requires numpy and the VSCO samples.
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
from build_flood_sounds import swelling, surf  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX")

# Seconds after the break: the wave is at its biggest on screen, and its last strokes leave the corners
# (HeartstringWaveVfx.SweepDuration 1.15). Re-render if the sweep's timing changes much.
PEAK = 0.43
GONE = 1.45
SECONDS = 2.3
# Loudest 0.4 s, K-weighted. The strum's is -14.9: this sits under it.
LUFS = -17.5


def widening(x, full):
    """Mono at the start, full stereo by `full` seconds: the sound spreads from the portrait to the screen's edges."""
    side = np.clip(np.arange(len(x)) / SR / full, 0, 1)[:, None]
    mid = x.mean(axis=1, keepdims=True) * math.sqrt(2)
    return mid * (1 - side) + x * side


def wave(L, rng):
    m = rs.Mix(SECONDS)
    opening = cs.sweep_filter(cs.noise(rng, PEAK + 0.1), 60, 90, 240, 1000)
    closing = cs.sweep_filter(cs.noise(rng, SECONDS - PEAK), 90, 55, 1000, 220)
    rush = np.zeros((int(SECONDS * SR), 2))
    n, k = int(0.1 * SR), int(PEAK * SR)
    fade = np.linspace(0, 1, n)[:, None]
    opening[-n:] *= np.sqrt(1 - fade[:len(opening[-n:])])
    closing[:n] *= np.sqrt(fade)
    rush[:len(opening)] += opening
    rush[k:k + len(closing)] += closing[:len(rush) - k]
    cs.place(m, widening(rush * cs.swell(SECONDS, PEAK, GONE - PEAK + 0.35), 0.8), 0.0, gain=0.95)
    # Paint moving inside it, so it flows rather than hisses
    flow = ds.lowpass(surf(rng, 1.7, lambda t: 70 * math.exp(-t / 0.8) + 8, lo=110, hi=800), 1000)
    cs.place(m, widening(flow, 0.8) * cs.swell(1.7, PEAK, 1.1), 0.0, gain=0.8)

    # The gold in it: C and G under the strum's C major
    hold = SECONDS - 0.1
    cs.place(m, swelling(L, "ContrabassSusVB", 36, hold, PEAK, 1.5), 0.0, gain=0.3)
    cs.place(m, swelling(L, "CelloEnsSusVib", 43, hold, PEAK + 0.05, 1.5, vel=90), 0.0, gain=0.4, pan=-0.2)
    cs.place(m, swelling(L, "CelloEnsSusVib", 48, hold, PEAK + 0.1, 1.4, vel=90), 0.0, gain=0.32, pan=0.2)
    cs.place(m, ds.lowpass(swelling(L, "FHornSus", 48, hold, PEAK + 0.1, 1.2, vel=80), 900), 0.0, gain=0.28)

    # The string breaking, felt more than heard
    cs.place(m, ds.sub(1.1, 65.4, 43, 0.35, attack=0.04), 0.02, gain=0.11)
    return m.buf


def settle_width(x):
    """Lows in the middle and the sides under the middle, so it holds together on one speaker."""
    mid, side = x.mean(axis=1, keepdims=True), (x[:, :1] - x[:, 1:]) * 0.5
    side = rs.highpass(np.repeat(side, 2, axis=1), 180.0)[:, :1] * 0.7
    return np.hstack([mid + side, mid - side])


def finish(dry):
    ir = rs.temple_ir(2.0, seed=13, decay=0.55)
    rev = rs.convolve(dry, ir)
    out = np.zeros_like(rev)
    out[:len(dry)] += dry
    out += rev * 0.4
    out = settle_width(rs.highpass(out, 35.0))[:int((SECONDS + 0.4) * SR)]
    tail = int(0.5 * SR)
    out[-tail:] *= np.linspace(1, 0, tail)[:, None] ** 2
    head = int(0.005 * SR)
    out[:head] *= np.linspace(0, 1, head)[:, None]
    return out * min(10 ** ((LUFS - cs.k_loudness(out)) / 20), rs.PEAK_CEILING / np.abs(out).max())


def report(name, buf):
    """Level through time, how much of the energy is low, and the stereo width: a check without ears."""
    print("%s  %.2fs  peak %.1f dBFS  %.1f LUFS" % (name, len(buf) / SR, 20 * math.log10(np.abs(buf).max()), cs.k_loudness(buf)))
    for t in np.arange(0, len(buf) / SR - 0.1, 0.2):
        w = buf[int(t * SR):int((t + 0.2) * SR)]
        spec = np.abs(np.fft.rfft(w.mean(axis=1) * np.hanning(len(w)))) ** 2
        f = np.fft.rfftfreq(len(w), 1 / SR)
        share = [100 * spec[(f >= a) & (f < b)].sum() / max(spec.sum(), 1e-12) for a, b in ((0, 250), (250, 1000), (1000, 22050))]
        width = np.std(w[:, 0] - w[:, 1]) / max(np.std(w[:, 0] + w[:, 1]), 1e-9)
        print("  %.1fs %6.1f dB  low/mid/high %3.0f/%3.0f/%3.0f%%  width %.2f" % (
            t, 20 * math.log10(max(np.sqrt((w ** 2).mean()), 1e-6)), *share, width))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--samples", default=rs.DEFAULT_SAMPLES)
    parser.add_argument("--seed", type=int, default=7)
    args = parser.parse_args()
    path = os.path.join(args.out, "HeartstringWave.wav")
    rs.write_wav(path, finish(wave(rs.Library(args.samples), np.random.default_rng(args.seed))))
    report("HeartstringWave", rs.read_wav(path))


if __name__ == "__main__":
    main()
