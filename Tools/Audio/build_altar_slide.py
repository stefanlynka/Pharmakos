"""Renders the menu altar grinding back off the stair to the Descents (Assets/Scripts/Descents/DescentStair.cs): a heavy
altar breaking loose, dragging over the floor for the length of the slide, and stopping with a low thump.

The scrape is the ritual tablet's own (Assets/Resources/Audio/SFX/Rituals/StoneDrag.wav, a recorded brick scrape), cut
into grains, pitched down and laid end to end with uneven gaps, over a slow stick-slip grind and a low rumble. Loudness
follows the altar's speed (`speed`, the same curve as DescentStair.SlideCurve). It plays in the same dark stone hall as
the altar thud (build_ritual_sounds.temple_ir / master).
    python Tools/Audio/build_altar_slide.py [--out <folder>] [--seed N]
Output: Assets/Resources/Audio/SFX/Altar/AltarSlide.wav (44.1 kHz, 16-bit stereo). Volume is on DescentStair.
Requires numpy and the VSCO samples in Tools/Audio/Samples.
"""
import argparse
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_death_sounds as ds  # noqa: E402
import build_ritual_sounds as rs  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Altar")
SCRAPE = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Rituals", "StoneDrag.wav")

SECONDS = 2.4     # keep in step with DescentStair.SlideDuration
SCRAPE_PART = (0.03, 0.34)  # the tablet's slide, before it settles


def speed(u):
    """The altar's speed over the slide (0..1, peak 1): it catches, then moves, then slows to a stop."""
    return np.sin(math.pi * np.clip(u, 0, 1) ** 0.8) ** 0.8


def scrape_bed(rng):
    n = int(SECONDS * SR)
    src = rs.read_wav(SCRAPE)
    src = src[int(SCRAPE_PART[0] * SR):int(SCRAPE_PART[1] * SR)]
    out = np.zeros((n + SR, 2))
    at = 0.0
    while at < SECONDS:
        ratio = rng.uniform(0.42, 0.62)                    # an octave down and more: weight, not grit
        grain = rs.resample(src, ratio)
        length = int(rng.uniform(0.26, 0.42) * SR)
        start = int(rng.uniform(0, max(1, len(grain) - length)))
        grain = grain[start:start + length].copy()
        if rng.random() < 0.5:
            grain = grain[:, ::-1]
        w = np.sin(np.linspace(0, math.pi, len(grain))) ** 0.7
        i = int(at * SR)
        out[i:i + len(grain)] += grain * w[:, None] * rng.uniform(0.7, 1.0)
        at += rng.uniform(0.07, 0.13)
    return ds.bandpass(out[:n], 120, 2200)


def grind(rng):
    """Stick-slip: low noise in uneven catches, faster as the altar gets going."""
    n = int(SECONDS * SR)
    u = np.arange(n) / n
    phase = np.cumsum(9 + 17 * speed(u)) / SR
    drift = np.interp(u, np.linspace(0, 1, 60), rng.uniform(-0.35, 0.35, 60))
    catches = (0.5 + 0.5 * np.cos(2 * math.pi * (phase + drift))) ** 2.5
    level = np.interp(u, np.linspace(0, 1, 34), rng.uniform(0.45, 1.0, 34))
    return ds.bandpass(rng.standard_normal((n, 2)), 90, 460) * (catches * level)[:, None]


def rumble(rng):
    n = int(SECONDS * SR)
    return ds.bandpass(rng.standard_normal((n, 2)), 38, 110)


def knock(rng, seconds=0.09):
    n = int(seconds * SR)
    return ds.bandpass(rng.standard_normal((n, 2)) * np.exp(-np.arange(n) / SR / 0.018)[:, None], 180, 900)


def unit(x):
    return x / np.abs(x).max()


def slide(lib, rng):
    n = int(SECONDS * SR)
    v = speed(np.arange(n) / n)[:, None]
    m = rs.Mix(SECONDS + 1.6)
    m.add(unit(unit(scrape_bed(rng)) * v), 0.0, gain=1.25, align=False, norm=False)
    m.add(unit(unit(grind(rng)) * v ** 0.8), 0.0, gain=0.6, align=False, norm=False)
    m.add(unit(unit(rumble(rng)) * v ** 0.7), 0.0, gain=0.2, align=False, norm=False)
    # Breaking loose, and coming to rest
    m.add(unit(knock(rng)), 0.0, gain=0.5, align=False, norm=False)
    m.add(ds.sub(0.4, 80, 44, 0.09, attack=0.004), 0.01, gain=0.4, align=False, norm=False)
    end = SECONDS - 0.1
    m.add(ds.lowpass(lib.file(ds.BASS_DRUM, -8), 420), end, gain=0.5)
    m.add(ds.sub(0.9, 64, 36, 0.22), end, gain=0.5, align=False, norm=False)
    m.add(unit(knock(rng)), end, gain=0.35, align=False, norm=False)
    return rs.master(m.buf, rs.temple_ir(2.2, seed=7, decay=0.9), wet=0.16)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--samples", default=rs.DEFAULT_SAMPLES)
    parser.add_argument("--seed", type=int, default=21)
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    path = os.path.join(args.out, "AltarSlide.wav")
    rs.write_wav(path, slide(rs.Library(args.samples), np.random.default_rng(args.seed)))
    print(path)


if __name__ == "__main__":
    main()
