"""Write ComfyUI workflows (UI format) for FLUX.2 Klein 4B text-to-image, into ComfyUI's workflow folder.
python3 Tools/Art/workflows/make_klein_workflow.py   ->  "Hecatomb Klein.json" (distilled) and "Hecatomb Klein Base.json"."""
import json, os, uuid
OUT = os.path.expanduser("~/comfyui/ComfyUI/user/default/workflows")
PROMPT = ("white and black ghostly figure floating in the darkness, the figure looks haunted, the figure has its arms "
          "outstretched, dark background, dark scene, oil painting, chiaroscuro, high renaissance, ancient greek, "
          "highly saturated color, impasto,")
NEG = "photo, photorealistic, 3d render, digital art, smooth, glossy, airbrushed, text, watermark"

def build(unet, steps, cfg, title, prompt=PROMPT, neg=NEG, note=None, lora=None, strength=1.0, size=(832, 1248), refs=()):
    nodes, links = [], []
    def node(nid, typ, pos, size, inputs, outputs, widgets, title=None):
        n = {"id": nid, "type": typ, "pos": pos, "size": size, "flags": {}, "order": nid, "mode": 0,
             "inputs": [{"name": i[0], "type": i[1], "link": None} for i in inputs],
             "outputs": [{"name": o[0], "type": o[1], "links": [], "slot_index": k} for k, o in enumerate(outputs)],
             "properties": {"Node name for S&R": typ}, "widgets_values": widgets}
        if title: n["title"] = title
        nodes.append(n); return n
    def link(a, ao, b, bi):
        lid = len(links) + 1; t = nodes_by[a]["outputs"][ao]["type"]
        links.append([lid, a, ao, b, bi, t]); nodes_by[a]["outputs"][ao]["links"].append(lid); nodes_by[b]["inputs"][bi]["link"] = lid
    node(1, "UNETLoader", [0, 0], [330, 82], [], [("MODEL", "MODEL")], [unet, "default"])
    node(2, "CLIPLoader", [0, 130], [330, 106], [], [("CLIP", "CLIP")], ["qwen_3_4b.safetensors", "flux2", "default"])
    node(3, "VAELoader", [0, 290], [330, 58], [], [("VAE", "VAE")], ["flux2-vae.safetensors"])
    node(4, "CLIPTextEncode", [380, 0], [420, 200], [("clip", "CLIP")], [("CONDITIONING", "CONDITIONING")], [prompt], "Prompt")
    node(5, "CLIPTextEncode", [380, 240], [420, 120], [("clip", "CLIP")], [("CONDITIONING", "CONDITIONING")], [neg if cfg > 1 else ""],
         "Negative (only used when cfg > 1)")
    node(6, "CFGGuider", [850, 0], [270, 98], [("model", "MODEL"), ("positive", "CONDITIONING"), ("negative", "CONDITIONING")], [("GUIDER", "GUIDER")], [cfg])
    sw, sh = size
    node(7, "EmptyFlux2LatentImage", [850, 140], [270, 106], [], [("LATENT", "LATENT")], [sw, sh, 1],
         "Size (card %dx%d, god %dx%d)" % ((512, 768, 768, 768) if lora else (832, 1248, 1024, 1024)))
    node(8, "Flux2Scheduler", [850, 290], [270, 106], [], [("SIGMAS", "SIGMAS")], [steps, sw, sh], "Scheduler (keep width/height = the size)")
    node(9, "KSamplerSelect", [850, 440], [270, 58], [], [("SAMPLER", "SAMPLER")], ["euler"])
    node(10, "RandomNoise", [850, 540], [270, 82], [], [("NOISE", "NOISE")], [1, "randomize"])
    node(11, "SamplerCustomAdvanced", [1170, 0], [300, 106], [("noise", "NOISE"), ("guider", "GUIDER"), ("sampler", "SAMPLER"), ("sigmas", "SIGMAS"), ("latent_image", "LATENT")],
         [("output", "LATENT"), ("denoised_output", "LATENT")], [])
    node(12, "VAEDecode", [1170, 160], [210, 46], [("samples", "LATENT"), ("vae", "VAE")], [("IMAGE", "IMAGE")], [])
    node(13, "SaveImage", [1500, 0], [420, 640], [("images", "IMAGE")], [], ["Hecatomb_Klein/img"])
    node(14, "Note", [0, 400], [330, 260], [], [], [
        "FLUX.2 Klein 4B (Apache 2.0).\n\nDistilled (flux-2-klein-4b): 4 steps, cfg 1, ~5 s.\n"
        "Base (flux-2-klein-base-4b): 20 steps, cfg 5, negative prompt works, ~36 s.\n\n"
        "Klein reads plain sentences well. It can't use the Flux.1 LoRAs (gopFLUX, impasto); a Klein LoRA goes "
        "between the UNET loader and the guider (LoraLoaderModelOnly).\n\n"
        "When you change the size, set the same width/height on the Scheduler."] if note is None else [note], "Notes")
    if lora:
        node(15, "LoraLoaderModelOnly", [0, 700], [330, 82], [("model", "MODEL")], [("MODEL", "MODEL")], [lora, strength], "Hecatomb style LoRA")
    # Reference images (Klein's native multi-reference): each is scaled to ~0.4 MP, VAE-encoded and attached to both the
    # positive and the negative conditioning with ReferenceLatent, chained one after another.
    for k, ref in enumerate(refs):
        b, y = 20 + 6 * k, 800 + 330 * k
        node(b, "LoadImage", [380, y], [300, 314], [], [("IMAGE", "IMAGE"), ("MASK", "MASK")], [ref, "image"], "Reference %d" % (k + 1))
        node(b + 1, "ImageScaleToTotalPixels", [700, y], [270, 106], [("image", "IMAGE")], [("IMAGE", "IMAGE")], ["lanczos", 0.4, 16])
        node(b + 2, "VAEEncode", [700, y + 140], [210, 46], [("pixels", "IMAGE"), ("vae", "VAE")], [("LATENT", "LATENT")], [])
        node(b + 3, "ReferenceLatent", [1000, y], [210, 46], [("conditioning", "CONDITIONING"), ("latent", "LATENT")], [("CONDITIONING", "CONDITIONING")], [], "Ref %d (prompt)" % (k + 1))
        node(b + 4, "ReferenceLatent", [1000, y + 90], [210, 46], [("conditioning", "CONDITIONING"), ("latent", "LATENT")], [("CONDITIONING", "CONDITIONING")], [], "Ref %d (negative)" % (k + 1))
    global nodes_by; nodes_by = {n["id"]: n for n in nodes}
    if lora:
        link(1, 0, 15, 0); link(15, 0, 6, 0)
    else:
        link(1, 0, 6, 0)
    link(2, 0, 4, 0); link(2, 0, 5, 0)
    pos, neg = 4, 5
    for k in range(len(refs)):
        b = 20 + 6 * k
        link(b, 0, b + 1, 0); link(b + 1, 0, b + 2, 0); link(3, 0, b + 2, 1)
        link(pos, 0, b + 3, 0); link(b + 2, 0, b + 3, 1); link(neg, 0, b + 4, 0); link(b + 2, 0, b + 4, 1)
        pos, neg = b + 3, b + 4
    link(pos, 0, 6, 1); link(neg, 0, 6, 2)
    link(10, 0, 11, 0); link(6, 0, 11, 1); link(9, 0, 11, 2); link(8, 0, 11, 3); link(7, 0, 11, 4)
    link(11, 0, 12, 0); link(3, 0, 12, 1); link(12, 0, 13, 0)
    return {"id": str(uuid.uuid4()), "revision": 0, "last_node_id": max(n["id"] for n in nodes), "last_link_id": len(links), "nodes": nodes,
            "links": links, "groups": [], "config": {}, "extra": {"ds": {"scale": 0.7, "offset": [60, 80]}}, "version": 0.4}

import sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import klein_draft
STYLE_PROMPT = klein_draft.prompt_for("a bearded smith god in a leather apron raising a heavy hammer over a glowing anvil, his eyes "
                                      "hidden by a band of dark static", "fiery orange")
STYLE_NOTE = ("Hecatomb-Flux2-Style1: the Shade-like rough impasto look on FLUX.2 Klein 4B base (cfg 5, 20 steps, euler).\n\n"
              "Edit only the subject (after the colon) and the background colour ('smoky ... fading to black'). Keep the rest.\n\n"
              "Drafting: 12 steps keeps the same composition as 20 on the same seed, so draft at 12 and re-run the picked seed at 20.\n\n"
              "Faces: say how the face is hidden (shadow, helmet, cup, static band). Gods: 768x768 and remove 'visible eyes' from the "
              "negative if the prompt describes a static band.\n\n"
              "Daylight subjects: replace the background phrase with 'against a background of <colour>'.\n\n"
              "Command line: Tools/Art/klein_draft.py does the same with contact sheets.")
FORCE = "--force" in sys.argv   # without it, existing workflows (maybe edited and saved in ComfyUI) are left alone

def write(fname, wf):
    path = os.path.join(OUT, fname)
    if os.path.exists(path) and not FORCE:
        print("kept", path, "(exists; --force to overwrite)"); return
    json.dump(wf, open(path, "w"), indent=1); print("wrote", path)

