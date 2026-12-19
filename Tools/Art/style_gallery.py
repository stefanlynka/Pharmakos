"""Style gallery: every in-game card painting and every Hubris card draft in one zoomable grid, for flagging the
ones that match the ideal card style.

    python3 Tools/Art/style_gallery.py            # copies new art, then serves http://127.0.0.1:8766

Copies go to Claude/Art/style-pick/full/ (originals, for zooming in) and thumbs/ (small JPGs for the zoomed-out
grid); rerunning only copies what's new. Flags are saved as you click, to Claude/Art/style-pick/_flags.json
({image id: true}); the id says where each image came from ("ingame__Name" or "hubris__Name__r3__3012").

Grid: click flags/unflags, right-click (or Space over an image) opens it full size, Ctrl+wheel or +/- zooms,
F shows all / flagged / unflagged, L toggles labels.
"""
import glob, json, os, re, shutil, sys
from http.server import HTTPServer, SimpleHTTPRequestHandler
from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "Claude", "Art", "style-pick")
HUB = os.path.join(REPO, "Claude", "Art", "hubris")
CARD_GROUPS = ("Zeus deck", "Hubris cards", "Acolytes")
THUMB_W = 320
PORT = 8766


def collect():
    """Return the gallery entries, copying anything new into full/ and thumbs/."""
    os.makedirs(os.path.join(OUT, "full"), exist_ok=True)
    os.makedirs(os.path.join(OUT, "thumbs"), exist_ok=True)
    picks = {}
    if os.path.exists(os.path.join(HUB, "_picks.json")):
        for name, v in json.load(open(os.path.join(HUB, "_picks.json"))).items():
            if v.get("status") == "locked" and v.get("pick"):
                picks[os.path.normpath(os.path.join(REPO, v["pick"]))] = True
    entries = []
    for f in sorted(glob.glob(os.path.join(REPO, "Assets/Resources/Images/Cards/*"))):
        if f.endswith(".meta"):
            continue
        name = os.path.splitext(os.path.basename(f))[0]
        entries.append({"id": "ingame__" + name, "src": f, "group": "In game", "name": name, "label": name})
    items = json.load(open(os.path.join(HUB, "_items.json")))
    items = items["items"] if isinstance(items, dict) else items
    for group in CARD_GROUPS:
        for it in sorted((i for i in items if i["group"] == group), key=lambda i: i["name"]):
            for f in sorted(glob.glob(os.path.join(HUB, it["name"], "r*", "*.png"))):
                rnd = os.path.basename(os.path.dirname(f))
                stem = os.path.splitext(os.path.basename(f))[0]
                tail = stem.split("_")[-1]
                entries.append({"id": "hubris__%s__%s__%s" % (it["name"], rnd, re.sub(r"[^A-Za-z0-9]+", "-", stem.replace(it["name"], "").strip("_"))),
                                "src": f, "group": "Hubris: " + group, "name": it["name"],
                                "label": "%s %s %s" % (it["name"], rnd, tail), "picked": os.path.normpath(f) in picks})
    new = 0
    for e in entries:
        ext = os.path.splitext(e["src"])[1].lower()
        full = os.path.join(OUT, "full", e["id"] + ext)
        thumb = os.path.join(OUT, "thumbs", e["id"] + ".jpg")
        if not os.path.exists(full):
            shutil.copy2(e["src"], full)
            new += 1
        if not os.path.exists(thumb):
            im = Image.open(full).convert("RGB")
            im.thumbnail((THUMB_W, THUMB_W * 2))
            im.save(thumb, quality=86)
        with Image.open(full) as im:
            e["w"], e["h"] = im.size
        e["full"] = "full/" + e["id"] + ext
        e["thumb"] = "thumbs/" + e["id"] + ".jpg"
        del e["src"]
    print("%d images (%d newly copied) in %s" % (len(entries), new, OUT))
    return entries


