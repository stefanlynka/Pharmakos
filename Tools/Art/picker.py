#!/usr/bin/env python3
"""Draft picker: a small local web page for choosing between the drafts made for each piece of art.

    python3 Tools/Art/picker.py [--root Claude/Art/hubris] [--port 8765]

then open http://127.0.0.1:8765. Each item (a card, ritual, icon...) shows its latest round of drafts. Pick one and
lock it in, or flag the item for a redraft with a note saying what should change. Decisions go to <root>/_picks.json,
which the art workflow reads: locked picks are finished and installed, redraft notes become the next round.

Layout of <root>:
    _items.json                     the items, in order: name, title, group, kind, text, current art, rounds
    _picks.json                     written by this page: {name: {status, pick, note, round, at}}
    <name>/r<k>/*.png               round k's drafts (each with a .json sidecar from hecatomb_art.py)
    <name>/final.png                the finished pick, once made

Keys: Left/Right move between items, 1-8 select a draft, Enter locks the selection in, R writes a redraft note
(Ctrl+Enter sends it), Space or Z zooms the selected draft, N jumps to the next item waiting on you.
"""
import argparse
import datetime
import glob
import json
import mimetypes
import os
import re
import sys
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
LOCK = threading.Lock()


def load_json(path, default):
    try:
        with open(path) as f:
            return json.load(f)
    except (OSError, ValueError):
        return default


def save_json(path, data):
    tmp = path + ".tmp"
    with open(tmp, "w") as f:
        json.dump(data, f, indent=1)
    os.replace(tmp, path)


def rel(path):
    return os.path.relpath(path, REPO)


def state(root):
    items = load_json(os.path.join(root, "_items.json"), {"items": []}).get("items", [])
    picks = load_json(os.path.join(root, "_picks.json"), {})
    out = []
    for it in items:
        name = it["name"]
        rounds = []
        for d in sorted(glob.glob(os.path.join(root, name, "r*")), key=lambda p: int(re.sub(r"\D", "", os.path.basename(p)) or 0)):
            files = sorted(f for f in glob.glob(os.path.join(d, "*.png")) if not os.path.basename(f).startswith("_"))
            k = int(re.sub(r"\D", "", os.path.basename(d)) or 0)
            meta = next((r for r in it.get("rounds", []) if r.get("round") == k), {})
            rounds.append({"round": k, "files": [rel(f) for f in files], "subject": meta.get("subject", ""),
                           "note": meta.get("note", "")})
        final = os.path.join(root, name, "final.png")
        out.append(dict(it, rounds=rounds, pick=picks.get(name), final=rel(final) if os.path.exists(final) else None))
    return {"items": out}


