"""Cleveland Museum of Art open access (CC0) painting candidates -> raw/cma_<id>.jpg + cma_index.json"""
import json, os, time, urllib.request, urllib.parse
UA = {"User-Agent": "hecatomb-art-research/1.0"}
ARTISTS = ["Delacroix", "Géricault", "Goya", "Rubens", "Tiepolo", "Magnasco", "Monticelli", "Ryder", "Turner", "Daumier",
           "Díaz de la Peña", "Decamps", "Couture", "Fragonard", "Moreau", "Böcklin", "Salvator Rosa", "Giordano",
           "Sebastiano Ricci", "Chassériau", "Constable", "Courbet", "Corot", "Millet", "Daubigny", "Rousseau",
           "Schreyer", "Fromentin", "Cole", "Blakelock", "Inness", "Fuseli", "West", "Etty", "Watts", "Rembrandt",
           "Ribera", "Tintoretto", "Titian", "El Greco", "Bassano", "Hals", "van Dyck", "Gros", "Vernet", "Bonheur",
           "Michel", "Dupré", "Zorn", "Sorolla", "Repin", "Sargent", "Manet", "Redon", "Cézanne", "Stuck", "Martin"]
idx = json.load(open("cma_index.json")) if os.path.exists("cma_index.json") else {}
def get(url):
    for a in range(3):
        try:
            return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=40).read()
        except Exception:
            time.sleep(3)
    return None
for a in ARTISTS:
    q = urllib.parse.urlencode({"type": "Painting", "cc0": 1, "has_image": 1, "q": a, "limit": 60})
    d = get("https://openaccess-api.clevelandart.org/api/artworks/?" + q)
    n = 0
    for o in (json.loads(d)["data"] if d else []):
        creators = " ".join(c.get("description", "") for c in (o.get("creators") or []))
        if a.split()[-1].lower() not in creators.lower(): continue
        if o.get("share_license_status") != "CC0": continue
        if "oil" not in (o.get("technique") or "").lower(): continue
        url = ((o.get("images") or {}).get("web") or {}).get("url")
        key = "cma_%d" % o["id"]
        if not url or key in idx: continue
        data = get(url)
        if not data or len(data) < 20000: continue
        open("raw/%s.jpg" % key, "wb").write(data)
        idx[key] = {"src": "Cleveland Museum of Art", "licence": "CC0", "title": o["title"], "artist": creators[:80],
                    "date": o.get("creation_date"), "file": "raw/%s.jpg" % key}
        n += 1
    print(a, n, "total", len(idx), flush=True)
    json.dump(idx, open("cma_index.json", "w"), indent=1)
