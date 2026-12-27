"""Generates source surface tiles for the boards (Tools/Boards/gen) on the local ComfyUI, with FLUX.2 Klein 4B.

    python3 Tools/Boards/gen_tiles.py                     every tile in tiles.json that has no picked image yet, 4 drafts each
    python3 Tools/Boards/gen_tiles.py Serpent_Grass       just these
    python3 Tools/Boards/gen_tiles.py --pick Serpent_Grass=3 ...      copy a draft to Tools/Boards/gen/<name>.png

Drafts: Claude/Boards/tiles/<name>_<seed>.png, and a contact sheet Claude/Boards/tiles/_sheet.png. Ask for *surfaces*
(a flat stone face, sand), never scenes; the recipes add layout, wear and light (Docs/Boards.md, "Generated art").
"""
import json
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, os.path.join(ROOT, 'Tools', 'Art'))
import klein_draft  # noqa: E402  (its ComfyUI client)

DRAFTS = os.path.join(ROOT, 'Claude', 'Boards', 'tiles')
GEN = os.path.join(HERE, 'gen')
WRAP = ('Seamless tileable game texture, seen straight from above, perfectly flat and evenly lit, filling the whole image: '
        '{s}. Hand-painted in a realistic, muted, weathered style, matte, no horizon, no perspective, no objects standing up, '
        'no text, no border.')
WALL = ('Seamless tileable game texture of a flat vertical surface seen straight on, evenly lit, filling the whole image: '
        '{s}. Hand-painted in a realistic, muted, weathered style, matte, no perspective, no text, no border.')


def graph(text, seed, size=1024, steps=6):
    g = klein_draft.graph(text, '', seed, steps, 1.0, size, size, 'tile')
    g['1']['inputs']['unet_name'] = 'flux-2-klein-4b.safetensors'     # the distilled model: 4-8 steps, no negative
    return g


def main():
    tiles = json.load(open(os.path.join(HERE, 'tiles.json')))
    args = sys.argv[1:]
    if '--pick' in args:
        for a in args[args.index('--pick') + 1:]:
            name, seed = a.split('=')
            shutil.copy(os.path.join(DRAFTS, '%s_%s.png' % (name, seed)), os.path.join(GEN, name + '.png'))
            print('picked', name, seed)
        return
    count = 4
    names = args or [n for n in tiles if not os.path.exists(os.path.join(GEN, n + '.png'))]
    os.makedirs(DRAFTS, exist_ok=True)
    for n in names:
        s = tiles[n]
        text = (WALL if s.startswith('WALL ') else WRAP).format(s=s.replace('WALL ', ''))
        for seed in range(1, count + 1):
            dst = os.path.join(DRAFTS, '%s_%d.png' % (n, seed))
            if not os.path.exists(dst):
                klein_draft.render(graph(text, seed), dst)
        print('tile', n, flush=True)
    sheet(names, count)


def sheet(names, count, s=300):
    from PIL import Image, ImageDraw
    per = 2                                            # tiles per row (each a strip of its drafts)
    rows = (len(names) + per - 1) // per
    im = Image.new('RGB', (per * count * s, rows * s))
    d = ImageDraw.Draw(im)
    for i, n in enumerate(names):
        for k in range(count):
            x, y = (i % per) * count * s + k * s, (i // per) * s
            im.paste(Image.open(os.path.join(DRAFTS, '%s_%d.png' % (n, k + 1))).convert('RGB').resize((s - 4, s - 4)), (x, y))
            d.text((x + 5, y + 5), '%s %d' % (n, k + 1), fill=(255, 255, 0))
    im.save(os.path.join(DRAFTS, '_sheet.png'))


if __name__ == '__main__':
    main()
