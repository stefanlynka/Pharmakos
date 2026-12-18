# Rituals: notes

- **A ritual's cost lives in `Ritual.GetCost(type, owner)`.** It applies the owner's `RitualCostReductions` (the
  discount trinkets) and the rule that a ritual is never entirely free: any one offering may drop to 0, but if every
  offering it costs would, the one it costs most of (ties: Blood, Bone, Crop, Scroll) stays at 1. Paying
  (`Player.CanPayForRitual` / `PayRitualCosts`), the altar's cost labels, the Hubris count and preview, and DuelSim all
  read it from there. Don't recompute `cost - reduction` anywhere else.
- `ritual.Costs` is the printed cost. Cosmetic code (the cursor tokens, the invocation motes) and the trinket-pool
  filter in `ProgressionHandler` read it on purpose.
