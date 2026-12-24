#!/usr/bin/env python3
"""Generate Hecatomb art with the local ComfyUI server, in the game's locked style.

Builds the Flux graph the shipped god and card art was made with (styles.json), queues it, and saves
each image with a sidecar JSON holding every setting, so any image can be remade exactly.

  hecatomb_art.py gen --kind god --name PanMinor --subject "..." --static green --seeds 1,2,3
  hecatomb_art.py batch Tools/Art/specs/consistency.json      # many jobs from one file
  hecatomb_art.py sheet Claude/Art/consistency               # contact sheet of a folder
  hecatomb_art.py rerun Assets/Resources/Images/Rituals/AphroditeMinor.png   # remake from a PNG's metadata

Output: Claude/Art/<run>/<name>_<seed>.png + .json (git-ignored); ComfyUI also keeps a copy in
output/Hecatomb_Claude/<run>/. Existing images are skipped, so an interrupted batch can be rerun.
Needs Python 3 and Pillow (sheet, rerun, --upscale only).
"""
import argparse, json, os, random, socket, subprocess, sys, time, urllib.parse, urllib.request, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
STYLES = os.path.join(HERE, "styles.json")
OUT_ROOT = os.path.join(REPO, "Claude", "Art")
COMFY_FOLDER = "Hecatomb_Claude"
# Drafts (2026-12-18 step ladder): Q8 at 6 steps keeps the composition and takes ~11 s a card, 4x today's 41 s.
# Q8 is faster than Q5 on the 7900 XTX (1.57 vs 2.0 s/step). EasyCache adds grain; 4 steps smears.
DRAFT = {"steps": 6, "unet": "flux1-dev-Q8_0.gguf"}


# ---------------------------------------------------------------- server

def candidate_urls():
    urls = []
    if os.environ.get("COMFYUI_URL"):
        urls.append(os.environ["COMFYUI_URL"].rstrip("/"))
    hosts = ["192.168.1.73", "127.0.0.1"]
    try:
        hosts += subprocess.run(["hostname", "-I"], capture_output=True, text=True, timeout=3).stdout.split()
    except Exception:
        pass
    for h in hosts:
        u = "http://%s:8188" % h
        if u not in urls:
            urls.append(u)
    return urls


def find_server():
    for u in candidate_urls():
        try:
            with urllib.request.urlopen(u + "/system_stats", timeout=2):
                return u
        except Exception:
            continue
    sys.exit("No ComfyUI answers on %s. Start it (~/comfyui/webui.sh) or set COMFYUI_URL." % ", ".join(candidate_urls()))


def http(url, data=None, timeout=30):
    req = urllib.request.Request(url, data=json.dumps(data).encode() if data is not None else None,
                                 headers={"Content-Type": "application/json"} if data is not None else {})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return json.load(r)


