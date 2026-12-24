"""Card art with FLUX.2 Klein 4B base + the Hecatomb style LoRA ("Style2", Dec 2026).

    python3 Tools/Art/klein_paint.py "a white pegasus with great brown wings rearing up among golden storm clouds" --seeds 1-8
    python3 Tools/Art/klein_paint.py "..." --seeds 5 --steps 20 --name Pegasus      # finish the seed you picked

Everything in the pipeline is licence-clean for a commercial game: Klein 4B base is Apache 2.0 and the LoRA was trained
only on public-domain (CC0) museum photographs of paintings. See Tools/Art/style2/README.md for how it was made.

Write the subject the way you'd describe the painting to a person: what is in it, what it's doing and the colours that
matter. The style words are added for you. The look of the best cards comes from one subject filling the frame against a
coloured ground, so end with the background ("...against a crimson background") or pass --ground crimson. The tool turns
that into a mottled, smoky ground of broken colour, like the cards (--flat keeps it as written). Offering
colours (bone white, blood red, crop green, scroll blue) are good grounds for cards tied to an offering.
**Name the Greek clothes.** "Oil painting" pulls people into old-master costume (powdered wigs, sailors' coats, Victorian
banquets). Say "in a dark red Greek chiton and a gold diadem", "a bronze Corinthian helmet and a short tunic", "men in
draped himatia reclining on couches", and name the god ("the Greek god Hades"). The negative also bans 18th/19th-century
dress. Describe odd objects by shape: a lyre is "a small round tortoise-shell sound box with two curved horn arms joined
by a crossbar"; "lyre" alone gives a harp.
**Composite monsters are the weak spot** (Klein 4B itself can't draw most of them). Spell the anatomy out part by part
("one huge black dog with three heads on three necks from one body") and pass --anatomy 7 so plain Klein lays out the
body first: that gets Cerberus's three heads and the chimera's goat head and snake tail. A Greek sphinx turns Egyptian
(say "a Greek sphinx, no headdress"); the manticore's man-face, the harpy's hag-head and the griffin's lion half mostly
don't come: draft 8+ seeds and expect to fix one by hand.
Composition holds from 12 steps to 20 on the same seed, so draft with the default 12 steps and finish the pick at 20.
--god renders 768x768 (ritual paintings). Writes Claude/Art/paint/<name>/<name>_<seed>.png and a contact sheet.
Needs the LoRA at ComfyUI/models/loras/Klein/ (LORA below) and, if you ever add image-to-image, --fp32-vae.
"""
import argparse, json, os, re, time, urllib.request


def mottle(subject):
    """'...against a deep blue background' -> '...against a mottled, smoky deep blue background of broken colour, with
    dabs of contrasting colour'. A flat one-colour ground is the biggest thing separating plain renders from the cards."""
    m = re.search(r"against an? (?:smoky |mottled |dark smoky )?(.*?) (background|sky|night|sea|glow)$", subject)
    if not m or "broken colour" in subject:
        return subject
    return subject[:m.start()] + GROUND.format(c=m.group(1), w=m.group(2))
from PIL import Image, ImageDraw, ImageStat

U = "http://192.168.1.73:8188"
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

LORA = "Klein/hcmb_v3_e03.safetensors"
STRENGTH = 1.0
PROMPT = ("A hcmb oil painting with thick, loose, confident brushwork and visible palette-knife marks, rich colour and strong "
          "chiaroscuro: {s}.")
ROUGH = ("A rough hcmb oil painting, thick crusty impasto laid on with a palette knife, broken edges dissolving into the "
         "background, rich colour and strong chiaroscuro: {s}.")
GROUND = "against a mottled, smoky {c} {w} of broken colour, with dabs of contrasting colour"
NEG = ("photograph, photo, 3d render, cgi, digital art, glossy, airbrushed, smooth, clean lines, cartoon, anime, comic, "
       "illustration, signature, letters, text, watermark, frame, nude, 18th century, 19th century, rococo, victorian, "
       "powdered wig, top hat, waistcoat, modern clothes")
