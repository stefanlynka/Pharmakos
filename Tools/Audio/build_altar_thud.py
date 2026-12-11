"""Renders the altar landing: the reward altar dropping onto the board after a won fight (AltarDropTransition).
A heavy stone block hitting stone: a deep sub thump sweeping down, a low drum body, a dull stone knock and a short
low rumble as the board settles. Kept low and dry at the top, no hiss or scraping grains (dread sounds sit low).

Same dark stone hall as the ritual invocations and the death strike (build_ritual_sounds.temple_ir / master).
    python Tools/Audio/build_altar_thud.py [--out <folder>] [--seed N]
Output: Assets/Resources/Audio/SFX/Altar/AltarThud.wav; volume is AltarDropTransition.ThudVolume.
Requires numpy and the VSCO samples in Tools/Audio/Samples.
"""
import argparse
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ritual_sounds as rs  # noqa: E402
import build_death_sounds as ds  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Altar")


def rumble(rng, seconds, tau):
    """The board settling under the weight: low-passed noise, slow decay."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal((n, 2)) * (np.minimum(t / 0.01, 1) * np.exp(-t / tau))[:, None]
    return ds.bandpass(noise, 30, 180)


def stone_knock(rng, seconds=0.09):
    """Stone on stone: a dull, low band of noise with a fast decay (no bright crack)."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal((n, 2)) * np.exp(-t / 0.018)[:, None]
    return ds.bandpass(noise, 220, 1100)


def thud(lib, rng):
    m = rs.Mix(2.6)
    m.add(ds.lowpass(lib.file(ds.BASS_DRUM, -7), 500), 0.0, gain=0.9)
    m.add(ds.lowpass(lib.file(ds.HAND, -9), 700), 0.0, gain=0.55)
    m.add(ds.sub(1.2, 62, 31, 0.38), 0.0, gain=1.15, align=False)
    m.add(stone_knock(rng), 0.0, gain=0.45, align=False)
    m.add(rumble(rng, 1.6, 0.45), 0.01, gain=0.5, align=False)
    return rs.master(m.buf, rs.temple_ir(2.4, seed=7, decay=0.9), wet=0.2)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--samples", default=rs.DEFAULT_SAMPLES)
    parser.add_argument("--seed", type=int, default=13)
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    lib = rs.Library(args.samples)
    rng = np.random.default_rng(args.seed)
    path = os.path.join(args.out, "AltarThud.wav")
    rs.write_wav(path, thud(lib, rng))
    print(path)


if __name__ == "__main__":
    main()