def busy(url):
    """Someone else's job on this one GPU: a queued job of ours would slow it down or crash it."""
    q = http(url + "/queue")
    jobs = len(q["queue_running"]) + len(q["queue_pending"])
    # The open Unity editor alone spikes the GPU to ~30% now and then: take the median of a few readings.
    paths = ["/sys/class/drm/%s/device/gpu_busy_percent" % c for c in sorted(os.listdir("/sys/class/drm"))] \
        if os.path.isdir("/sys/class/drm") else []
    paths = [p for p in paths if os.path.exists(p)]
    readings = []
    for _ in range(5 if paths else 0):
        vals = []
        for p in paths:
            try:
                vals.append(int(open(p).read().strip()))
            except ValueError:
                pass
        readings.append(max(vals or [0]))
        time.sleep(0.4)
    gpu = sorted(readings)[len(readings) // 2] if readings else 0
    return jobs, gpu


# ---------------------------------------------------------------- prompts and graph

def load_styles():
    with open(STYLES) as f:
        return json.load(f)


def clean(text):
    text = " ".join(text.split())
    while ", ," in text or ",," in text:
        text = text.replace(", ,", ",").replace(",,", ",")
    return text.strip().rstrip(",").strip() + ","


def build_job(st, kind, subject, tags="", static=None, guard=None, eyes=None, guidance=None, impasto=None,
              size=None, t5=None, clip_l=None, init=None, denoise=None):
    k = st["kinds"][kind]
    use_guard = k["guard"] if guard is None else guard
    use_eyes = k["eyes"] if eyes is None else eyes
    if use_eyes and not static:
        sys.exit("--kind %s hides the god's eyes with static: pass --static <colour> (e.g. 'deep green'), "
                 "or --no-eyes if the subject covers them another way." % kind)
    fill = {
        "subject": subject.strip().rstrip(","),
        "tags": tags.strip(),
        "style": st["style"],
        "guard": st["guard"] if use_guard else "",
        "eyes": st["eyes"].format(static=static) if use_eyes else "",
    }
    return {
        "kind": kind,
        "t5": t5 if t5 is not None else clean(k["t5"].format(**fill)),
        "clip_l": clip_l if clip_l is not None else clean(k["clip_l"].format(**fill)),
        "guidance": k["guidance"] if guidance is None else guidance,
        "impasto": k["impasto"] if impasto is None else impasto,
        "size": list(size or k["size"]),
        "subject": subject, "tags": tags, "static": static if use_eyes else None,
        "guard": use_guard,
        "init_kind": init or k.get("init"),
        "denoise": denoise if denoise is not None else (k.get("denoise") or (0.98 if (init or k.get("init")) else 1.0)),
    }


def graph(st, job, seed, prefix):
    m = st["model"]
    g = {
        "unet": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": job.get("unet") or m["unet"]}},
        "clip": {"class_type": "DualCLIPLoaderGGUF", "inputs": {"clip_name1": m["clip_l"], "clip_name2": m["t5"], "type": "flux"}},
        "vae": {"class_type": "VAELoader", "inputs": {"vae_name": m["vae"]}},
    }
    model, clip = ["unet", 0], ["clip", 0]
    for i, l in enumerate(m["loras"]):
        sm = job["impasto"] if l["model"] == "impasto" else l["model"]
        g["lora%d" % i] = {"class_type": "LoraLoader", "inputs": {"lora_name": l["name"], "strength_model": sm,
                                                                   "strength_clip": l["clip"], "model": model, "clip": clip}}
        model, clip = ["lora%d" % i, 0], ["lora%d" % i, 1]
    if job.get("cache"):  # drafts: reuse steps that barely change (ComfyUI core EasyCache)
        g["cache"] = {"class_type": "EasyCache", "inputs": {"model": model, "reuse_threshold": job["cache"],
                                                            "start_percent": 0.15, "end_percent": 0.95, "verbose": False}}
        model = ["cache", 0]
    w, h = job["size"]
    if job.get("init"):
        # TwistOfFate's recipe: start from an uploaded image (a plain black frame) at denoise just under 1.
        g["init"] = {"class_type": "LoadImage", "inputs": {"image": job["init"]}}
        g["latent"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["init", 0], "vae": ["vae", 0]}}
    else:
        g["latent"] = {"class_type": "EmptyLatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}}
    g.update({
        "text": {"class_type": "CLIPTextEncodeFlux", "inputs": {"clip_l": job["clip_l"], "t5xxl": job["t5"],
                                                                "guidance": job["guidance"], "clip": clip}},
        "noise": {"class_type": "RandomNoise", "inputs": {"noise_seed": seed}},
        "guider": {"class_type": "BasicGuider", "inputs": {"model": model, "conditioning": ["text", 0]}},
        "sampler": {"class_type": "KSamplerSelect", "inputs": {"sampler_name": m["sampler"]}},
        "sigmas": {"class_type": "BasicScheduler", "inputs": {"scheduler": m["scheduler"], "steps": job.get("steps") or m["steps"],
                                                               "denoise": job.get("denoise", 1.0), "model": model}},
        "sample": {"class_type": "SamplerCustomAdvanced", "inputs": {"noise": ["noise", 0], "guider": ["guider", 0], "sampler": ["sampler", 0],
                                                                      "sigmas": ["sigmas", 0], "latent_image": ["latent", 0]}},
        "decode": {"class_type": "VAEDecode", "inputs": {"samples": ["sample", 0], "vae": ["vae", 0]}},
        "save": {"class_type": "SaveImage", "inputs": {"filename_prefix": prefix, "images": ["decode", 0]}},
    })
    return g


def black_init(url, size):
    """Upload a plain black frame of this size (TwistOfFate's starting image) and return its ComfyUI name."""
    from PIL import Image
    w, h = size
    path = os.path.join(OUT_ROOT, "_init", "black_%dx%d.png" % (w, h))
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        Image.new("RGB", (w, h), (0, 0, 0)).save(path)
    return upload(url, path)


# ---------------------------------------------------------------- running

def run_graph(url, g, save_node, timeout=900):
    pid = http(url + "/prompt", {"prompt": g, "client_id": str(uuid.uuid4())})["prompt_id"]
    t0 = time.time()
    while True:
        h = http(url + "/history/" + pid)
        if pid in h:
            st = h[pid]["status"]
            if st.get("status_str") != "success":
                msgs = [m for m in st.get("messages", []) if m[0] == "execution_error"]
                raise RuntimeError(json.dumps(msgs or st)[:1500])
            img = h[pid]["outputs"][save_node]["images"][0]
            q = "/view?" + urllib.parse.urlencode({"filename": img["filename"], "subfolder": img["subfolder"], "type": img["type"]})
            with urllib.request.urlopen(url + q, timeout=60) as r:
                return r.read(), time.time() - t0
        if time.time() - t0 > timeout:
            raise TimeoutError("no result after %ds (prompt %s)" % (timeout, pid))
        time.sleep(1.5)


def generate(url, st, job, name, seeds, run, upscale=1, dry=False):
    out_dir = os.path.join(OUT_ROOT, run)
    os.makedirs(out_dir, exist_ok=True)
    made = []
    for seed in seeds:
        base = os.path.join(out_dir, "%s_%d" % (name, seed))
        if os.path.exists(base + ".png"):
            print("skip  %s.png (exists)" % os.path.relpath(base, REPO))
            made.append(base + ".png")
            continue
        if job.get("init_kind") and not dry and not job.get("init"):
            if job["init_kind"] == "black":
                job["init"] = black_init(url, job["size"])
            else:  # repaint an existing image in the house style (img2img); the job's size follows the image
                from PIL import Image
                job["size"] = list(Image.open(job["init_kind"]).size)
                job["init"] = upload(url, job["init_kind"])
        g = graph(st, job, seed, "%s/%s/%s_%d" % (COMFY_FOLDER, run, name, seed))
        if dry:
            print("DRY  %s  seed %d  %sx%s  g%.1f  impasto %.2f  init %s/%.2f\n  t5:     %s\n  clip_l: %s"
                  % (name, seed, job["size"][0], job["size"][1], job["guidance"], job["impasto"], job.get("init_kind"),
                     job["denoise"], job["t5"], job["clip_l"]))
            continue
        data, secs = run_graph(url, g, "save")
        with open(base + ".png", "wb") as f:
            f.write(data)
        if upscale and upscale != 1:
            from PIL import Image
            im = Image.open(base + ".png")
            im.resize((im.width * upscale, im.height * upscale), Image.LANCZOS).save(base + "_x%d.png" % upscale)
        with open(base + ".json", "w") as f:
            json.dump({"name": name, "seed": seed, "run": run, **job, "model": st["model"], "graph": g}, f, indent=1)
        print("saved %s.png  (%.0fs)" % (os.path.relpath(base, REPO), secs), flush=True)
        made.append(base + ".png")
    return made


def parse_seeds(args):
    if args.seeds:
        return [int(s) for s in str(args.seeds).split(",") if s.strip()]
    return [random.randrange(1, 2**48) for _ in range(args.count)]


def preflight(args):
    url = find_server()
    if not args.dry_run:
        jobs, gpu = busy(url)
        if (jobs or gpu >= 50) and not args.allow_busy:
            sys.exit("ComfyUI at %s is busy (%d queued/running, GPU %d%%). Wait, or pass --allow-busy." % (url, jobs, gpu))
    return url


# ---------------------------------------------------------------- commands

def cmd_gen(args):
    st = load_styles()
    job = build_job(st, args.kind, args.subject, args.tags, args.static,
                    guard=False if args.no_guard else None, eyes=False if args.no_eyes else None,
                    guidance=args.guidance, impasto=args.impasto,
                    size=[int(x) for x in args.size.lower().split("x")] if args.size else None,
                    t5=args.t5, clip_l=args.clip_l, init="black" if args.black_init else args.init, denoise=args.denoise)
    job["steps"] = args.steps or (DRAFT["steps"] if args.draft else None)
    job["cache"] = args.cache
    job["unet"] = args.unet or (DRAFT["unet"] if args.draft else None)
    name = args.name + ("_draft" if args.draft else "")
    url = preflight(args)
    generate(url, st, job, name, parse_seeds(args), args.run, args.upscale, args.dry_run)


def cmd_batch(args):
    """Spec: {"run": "...", "seeds": [..], "jobs": [{"name", "kind", "subject", "tags"?, "static"?, ...}]}"""
    st = load_styles()
    spec = json.load(open(args.spec))
    run = args.run or spec.get("run") or os.path.splitext(os.path.basename(args.spec))[0]
    seeds = parse_seeds(args) if (args.seeds or args.count != 1) else spec.get("seeds") or parse_seeds(args)
    url = preflight(args)
    total = sum(len(j.get("seeds", seeds)) for j in spec["jobs"])
    print("%d jobs, %d images -> Claude/Art/%s/" % (len(spec["jobs"]), total, run), flush=True)
    failed = []
    for j in spec["jobs"]:
        job = build_job(st, j["kind"], j["subject"], j.get("tags", ""), j.get("static"),
                        guard=j.get("guard"), eyes=j.get("eyes"), guidance=j.get("guidance"),
                        impasto=j.get("impasto"), size=j.get("size"), t5=j.get("t5"), clip_l=j.get("clip_l"),
                        init=j.get("init"), denoise=j.get("denoise"))
        job["steps"] = j.get("steps") or (DRAFT["steps"] if args.draft else None)
        job["unet"] = j.get("unet") or (DRAFT["unet"] if args.draft else None)
        job["cache"] = j.get("cache")
        name = j["name"] + ("_draft" if args.draft else "")
        try:
            generate(url, st, job, name, j.get("seeds", seeds), run, j.get("upscale", 1), args.dry_run)
        except Exception as e:  # keep going: one bad job shouldn't lose the rest of the batch
            print("FAILED %s: %s" % (j["name"], e), flush=True)
            failed.append(j["name"])
    if failed:
        sys.exit("failed: " + ", ".join(failed))


def cmd_sheet(args):
    from PIL import Image, ImageDraw, ImageFont
    d = args.folder
    pngs = sorted(f for f in os.listdir(d) if f.endswith(".png") and not f.startswith("_sheet") and "_x" not in f)
    rows = {}
    for f in pngs:
        name, _, seed = f[:-4].rpartition("_")
        rows.setdefault(name, []).append(f)
    cell = args.cell
    cols = max(len(v) for v in rows.values())
    label_w, pad = 190, 8
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 15)
    except OSError:
        font = ImageFont.load_default()
    heights = []
    for name, files in rows.items():
        im = Image.open(os.path.join(d, files[0]))
        heights.append(int(cell * im.height / im.width))
    W = label_w + cols * (cell + pad) + pad
    H = sum(h + pad for h in heights) + pad
    sheet = Image.new("RGB", (W, H), (24, 22, 20))
    draw = ImageDraw.Draw(sheet)
    y = pad
    for (name, files), h in zip(rows.items(), heights):
        draw.text((pad, y + 4), name, fill=(230, 220, 200), font=font)
        for i, f in enumerate(files):
            im = Image.open(os.path.join(d, f)).convert("RGB").resize((cell, h), Image.LANCZOS)
            x = label_w + i * (cell + pad)
            sheet.paste(im, (x, y))
            draw.text((x + 4, y + h - 20), f[:-4].rpartition("_")[2], fill=(255, 255, 255), font=font)
        y += h + pad
    out = args.out or os.path.join(d, "_sheet.jpg")
    sheet.save(out, quality=90)
    print("sheet", out, sheet.size)