PAGE = r"""<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><title>Hecatomb draft picker</title>
<style>
:root { --bg:#17130f; --panel:#221c16; --line:#3a3027; --ink:#e8dcc4; --dim:#9c8f78; --gold:#d6a84a; --blood:#b5332b; --ok:#6f9e5a; }
* { box-sizing:border-box; }
body { margin:0; background:var(--bg); color:var(--ink); font:14px/1.4 Georgia, "Times New Roman", serif; height:100vh; display:flex; flex-direction:column; }
header { display:flex; align-items:center; gap:16px; padding:10px 18px; border-bottom:1px solid var(--line); background:var(--panel); }
header h1 { font-size:22px; margin:0; font-weight:normal; letter-spacing:.5px; }
.badge { padding:2px 9px; border-radius:10px; font-size:12px; border:1px solid var(--line); color:var(--dim); }
.badge.locked { color:#cfe8c0; border-color:var(--ok); background:#2b3a24; }
.badge.redraft { color:#f3c9c4; border-color:var(--blood); background:#3a1f1c; }
.badge.drafting { color:var(--gold); border-color:#6b5427; }
.spacer { flex:1; }
.nav button, .actions button { background:#2d251d; color:var(--ink); border:1px solid var(--line); border-radius:6px; padding:6px 12px; font:inherit; cursor:pointer; }
.nav button:hover, .actions button:hover { border-color:var(--gold); }
main { flex:1; display:flex; min-height:0; }
#grid { flex:1; display:grid; grid-template-columns:repeat(4, 1fr); gap:12px; padding:14px; align-content:center; justify-content:center; overflow:auto; min-width:0; }
.draft { position:relative; border:2px solid transparent; border-radius:6px; cursor:pointer; background:#000; }
.draft img { width:100%; display:block; border-radius:4px; aspect-ratio:var(--ar, 2/3); object-fit:contain; }
.draft .n { position:absolute; top:6px; left:8px; font-size:15px; color:#fff; text-shadow:0 0 4px #000, 0 0 2px #000; }
.draft.sel { border-color:var(--gold); box-shadow:0 0 0 2px var(--gold); }
.draft.picked::after { content:"locked in"; position:absolute; bottom:6px; right:8px; font-size:12px; background:var(--ok); color:#111; padding:1px 7px; border-radius:8px; }
.empty { grid-column:1/-1; color:var(--dim); padding:60px; text-align:center; font-size:16px; }
aside { width:330px; border-left:1px solid var(--line); background:var(--panel); padding:14px; overflow:auto; display:flex; flex-direction:column; gap:12px; }
aside h3 { margin:0 0 4px; font-size:12px; text-transform:uppercase; letter-spacing:1px; color:var(--dim); font-weight:normal; }
.text { white-space:pre-wrap; font-size:15px; }
.thumbs { display:flex; gap:8px; }
.thumbs figure { margin:0; flex:1; }
.thumbs img { width:100%; border-radius:4px; display:block; }
.thumbs figcaption { font-size:11px; color:var(--dim); text-align:center; }
.subject { font-size:12px; color:var(--dim); font-style:italic; }
textarea { width:100%; min-height:90px; background:#120f0c; color:var(--ink); border:1px solid var(--line); border-radius:6px; padding:8px; font:inherit; resize:vertical; }
textarea:focus { outline:none; border-color:var(--blood); }
.actions { display:flex; gap:8px; flex-wrap:wrap; }
.actions .lock { border-color:var(--ok); }
.actions .redraft { border-color:var(--blood); }
.rounds { display:flex; gap:6px; flex-wrap:wrap; }
.rounds button { background:none; border:1px solid var(--line); color:var(--dim); border-radius:6px; padding:2px 8px; cursor:pointer; font:inherit; font-size:12px; }
.rounds button.on { color:var(--ink); border-color:var(--gold); }
.keys { font-size:11px; color:var(--dim); line-height:1.7; }
kbd { border:1px solid var(--line); border-radius:3px; padding:0 4px; font-size:11px; color:var(--ink); }
#list { display:flex; gap:3px; flex-wrap:wrap; }
#list span { width:10px; height:10px; border-radius:2px; background:#3a3027; cursor:pointer; }
#list span.locked { background:var(--ok); } #list span.redraft { background:var(--blood); } #list span.cur { outline:2px solid var(--gold); }
#zoom { position:fixed; inset:0; background:rgba(0,0,0,.92); display:none; align-items:center; justify-content:center; z-index:9; cursor:zoom-out; }
#zoom img { max-height:96vh; max-width:96vw; }
#toast { position:fixed; bottom:18px; left:50%; transform:translateX(-50%); background:#2d251d; border:1px solid var(--gold); padding:8px 16px; border-radius:8px; display:none; }
</style></head><body>
<header>
  <div class="nav"><button id="prev" title="Left arrow">&larr;</button></div>
  <div><div class="badge" id="group"></div></div>
  <h1 id="title">...</h1>
  <span class="badge" id="status"></span>
  <div class="spacer"></div>
  <div id="progress" class="badge"></div>
  <div class="nav"><button id="next" title="Right arrow">&rarr;</button></div>
</header>
<main>
  <div id="grid"></div>
  <aside>
    <div><h3>Card text</h3><div class="text" id="text"></div></div>
    <div class="thumbs"><figure id="curfig"><img id="current"><figcaption>in game now</figcaption></figure>
      <figure id="finfig"><img id="final"><figcaption>finished pick</figcaption></figure></div>
    <div><h3>Round</h3><div class="rounds" id="rounds"></div></div>
    <div><h3>Prompt subject</h3><div class="subject" id="subject"></div></div>
    <div class="actions"><button class="lock" id="lock">Lock in selection <kbd>Enter</kbd></button></div>
    <div><h3>Needs a redraft? Say what should change</h3>
      <textarea id="note" placeholder="e.g. one big eye in the middle of his forehead, stormier sky, less armour"></textarea></div>
    <div class="actions"><button class="redraft" id="redraft">Flag for redraft <kbd>Ctrl+Enter</kbd></button>
      <button id="clear">Clear decision</button></div>
    <div><h3>All items</h3><div id="list"></div></div>
    <div class="keys"><kbd>&larr;</kbd><kbd>&rarr;</kbd> items &nbsp; <kbd>1</kbd>-<kbd>8</kbd> select &nbsp; <kbd>Enter</kbd> lock in<br>
      <kbd>R</kbd> write a note &nbsp; <kbd>Ctrl+Enter</kbd> redraft &nbsp; <kbd>Space</kbd>/<kbd>Z</kbd> zoom<br>
      <kbd>N</kbd> next waiting on you &nbsp; <kbd>Esc</kbd> leave the note box</div>
  </aside>
</main>
<div id="zoom"><img></div><div id="toast"></div>
<script>
let S = {items: []}, idx = 0, sel = null, viewRound = null;
const $ = id => document.getElementById(id);
const img = p => p ? "/img?p=" + encodeURIComponent(p) : "";
function item() { return S.items[idx]; }
function latest(it) { return it.rounds.length ? it.rounds[it.rounds.length - 1] : null; }
function shown(it) { return it.rounds.find(r => r.round === viewRound) || latest(it); }
function status(it) {
  if (it.pick && it.pick.status === "redraft" && latest(it) && latest(it).round > it.pick.round) return null;
  return it.pick ? it.pick.status : null;
}
function waiting(it) { const st = status(it); return latest(it) && latest(it).files.length && !st; }
async function load() {
  const r = await fetch("/api/state"); const fresh = await r.json();
  const name = item() && item().name;
  S = fresh;
  if (name) { const i = S.items.findIndex(x => x.name === name); if (i >= 0) idx = i; }
  render(false);
}
function render(reset) {
  const it = item(); if (!it) { $("title").textContent = "No items yet"; return; }
  if (reset) { viewRound = null; sel = null; $("note").value = (it.pick && it.pick.status === "redraft" && status(it)) ? it.pick.note : ""; }
  const rd = shown(it), st = status(it);
  $("title").textContent = it.title || it.name;
  $("group").textContent = (it.group || "") + (it.kind ? " · " + it.kind : "");
  $("status").textContent = st === "locked" ? "locked in" : st === "redraft" ? "redraft requested" : (!rd || !rd.files.length) ? "drafting…" : "waiting on you";
  $("status").className = "badge " + (st || (!rd || !rd.files.length ? "drafting" : ""));
  const done = S.items.filter(x => status(x) === "locked").length;
  $("progress").textContent = `${idx + 1} / ${S.items.length} · ${done} locked`;
  $("text").textContent = it.text || "";
  $("current").src = img(it.current); $("curfig").style.display = it.current ? "" : "none";
  $("final").src = img(it.final); $("finfig").style.display = it.final ? "" : "none";
  $("subject").textContent = rd ? rd.subject + (rd.note ? "\n\nYour note: " + rd.note : "") : "";
  $("rounds").innerHTML = "";
  it.rounds.forEach(r => { const b = document.createElement("button"); b.textContent = "Round " + r.round;
    if (rd && r.round === rd.round) b.className = "on"; b.onclick = () => { viewRound = r.round; sel = null; render(false); }; $("rounds").appendChild(b); });
  const g = $("grid"); g.innerHTML = "";
  g.style.setProperty("--ar", it.aspect || "2/3");
  if (!rd || !rd.files.length) { g.innerHTML = '<div class="empty">Drafts for this one are still being painted. This page refreshes by itself.</div>'; }
  else rd.files.forEach((f, i) => {
    const d = document.createElement("div"); d.className = "draft";
    if (sel === i) d.classList.add("sel");
    if (it.pick && it.pick.status === "locked" && it.pick.pick === f) d.classList.add("picked");
    if (sel === null && it.pick && it.pick.pick === f && rd.round === it.pick.round) { sel = i; d.classList.add("sel"); }
    d.innerHTML = `<img loading="lazy" src="${img(f)}"><span class="n">${i + 1}</span>`;
    d.onclick = () => { sel = i; render(false); };
    d.ondblclick = () => { sel = i; zoom(); };
    g.appendChild(d);
  });
  fit();
  $("list").innerHTML = "";
  S.items.forEach((x, i) => { const s = document.createElement("span"); s.className = (status(x) || "") + (i === idx ? " cur" : "");
    s.title = x.title || x.name; s.onclick = () => go(i); $("list").appendChild(s); });
}
// Size the drafts so every one is fully visible: try each column count and keep the one with
// the biggest tiles that still fit the grid's width and height.
function fit() {
  const g = $("grid"), n = g.querySelectorAll(".draft").length;
  if (!n) { g.style.gridTemplateColumns = ""; return; }
  const [aw, ah] = (getComputedStyle(g).getPropertyValue("--ar") || "2/3").split("/").map(Number), ar = aw / ah;
  const gap = 12, pad = 28, W = g.clientWidth - pad, H = g.clientHeight - pad;
  let best = 0, bestCols = 4;
  for (let cols = 1; cols <= n; cols++) {
    const rows = Math.ceil(n / cols);
    const w = Math.min((W - gap * (cols - 1)) / cols - 4, ((H - gap * (rows - 1)) / rows - 4) * ar);
    if (w > best) { best = w; bestCols = cols; }
  }
  g.style.gridTemplateColumns = `repeat(${bestCols}, ${Math.max(40, Math.floor(best))}px)`;
}
window.addEventListener("resize", fit);
function go(i) { idx = (i + S.items.length) % S.items.length; render(true); }
function toast(t) { const e = $("toast"); e.textContent = t; e.style.display = "block"; clearTimeout(e._t); e._t = setTimeout(() => e.style.display = "none", 1600); }
async function decide(body) {
  const it = item(), rd = shown(it);
  body.name = it.name; body.round = rd ? rd.round : 0;
  await fetch("/api/pick", {method: "POST", headers: {"Content-Type": "application/json"}, body: JSON.stringify(body)});
  await load();
}
async function lock() {
  const rd = shown(item()); if (!rd || sel === null || !rd.files[sel]) { toast("Select a draft first (1-8)"); return; }
  await decide({status: "locked", pick: rd.files[sel], note: ""}); toast("Locked in"); next(true);
}
async function redraft() {
  const note = $("note").value.trim(); if (!note) { toast("Write what should change first"); $("note").focus(); return; }
  const rd = shown(item());
  await decide({status: "redraft", pick: rd && sel !== null ? rd.files[sel] : null, note}); $("note").blur(); toast("Flagged for redraft"); next(true);
}
function next(onlyWaiting) {
  if (!onlyWaiting) return go(idx + 1);
  for (let k = 1; k <= S.items.length; k++) { const i = (idx + k) % S.items.length; if (waiting(S.items[i])) return go(i); }
  go(idx + 1);
}
function zoom() { const rd = shown(item()); if (!rd || sel === null) return; const z = $("zoom"); z.querySelector("img").src = img(rd.files[sel]); z.style.display = "flex"; }
$("zoom").onclick = () => $("zoom").style.display = "none";
$("prev").onclick = () => go(idx - 1); $("next").onclick = () => go(idx + 1);
$("lock").onclick = lock; $("redraft").onclick = redraft;
$("clear").onclick = async () => { await decide({status: null}); toast("Cleared"); };
document.addEventListener("keydown", e => {
  if (e.target === $("note")) {
    if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) { e.preventDefault(); redraft(); }
    else if (e.key === "Escape") $("note").blur();
    return;
  }
  if ($("zoom").style.display === "flex" && (e.key === "Escape" || e.key === " " || e.key === "z")) { e.preventDefault(); $("zoom").style.display = "none"; return; }
  const n = parseInt(e.key, 10);
  if (n >= 1 && n <= 9) { const rd = shown(item()); if (rd && rd.files[n - 1]) { sel = n - 1; render(false); } }
  else if (e.key === "ArrowRight") go(idx + 1);
  else if (e.key === "ArrowLeft") go(idx - 1);
  else if (e.key === "Enter") { e.preventDefault(); lock(); }
  else if (e.key === "r" || e.key === "R") { e.preventDefault(); $("note").focus(); }
  else if (e.key === " " || e.key === "z") { e.preventDefault(); zoom(); }
  else if (e.key === "n" || e.key === "N") next(true);
});
load().then(() => { const i = S.items.findIndex(waiting); if (i >= 0) go(i); else render(true); });
setInterval(() => { if (document.activeElement !== $("note")) load(); }, 5000);
</script></body></html>
"""


