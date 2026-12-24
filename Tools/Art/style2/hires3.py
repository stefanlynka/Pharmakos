import json, os, time, urllib.request, io
from PIL import Image
Image.MAX_IMAGE_PIXELS = 400_000_000
UA = {"User-Agent": "hecatomb-art-research/1.0", "AIC-User-Agent": "hecatomb-art-research"}
DROP = {"aic_81501", "met_436949", "cma_111691", "cma_124796", "cma_127746", "cma_97170", "cma_129386", "cma_95264", "met_437792", "cma_97141"}
picks = json.load(open("picks3.json")); NGA = json.load(open("index_nga.json"))
def get(url):
    for a in range(3):
        try:
            return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=90).read()
        except Exception as e:
            err = e; time.sleep(4)
    print("  fail", url, err); return None
ok = 0
for k in picks:
    out = "hires/%s.jpg" % k
    if os.path.exists(out): ok += 1; continue
    src, i = k.split("_")
    url = None
    if src == "aic":
        d = get("https://api.artic.edu/api/v1/artworks/%s?fields=image_id" % i)
        if d: url = "https://www.artic.edu/iiif/2/%s/full/1686,/0/default.jpg" % json.loads(d)["data"]["image_id"]
    elif src == "met":
        d = get("https://collectionapi.metmuseum.org/public/collection/v1/objects/%s" % i)
        if d: url = json.loads(d).get("primaryImage")
    elif src == "nga":
        url = NGA[k]["iiif"] + "/full/!1600,1600/0/default.jpg"
    else:
        d = get("https://openaccess-api.clevelandart.org/api/artworks/%s" % i)
        if d:
            im = json.loads(d)["data"].get("images") or {}
            url = (im.get("print") or im.get("full") or im.get("web") or {}).get("url")
    data = get(url) if url else None
    if not data: continue
    im = Image.open(io.BytesIO(data)).convert("RGB")
    im.thumbnail((2048, 2048), Image.LANCZOS)
    im.save(out, quality=94); ok += 1
    print(k, im.size, flush=True)
print("done", ok, "of", len(picks))