def cmd_finish(args):
    """Render picked drafts at full quality. Default: repaint the draft itself (img2img), so the composition you
    picked is kept by construction; --fresh re-renders the seed from scratch instead (can drift: 1 in 4 did)."""
    st = load_styles()
    url = preflight(args)
    for png in args.drafts:
        side = os.path.splitext(png)[0] + ".json"
        d = json.load(open(side))
        keep = ("kind", "t5", "clip_l", "guidance", "impasto", "size", "subject", "tags", "static", "guard", "unet")
        job = {k: d[k] for k in keep if k in d}
        job["unet"] = args.unet or d.get("unet")
        # ComfyUI's scheduler always runs `steps` steps, even for a partial repaint: run only the share of the
        # locked 20 that the denoise covers (0.55 -> 11), the same spacing as a full render's last steps.
        full = st["model"]["steps"]
        job["steps"] = args.steps or (full if args.fresh else max(4, round(full * args.denoise)))
        job["cache"] = None
        if args.fresh:
            job["init_kind"], job["denoise"] = d.get("init_kind"), d.get("denoise", 1.0)
            if job["init_kind"] not in (None, "black"):
                job["init_kind"] = None
        else:
            job["init_kind"], job["denoise"] = png, args.denoise
        name = d["name"].replace("_draft", "") + ("" if args.fresh else "_fin%02d" % round(args.denoise * 100))
        generate(url, st, job, name, [d["seed"]], args.run or d["run"], 1, args.dry_run)


