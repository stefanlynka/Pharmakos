"""National Gallery of Art open-access (CC0) oil paintings by the target painters -> raw/nga_<id>.jpg + index_nga.json.
Needs objects.csv and published_images.csv from github.com/NationalGalleryOfArt/opendata in ./nga/.
Only images with openaccess=1 are taken (NGA releases those as CC0)."""
import csv, json, os, urllib.request
csv.field_size_limit(10**9)
ART = ["Monticelli", "Díaz", "Diaz", "Ryder", "Blakelock", "Daumier", "Delacroix", "Constable", "Turner", "Mancini", "Corinth", "Redon",
       "Ziem", "Géricault", "Gericault", "Guardi", "Magnasco", "Fortuny", "Dupré", "Courbet", "Moreau", "Böcklin", "Gogh", "Fetti",
       "Crespi", "Carrière", "Fantin", "Isabey", "Decamps", "Rembrandt", "Hals", "Goya", "Daubigny", "Vollon", "Ribot", "Bonvin",
       "Couture", "Chassériau", "Sargent", "Zorn", "Sorolla", "Boldini", "Rubens", "Tiepolo", "Tintoretto", "El Greco", "Fragonard",
       "Gros", "Vernet", "Bonheur", "Millet", "Rosa", "Giordano", "Ricci", "Bassano", "Inness", "Homer", "Cole", "Allston", "Doré"]
objs = {}
for r in csv.DictReader(open("nga/objects.csv", encoding="utf-8")):
    if r["classification"] != "Painting" or "oil" not in r["medium"].lower(): continue
    a = r["attribution"]
    if not any(x in a for x in ART) or any(x in a for x in ("Follower", "Circle of", "Style of", "Imitator", "after ")): continue
    objs[r["objectid"]] = {"title": r["title"], "artist": a, "date": r["displaydate"]}
imgs = {r["depictstmsobjectid"]: r["iiifurl"] for r in csv.DictReader(open("nga/published_images.csv", encoding="utf-8"))
        if r["depictstmsobjectid"] in objs and r["viewtype"] == "primary" and r["openaccess"] == "1"}
idx = json.load(open("index_nga.json")) if os.path.exists("index_nga.json") else {}
for oid, url in imgs.items():
    k = "nga_%s" % oid
    if k in idx: continue
    d = urllib.request.urlopen(urllib.request.Request(url + "/full/!700,700/0/default.jpg", headers={"User-Agent": "hecatomb-art-research/1.0"}), timeout=40).read()
    open("raw/%s.jpg" % k, "wb").write(d)
    idx[k] = dict(objs[oid], src="National Gallery of Art", licence="CC0", file="raw/%s.jpg" % k, iiif=url)
json.dump(idx, open("index_nga.json", "w"), indent=1)
print(len(idx))
