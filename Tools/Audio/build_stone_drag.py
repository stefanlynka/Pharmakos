"""Renders two small stone slides in the voice of the menu altar's (build_altar_slide.py): the same recorded scrape, cut
into grains, pitched down and overlapped so it runs smoothly, with none of the altar's stick-slip or its heavy thump.

- StoneDrag.wav: a ritual's tablet sliding into a new place on the ritual select screen (RitualRewardHandler). One short
  even slide that eases in and out, with a soft low seat at the end. Volume: AudioHandler.StoneDragVolume.
- KraterTurn.wav: the event krater turning on its stand (EventKraterStage). A seamless loop, lighter and quieter; the
  game sets its loudness from how fast the krater turns.
    python Tools/Audio/build_stone_drag.py [--out <Audio/SFX folder>]
Requires numpy.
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
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX")
SCRAPE = os.path.join(rs.ROOT, "Tools", "Audio", "Samples", "TabletScrape.wav")
SCRAPE_PART = (0.03, 0.34)  # the scrape itself, before the sample's own thump

DRAG_SECONDS = 0.75
TURN_SECONDS = 4.0


def unit(x):
    return x / np.abs(x).max()


def bed(rng, seconds, ratios, low, high):
    """Grains of the scrape laid close together (about five deep), so no single one is heard: smooth, still stone."""
    n = int(seconds * SR)
    src = rs.read_wav(SCRAPE)[int(SCRAPE_PART[0] * SR):int(SCRAPE_PART[1] * SR)]
    out = np.zeros((n + 2 * SR, 2))
    at = 0.0
    while at < seconds + 0.5:
        grain = rs.resample(src, rng.uniform(*ratios))
        length = int(rng.uniform(0.28, 0.4) * SR)
        start = int(rng.uniform(0, max(1, len(grain) - length)))
        grain = grain[start:start + length].copy()
        if rng.random() < 0.5:
            grain = grain[:, ::-1]
        w = np.sin(np.linspace(0, math.pi, len(grain))) ** 2
        # Level each grain: the recording's own bumps are what made the old slide judder
        level = np.sqrt(np.mean(grain ** 2)) + 1e-9
        i = int(at * SR)
        out[i:i + len(grain)] += grain / level * w[:, None]
        at += rng.uniform(0.05, 0.075)
    return ds.bandpass(out, low, high)[int(0.4 * SR):int(0.4 * SR) + n]


def even(x, seconds=0.09):
    """Holds the loudness steady: divides out the slow swells left in the bed."""
    k = int(seconds * SR)
    env = np.sqrt(np.convolve(np.mean(x ** 2, axis=1), np.hanning(k) / np.hanning(k).sum(), mode="same"))
    return x / np.maximum(env, env.mean() * 0.4)[:, None]


def stone_drag(rng):
    n = int(DRAG_SECONDS * SR)
    u = np.arange(n) / n
    v = (np.sin(math.pi * u ** 0.75) ** 1.3)[:, None]        # eases in, and out longer
    m = rs.Mix(1.7)
    m.add(unit(even(bed(rng, DRAG_SECONDS, (0.45, 0.6), 110, 1500)) * v), 0.0, gain=1.0, align=False, norm=False)
    m.add(unit(ds.bandpass(rng.standard_normal((n, 2)), 50, 170) * v), 0.0, gain=0.3, align=False, norm=False)
    m.add(ds.sub(0.4, 78, 46, 0.09, attack=0.012), DRAG_SECONDS - 0.14, gain=0.4, align=False, norm=False)
    return rs.master(m.buf, rs.temple_ir(1.4, seed=7, decay=0.7), wet=0.1)


def krater_turn(rng):
    fade = int(0.5 * SR)
    n = int(TURN_SECONDS * SR)
    x = even(bed(rng, TURN_SECONDS + 0.5, (0.55, 0.75), 160, 1700), 0.15)
    x = unit(x) + 0.35 * unit(ds.bandpass(rng.standard_normal((len(x), 2)), 70, 200))
    # The tail folds over the head (equal power), so the loop has no seam
    up = np.sin(np.linspace(0, math.pi / 2, fade))[:, None]
    loop = x[:n].copy()
    loop[:fade] = x[:fade] * up + x[n:n + fade] * up[::-1]
    return loop * (10 ** (-24 / 20) / np.sqrt(np.mean(loop ** 2)))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    args = parser.parse_args()
    for folder, name, make, seed in (("Rituals", "StoneDrag", stone_drag, 5), ("Events", "KraterTurn", krater_turn, 9)):
        os.makedirs(os.path.join(args.out, folder), exist_ok=True)
        path = os.path.join(args.out, folder, name + ".wav")
        rs.write_wav(path, make(np.random.default_rng(seed)))
        print(path)


if __name__ == "__main__":
    main()