def upload(url, path):
    """Put an image in ComfyUI's input folder (overwrites a file of the same name)."""
    boundary = uuid.uuid4().hex
    name = os.path.basename(path)
    body = b"".join([
        ("--%s\r\nContent-Disposition: form-data; name=\"image\"; filename=\"%s\"\r\nContent-Type: image/png\r\n\r\n"
         % (boundary, name)).encode(), open(path, "rb").read(),
        ("\r\n--%s\r\nContent-Disposition: form-data; name=\"subfolder\"\r\n\r\nhecatomb_claude"
         "\r\n--%s\r\nContent-Disposition: form-data; name=\"overwrite\"\r\n\r\ntrue\r\n--%s--\r\n" % (boundary, boundary, boundary)).encode(),
    ])
    req = urllib.request.Request(url + "/upload/image", data=body,
                                 headers={"Content-Type": "multipart/form-data; boundary=" + boundary})
    with urllib.request.urlopen(req, timeout=60) as r:
        res = json.load(r)
    return (res["subfolder"] + "/" if res.get("subfolder") else "") + res["name"]


def edit_graph(st, image, instruction, seed, prefix, guidance, loras, steps, unet):
    """Flux Kontext: the source image is both the reference and the starting latent (ComfyUI's template)."""
    m = st["model"]
    g = {
        "unet": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": unet}},
        "clip": {"class_type": "DualCLIPLoaderGGUF", "inputs": {"clip_name1": m["clip_l"], "clip_name2": m["t5"], "type": "flux"}},
        "vae": {"class_type": "VAELoader", "inputs": {"vae_name": m["vae"]}},
        "load": {"class_type": "LoadImage", "inputs": {"image": image}},
        "scale": {"class_type": "FluxKontextImageScale", "inputs": {"image": ["load", 0]}},
        "encode": {"class_type": "VAEEncode", "inputs": {"pixels": ["scale", 0], "vae": ["vae", 0]}},
    }
    model, clip = ["unet", 0], ["clip", 0]
    if loras:  # the style LoRAs, at the generator's strengths
        for i, l in enumerate(m["loras"]):
            sm = 0.0 if l["model"] == "impasto" else l["model"]
            g["lora%d" % i] = {"class_type": "LoraLoader", "inputs": {"lora_name": l["name"], "strength_model": sm,
                                                                       "strength_clip": l["clip"], "model": model, "clip": clip}}
            model, clip = ["lora%d" % i, 0], ["lora%d" % i, 1]
    g.update({
        "text": {"class_type": "CLIPTextEncode", "inputs": {"text": instruction, "clip": clip}},
        "ref": {"class_type": "ReferenceLatent", "inputs": {"conditioning": ["text", 0], "latent": ["encode", 0]}},
        "guide": {"class_type": "FluxGuidance", "inputs": {"conditioning": ["ref", 0], "guidance": guidance}},
        "noise": {"class_type": "RandomNoise", "inputs": {"noise_seed": seed}},
        "guider": {"class_type": "BasicGuider", "inputs": {"model": model, "conditioning": ["guide", 0]}},
        "sampler": {"class_type": "KSamplerSelect", "inputs": {"sampler_name": "euler"}},
        "sigmas": {"class_type": "BasicScheduler", "inputs": {"scheduler": "simple", "steps": steps, "denoise": 1.0, "model": model}},
        "sample": {"class_type": "SamplerCustomAdvanced", "inputs": {"noise": ["noise", 0], "guider": ["guider", 0], "sampler": ["sampler", 0],
                                                                      "sigmas": ["sigmas", 0], "latent_image": ["encode", 0]}},
        "decode": {"class_type": "VAEDecode", "inputs": {"samples": ["sample", 0], "vae": ["vae", 0]}},
        "save": {"class_type": "SaveImage", "inputs": {"filename_prefix": prefix, "images": ["decode", 0]}},
    })
    return g