import klein_paint
STYLE2_PROMPT = klein_paint.PROMPT.format(s=klein_paint.mottle(
    "the Greek god Hades, a stern dark-bearded king in a black Greek himation on a throne of bones, blue fire beside him, "
    "against a deep blue background"))
STYLE2_NOTE = ("Hecatomb-Flux2-Style2: FLUX.2 Klein 4B base + the Hecatomb style LoRA (hcmb, trained on public-domain "
               "paintings only), cfg 4, euler, 20 steps, 512x768 (gods 768x768).\n\n"
               "Edit only the subject after the colon. Keep 'A hcmb oil painting...' at the start: hcmb is the LoRA's trigger.\n\n"
               "One subject filling the frame against a coloured ground looks most like the best cards. Write the ground as "
               "'against a mottled, smoky <colour> background of broken colour, with dabs of contrasting colour': a flat "
               "one-colour ground is what makes a render look plain.\n\n"
               "Rougher paint for beasts and objects (it turns faces to plaster): start the prompt with 'A rough hcmb oil "
               "painting, thick crusty impasto laid on with a palette knife, broken edges dissolving into the background, "
               "rich colour and strong chiaroscuro:'.\n\n"
               "Name the Greek clothes ('a dark red Greek chiton', 'a bronze Corinthian helmet and a short tunic') or people come "
               "out in 18th/19th-century costume. Describe odd objects by shape (a lyre: 'a small round tortoise-shell sound box "
               "with two curved horn arms joined by a crossbar').\n\n"
               "Drafting: 12 steps gives the same picture as 20 on the same seed. Command line with contact sheets: "
               "Tools/Art/klein_paint.py.")
write("Hecatomb-Flux2-Style2.json", build("flux-2-klein-base-4b.safetensors", 20, 4.0, "style2", STYLE2_PROMPT, klein_paint.NEG,
                                          STYLE2_NOTE, lora=klein_paint.LORA, strength=klein_paint.STRENGTH, size=(512, 768)))
STYLE3_REFS = ("hecatomb_refs/FinalRites.png", "hecatomb_refs/ColchianDragon.png", "hecatomb_refs/FirstFlame.png")
STYLE3_PROMPT = ("A hcmb oil painting in the heavy impasto oil painting style and brushwork of image 1, image 2 and image 3: "
                 + klein_paint.mottle("the Greek god Hades, a stern dark-bearded king in a black Greek himation on a throne of "
                                      "bones, blue fire beside him, against a deep blue background") + ".")
STYLE3_NOTE = ("Hecatomb-Flux2-Style3-Refs: Style2 (Klein 4B base + hcmb LoRA, cfg 4, 20 steps) plus three style reference images "
               "fed in with ReferenceLatent (Klein's native multi-reference).\n\n"
               "Pick 2-3 visually unrelated cards as references so no one pose or subject leaks in; the prompt names them "
               "'image 1, image 2 and image 3'. To use fewer, bypass a Reference's nodes (Ctrl+B) and fix the wording.\n\n"
               "Put reference images in ComfyUI/input/hecatomb_refs/.\n\n"
               "LICENCE: the default references (FinalRites, ColchianDragon, FirstFlame) were made with gopFLUX. Using them as "
               "references is for experiments only; art meant to ship should use references that are licence-clean "
               "(public-domain paintings, or Style2 renders).\n\n"
               "Each reference adds a few seconds. Set LoRA strength to 0 to try references alone.")
write("Hecatomb-Flux2-Style3-Refs.json", build("flux-2-klein-base-4b.safetensors", 20, 4.0, "style3", STYLE3_PROMPT, klein_paint.NEG,
                                          STYLE3_NOTE, lora=klein_paint.LORA, strength=klein_paint.STRENGTH, size=(512, 768),
                                          refs=STYLE3_REFS))
write("Hecatomb-Flux2-Style1.json", build("flux-2-klein-base-4b.safetensors", 20, 5.0, "style", STYLE_PROMPT, klein_draft.NEG, STYLE_NOTE))
for fname, args in (("Hecatomb Klein.json", ("flux-2-klein-4b.safetensors", 4, 1.0, "distilled")),
                    ("Hecatomb Klein Base.json", ("flux-2-klein-base-4b.safetensors", 20, 5.0, "base"))):
    write(fname, build(*args))
