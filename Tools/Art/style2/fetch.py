"""Collect CC0 public-domain painting candidates (Art Institute of Chicago + The Met). Writes raw/<src>_<id>.jpg + index.json"""
import json, os, sys, time, urllib.request, urllib.parse
UA = {"User-Agent": "hecatomb-art-research/1.0", "AIC-User-Agent": "hecatomb-art-research"}
ARTISTS = ["Eugène Delacroix", "Théodore Gericault", "Francisco de Goya", "Peter Paul Rubens", "Giovanni Battista Tiepolo",
           "Gustave Moreau", "Arnold Böcklin", "Albert Pinkham Ryder", "Honoré Daumier", "Adolphe Monticelli",
           "Joseph Mallord William Turner", "Rembrandt", "Jusepe de Ribera", "Salvator Rosa", "Jean Honoré Fragonard",
           "Narcisse Díaz de la Peña", "Thomas Couture", "Alexandre Gabriel Decamps", "Gustave Courbet", "John Martin",
           "Henry Fuseli", "George Frederic Watts", "Franz von Stuck", "John Singer Sargent", "Frans Hals", "El Greco",
           "Tintoretto", "Titian", "Diego Velázquez", "Anthony van Dyck", "Jacopo Bassano", "Luca Giordano",
           "Gaspard Dughet", "Jean-Baptiste-Camille Corot", "Rosa Bonheur", "Carle Vernet", "Horace Vernet",
           "Antoine-Jean Gros", "Pierre-Paul Prud'hon", "Anne-Louis Girodet", "William Etty", "Jean-François Millet",
           "Paul Cézanne", "Édouard Manet", "Odilon Redon", "Ilya Repin", "Anders Zorn", "Joaquín Sorolla"]
idx = json.load(open("index.json")) if os.path.exists("index.json") else {}
def get(url):
    for a in range(3):
        try:
            return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=40).read()
        except Exception as e:
            time.sleep(3)
    return None
def save_img(key, url, meta):
    p = "raw/%s.jpg" % key
    if key in idx and os.path.exists(p): return
    data = get(url)
    if not data or len(data) < 20000: return
    open(p, "wb").write(data); meta["file"] = p; idx[key] = meta
def aic(artist):
    q = urllib.parse.urlencode({"q": artist, "query[term][is_public_domain]": "true", "limit": 60,
                                "fields": "id,title,artist_title,image_id,date_end,medium_display,classification_title,is_public_domain"})
    d = get("https://api.artic.edu/api/v1/artworks/search?" + q)
    if not d: return 0
    n = 0
    for a in json.loads(d)["data"]:
        if not a.get("image_id") or not a.get("is_public_domain"): continue
        if "paint" not in (a.get("classification_title") or "") or "oil" not in (a.get("medium_display") or "").lower(): continue
        if artist.split()[-1].lower() not in (a.get("artist_title") or "").lower(): continue
        save_img("aic_%d" % a["id"], "https://www.artic.edu/iiif/2/%s/full/843,/0/default.jpg" % a["image_id"],
                 {"src": "Art Institute of Chicago", "licence": "CC0", "title": a["title"], "artist": a["artist_title"], "date": a.get("date_end")}); n += 1
    return n
def met(artist):
    q = urllib.parse.urlencode({"isPublicDomain": "true", "hasImages": "true", "artistOrCulture": "true", "q": artist})
    d = get("https://collectionapi.metmuseum.org/public/collection/v1.1/search?" + q + "&limit=80&medium=Paintings")
    if not d: return 0
    ids = (json.loads(d).get("objectIDs") or [])[:60]
    n = 0
    for i in ids:
        o = get("https://collectionapi.metmuseum.org/public/collection/v1/objects/%d" % i)
        if not o: continue
        o = json.loads(o)
        if not o.get("isPublicDomain") or not o.get("primaryImageSmall"): continue
        if "oil" not in (o.get("medium") or "").lower() or o.get("classification") not in ("Paintings", ""): continue
        if artist.split()[-1].lower() not in (o.get("artistDisplayName") or "").lower(): continue
        save_img("met_%d" % i, o["primaryImageSmall"], {"src": "The Met", "licence": "CC0", "title": o["title"],
                 "artist": o["artistDisplayName"], "date": o.get("objectEndDate")}); n += 1
    return n
for a in ARTISTS:
    na = aic(a); nm = met(a)
    print(a, "aic", na, "met", nm, "total", len(idx), flush=True)
    json.dump(idx, open("index.json", "w"), indent=1)
