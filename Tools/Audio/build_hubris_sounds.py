"""Renders the Hubris system's stings (HubrisSounds in Assets/Scripts/Hubris/HubrisAnimations.cs):

    Hecatomb.wav    The line is crossed. A short low-brass call (D, D, then a long Eb a semitone above: the Ire's
                    unresolved menace) over timpani and a low gong, with a brief low choir swelling under the long note.
                    About 2 s before the hall's tail; the Ire's drone (AudioHandler.PlayRefusalRumble) carries on after.
    GodArrives.wav  The god's face is revealed. The Eb falls back to a full D minor chord in brass and choir, on a heavy
                    hit: the tension the Hecatomb opened resolves, darkly. About 1.5 s before the tail.

    Bronze.wav      Ares's spears strike: bronze on bronze (anvils and a brake drum) with a dark ring of gong under it.
    SourLyre.wav    Apollo lands: a bright lyre chord (harp, D major) whose strings slacken until it is out of tune.

Built from the game's own VSCO 2 CE samples (Assets/Resources/Audio/Instruments, read through their .sfz mappings) with
the ritual builder's helpers (build_ritual_sounds.py: Library, Mix, the temple reverb, master). VSCO has no choir, so the
choir is synthesised: low male voices (several slightly detuned voices per note, each a harmonic series with its own
vibrato) shaped by "aw" vowel formants. It sits low and brief under the brass, never alone (dread sounds sit low: no
hiss, no breath noise).

    python Tools/Audio/build_hubris_sounds.py [--out <folder>] [--no-choir] [--only Bronze SourLyre]
Output: Assets/Resources/Audio/SFX/Hubris/<Name>.wav (44.1 kHz, 16-bit stereo). Requires numpy.
"""
import argparse
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build_ritual_sounds as rs  # noqa: E402

SR = rs.SR
ROOT = rs.ROOT
SAMPLES = os.path.join(ROOT, "Assets", "Resources", "Audio", "Instruments")
DEFAULT_OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "SFX", "Hubris")

# MIDI: 26 D1, 27 Eb1, 38 D2, 39 Eb2, 45 A2, 46 Bb2, 50 D3, 51 Eb3, 53 F3, 57 A3, 58 Bb3, 62 D4


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12.0)


# ------------------------------------------------------------------ choir ---
# Male "aw" (between "ah" and "oh"): formant centre, bandwidth, level in dB.
FORMANTS_AW = [(640, 80, 0.0), (1000, 100, -6.0), (2450, 150, -22.0), (3300, 220, -30.0)]


def formant_gain(freq, formants):
    g = np.zeros_like(freq)
    for centre, bw, db in formants:
        g += 10 ** (db / 20) / (1 + ((freq - centre) / (bw * 0.5)) ** 2)
    # a gentle overall tilt so the low partials (the chest) carry the weight
    return g + 0.35 / (1 + (freq / 400.0) ** 2)


def choir_note(midi, seconds, attack, release, voices=6, seed=0, formants=FORMANTS_AW):
    """One choir note: `voices` singers, each a harmonic series (up to ~4.5 kHz, falling at 1/n^1.4) with its own
    detune, vibrato and drift, weighted by the vowel's formants at each harmonic's frequency."""
    rng = np.random.default_rng(seed + midi * 7)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    f0 = hz(midi)
    for v in range(voices):
        detune = 2 ** (rng.uniform(-14, 14) / 1200.0)
        rate = rng.uniform(4.6, 5.8)
        depth = rng.uniform(0.0025, 0.0045)
        vib_in = np.clip((t - 0.15) / 0.4, 0, 1)  # vibrato grows in after the onset, like a real singer's
        drift = np.cumsum(rng.standard_normal(n)) / SR
        drift = np.convolve(drift, np.ones(2205) / 2205, mode="same") * 0.004
        freq = f0 * detune * (1 + depth * vib_in * np.sin(2 * math.pi * rate * t + rng.uniform(0, 6.28)) + drift)
        phase = 2 * math.pi * np.cumsum(freq) / SR
        voice = np.zeros(n)
        k = 1
        while f0 * k < 4500:
            amp = formant_gain(np.array([f0 * k]), formants)[0] / k ** 1.4
            voice += amp * np.sin(k * phase + rng.uniform(0, 6.28))
            k += 1
        # each singer starts a touch late or early, and swells slightly differently
        lag = rng.uniform(0, 0.06)
        env = np.clip((t - lag) / attack, 0, 1) ** 1.5
        env *= np.where(t > seconds - release, np.clip((seconds - t) / release, 0, 1) ** 1.2, 1.0)
        pan = rng.uniform(-0.6, 0.6)
        a = (pan + 1) * math.pi / 4
        out[:, 0] += voice * env * math.cos(a)
        out[:, 1] += voice * env * math.sin(a)
    peak = np.abs(out).max()
    return out / peak if peak > 0 else out


