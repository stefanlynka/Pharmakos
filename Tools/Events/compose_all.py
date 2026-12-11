"""Compose every event's krater frieze from its panels in Tools/Events/gen/panels.

Panels are named <Event>_<i>.png: 0 is the scene, 1 + n is option n (prompts in gen/panels/prompts.md). Each frieze
is written to Assets/Resources/Images/Events/Friezes/<Event>.png with compose_frieze.py --fit, which finds the ground
lines and trims borders itself. Pandora was laid out by hand before --fit existed; its command is in prompts.md.

    python Tools/Events/compose_all.py             # every event
    python Tools/Events/compose_all.py Medusa Zeus # just these
"""
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PANELS = os.path.join(HERE, "gen", "panels")
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "Images", "Events", "Friezes")

# event -> number of options (the frieze has one more panel, the scene)
EVENTS = {
    "Belleraphon": 2,
    "Demeter": 4,
    "Leander": 2,
    "Lynceus": 2,
    "Medusa": 2,
    "Narcissus": 2,
    "Penelope": 2,
    "Prometheus": 3,
    "Psyche": 2,
    "Pygmalion": 2,
    "Tiresias": 2,
    "Zeus": 2,
}

# event -> ["panelIndex:x0,y0,x1,y1", ...] boxes painted out of the source panels (stray signatures, specks)
BLACKOUTS = {
    "Leander": ["0:0,0,1340,85"],  # paper specks along the scene's top edge
}


def compose(event):
    count = EVENTS[event] + 1
    panels = [os.path.join(PANELS, "%s_%d.png" % (event, i)) for i in range(count)]
    missing = [p for p in panels if not os.path.exists(p)]
    if missing:
        print("skip", event, "- missing", ", ".join(os.path.basename(p) for p in missing))
        return False
    cmd = [sys.executable, os.path.join(HERE, "compose_frieze.py"), os.path.join(OUT, event + ".png"), *panels, "--fit"]
    for b in BLACKOUTS.get(event, []):
        cmd += ["--blackout", b]
    subprocess.run(cmd, check=True, cwd=HERE)
    return True


def main():
    names = sys.argv[1:] or list(EVENTS)
    for n in names:
        compose(n)


if __name__ == "__main__":
    main()
