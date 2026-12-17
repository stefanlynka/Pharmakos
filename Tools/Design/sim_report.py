"""Tables from DuelSim batches (Assets/Scripts/Dev/DuelSim.cs) for design notes.

    python Tools/Design/sim_report.py <batch> [--group-by enemy|variant] [--baseline NAME]

Reads Claude/Design/Sim/<batch>_fights.csv and _turns.csv. Matchup names are "<variant> vs <enemy>" (the batches in
Docs/Design/README.md are named that way), so results can be grouped by either side. With --baseline, each variant's
win rate and margin are shown against that variant's, fight for fight where seeds are paired.

Margin: +HP left (as a share of the player's starting HP) for a win, minus the enemy's HP left (as a share of its
starting HP) for a loss. It separates close fights from stomps better than win rate alone.
"""
import argparse
import csv
import os
import statistics
from collections import defaultdict

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SIM = os.path.join(ROOT, "Claude", "Design", "Sim")


def num(v):
    try:
        return float(v)
    except (TypeError, ValueError):
        return 0.0


def split(name):
    if " vs " in name:
        a, b = name.split(" vs ", 1)
        return a.strip(), b.strip()
    return name, ""


def pct(values, q):
    if not values:
        return 0.0
    v = sorted(values)
    k = (len(v) - 1) * q
    lo = int(k)
    hi = min(lo + 1, len(v) - 1)
    return v[lo] + (v[hi] - v[lo]) * (k - lo)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("batch")
    ap.add_argument("--group-by", default="variant", choices=["variant", "enemy", "matchup"])
    ap.add_argument("--baseline", default=None)
    ap.add_argument("--start-hp", type=float, default=0, help="player starting HP, for the margin (0: from the turns file)")
    args = ap.parse_args()

    fights = list(csv.DictReader(open(os.path.join(SIM, args.batch + "_fights.csv"), encoding="utf-8")))
    turns = list(csv.DictReader(open(os.path.join(SIM, args.batch + "_turns.csv"), encoding="utf-8")))

    # Starting HP per matchup: the first turn's own health plus damage taken is unknown, so read the max seen.
    start_hp = defaultdict(float)
    enemy_start = defaultdict(float)
    for t in turns:
        key = t["matchup"]
        if t["side"] == "player":
            start_hp[key] = max(start_hp[key], num(t["own_health"]))
            enemy_start[key] = max(enemy_start[key], num(t["enemy_health"]))
        else:
            enemy_start[key] = max(enemy_start[key], num(t["own_health"]))
            start_hp[key] = max(start_hp[key], num(t["enemy_health"]))

    ritual_turns = defaultdict(list)
    generated = defaultdict(list)
    for t in turns:
        if t["side"] != "player":
            continue
        generated[t["matchup"]].append(num(t["generated"]))
        if t["rituals"]:
            ritual_turns[t["matchup"]].append(num(t["ritual_spend"]))

    def key_of(f):
        variant, enemy = split(f["matchup"])
        return {"variant": variant, "enemy": enemy, "matchup": f["matchup"]}[args.group_by]

    groups = defaultdict(list)
    for f in fights:
        if f["error"]:
            continue
        groups[key_of(f)].append(f)

    def margin(f):
        if f["winner"] == "player":
            return num(f["player_health"]) / max(1.0, args.start_hp or start_hp[f["matchup"]])
        if f["winner"] == "enemy":
            return -num(f["enemy_health"]) / max(1.0, enemy_start[f["matchup"]])
        return -0.5

    base = None
    if args.baseline:
        base = {(split(f["matchup"])[1], f["index"]): f for f in groups.get(args.baseline, [])} if args.group_by == "variant" else None

    rows = []
    for k, fs in groups.items():
        wins = sum(1 for f in fs if f["winner"] == "player")
        m = statistics.mean(margin(f) for f in fs)
        turns_won = [num(f["player_turns"]) for f in fs if f["winner"] == "player"]
        uses = statistics.mean(num(f["player_ritual_uses"]) for f in fs)
        best = [num(f["player_best_ritual_turn"]) for f in fs]
        gen = [g for f in fs for g in generated[f["matchup"]]][:100000]
        delta = ""
        if base is not None and k != args.baseline:
            diffs = []
            for f in fs:
                b = base.get((split(f["matchup"])[1], f["index"]))
                if b is not None:
                    diffs.append(margin(f) - margin(b))
            if diffs:
                delta = "%+.2f" % statistics.mean(diffs)
        rows.append((k, len(fs), 100.0 * wins / len(fs), m, delta,
                     statistics.mean(turns_won) if turns_won else 0, uses, pct(best, 0.5), pct(best, 0.9), max(best) if best else 0))

    rows.sort(key=lambda r: -r[3])
    print("| %s | Fights | Win %% | Margin | vs baseline | Turns to win | Ritual uses | Best ritual turn (median / 90th / max) |" % args.group_by.title())
    print("|---|---|---|---|---|---|---|---|")
    for r in rows:
        print("| %s | %d | %.0f | %+.2f | %s | %.1f | %.1f | %.0f / %.0f / %.0f |" % (r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9]))


if __name__ == "__main__":
    main()
