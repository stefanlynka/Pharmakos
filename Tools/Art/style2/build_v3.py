"""v3 training set: v2 minus 30 period-costume portraits (wigs, ruffs, frock coats: they made gods come out in Rococo dress),
plus 69 myth scenes, oil sketches and thick dark paintings (Moreau, Monticelli, Rubens and Tiepolo sketches, Salvator Rosa,
Ryder, Blakelock...). Detail crops are tighter (55% and 35%) for a bigger stroke scale.
Run with the comfyui_env python (numpy). Writes ~/lora-training/data/hcmb_v3/<key>{,_d,_t}.png + .txt"""
import json, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from prep import trim, tone, crop23
exec(open(os.path.join(os.path.dirname(__file__), "captions.py")).read())
exec(open(os.path.join(os.path.dirname(__file__), "captions3.py")).read())
exec(open(os.path.join(os.path.dirname(__file__), "captions4.py")).read())
CC = os.path.expanduser("~/lora-training/cc0"); OUT = os.path.expanduser("~/lora-training/data/hcmb_v3")
p2 = json.load(open(CC + "/picks2.json"))
SMOOTH = {19, 20, 38, 42, 43, 44, 62, 77, 86, 87, 88, 98, 113, 115}   # smooth portraits / pale sketches dropped from v1's list
COSTUME = {"aic_16558", "cma_119705", "cma_127573", "met_436001", "met_436015", "met_436017", "met_436322", "met_436616",
           "met_436622", "met_436625", "met_436628", "met_436256", "met_436258", "met_435869", "met_437869", "aic_111625",
           "cma_149565", "met_12446", "met_436297", "met_436533", "nga_195605", "nga_30211", "nga_41694", "nga_46057",
           "nga_46488", "nga_46500", "nga_46659", "nga_79", "nga_85", "nga_92996"}
keys = [k for i, k in enumerate(p2) if i not in SMOOTH] + json.load(open(CC + "/picks3.json"))
keys = [k for k in keys if k not in COSTUME] + json.load(open(CC + "/picks4.json"))
os.makedirs(OUT, exist_ok=True)
CAP = dict(C); CAP.update(C3); CAP.update(C4)
def devarnish(im, amt=0.5):
    a = np.asarray(im).astype(np.float32)
    L = a.mean(2); m = (L > 40) & (L < 215)
    mean = a[m].mean(0); g = mean.mean()
    gain = 1 + amt * (g / mean - 1)
    return Image.fromarray(np.clip(a * gain, 0, 255).astype(np.uint8))
def busiest(im, frac):
    g = np.asarray(im.convert("L").resize((96, int(96 * im.height / im.width)))).astype(np.float32)
    gy, gx = np.gradient(g); e = np.hypot(gx, gy)
    best, bc = -1, (0.5, 0.45)
    for cx in (0.3, 0.4, 0.5, 0.6, 0.7):
        for cy in (0.3, 0.4, 0.5, 0.6, 0.7):
            c = crop23(Image.fromarray(e), frac, cx, cy); s = np.asarray(c).mean()
            if s > best: best, bc = s, (cx, cy)
    return bc
def save(im, name, cap, maxside=1152):
    im = im.copy(); im.thumbnail((maxside, maxside), Image.LANCZOS)
    im.save("%s/%s.png" % (OUT, name)); open("%s/%s.txt" % (OUT, name), "w").write(cap)
n = 0
for k in keys:
    if not os.path.exists("%s/hires/%s.jpg" % (CC, k)) or k not in CAP: print("skip", k); continue
    im = Image.open("%s/hires/%s.jpg" % (CC, k)).convert("RGB")
    im = tone(devarnish(trim(im)), cut=0.5, sat=1.22, con=1.05)
    c = CAP[k].rstrip("."); low = c[0].lower() + c[1:]
    save(im, k, "A hcmb oil painting: %s." % c)
    save(crop23(im, 0.55, 0.5, 0.45), k + "_d", "A hcmb oil painting: a close-up detail of %s." % low)
    cx, cy = busiest(im, 0.35)
    save(crop23(im, 0.35, cx, cy), k + "_t", "A hcmb oil painting: a close-up detail of %s." % low)
    n += 1
print(n, "paintings,", 3 * n, "images")
