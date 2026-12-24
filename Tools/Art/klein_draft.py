"""Draft card art with FLUX.2 Klein 4B base in the June-card style (found by prompt iteration, Dec 2026).

    python3 Tools/Art/klein_draft.py "an old woman ... holding open iron shears|blood red" --seeds 1-8
    python3 Tools/Art/klein_draft.py "subject|colour" --seeds 3 --steps 20 --name Atropos     # finish one seed

The text after "|" is the background colour ("smoky <colour> fading to black"); default deep umber.
--bright swaps the dark ground for a plain background of that colour (daylight subjects like Nike or Pegasus).
--god renders 768x768 (ritual paintings) and allows eyes in the prompt (static bands etc.).
Composition holds from 12 steps to 20 on the same seed, so draft with --steps 12 and finish the pick at 20.
Writes Claude/Art/klein/<name>/<name>_<seed>.png and a contact sheet _sheet.jpg. Text-to-image only: needs no
image encode, so it works on the normal webui.sh (img2img with the FLUX.2 VAE needs --fp32-vae on this ROCm box).
"""
import argparse, json, os, re, time, urllib.request
from PIL import Image, ImageDraw

U = "http://192.168.1.73:8188"
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

STYLE = ("A rough expressionist oil painting made with a palette knife: {s}. An asymmetric, off-centre composition caught mid-motion, "
         "with a strong diagonal. The subject is the brightest thing in the painting, built from thick, crusty impasto in broken tones of its "
         "own natural colours, with its highlights in thick pale paint, while other areas are thin, scraped and smeared. Its colours are dirty "
         "and mixed with black, never clean. Dramatic light against a dark background of smoky {c} fading to black, with strong value "
         "contrast. Edges are ragged and torn and dissolve into the dark in smears, drips and scraped streaks. No fine detail and no clean lines.")
BRIGHT = ("against a dark background of smoky {c} fading to black", "against a background of {c}")
NEG = ("smooth, glossy, digital art, 3d render, detailed, sharp focus, photorealistic, clean lines, illustration, outline, neon, flat "
       "background, sepia, beige, visible eyes, detailed face, symmetrical, centered, stiff pose, bright saturated colours, plaster statue")


def prompt_for(subject, colour, bright=False):
    st = STYLE.replace(*BRIGHT) if bright else STYLE
    return st.format(s=subject, c=colour)


def graph(text, neg, seed, steps, cfg, w, h, prefix):
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "flux-2-klein-base-4b.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_3_4b.safetensors", "type": "flux2", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": text}},
        "5": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": neg}},
        "6": {"class_type": "CFGGuider", "inputs": {"model": ["1", 0], "positive": ["4", 0], "negative": ["5", 0], "cfg": cfg}},
        "7": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "8": {"class_type": "Flux2Scheduler", "inputs": {"steps": steps, "width": w, "height": h}},
        "9": {"class_type": "KSamplerSelect", "inputs": {"sampler_name": "euler"}},
        "10": {"class_type": "RandomNoise", "inputs": {"noise_seed": seed}},
        "11": {"class_type": "SamplerCustomAdvanced", "inputs": {"noise": ["10", 0], "guider": ["6", 0], "sampler": ["9", 0],
                                                                 "sigmas": ["8", 0], "latent_image": ["7", 0]}},
        "12": {"class_type": "VAEDecode", "inputs": {"samples": ["11", 0], "vae": ["3", 0]}},
        "13": {"class_type": "SaveImage", "inputs": {"images": ["12", 0], "filename_prefix": "Hecatomb_Klein/" + prefix}},
    }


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


def seeds_arg(s):
    out = []
    for part in s.split(","):
        a, _, b = part.partition("-")
        out += list(range(int(a), int(b) + 1)) if b else [int(a)]
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("subject", help='"subject text|background colour"')
    ap.add_argument("--seeds", default="1-8")
    ap.add_argument("--steps", type=int, default=12)
    ap.add_argument("--cfg", type=float, default=5.0)
    ap.add_argument("--name", help="output folder name (default: from the subject)")
    ap.add_argument("--bright", action="store_true", help="plain background of the colour instead of a dark smoky one")
    ap.add_argument("--god", action="store_true", help="768x768 ritual painting; eyes allowed in the prompt")
    a = ap.parse_args()
    subject, _, colour = a.subject.partition("|")
    colour = colour or "deep umber"
    name = a.name or re.sub(r"[^A-Za-z0-9]+", "_", subject)[:32].strip("_")
    out = os.path.join(REPO, "Claude", "Art", "klein", name)
    os.makedirs(out, exist_ok=True)
    w, h = (768, 768) if a.god else (512, 768)
    neg = NEG.replace("visible eyes, ", "") if a.god else NEG
    text = prompt_for(subject, colour, a.bright)
    files = []
    for sd in seeds_arg(a.seeds):
        dst = os.path.join(out, "%s_%d%s.png" % (name, sd, "" if a.steps >= 20 else "_s%d" % a.steps))
        if not os.path.exists(dst):
            t = time.time()
            render(graph(text, neg, sd, a.steps, a.cfg, w, h, name), dst)
            print("saved", dst, "%.1fs" % (time.time() - t))
        files.append(dst)
    json.dump({"prompt": text, "negative": neg, "steps": a.steps, "cfg": a.cfg, "size": [w, h]},
              open(os.path.join(out, "_prompt.json"), "w"), indent=1)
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