def choir_chord(notes, seconds, attack, release, seed):
    total = None
    for i, midi in enumerate(notes):
        part = choir_note(midi, seconds, attack, release, seed=seed + i)
        total = part if total is None else total + part
    return total / len(notes)


# ----------------------------------------------------------------- stings ---
def hecatomb(L, choir):
    m = rs.Mix(5.0)
    call = [0.0, 0.2]
    long_at = 0.46
    # The call: two short low accents on D, brass in octaves.
    for at, vel in zip(call, (100, 108)):
        rs.chord(L, m, "TromboneSus", [38], at, vel, 0.85, 0.13, release=0.08)
        rs.chord(L, m, "TubaSus", [26], at, vel, 0.7, 0.13, release=0.08)
        rs.chord(L, m, "FHornSus", [50], at, vel - 10, 0.5, 0.13, release=0.08)
        m.add(L.note("Timpani", 38, vel), at, gain=0.8, dur=0.25, release=0.2)
    # The long note: Eb a semitone above, horns adding the fifth (Bb), held then cut.
    rs.chord(L, m, "TromboneSus", [39, 46], long_at, 122, 0.85, 0.85, release=0.45, pan_spread=0.3)
    rs.chord(L, m, "TubaSus", [27], long_at, 120, 0.75, 0.85, release=0.45)
    rs.chord(L, m, "FHornSus", [51, 58], long_at, 118, 0.6, 0.85, release=0.45, pan_spread=0.4)
    m.add(L.note("Timpani", 39, 122), long_at, gain=1.1, dur=1.2, release=0.6)
    m.add(L.file("VSCO 1 Percussion/drums/bass/bdrum3_fff_1.wav"), long_at, gain=0.8, dur=1.0, release=0.5)
    rs.gong(L, m, long_at, "ff", 0.45)
    m.add(rs.resample(L.file("VSCO 1 Percussion/varMetal/Gong/gong_hit_ff.wav"), 2 ** (-5 / 12)), long_at,
          gain=0.35, dur=2.0, release=0.8)
    if choir:
        # Low voices on Eb and Bb, swelling in just behind the long note and gone with it.
        voices = choir_chord([39, 46, 51], 1.55, attack=0.32, release=0.55, seed=11)
        m.add(voices, long_at + 0.04, gain=0.55, align=False)
    weight = [(sub_hit(long_at), 0.8, long_at, long_at + 0.35)]
    return rs.master(m.buf, rs.temple_ir(2.6, seed=7), wet=0.3, weight=weight)


def god_arrives(L, choir):
    m = rs.Mix(5.0)
    at = 0.0
    # D minor: tuba D1, trombones D2 + A2, horns D3 + F3, trumpets low A3 for edge.
    rs.chord(L, m, "TubaSus", [26], at, 125, 0.8, 0.75, release=0.6)
    rs.chord(L, m, "TromboneSus", [38, 45], at, 125, 0.9, 0.75, release=0.6, pan_spread=0.3)
    rs.chord(L, m, "FHornSus", [50, 53], at, 120, 0.7, 0.75, release=0.6, pan_spread=0.4)
    rs.chord(L, m, "TrumpetSus", [57], at, 110, 0.35, 0.6, release=0.5)
    m.add(L.note("Timpani", 38, 127), at, gain=1.2, dur=1.4, release=0.7)
    rs.gong(L, m, at, "ff", 0.55)
    rs.crash(L, m, at, 0.3)
    if choir:
        voices = choir_chord([38, 45, 50, 53], 1.3, attack=0.14, release=0.6, seed=23)
        m.add(voices, at + 0.02, gain=0.6, align=False)
    weight = [(sub_hit(at), 1.0, at, at + 0.35)]
    return rs.master(m.buf, rs.temple_ir(3.0, seed=9), wet=0.34, weight=weight)