PAGE = r"""<!doctype html><html><head><meta charset="utf-8"><title>Style gallery</title><style>
:root { --w: 160px; }
* { box-sizing: border-box; }
body { margin: 0; background: #141210; color: #ddd; font: 13px system-ui, sans-serif; }
header { position: sticky; top: 0; z-index: 5; display: flex; gap: 14px; align-items: center; flex-wrap: wrap;
  padding: 8px 12px; background: #1e1b18ee; border-bottom: 1px solid #333; }
header b { color: #f0c36a; }
header input[type=range] { width: 260px; }
header button, header select { background: #2b2722; color: #ddd; border: 1px solid #444; border-radius: 4px; padding: 3px 8px; }
#ref { height: 44px; border: 1px solid #555; cursor: zoom-in; }
#grid { display: grid; grid-template-columns: repeat(auto-fill, var(--w)); gap: 6px; padding: 10px; justify-content: center; }
.hd { grid-column: 1 / -1; padding: 14px 2px 2px; font-size: 16px; color: #f0c36a; border-bottom: 1px solid #3a342c; }
.c { position: relative; width: var(--w); cursor: pointer; border: 3px solid transparent; border-radius: 3px; background: #000; }
.c img { display: block; width: 100%; height: auto; }
.c.flag { border-color: #f0c36a; box-shadow: 0 0 0 2px #f0c36a55; }
.c.flag::after { content: "\2691"; position: absolute; top: 2px; right: 4px; font-size: 18px; color: #f0c36a; text-shadow: 0 0 4px #000; }
.c .pk { position: absolute; top: 3px; left: 3px; width: 9px; height: 9px; border-radius: 50%; background: #6ad06a; box-shadow: 0 0 3px #000; }
.c .lb { position: absolute; left: 0; right: 0; bottom: 0; padding: 2px 4px; font-size: 11px; background: #000a; color: #eee;
  white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
body.nolabels .lb { display: none; }
#lightbox { position: fixed; inset: 0; z-index: 10; background: #000e; display: none; align-items: center; justify-content: center; flex-direction: column; }
#lightbox img { max-width: 96vw; max-height: 90vh; image-rendering: auto; }
#lightbox div { margin-top: 6px; color: #ccc; }
</style></head><body>
<header>
  <span><b id="nflag">0</b> flagged / <span id="nshown">0</span> shown</span>
  <label>Zoom <input id="zoom" type="range" min="40" max="1400" value="160"></label>
  <select id="filter"><option value="all">All</option><option value="flag">Flagged</option><option value="unflag">Not flagged</option></select>
  <select id="source"><option value="all">In game + Hubris</option><option value="In game">In game only</option><option value="Hubris">Hubris drafts only</option><option value="picked">Hubris picks only</option></select>
  <button id="labels">Labels (L)</button>
  <span title="Reference: Shade">Shade: <img id="ref" src="full/ingame__Shade.png"></span>
  <span style="color:#888">click = flag · right-click / Space = full size · Ctrl+wheel or +/- = zoom · <span style="color:#6ad06a">●</span> = your locked pick</span>
</header>
<div id="grid"></div>
<div id="lightbox"><img id="lbimg"><div id="lbcap"></div></div>
<script>
let E = [], F = {}, hover = null;
const grid = document.getElementById("grid"), zoom = document.getElementById("zoom");
const cells = {};
async function load() {
  E = await (await fetch("index.json")).json();
  F = await (await fetch("flags")).json();
  let lastGroup = null;
  for (const e of E) {
    if (e.group !== lastGroup) {
      const h = document.createElement("div"); h.className = "hd"; h.dataset.group = e.group;
      h.textContent = e.group + " (" + E.filter(x => x.group === e.group).length + ")"; grid.appendChild(h); lastGroup = e.group;
    }
    const c = document.createElement("div"); c.className = "c"; c.dataset.id = e.id;
    c.style.aspectRatio = e.w + " / " + e.h;
    c.innerHTML = '<img loading="lazy"><div class="lb"></div>' + (e.picked ? '<div class="pk" title="your locked pick"></div>' : "");
    c.querySelector(".lb").textContent = e.label;
    c.onclick = () => toggle(e.id);
    c.oncontextmenu = ev => { ev.preventDefault(); open(e); };
    c.onmouseenter = () => hover = e; c.onmouseleave = () => { if (hover === e) hover = null; };
    grid.appendChild(c); cells[e.id] = c;
  }
  const z = +localStorage.getItem("zoom") || 160; zoom.value = z;
  setZoom(z); apply();
}
function src(e, w) { return (w * devicePixelRatio > 330) ? e.full : e.thumb; }
function setZoom(w, anchor) {
  w = Math.max(40, Math.min(1400, Math.round(w)));
  const a = anchor || centreCell(); const before = a ? a.getBoundingClientRect().top : 0;
  document.documentElement.style.setProperty("--w", w + "px"); zoom.value = w; localStorage.setItem("zoom", w);
  for (const e of E) { const img = cells[e.id].firstChild, s = src(e, w); if (img.getAttribute("src") !== s) img.src = s; }
  if (a) window.scrollBy(0, a.getBoundingClientRect().top - before);
}
function centreCell() {
  const el = document.elementFromPoint(innerWidth / 2, innerHeight / 2);
  return el && el.closest ? el.closest(".c") : null;
}
function toggle(id) {
  if (F[id]) delete F[id]; else F[id] = true;
  cells[id].classList.toggle("flag", !!F[id]);
  fetch("flags", {method: "POST", body: JSON.stringify({id: id, flag: !!F[id]})});
  count();
}
function shown(e) {
  const f = document.getElementById("filter").value, s = document.getElementById("source").value;
  if (f === "flag" && !F[e.id]) return false;
  if (f === "unflag" && F[e.id]) return false;
  if (s === "In game" && e.group !== "In game") return false;
  if (s === "Hubris" && e.group === "In game") return false;
  if (s === "picked" && !e.picked) return false;
  return true;
}
function apply() {
  const groups = {};
  for (const e of E) { const v = shown(e); cells[e.id].style.display = v ? "" : "none"; cells[e.id].classList.toggle("flag", !!F[e.id]); if (v) groups[e.group] = 1; }
  for (const h of grid.querySelectorAll(".hd")) h.style.display = groups[h.dataset.group] ? "" : "none";
  count();
}
function count() {
  document.getElementById("nflag").textContent = Object.keys(F).length;
  document.getElementById("nshown").textContent = E.filter(shown).length;
}
function open(e) {
  document.getElementById("lbimg").src = e.full;
  document.getElementById("lbcap").textContent = e.label + (F[e.id] ? "  ⚑ flagged" : "") + "   (F to flag, Esc to close)";
  document.getElementById("lightbox").style.display = "flex"; lbOpen = e;
}
let lbOpen = null;
function close() { document.getElementById("lightbox").style.display = "none"; lbOpen = null; }
document.getElementById("lightbox").onclick = close;
zoom.oninput = () => setZoom(+zoom.value);
document.getElementById("filter").onchange = apply;
document.getElementById("source").onchange = apply;
document.getElementById("labels").onclick = () => document.body.classList.toggle("nolabels");
document.getElementById("ref").onclick = () => open(E.find(e => e.id === "ingame__Shade"));
addEventListener("wheel", ev => {
  if (!ev.ctrlKey) return; ev.preventDefault();
  const el = document.elementFromPoint(ev.clientX, ev.clientY), a = el && el.closest ? el.closest(".c") : null;
  setZoom(+zoom.value * (ev.deltaY < 0 ? 1.15 : 1 / 1.15), a);
}, {passive: false});
addEventListener("keydown", ev => {
  if (ev.target.tagName === "SELECT") return;
  if (ev.key === "Escape") close();
  else if (ev.key === "+" || ev.key === "=") setZoom(+zoom.value * 1.25);
  else if (ev.key === "-") setZoom(+zoom.value / 1.25);
  else if (ev.key === "l" || ev.key === "L") document.body.classList.toggle("nolabels");
  else if (ev.key === " ") { ev.preventDefault(); if (lbOpen) close(); else if (hover) open(hover); }
  else if ((ev.key === "f" || ev.key === "F") && lbOpen) { toggle(lbOpen.id); open(lbOpen); }
  else if (ev.key === "f" || ev.key === "F") { const s = document.getElementById("filter"); s.selectedIndex = (s.selectedIndex + 1) % 3; apply(); }
});
load();
</script></body></html>"""