CFG = 4.0


def graph(text, neg, seed, steps, cfg, w, h, lora, strength, prefix, switch=0):
    g = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "flux-2-klein-base-4b.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_3_4b.safetensors", "type": "flux2", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": text}},
        "5": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": neg}},
        "14": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["1", 0], "lora_name": lora, "strength_model": strength}},
        "6": {"class_type": "CFGGuider", "inputs": {"model": ["14", 0], "positive": ["4", 0], "negative": ["5", 0], "cfg": cfg}},
        "7": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "8": {"class_type": "Flux2Scheduler", "inputs": {"steps": steps, "width": w, "height": h}},
        "9": {"class_type": "KSamplerSelect", "inputs": {"sampler_name": "euler"}},
        "10": {"class_type": "RandomNoise", "inputs": {"noise_seed": seed}},
        "11": {"class_type": "SamplerCustomAdvanced", "inputs": {"noise": ["10", 0], "guider": ["6", 0], "sampler": ["9", 0],
                                                                 "sigmas": ["8", 0], "latent_image": ["7", 0]}},
        "12": {"class_type": "VAEDecode", "inputs": {"samples": ["11", 0], "vae": ["3", 0]}},
        "13": {"class_type": "SaveImage", "inputs": {"images": ["12", 0], "filename_prefix": "Hecatomb_Paint/" + prefix}},
    }
    if not lora:
        g["6"]["inputs"]["model"] = ["1", 0]
        del g["14"]
    elif switch:
        # plain Klein for the first `switch` steps (composition and anatomy), then the same latent continues with the LoRA
        g["15"] = {"class_type": "CFGGuider", "inputs": {"model": ["1", 0], "positive": ["4", 0], "negative": ["5", 0], "cfg": cfg}}
        g["16"] = {"class_type": "SplitSigmas", "inputs": {"sigmas": ["8", 0], "step": switch}}
        g["17"] = {"class_type": "SamplerCustomAdvanced", "inputs": {"noise": ["10", 0], "guider": ["15", 0], "sampler": ["9", 0],
                                                                     "sigmas": ["16", 0], "latent_image": ["7", 0]}}
        g["18"] = {"class_type": "DisableNoise", "inputs": {}}
        g["11"]["inputs"].update(noise=["18", 0], sigmas=["16", 1], latent_image=["17", 0])
    return g


def render(g, dst):
    req = urllib.request.Request(U + "/prompt", data=json.dumps({"prompt": g}).encode(), headers={"Content-Type": "application/json"})
    pid = json.load(urllib.request.urlopen(req, timeout=60))["prompt_id"]
    while True:
        time.sleep(0.7)
        h = json.load(urllib.request.urlopen(U + "/history/" + pid, timeout=30))
        if pid in h:
            break
    st = h[pid]["status"]
    if st.get("status_str") == "error":
        raise RuntimeError([m for m in st["messages"] if m[0] == "execution_error"][0][1].get("exception_message", ""))
    im = h[pid]["outputs"]["13"]["images"][0]
    data = urllib.request.urlopen(U + "/view?filename=%s&subfolder=%s&type=output" % (im["filename"], im["subfolder"]), timeout=60).read()
    open(dst, "wb").write(data)


def wait_for_server(limit=360):
    """This machine's GPU faults now and then and ComfyUI restarts (Claude/Art/style2/watchdog.sh, or by hand): wait."""
    t = time.time()
    while time.time() - t < limit:
        try:
            urllib.request.urlopen(U + "/queue", timeout=10).read()
            return True
        except Exception:
            time.sleep(10)
    return False


def render_safely(g, dst, tries=4):
    for attempt in range(tries):
        try:
            render(g, dst)
            return
        except (OSError, RuntimeError, KeyError, ValueError) as e:   # URLError, connection reset, a failed run
            print("  ComfyUI failed (%s), waiting for it and retrying" % (str(e)[:80] or type(e).__name__))
            time.sleep(15)
            if not wait_for_server():
                raise
    raise RuntimeError("gave up after %d tries" % tries)


