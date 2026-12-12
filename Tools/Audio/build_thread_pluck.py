"""Renders the loom shop's thread plucks: one soft harp note per thread, played when a thread lights up under the
cursor (ShopHandler). Notes are C major pentatonic, the key of the heartstring strum (C4 E4 G4), rising left to right
across the loom like a lyre's strings; a trinket's pair of threads plucks two neighbouring notes.
Soft and short (mp, highs rolled off, a little of the stone hall) so hovering along the stock never tires the ear.
    python Tools/Audio/build_thread_pluck.py [--out <folder>]
Output: Assets/Resources/Audio/SFX/Shop/ThreadPluck_0..7.wav; volume is AudioHandler.ThreadPluckVolume.
Requires numpy and the VSCO harp samples in Tools/Audio/Samples.
"""
import argparse
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ritual_sounds as rs  # noqa: E402

SR = rs.SR
OUT = os.path.join(rs.ROOT, "Assets", "Resources", "Audio", "SFX", "Shop")
NOTES = [60, 62, 64, 67, 69, 72, 74, 76]  # C4 D4 E4 G4 A4 C5 D5 E5
PEAK = 0.3  # under the strum's 0.42: this plays on every hover


def pluck(lib, midi, ir):
    d = lib.note("Harp", midi, vel=70)
    d = d[rs.onset(d):]
    d = d[: int(1.6 * SR)]
    n = len(d)
    t = np.arange(n) / SR
    d = d * np.exp(-t / 0.55)[:, None]  # shorter than the harp's natural ring
    d = rs.lowpass(d, 2800)
    wet = rs.convolve(d, ir)[: n + int(0.6 * SR)]
    out = np.zeros_like(wet)
    out[:n] += d
    out += wet * 0.12
    out = rs.highpass(out, 60.0)
    fade = int(0.2 * SR)
    out[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2
    return out * (PEAK / np.abs(out).max())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--samples", default=rs.DEFAULT_SAMPLES)
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    lib = rs.Library(args.samples)
    ir = rs.temple_ir(1.6, seed=5, decay=0.8)
    for i, midi in enumerate(NOTES):
        path = os.path.join(args.out, "ThreadPluck_%d.wav" % i)
        rs.write_wav(path, pluck(lib, midi, ir))
        print("wrote", path)


if __name__ == "__main__":
    main()
