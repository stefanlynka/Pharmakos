"""Paint frieze panels locally with FLUX.2 Klein in ComfyUI (the shipped ones came from its big sibling, FLUX.2 Pro on fal).

    python3 Tools/Events/gen_panels.py Actaeon_0 --seeds 1-3      # drafts into Claude/Art/friezes/<Panel>/
    python3 Tools/Events/gen_panels.py --all --seeds 1-3          # every panel in panels.json
    python3 Tools/Events/gen_panels.py --pick Actaeon_0=2 ...     # keeps a draft as gen/panels/<Panel>.png

Scenes are in gen/panels.json ({"Actaeon_0": "scene..."}; one that starts with "(object) " is about a thing, not people); then compose_all.py builds the friezes.
"""
import argparse, json, os, sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(REPO, "Tools", "Art"))
from klein_draft import graph, render, seeds_arg  # noqa: E402

PANELS = os.path.join(HERE, "gen", "panels")
DRAFTS = os.path.join(REPO, "Claude", "Art", "friezes")
W, H = 1536, 688

STYLE = ("Ancient Greek Attic red-figure vase painting, unrolled flat frieze panel. Terracotta-orange figures reserved against a solid "
         "pure black glaze background, fine black relief lines drawing anatomy, faces in profile and finely pleated drapery. Classical 5th "
         "century BC style of the Berlin Painter: elegant, sparse, {f} filling the height, standing on a thin "
         "terracotta ground line at the bottom. Scene: {s} All figures are fully clothed. Flat, no perspective, no shading, no border, no "
         "ornament band, no text, no letters, solid black background everywhere around the figures.")
NEG = ("text, letters, signature, border, frame, ornament band, cracks, photo, 3d render, shading, gradient, perspective, colour, blue, "
       "green, white background, nude, extra limbs, extra fingers, crowd")


def drop_frame(im):
    """Klein likes to frame a panel with thin lines. On the pot the top one floats in mid air and the side ones keep
    compose_frieze from trimming the empty black, so paint them out. The ground line stays."""
    im = im.convert("RGB")
    w, h = im.size
    lit = im.getchannel("R").point(lambda v: 255 if v > 70 else 0)
    d = ImageDraw.Draw(im)
    rows = [y for y in range(int(h * 0.1)) if lit.crop((0, y, w, y + 1)).histogram()[255] > w * 0.85]
    if rows:
        d.rectangle((0, 0, w, rows[-1] + 4), fill=(0, 0, 0))
    top, foot = (rows[-1] + 5 if rows else 0), int(h * 0.84)
    for left in (True, False):
        def share(i):
            x = i if left else w - 1 - i
            return lit.crop((x, top, x + 1, foot)).histogram()[255] / (foot - top)
        profile = [share(i) for i in range(40)]
        lines = [i for i in range(30) if profile[i] > 0.08]
        # a line ends in black; a rock or a tree that runs off the panel doesn't
        if lines and max(profile[lines[-1] + 3:lines[-1] + 9]) < 0.03:
            i = lines[-1] + 3
            d.rectangle((0, 0, i, foot) if left else (w - 1 - i, 0, w, foot), fill=(0, 0, 0))
    return im


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("panels", nargs="*")
    ap.add_argument("--all", action="store_true")
    ap.add_argument("--seeds", default="1-3")
    ap.add_argument("--steps", type=int, default=20)
    ap.add_argument("--cfg", type=float, default=4.0)
    ap.add_argument("--pick", action="store_true", help="arguments are Panel=seed: keep those drafts in gen/panels, without the thin frame Klein draws")
    a = ap.parse_args()
    if a.pick:
        for p in a.panels:
            name, _, seed = p.partition("=")
            drop_frame(Image.open(os.path.join(DRAFTS, name, "%s_%s.png" % (name, seed)))).save(os.path.join(PANELS, name + ".png"))
            print("picked", name, seed)
        return
    scenes = json.load(open(os.path.join(HERE, "gen", "panels.json")))
    for name in (scenes if a.all else a.panels):
        out = os.path.join(DRAFTS, name)
        os.makedirs(out, exist_ok=True)
        for seed in seeds_arg(a.seeds):
            dst = os.path.join(out, "%s_%d.png" % (name, seed))
            if os.path.exists(dst):
                continue
            scene, figures = scenes[name], "two or three large figures"
            if scene.startswith("(object) "):
                scene, figures = scene[9:], "one large object"
            render(graph(STYLE.format(s=scene, f=figures), NEG, seed, a.steps, a.cfg, W, H, "Frieze_" + name), dst)
            print("saved", dst, flush=True)


if __name__ == "__main__":
    main()
