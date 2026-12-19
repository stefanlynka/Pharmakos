"""Write the 'Hecatomb Tagger' ComfyUI workflow (UI format) into ComfyUI's workflow folder.

LoadImage -> JoyCaption Beta One GGUF on the CPU (descriptive sentences, which suit FLUX.2 Klein's Qwen3 text encoder) -> Show Text,
then the caption + a style line -> FLUX.2 Klein 4B, so one Run shows the caption and what Klein makes of it.
Bypass the Klein group (select it, Ctrl+B) to caption only.

python3 Tools/Art/workflows/make_tagger_workflow.py   (needs ComfyUI running: widget orders come from /object_info)"""
import json, os, urllib.request, uuid

COMFY = "http://192.168.1.73:8188"
OUT = os.path.expanduser("~/comfyui/ComfyUI/user/default/workflows/Hecatomb Tagger.json")
STYLE = ("dark background, dark scene, oil painting, chiaroscuro, high renaissance, ancient greek, "
         "highly saturated color, impasto")
EXTRA_ON = {"include_lighting", "exclude_image_resolution", "exclude_text", "do_not_use_ambiguous_language",
            "do_not_include_artist_name_or_title", "avoid_meta_descriptive_phrases"}

info = json.load(urllib.request.urlopen(COMFY + "/object_info", timeout=30))
nodes, links, by = [], [], {}

def node(nid, typ, pos, size, widgets, title=None, mode=0):
    spec = info.get(typ, {"input": {}, "output": [], "output_name": []})   # Note is frontend-only
    req = spec["input"].get("required", {}); opt = spec["input"].get("optional", {})
    ins = []
    for name, v in list(req.items()) + list(opt.items()):
        kind = v[0] if isinstance(v[0], str) else "COMBO"
        is_widget = kind in ("INT", "FLOAT", "STRING", "BOOLEAN", "COMBO") and not (len(v) > 1 and v[1].get("forceInput"))
        entry = {"name": name, "type": kind, "link": None}
        if is_widget: entry["widget"] = {"name": name}
        if is_widget and kind == "STRING" and name not in ("text", "string_a", "string"):   # plain widgets need no socket
            continue
        if is_widget and kind != "STRING":
            continue
        ins.append(entry)
    outs = [{"name": n, "type": t, "links": [], "slot_index": k}
            for k, (n, t) in enumerate(zip(spec.get("output_name", spec["output"]), spec["output"]))]
    n = {"id": nid, "type": typ, "pos": pos, "size": size, "flags": {}, "order": nid, "mode": mode,
         "inputs": ins, "outputs": outs, "properties": {"Node name for S&R": typ}, "widgets_values": widgets}
    if title: n["title"] = title
    nodes.append(n); by[nid] = n

def link(a, ao, b, bname):
    lid = len(links) + 1
    t = by[a]["outputs"][ao]["type"]
    inp = next(i for i in by[b]["inputs"] if i["name"] == bname)
    links.append([lid, a, ao, b, by[b]["inputs"].index(inp), t])
    by[a]["outputs"][ao]["links"].append(lid); inp["link"] = lid

extra_order = list(info["JC_ExtraOptions"]["input"]["required"].keys())
extra_vals = [(k in EXTRA_ON) if k != "character_name" else "" for k in extra_order]

# Captioning
node(1, "LoadImage", [0, 0], [340, 420], ["Ataphoi.png", "image"], "Image to caption")
node(2, "JC_ExtraOptions", [0, 470], [340, 700], extra_vals, "Caption options")
node(3, "JC_GGUF_adv", [400, 0], [360, 330],
     ["JoyCaption Beta One (Q4_K_M)", "CPU", "Descriptive", "medium", 320, 0.6, 0.9, 0, "", "Keep in Memory"],
     "JoyCaption (GGUF, CPU)")