def cmd_edit(args):
    """Edit an existing image with an instruction (Flux Kontext); the result is scaled back to the source's size."""
    from PIL import Image
    st = load_styles()
    url = preflight(args)
    src = Image.open(args.image)
    remote = upload(url, args.image)
    out_dir = os.path.join(OUT_ROOT, args.run)
    os.makedirs(out_dir, exist_ok=True)
    for seed in parse_seeds(args):
        base = os.path.join(out_dir, "%s_%d" % (args.name, seed))
        if os.path.exists(base + ".png"):
            print("skip  %s.png (exists)" % os.path.relpath(base, REPO))
            continue
        g = edit_graph(st, remote, args.instruction, seed, "%s/%s/%s_%d" % (COMFY_FOLDER, args.run, args.name, seed),
                       args.guidance, args.loras, args.steps, args.unet)
        data, secs = run_graph(url, g, "save")
        open(base + "_raw.png", "wb").write(data)
        Image.open(base + "_raw.png").convert("RGB").resize(src.size, Image.LANCZOS).save(base + ".png")
        with open(base + ".json", "w") as f:
            json.dump({"name": args.name, "seed": seed, "source": os.path.abspath(args.image), "instruction": args.instruction,
                       "guidance": args.guidance, "loras": args.loras, "steps": args.steps, "unet": args.unet, "graph": g}, f, indent=1)
        print("saved %s.png  (%.0fs)" % (os.path.relpath(base, REPO), secs), flush=True)