def make_handler(root):
    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *a):
            pass

        def send(self, code, body, ctype="application/json"):
            if isinstance(body, str):
                body = body.encode()
            self.send_response(code)
            self.send_header("Content-Type", ctype)
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(body)

        def do_GET(self):
            u = urlparse(self.path)
            if u.path == "/":
                return self.send(200, PAGE, "text/html; charset=utf-8")
            if u.path == "/api/state":
                return self.send(200, json.dumps(state(root)))
            if u.path == "/img":
                p = parse_qs(u.query).get("p", [""])[0]
                full = os.path.realpath(os.path.join(REPO, p))
                if not full.startswith(REPO + os.sep) or not os.path.isfile(full):
                    return self.send(404, "{}")
                with open(full, "rb") as f:
                    return self.send(200, f.read(), mimetypes.guess_type(full)[0] or "application/octet-stream")
            self.send(404, "{}")

        def do_POST(self):
            if urlparse(self.path).path != "/api/pick":
                return self.send(404, "{}")
            try:
                body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")
                name = str(body["name"])
            except (ValueError, KeyError):
                return self.send(400, "{}")
            path = os.path.join(root, "_picks.json")
            with LOCK:
                picks = load_json(path, {})
                if body.get("status") in ("locked", "redraft"):
                    picks[name] = {"status": body["status"], "pick": body.get("pick"), "note": body.get("note", ""),
                                   "round": body.get("round", 0),
                                   "at": datetime.datetime.now().isoformat(timespec="seconds")}
                else:
                    picks.pop(name, None)
                save_json(path, picks)
            self.send(200, "{}")

    return Handler


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--root", default=os.path.join(REPO, "Claude", "Art", "hubris"))
    ap.add_argument("--port", type=int, default=8765)
    ap.add_argument("--host", default="127.0.0.1")
    a = ap.parse_args()
    root = os.path.abspath(a.root)
    os.makedirs(root, exist_ok=True)
    srv = ThreadingHTTPServer((a.host, a.port), make_handler(root))
    print("Draft picker on http://%s:%d  (items: %s)" % (a.host, a.port, rel(root)), flush=True)
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    sys.exit(main())
