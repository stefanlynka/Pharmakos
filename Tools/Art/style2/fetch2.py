"""More CC0 candidates for loose, thick-impasto painters. Same three open-access sources. -> raw/ + index2.json"""
import json, os, sys, time, urllib.request, urllib.parse
UA = {"User-Agent": "hecatomb-art-research/1.0", "AIC-User-Agent": "hecatomb-art-research"}
ARTISTS = ["Monticelli", "Diaz de la Peña", "Ryder", "Blakelock", "Daumier", "Delacroix", "Constable", "Turner",
           "Mancini", "Corinth", "Redon", "Ziem", "Géricault", "Guardi", "Magnasco", "Fortuny", "Dupré", "Courbet",
           "Moreau", "Böcklin", "Stuck", "Van Gogh", "Rouault", "Fetti", "Crespi", "Mastroianni", "Carrière",
           "Fantin-Latour", "Michel", "Diaz", "Isabey", "Decamps", "Rembrandt", "Hals", "Goya", "Daubigny", "Vollon",
           "Ribot", "Bonvin", "Couture", "Chassériau", "Tassaert", "Sargent", "Zorn", "Sorolla", "Boldini", "Inness",
           "Kuehl", "Leibl", "Trübner", "Schuch", "Menzel", "Liebermann", "Slevogt", "Segantini", "Whistler"]
idx = json.load(open("index2.json")) if os.path.exists("index2.json") else {}
known = set(idx)
for f in ("index.json", "cma_index.json"):
    if os.path.exists(f): known |= set(json.load(open(f)))
def get(url):
    for a in range(3):
        try: return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=40).read()
        except Exception: time.sleep(3)
def save(key, url, meta):
    if key in known: return 0
    d = get(url)
    if not d or len(d) < 20000: return 0
    open("raw/%s.jpg" % key, "wb").write(d); meta["file"] = "raw/%s.jpg" % key; idx[key] = meta; known.add(key); return 1
def last(a): return a.split()[-1].lower()
for a in ARTISTS:
    n = 0
    d = get("https://api.artic.edu/api/v1/artworks/search?" + urllib.parse.urlencode({"q": a, "query[term][is_public_domain]": "true", "limit": 80,
            "fields": "id,title,artist_title,image_id,medium_display,classification_title,is_public_domain"}))
    for o in (json.loads(d)["data"] if d else []):
        if o.get("image_id") and o.get("is_public_domain") and "paint" in (o.get("classification_title") or "") \
           and "oil" in (o.get("medium_display") or "").lower() and last(a) in (o.get("artist_title") or "").lower():
            n += save("aic_%d" % o["id"], "https://www.artic.edu/iiif/2/%s/full/843,/0/default.jpg" % o["image_id"],
                      {"src": "Art Institute of Chicago", "licence": "CC0", "title": o["title"], "artist": o["artist_title"]})
    d = get("https://collectionapi.metmuseum.org/public/collection/v1.1/search?" + urllib.parse.urlencode(
            {"isPublicDomain": "true", "hasImages": "true", "artistOrCulture": "true", "q": a, "limit": 80, "medium": "Paintings"}))
    for i in ((json.loads(d).get("objectIDs") or []) if d else []):
        if "met_%d" % i in known: continue
        o = get("https://collectionapi.metmuseum.org/public/collection/v1/objects/%d" % i)
        if not o: continue
        o = json.loads(o)
        if o.get("isPublicDomain") and o.get("primaryImageSmall") and "oil" in (o.get("medium") or "").lower() \
           and last(a) in (o.get("artistDisplayName") or "").lower():
            n += save("met_%d" % i, o["primaryImageSmall"], {"src": "The Met", "licence": "CC0", "title": o["title"], "artist": o["artistDisplayName"]})
    d = get("https://openaccess-api.clevelandart.org/api/artworks/?" + urllib.parse.urlencode({"type": "Painting", "cc0": 1, "has_image": 1, "q": a, "limit": 80}))
    for o in (json.loads(d)["data"] if d else []):
        cr = " ".join(c.get("description", "") for c in (o.get("creators") or []))
        url = ((o.get("images") or {}).get("web") or {}).get("url")
        if url and o.get("share_license_status") == "CC0" and "oil" in (o.get("technique") or "").lower() and last(a) in cr.lower():
            n += save("cma_%d" % o["id"], url, {"src": "Cleveland Museum of Art", "licence": "CC0", "title": o["title"], "artist": cr[:80]})
    print(a, n, "total new", len(idx), flush=True)
    json.dump(idx, open("index2.json", "w"), indent=1)