def cmd_rerun(args):
    """Remake an image from the ComfyUI graph saved in its PNG (only the branch that made it)."""
    from PIL import Image
    g = json.loads(Image.open(args.png).info["prompt"])
    saves = [k for k, n in g.items() if n["class_type"] == "SaveImage" and "images" in n["inputs"]]
    save = args.save_node or saves[0]
    keep, todo = set(), [save]
    while todo:
        k = todo.pop()
        if k in keep:
            continue
        keep.add(k)
        todo += [v[0] for v in g[k]["inputs"].values() if isinstance(v, list) and len(v) == 2 and isinstance(v[0], str)]
    api = {k: g[k] for k in keep}
    name = os.path.splitext(os.path.basename(args.png))[0]
    api[save]["inputs"]["filename_prefix"] = "%s/%s/%s" % (COMFY_FOLDER, args.run, name)
    url = preflight(args)
    data, secs = run_graph(url, api, save)
    os.makedirs(os.path.join(OUT_ROOT, args.run), exist_ok=True)
    out = os.path.join(OUT_ROOT, args.run, name + ".png")
    open(out, "wb").write(data)
    print("saved %s (%.0fs)" % (os.path.relpath(out, REPO), secs))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)

    def common(p):
        p.add_argument("--seeds", help="comma-separated seeds (default: --count random ones)")
        p.add_argument("--count", type=int, default=1)
        p.add_argument("--dry-run", action="store_true", help="print the prompts, queue nothing")
        p.add_argument("--allow-busy", action="store_true", help="queue even if ComfyUI or the GPU is busy")

    p = sub.add_parser("gen", help="one subject, one or more seeds")
    p.add_argument("--kind", required=True, choices=sorted(load_styles()["kinds"]))
    p.add_argument("--name", required=True, help="file name stem, e.g. the card's class name")
    p.add_argument("--subject", required=True, help="what's in the picture, in plain sentences")
    p.add_argument("--tags", default="", help="extra short tags for the CLIP-L prompt")
    p.add_argument("--static", help="god kind: colour of the static hiding the eyes")
    p.add_argument("--no-eyes", action="store_true", help="god kind: the subject covers the eyes itself")
    p.add_argument("--no-guard", action="store_true", help="drop the clothing guard (objects, beasts, scenes)")
    p.add_argument("--guidance", type=float)
    p.add_argument("--impasto", type=float, help="impasto LoRA model strength (cards 0-0.4)")
    p.add_argument("--size", help="WxH, overrides the kind's size")
    p.add_argument("--t5", help="use this T5 prompt verbatim")
    p.add_argument("--clip-l", help="use this CLIP-L prompt verbatim")
    p.add_argument("--black-init", action="store_true", help="start from a black frame (TwistOfFate's recipe), denoise 0.98")
    p.add_argument("--init", help="repaint this image in the house style (img2img); use with --denoise 0.3-0.5")
    p.add_argument("--denoise", type=float)
    p.add_argument("--upscale", type=int, default=1, help="also save a Lanczos-enlarged copy (events: 2)")
    p.add_argument("--steps", type=int, help="sampling steps (the locked recipe is 20)")
    p.add_argument("--cache", type=float, help="EasyCache reuse threshold (0.2 is ComfyUI's default); drafts only")
    p.add_argument("--unet", help="Flux file (default: styles.json's)")
    p.add_argument("--draft", action="store_true", help="quick look: Q8 at 6 steps (~11 s a card), files named _draft; "
                   "then 'finish' the ones you like")
    p.add_argument("--run", default="drafts", help="output folder under Claude/Art/")
    common(p)
    p.set_defaults(func=cmd_gen)

    p = sub.add_parser("batch", help="many jobs from a JSON spec")
    p.add_argument("spec")
    p.add_argument("--draft", action="store_true", help="Q8 at 6 steps for every job, files named _draft")
    p.add_argument("--run")
    common(p)
    p.set_defaults(func=cmd_batch)

    p = sub.add_parser("sheet", help="contact sheet: one row per name, one column per seed")
    p.add_argument("folder")
    p.add_argument("--cell", type=int, default=256)
    p.add_argument("--out")
    p.set_defaults(func=cmd_sheet)

    p = sub.add_parser("finish", help="full-quality render of picked drafts (repaints the draft, keeping its composition)")
    p.add_argument("drafts", nargs="+", help="draft PNGs (their .json sidecars hold the settings)")
    p.add_argument("--denoise", type=float, default=0.55, help="how much of the draft is repainted (0.4-0.7)")
    p.add_argument("--fresh", action="store_true", help="re-render the seed from scratch instead of repainting")
    p.add_argument("--steps", type=int, help="default: the locked recipe's 20")
    p.add_argument("--unet", help="Flux file for the final (default: the draft's)")
    p.add_argument("--run", help="output folder (default: the draft's)")
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_finish)

    p = sub.add_parser("edit", help="change an existing image with an instruction (Flux Kontext)")
    p.add_argument("image")
    p.add_argument("--name", required=True)
    p.add_argument("--instruction", "-i", required=True, help='e.g. "Change the red static over her eyes to deep green. Keep everything else the same."')
    p.add_argument("--guidance", type=float, default=2.5)
    p.add_argument("--steps", type=int, default=20)
    p.add_argument("--loras", action="store_true", help="also apply the style LoRAs (gopFLUX, impasto clip)")
    p.add_argument("--unet", default="flux1-kontext-dev-Q8_0.gguf")
    p.add_argument("--run", default="edits")
    common(p)
    p.set_defaults(func=cmd_edit)

    p = sub.add_parser("rerun", help="remake an image from its PNG's ComfyUI metadata")
    p.add_argument("png")
    p.add_argument("--save-node")
    p.add_argument("--run", default="rerun")
    p.add_argument("--allow-busy", action="store_true")
    p.set_defaults(func=cmd_rerun, dry_run=False)

    args = ap.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
