"""Summarises the Hubris turn log: where good turns land, so the Hecatomb line can be set from real play.

Reads Claude/Hubris/hubris_log.csv (written by HubrisLog in the editor; a dev build writes hubris_log.csv in its
persistentDataPath, pass it with --log). By default only the developer's own runs count (mode "run"); --modes widens it
(run, tutorial, chamber, soak, clip). Writes Claude/Hubris/hubris_report.md and prints it.

    python Tools/Hubris/hubris_report.py [--log <csv>] [--modes run,tutorial] [--out <md>]

"hubris" is what counted toward the line (sated gods' rituals and fights without Hecatombs count 0); "spent" is every
offering the player's rituals took that turn. Lines are compared against "spent", the number the design is about.
"""
import argparse
import csv
import os
import statistics
from collections import defaultdict

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEFAULT_LOG = os.path.join(ROOT, "Claude", "Hubris", "hubris_log.csv")
DEFAULT_OUT = os.path.join(ROOT, "Claude", "Hubris", "hubris_report.md")
CANDIDATE_LINES = [10, 15, 20, 25, 30, 35, 40, 45, 50, 60]


def num(value):
    try:
        return int(value)
    except (TypeError, ValueError):
        return 0


def pct(values, q):
    if not values:
        return 0
    values = sorted(values)
    k = (len(values) - 1) * q
    lo, hi = int(k), min(int(k) + 1, len(values) - 1)
    return values[lo] + (values[hi] - values[lo]) * (k - lo)


def bar(count, total, width=30):
    if total == 0:
        return ""
    return "#" * max(1 if count else 0, round(width * count / total))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--log", default=DEFAULT_LOG)
    ap.add_argument("--modes", default="run")
    ap.add_argument("--out", default=DEFAULT_OUT)
    args = ap.parse_args()
    modes = set(m.strip() for m in args.modes.split(","))

    if not os.path.exists(args.log):
        print("No log yet at " + args.log + ": play a run in the editor first.")
        return
    with open(args.log, newline="", encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f) if r.get("mode") in modes]

    turns = [r for r in rows if r["kind"] == "turn"]
    events = [r for r in rows if r["kind"] != "turn"]
    out = []
    w = out.append
    w("# Hubris report")
    w("")
    w("Modes: " + ", ".join(sorted(modes)) + ". Source: `" + os.path.relpath(args.log, ROOT) + "`.")
    w("")
    if not turns:
        w("No turns logged in these modes yet.")
        text = "\n".join(out)
        print(text)
        return

    runs = sorted(set(r["run"] for r in turns))
    fights = defaultdict(list)  # (run, act, fight, enemy) -> turns
    for r in turns:
        fights[(r["run"], r["act"], r["fight"], r["enemy"])].append(r)
    ritual_turns = [r for r in turns if num(r["rituals_used"]) > 0]
    spent = [num(r["spent"]) for r in ritual_turns]

    w("## Overview")
    w("")
    w("| | |")
    w("|---|---|")
    w("| Runs | %d |" % len(runs))
    w("| Fights | %d |" % len(fights))
    w("| Player turns | %d |" % len(turns))
    w("| Turns with a ritual | %d (%.0f%%) |" % (len(ritual_turns), 100.0 * len(ritual_turns) / len(turns)))
    if spent:
        w("| Offerings per ritual turn: median / 90th pct / best | %.0f / %.0f / %d |"
          % (statistics.median(spent), pct(spent, 0.9), max(spent)))
    w("| Hecatombs | %d |" % sum(1 for e in events if e["kind"] == "hecatomb"))
    w("")

    w("## Offerings spent on rituals in one turn (turns with a ritual)")
    w("")
    buckets = [(1, 4), (5, 9), (10, 14), (15, 19), (20, 24), (25, 29), (30, 39), (40, 49), (50, 10 ** 6)]
    w("```")
    for lo, hi in buckets:
        n = sum(1 for v in spent if lo <= v <= hi)
        label = ("%d+" % lo) if hi >= 10 ** 6 else ("%d-%d" % (lo, hi))
        w("%-6s %4d  %s" % (label, n, bar(n, len(spent))))
    w("```")
    w("")

    best_by_fight = {k: max(num(t["spent"]) for t in v) for k, v in fights.items()}
    w("## How often a line would be crossed")
    w("")
    w("Share of fights whose best turn reaches the line, and Hecatombs per run if every such fight made one (ignoring")
    w("the line rising after each, and sated gods).")
    w("")
    w("| Line | Fights reaching it | Per run |")
    w("|---|---|---|")
    for line in CANDIDATE_LINES:
        n = sum(1 for v in best_by_fight.values() if v >= line)
        w("| %d | %d of %d (%.0f%%) | %.1f |" % (line, n, len(best_by_fight), 100.0 * n / len(best_by_fight), n / max(1, len(runs))))
    w("")

    w("## Best turn by act")
    w("")
    by_act = defaultdict(list)
    for (run, act, fight, enemy), best in best_by_fight.items():
        by_act[act].append(best)
    w("| Act | Fights | Median best turn | 90th pct | Highest |")
    w("|---|---|---|---|---|")
    for act in sorted(by_act, key=num):
        v = by_act[act]
        w("| %s | %d | %.0f | %.0f | %d |" % (act, len(v), statistics.median(v), pct(v, 0.9), max(v)))
    w("")

    w("## Runs")
    w("")
    w("| Run | Fights | Best turn | Rituals seen |")
    w("|---|---|---|---|")
    for run in runs:
        rt = [t for t in turns if t["run"] == run]
        rituals = sorted(set(x for t in rt for x in (t["minor"], t["major"]) if x))
        w("| %s | %d | %d | %s |" % (run, len(set((t["act"], t["fight"], t["enemy"]) for t in rt)),
                                      max(num(t["spent"]) for t in rt), ", ".join(rituals)))
    w("")

    w("## The ten biggest turns")
    w("")
    w("| Spent | Blood / Bone / Crop / Scroll | Rituals | Enemy | Act, fight, turn | Left unspent |")
    w("|---|---|---|---|---|---|")
    for r in sorted(ritual_turns, key=lambda r: -num(r["spent"]))[:10]:
        w("| %s | %s / %s / %s / %s | %s | %s | %s, %s, %s | %s |" % (
            r["spent"], r["blood"], r["bone"], r["crop"], r["scroll"], r["rituals"].replace("+", ", "),
            r["enemy"], r["act"], r["fight"], r["turn"], r["unspent"]))
    w("")

    if events:
        w("## Hubris events")
        w("")
        for e in events:
            if e["kind"] in ("hecatomb", "arrival", "enemy fell"):
                w("- %s %s (act %s, fight %s, turn %s): %s" % (e["utc"], e["kind"], e["act"], e["fight"], e["turn"], e["detail"]))
        w("")

    text = "\n".join(out)
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as f:
        f.write(text + "\n")
    print(text)


if __name__ == "__main__":
    main()