def bronze(L, choir):
    m = rs.Mix(2.6)
    percussion = "Percussion/"
    m.add(rs.resample(L.file(percussion + "Anvil_Hit1_v3_Sum.wav"), 2 ** (-7 / 12)), 0.0, gain=0.6, dur=0.5, release=0.6)
    m.add(rs.resample(L.file(percussion + "Anvil_Hit1_v2_Sum.wav"), 2 ** (-12 / 12)), 0.012, gain=0.55, pan=0.25, dur=0.7, release=0.7)
    m.add(rs.resample(L.file(percussion + "BrakeDrum1_Hammer_v3_Sum.wav"), 2 ** (-9 / 12)), 0.0, gain=0.6, pan=-0.2, dur=0.4, release=0.5)
    m.add(rs.resample(L.file(percussion + "gongHit_mf.wav"), 2 ** (-3 / 12)), 0.0, gain=0.4, dur=1.0, release=1.0)
    m.add(L.note("Timpani", 38, 120), 0.0, gain=0.6, dur=0.4, release=0.4)
    # Bronze, not steel: the top is taken off the anvils
    return rs.master(rs.lowpass(m.buf, 4200.0), rs.temple_ir(1.8, seed=5), wet=0.22)


def slacken(d, cents, start, over):
    """The pitch slides down by `cents` from `start` seconds, over `over` seconds: a string losing its tension."""
    t = np.arange(len(d)) / SR
    x = np.clip((t - start) / over, 0, 1)
    rate = 2 ** (-cents * x * x * (3 - 2 * x) / 1200.0)
    at = np.concatenate([[0.0], np.cumsum(rate)[:-1]])
    return np.stack([np.interp(at, np.arange(len(d)), d[:, c]) for c in range(2)], axis=1)


def sour_lyre(L, choir):
    m = rs.Mix(4.5)
    # D major, strummed low to high; each string then slackens by its own amount, the third the most (it turns minor)
    strings = [(50, 20), (57, 45), (62, 10), (66, 130), (69, 60), (74, 25)]
    for i, (midi, cents) in enumerate(strings):
        note = L.note("Harp", midi, 112)
        note = note if note.ndim == 2 else np.stack([note, note], axis=1)
        m.add(slacken(note, cents, 0.45, 1.1), 0.045 * i, gain=0.75, pan=-0.4 + 0.16 * i, dur=2.6, release=1.2)
    # what is underneath when the brightness has gone: a low bowed Eb against the D
    rs.chord(L, m, "ContrabassSusNV", [27], 0.9, 80, 0.5, 1.3, release=1.0)
    return rs.master(m.buf, rs.temple_ir(2.8, seed=13), wet=0.3)


def sub_hit(at):
    """The felt part of the hit: a sine dropping 90 -> 45 Hz (the ritual builder's recipe)."""
    buf = np.zeros((int(5.0 * SR), 2))
    hit = rs.sub_sweep(1.2, 90, 45, 0.3)
    i = int(at * SR)
    buf[i:i + len(hit)] += hit[:len(buf) - i]
    return buf


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=DEFAULT_OUT)
    ap.add_argument("--no-choir", action="store_true")
    ap.add_argument("--only", nargs="*", help="just these")
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    L = rs.Library(SAMPLES)
    choir = not args.no_choir
    for name, make in (("Hecatomb", hecatomb), ("GodArrives", god_arrives), ("Bronze", bronze), ("SourLyre", sour_lyre)):
        if args.only and name not in args.only:
            continue
        out = make(L, choir)
        path = os.path.join(args.out, name + ".wav")
        rs.write_wav(path, out)
        mono = out.mean(axis=1)
        print("%-12s %.2f s  peak %.1f dBFS" % (name, len(out) / SR, 20 * math.log10(np.abs(out).max())))


if __name__ == "__main__":
    main()
