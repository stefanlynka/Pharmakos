"""Renders the ritual-drop sound: a stone tablet dragged a short way over stone and settling into place, played when a
ritual is dropped on the ritual select screen (RitualRewardHandler). Brief and low: a heavy grinding scrape, with its
highs rolled off so it reads as weight rather than grit, ending in a soft seating thump.

The scrape is the brick scrape from Assets/Resources/Audio/Instruments/Miscellania Raw/Misc 1, pitched down an octave
and low-passed, over a stick-slip grind of low noise. It plays in the same dark stone hall as the ritual invocations
(build_ritual_sounds.temple_ir / master), with only a little of the hall so it stays close.
    python Tools/Audio/build_stone_drag.py [--out <folder>] [--seed N]
Output: Assets/Resources/Audio/SFX/Rituals/StoneDrag.wav (44.1 kHz, 16-bit stereo); volume is
AudioHandler.StoneDragVolume.
Requires numpy.
"""
import argparse
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ritual_sounds as rs  # noqa: E402
from build_death_sounds import bandpass, lowpass, sub  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Rituals")
SCRAPE = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "Instruments", "Miscellania Raw", "Misc 1",
                      "brick_scrape2.wav")

DRAG_SECONDS = 0.42   # the slide itself
SEAT_AT = 0.36        # the thump of the tablet settling, just before the scrape dies away


def pitch_down(x, ratio):
    """Plays x at `ratio` speed (0.5 = an octave down, twice as long) by resampling."""
    n = len(x)
    src = np.arange(n)
    dst = np.arange(0, n - 1, ratio)
    return np.stack([np.interp(dst, src, x[:, c]) for c in range(x.shape[1])], axis=1)


def envelope(n, attack, release):
    t = np.arange(n) / SR
    rise = np.minimum(t / attack, 1)
    fall = np.clip((n / SR - t) / release, 0, 1)
    return (rise * fall ** 1.5)[:, None]


def grind(rng, seconds):
    """Stick-slip friction: low noise chopped into uneven catches, about 30 per second, slowing as it stops."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    rate = 34 - 14 * (t / seconds)
    phase = np.cumsum(rate) / SR + rng.uniform(0, 1)
    catches = (0.5 + 0.5 * np.cos(2 * math.pi * phase)) ** 3
    jitter = np.interp(t, np.linspace(0, seconds, 40), rng.uniform(0.55, 1.0, 40))
    noise = bandpass(rng.standard_normal((n, 2)), 70, 420)
    return noise * (catches * jitter)[:, None]


def stone_drag(rng):
    scrape = rs.read_wav(SCRAPE)
    scrape = scrape[int(0.08 * SR):]                      # skip the sample's quiet lead-in
    scrape = pitch_down(scrape, 0.5)[:int(DRAG_SECONDS * SR)]
    scrape = lowpass(scrape, 1700)
    scrape *= envelope(len(scrape), 0.04, 0.16)

    body = grind(rng, DRAG_SECONDS)
    body *= envelope(len(body), 0.03, 0.14)

    scrape /= np.abs(scrape).max()
    body /= np.abs(body).max()
    knock = bandpass(rng.standard_normal((int(0.04 * SR), 2)), 150, 700)
    knock *= np.exp(-np.arange(len(knock)) / SR / 0.01)[:, None]
    knock /= np.abs(knock).max()

    m = rs.Mix(1.4)
    m.add(scrape, 0.0, gain=1.0, align=False, norm=False)
    m.add(body, 0.0, gain=0.45, align=False, norm=False)
    # The tablet settling: a short, dull low thump, with a muffled knock of stone on stone.
    m.add(sub(0.35, 90, 48, 0.07, attack=0.004), SEAT_AT, gain=0.35, align=False, norm=False)
    m.add(knock, SEAT_AT, gain=0.5, align=False, norm=False)
    return rs.master(m.buf, rs.temple_ir(1.2, seed=7, decay=0.6), wet=0.08)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--seed", type=int, default=5)
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    rng = np.random.default_rng(args.seed)
    path = os.path.join(args.out, "StoneDrag.wav")
    rs.write_wav(path, stone_drag(rng))
    print(path)


if __name__ == "__main__":
    main()
