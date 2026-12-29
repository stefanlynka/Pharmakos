"""Black-figure silhouettes of the twelve labours for the Trials board's carved frieze (recipes/trials.py), made on the
local ComfyUI with FLUX.2 Klein 4B (the client in gen_tiles.py).

    python3 Tools/Boards/gen_labours.py                 4 drafts of each in Claude/Boards/labours, and _sheet.png
    python3 Tools/Boards/gen_labours.py Hydra Bull      just these
    python3 Tools/Boards/gen_labours.py --pick Hydra=3 ...      copy a draft to Tools/Boards/gen/Labour_<name>.png

Only the shape is used: black is carved as relief, the thin white lines as cuts in it. So ask for flat black on white."""
import os
import shutil
import sys

import gen_tiles
from gen_tiles import GEN, ROOT, klein_draft

DRAFTS = os.path.join(ROOT, 'Claude', 'Boards', 'labours')
WRAP = ('A flat black silhouette on a plain pure white background: {s}. In the style of ancient Greek black-figure vase '
        'painting, side view, bold simple stylised shape, solid black with only a few thin white incised lines for the '
        'muscles and the eye. The whole figure fits inside the square image with an even white margin and fills most of it. '
        'No ground, no border, no text, no shading, no grey, no colour, no other figures.')
LABOURS = {
    'Lion': 'one male lion with a great mane, walking, one front paw raised, tail curled up over its back, mouth open',
    'Hydra': 'one hydra, a thick coiled serpent body from which nine long snake necks fan out and upward, each with a small snake head',
    'Hind': 'one slender deer with long branching antlers, leaping, its head turned to look back',
    'Boar': 'one huge wild boar charging, head low, long curved tusks, a crest of stiff bristles along its back',
    'Stables': 'one ox standing in rushing water, the water drawn as three wavy lines under its body',
    'Birds': 'two long-beaked cranes in flight with wide spread wings, one above the other, each wing feather separate',
    'Bull': 'one powerful bull charging, head lowered, long curved horns, tail lashing up',
    'Mares': 'one wild horse rearing up on its hind legs, mane flying, mouth open, teeth bared',
    'Belt': 'one Amazon warrior woman, fully clothed in a bronze breastplate over a long sleeved patterned tunic and trousers, a wide '
            'war belt, a crested helmet, running, a spear in one hand and a small crescent moon shaped shield in the other',
    'Cattle': 'two long-horned cows walking side by side, one a little ahead of the other',
    'Apples': 'one apple tree with a few big round apples, a snake coiled around its trunk',
    'Cerberus': 'one three-headed dog, three snarling dog heads on three necks, standing, its tail is a snake',
}


def main():
    args = sys.argv[1:]
    if '--pick' in args:
        for a in args[args.index('--pick') + 1:]:
            name, seed = a.split('=')
            shutil.copy(os.path.join(DRAFTS, '%s_%s.png' % (name, seed)), os.path.join(GEN, 'Labour_%s.png' % name))
            print('picked', name, seed)
        return
    names = args or list(LABOURS)
    os.makedirs(DRAFTS, exist_ok=True)
    for name in names:
        for seed in range(1, 5):
            dst = os.path.join(DRAFTS, '%s_%d.png' % (name, seed))
            if not os.path.exists(dst):
                klein_draft.render(gen_tiles.graph(WRAP.format(s=LABOURS[name]), seed, size=768), dst)
        print('labour', name, flush=True)
    gen_tiles.DRAFTS = DRAFTS
    gen_tiles.sheet(names, 4)


if __name__ == '__main__':
    main()
