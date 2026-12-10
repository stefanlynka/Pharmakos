"""Builds recoloured brushstroke sets for the stroke projectiles and cue VFX from the painted water strokes.

Each water stroke's brightness (its blue channel) is mapped through a three-stop gradient, alpha kept, so the new sets
keep the hand-painted bristle texture. Palette from Docs/StyleGuide.md:
    Blood  Blood offering red (#9E1B22) from a near-black clot to a wet highlight   (Hera's buff, Vengeance, Price Of...)
    Ink    Kiln Black (#141110) roots into ash grey and Bone (#E8DCC2) streaks: shades, curses, fear (Erinyes, Haunt, Panic)
    Gold   Votive Gold (#D9B45A) from fired umber to pale gold                     (Twist of Fate, gold cues)
    Sea    Scroll blue (#2E5C8A) from the abyss to foam bone: the water ramp     (floods, the Styx, Siren). The painted
           Water set itself stays as it is: it's the source every recoloured set is mapped from
    Abyss  near-black water up to Scroll blue: the body of the Styx flood
    Foam   Scroll blue up to foam bone: the Styx flood's crest, spray and the lace it leaves as it drains
The fire heat sets are mapped the same way from the painted fire strokes (their luminance), for burns that change
colour as they go (BrushStrokeFlurryVfx.HeatFolders):
    FireEmber  oxblood to deep red: the cool tips and the smoulder as a burn dies
    FireFlame  the orange body
    FireCore   orange through Votive Gold to pale cream: the hot heart and the first flare
    python Tools/VFX/build_stroke_sets.py [set names...]   (no names: every set)
Output: Assets/Resources/Images/Particles/<Set>/<n>.png (import settings are copied from the water sprites' .meta by
Unity defaults; set Texture Type = Sprite if a new folder imports as Default).
Requires numpy and Pillow.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PARTICLES = os.path.join(ROOT, "Assets", "Resources", "Images", "Particles")

SETS = {
    #             shadow                 mid                    highlight
    "Blood":     ((0.16, 0.01, 0.02), (0.62, 0.10, 0.13), (0.88, 0.30, 0.24)),
    "Ink":       ((0.06, 0.05, 0.05), (0.32, 0.29, 0.26), (0.91, 0.86, 0.76)),
    "Gold":      ((0.36, 0.22, 0.07), (0.85, 0.71, 0.35), (1.00, 0.94, 0.74)),
    "Sea":       ((0.03, 0.09, 0.16), (0.18, 0.37, 0.57), (0.66, 0.77, 0.80)),
    "Abyss":     ((0.02, 0.06, 0.13), (0.07, 0.19, 0.34), (0.30, 0.50, 0.67)),
    "Foam":      ((0.14, 0.31, 0.46), (0.52, 0.68, 0.77), (0.90, 0.93, 0.90)),
    "FireEmber": ((0.20, 0.03, 0.02), (0.56, 0.10, 0.05), (0.84, 0.26, 0.10)),
    "FireFlame": ((0.66, 0.15, 0.04), (0.93, 0.38, 0.09), (1.00, 0.66, 0.28)),
    "FireCore":  ((0.82, 0.38, 0.08), (0.98, 0.70, 0.32), (1.00, 0.93, 0.72)),
    "Growth":    ((0.11, 0.20, 0.09), (0.18, 0.42, 0.23), (0.66, 0.77, 0.48)),
    # God ramps: a god's own colour, muted like its altar, used only in its ritual (Docs/StyleGuide.md, rule 3)
    "Rose":      ((0.20, 0.03, 0.07), (0.70, 0.24, 0.32), (0.97, 0.80, 0.74)),   # Aphrodite: blood-red roses
    "Wine":      ((0.10, 0.02, 0.07), (0.42, 0.09, 0.27), (0.85, 0.62, 0.70)),   # Dionysus: wine-red marble
    "Olive":     ((0.09, 0.11, 0.07), (0.40, 0.45, 0.32), (0.88, 0.89, 0.78)),   # Athena: grey-green stone, silver olive
    "Lapis":     ((0.04, 0.05, 0.16), (0.24, 0.29, 0.60), (0.92, 0.84, 0.60)),   # Hera: lapis with gold veins
    "Sky":       ((0.08, 0.11, 0.17), (0.43, 0.52, 0.64), (0.95, 0.92, 0.84)),   # Hermes: sky slate, cream feathers
    "Verdigris": ((0.06, 0.08, 0.06), (0.22, 0.44, 0.38), (0.72, 0.84, 0.70)),   # the Old Ones: verdigris serpent
}

# The god ramps' hearts are light: keep them to the brightest streaks so the body stays the god's colour
GOD_RAMP_GAMMA = {"Rose": 1.8, "Wine": 1.6, "Olive": 2.0, "Lapis": 2.6, "Sky": 2.4, "Verdigris": 2.0}

# Source strokes per set (default Water) and how a pixel's brightness is read from them
SOURCE = {"FireEmber": "Fire", "FireFlame": "Fire", "FireCore": "Fire"}


def brightness(im, source):
    if source == "Water":
        return im[..., 2]  # the water strokes' blue channel carries their painted value
    return im[..., :3] @ np.array([0.299, 0.587, 0.114])


def gradient(t, stops):
    lo, mid, hi = (np.array(s) for s in stops)
    t = t[..., None]
    a = lo + (mid - lo) * np.clip(t / 0.55, 0, 1)
    b = mid + (hi - mid) * np.clip((t - 0.55) / 0.45, 0, 1)
    return np.where(t < 0.55, a, b)


def main():
    names = sys.argv[1:] or list(SETS)
    for name in names:
        stops = SETS[name]
        source = SOURCE.get(name, "Water")
        sources = sorted(glob.glob(os.path.join(PARTICLES, source, "*.png")))
        out_dir = os.path.join(PARTICLES, name)
        os.makedirs(out_dir, exist_ok=True)
        for path in sources:
            im = np.asarray(Image.open(path).convert("RGBA")).astype(np.float64) / 255.0
            lum = brightness(im, source)
            visible = im[..., 3] > 0.05
            lo, hi = np.percentile(lum[visible], 4), np.percentile(lum[visible], 99)
            t = np.clip((lum - lo) / max(hi - lo, 1e-3), 0, 1)
            if name == "Ink":
                t = t ** 1.25  # smoke: dark roots, ash-grey body, bone in the brightest bristle streaks
            if name == "Sea":
                t = t ** 2.5  # the water strokes are bright all over: keep foam to the brightest streaks
            if name == "Foam":
                t = t ** 1.8  # Scroll blue foam: bone white only in the brightest streaks
            if name == "Abyss":
                t = t ** 1.2  # deep water: mostly dark, Scroll blue in the brighter streaks
            t = t ** GOD_RAMP_GAMMA.get(name, 1.0)
            rgb = gradient(t, stops)
            out = np.concatenate([rgb, im[..., 3:4]], axis=2)
            target = os.path.join(out_dir, os.path.basename(path))
            Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA").save(target)
            print(target)


if __name__ == "__main__":
    main()