def is_black(path):
    """ROCm occasionally returns an all-black image (a NaN in the sampler); those get re-rendered."""
    return max(ImageStat.Stat(Image.open(path).convert("L")).extrema[0]) < 8


def seeds_arg(s):
    out = []
    for part in s.split(","):
        a, _, b = part.partition("-")
        out += list(range(int(a), int(b) + 1)) if b else [int(a)]
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("subject")
    ap.add_argument("--seeds", default="1-8")
    ap.add_argument("--steps", type=int, default=12)
    ap.add_argument("--cfg", type=float, default=CFG)
    ap.add_argument("--strength", type=float, default=STRENGTH, help="LoRA strength (0 = plain Klein)")
    ap.add_argument("--lora", default=LORA)
    ap.add_argument("--name", help="output folder name (default: from the subject)")
    ap.add_argument("--god", action="store_true", help="768x768 ritual painting")
    ap.add_argument("--ground", help="background colour, e.g. 'crimson', 'deep teal', 'hot ochre': adds 'against a <colour> "
                                     "background' (skip it if the subject already says the background)")
    ap.add_argument("--flat", action="store_true", help="keep the background as written (by default 'against a <colour> "
                                                         "background/sky/sea/night/glow' becomes a mottled ground of broken colour)")
    ap.add_argument("--rough", action="store_true", help="thicker, crustier palette-knife paint: great on beasts and objects, "
                                                          "turns faces to plaster")
    ap.add_argument("--anatomy", type=int, default=0, metavar="STEP",
                    help="let plain Klein draw the first STEP of 20 steps (try 7) for creatures the LoRA gets wrong "
                         "(centaurs, many-headed beasts), then paint with the LoRA")
    a = ap.parse_args()
    name = a.name or re.sub(r"[^A-Za-z0-9]+", "_", a.subject)[:32].strip("_")
    out = os.path.join(REPO, "Claude", "Art", "paint", name)
    os.makedirs(out, exist_ok=True)
    w, h = (768, 768) if a.god else (512, 768)
    subject = a.subject.rstrip(".")
    if a.ground:
        subject += ", against a %s background" % a.ground
    if not a.flat:
        subject = mottle(subject)
    text = (ROUGH if a.rough else PROMPT).format(s=subject)
    lora = a.lora if a.strength else None
    files = []
    for sd in seeds_arg(a.seeds):
        dst = os.path.join(out, "%s_%d%s.png" % (name, sd, "" if a.steps >= 20 else "_s%d" % a.steps))
        if not os.path.exists(dst):
            t = time.time()
            for attempt in range(3):
                render_safely(graph(text, NEG, sd, a.steps, a.cfg, w, h, lora, a.strength, name, round(a.anatomy * a.steps / 20)), dst)
                if not is_black(dst):
                    break
                print("  black image, retrying")
            print("saved", dst, "%.1fs" % (time.time() - t))
        files.append(dst)
    json.dump({"prompt": text, "negative": NEG, "steps": a.steps, "cfg": a.cfg, "size": [w, h], "lora": lora,
               "strength": a.strength, "anatomy": a.anatomy}, open(os.path.join(out, "_prompt.json"), "w"), indent=1)
    cw, ch = (256, 256) if a.god else (256, 384)
    cols = min(4, len(files))
    sheet = Image.new("RGB", (cols * cw, ((len(files) + cols - 1) // cols) * ch), (20, 20, 20))
    d = ImageDraw.Draw(sheet)
    for i, f in enumerate(files):
        x, y = (i % cols) * cw, (i // cols) * ch
        sheet.paste(Image.open(f).convert("RGB").resize((cw, ch)), (x, y))
        d.text((x + 4, y + 4), os.path.basename(f), fill=(255, 220, 0))
    sheet.save(os.path.join(out, "_sheet.jpg"), quality=88)
    print("sheet", os.path.join(out, "_sheet.jpg"))


if __name__ == "__main__":
    main()