class Handler(SimpleHTTPRequestHandler):
    entries = []

    def __init__(self, *a, **k):
        super().__init__(*a, directory=OUT, **k)

    def log_message(self, *a):
        pass

    def send(self, body, ctype):
        b = body.encode() if isinstance(body, str) else body
        self.send_response(200)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(b)))
        self.end_headers()
        self.wfile.write(b)

    def do_GET(self):
        if self.path in ("/", "/index.html"):
            return self.send(PAGE, "text/html; charset=utf-8")
        if self.path == "/index.json":
            return self.send(json.dumps(self.entries), "application/json")
        if self.path == "/flags":
            return self.send(json.dumps(read_flags()), "application/json")
        return super().do_GET()

    def do_POST(self):
        if self.path != "/flags":
            self.send_error(404)
            return
        d = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        flags = read_flags()
        if d.get("flag"):
            flags[d["id"]] = True
        else:
            flags.pop(d["id"], None)
        tmp = os.path.join(OUT, "_flags.json.tmp")
        json.dump(flags, open(tmp, "w"), indent=1, sort_keys=True)
        os.replace(tmp, os.path.join(OUT, "_flags.json"))
        self.send("{}", "application/json")


def read_flags():
    p = os.path.join(OUT, "_flags.json")
    return json.load(open(p)) if os.path.exists(p) else {}


if __name__ == "__main__":
    Handler.entries = collect()
    if "--build-only" in sys.argv:
        sys.exit(0)
    print("serving http://127.0.0.1:%d" % PORT)
    HTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