# The GGUF chat template doesn't stop on its own: after the answer it writes "###### ASSISTANT:" and repeats itself.
# max_new_tokens caps the waste; this cuts everything from the first "###".
node(20, "RegexReplace", [400, 380], [360, 160], ["", r"\s*#{3,}[\s\S]*$", "", True, False, False, 0], "Cut the runaway repeat")
node(4, "ShowText|pysssss", [400, 590], [360, 260], [""], "Caption")
node(5, "Note", [400, 900], [360, 330], [], "Notes")
nodes[-1]["widgets_values"] = [
    "JoyCaption Beta One writes plain descriptive sentences, which is what FLUX.2 Klein's text encoder (Qwen3) "
    "reads best. Booru tag lists (the old TaggerBooru) suit SDXL/anime models, not Klein.\n\n"
    "This is the GGUF build (Q4_K_M, ~5 GB) on the CPU: llama.cpp here has no GPU support, and the full 16 GB "
    "bf16 JoyCaption ran this machine out of RAM. On the CPU it never competes with Klein for VRAM.\n\n"
    "First caption loads the model; later ones are quicker ('Keep in Memory').\n\n"
    "Caption only: select the Klein group and press Ctrl+B to bypass it."]

# Klein from the caption
node(6, "StringConcatenate", [820, 0], [380, 200], ["", STYLE, ", "], "Caption + style")
node(7, "UNETLoader", [820, 250], [380, 82], ["flux-2-klein-4b.safetensors", "default"])
node(8, "CLIPLoader", [820, 370], [380, 106], ["qwen_3_4b.safetensors", "flux2", "default"])
node(9, "VAELoader", [820, 510], [380, 58], ["flux2-vae.safetensors"])
node(10, "CLIPTextEncode", [1240, 0], [340, 120], [""], "Prompt (from caption)")
node(11, "CLIPTextEncode", [1240, 160], [340, 100], [""], "Negative (only used when cfg > 1)")
node(12, "CFGGuider", [1240, 300], [340, 98], [1.0])
node(13, "EmptyFlux2LatentImage", [1240, 440], [340, 106], [832, 1248, 1], "Size")
node(14, "Flux2Scheduler", [1240, 590], [340, 106], [4, 832, 1248], "Scheduler (keep width/height = the size)")
node(15, "KSamplerSelect", [1240, 740], [340, 58], ["euler"])
node(16, "RandomNoise", [1240, 840], [340, 82], [1, "randomize"])
node(17, "SamplerCustomAdvanced", [1620, 0], [300, 106], [])
node(18, "VAEDecode", [1620, 150], [210, 46], [])
node(19, "SaveImage", [1620, 240], [420, 640], ["Hecatomb_Klein/tagged"])
for i in (10, 11):
    # the prompt text widget is fed by a link on node 10 only; keep node 11 a plain widget
    if i == 11:
        by[i]["inputs"] = [x for x in by[i]["inputs"] if x["name"] != "text"]

link(1, 0, 3, "image"); link(2, 0, 3, "extra_options"); link(3, 1, 20, "string"); link(20, 0, 4, "text")
link(20, 0, 6, "string_a"); link(6, 0, 10, "text")
link(8, 0, 10, "clip"); link(8, 0, 11, "clip")
link(7, 0, 12, "model"); link(10, 0, 12, "positive"); link(11, 0, 12, "negative")
link(16, 0, 17, "noise"); link(12, 0, 17, "guider"); link(15, 0, 17, "sampler"); link(14, 0, 17, "sigmas")
link(13, 0, 17, "latent_image"); link(17, 0, 18, "samples"); link(9, 0, 18, "vae"); link(18, 0, 19, "images")

groups = [{"id": 1, "title": "Caption", "bounding": [-20, -60, 800, 1320], "color": "#3f789e", "flags": {}},
          {"id": 2, "title": "Klein from the caption", "bounding": [800, -60, 1260, 1000], "color": "#8A8", "flags": {}}]
wf = {"id": str(uuid.uuid4()), "revision": 0, "last_node_id": len(nodes), "last_link_id": len(links),
      "nodes": nodes, "links": links, "groups": groups, "config": {},
      "extra": {"ds": {"scale": 0.6, "offset": [60, 100]}}, "version": 0.4}
json.dump(wf, open(OUT, "w"), indent=1)
print("wrote", OUT)
