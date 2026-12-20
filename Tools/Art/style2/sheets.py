"""Number every CC0 candidate and lay them out 8x5 per sheet for curation. Writes sheets/_NN.jpg + order.json"""
import json, glob, os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
idx = {}
for f in ("index.json", "cma_index.json"):
    if os.path.exists(f): idx.update(json.load(open(f)))
keys = sorted(k for k in idx if os.path.exists(idx[k]["file"]))
old = json.load(open("order.json")) if os.path.exists("order.json") else []
order = old + [k for k in keys if k not in old]
json.dump(order, open("order.json", "w"), indent=0)
C, R, S = 8, 5, 200
for p in range(0, len(order), C * R):
    sh = Image.new("RGB", (C * S, R * (S + 14)), (20, 20, 20)); d = ImageDraw.Draw(sh)
    for i, k in enumerate(order[p:p + C * R]):
        try:
            im = Image.open(idx[k]["file"]).convert("RGB"); im.thumbnail((S, S))
        except Exception:
            continue
        x, y = (i % C) * S, (i // C) * (S + 14)
        sh.paste(im, (x + (S - im.width) // 2, y + 14 + (S - im.height) // 2))
        d.text((x + 2, y), "%d %s" % (p + i, idx[k]["artist"].split(",")[0].split("(")[0][-18:]), fill=(255, 220, 0))
    sh.save("sheets/_%02d.jpg" % (p // (C * R)), quality=85)
print(len(order), "candidates,", (len(order) + C * R - 1) // (C * R), "sheets")
