# Rewards notes

- Ritual reward offers (`RitualRewardHandler.Load`) prefer rituals not yet seen this run: `ProgressionHandler.MarkRitualSeen/HasSeenRitual`, filled with the player's current rituals and every pair offered (including fixed event/tutorial offers). When unseen ones run out it falls back to seen ones, so two are always offered.
- The seen-set is saved as `RunSaveData.seenRituals` (class names, via `ProgressionHandler.Write/ReadRunProgress`). A new run gets a fresh `ProgressionHandler`, so it resets per run; saves from before the field load with an empty set.

## Reward stage (2026-12-09)

The card, ritual, trinket and starter-bundle areas (`3DAreas/CardRewardArea`, `RitualRewardArea`, `TrinketRewardArea`, `StarterBundleArea`) the temple (`TempleArea`, a trinket-scale copy) and the market (`ShopArea`) share one stage, built like a combat board (`Docs/StyleGuide.md`, "The five layers"): each has a `RewardStage` child with
- `Floor`: a quad at the old altar's top height (28.69 in the big areas, 1.79 in the trinket area, a 1/25.6-scale copy), stretched over the camera's view so the texture's fade to black lands at the frame's edges. Material `Assets/Materials/Stages/RewardFloor/RewardFloor.mat`; textures painted by `python Tools/RewardStage/reward_floor.py` from a generated basalt tile (`Tools/RewardStage/gen`). No collider.
- `PoolLight`: a soft warm spot almost straight above the choices (a light far in front puts its hot spot on the empty floor below them). Intensity 2000 (card), 1800 (ritual and starter, whose own item spots add light), 2000 × 0.039² in the trinket and temple areas (the temple's spot is 110° wide so its big cards sit inside it). That keeps the floor between the choices at about 0.20 display luminance, like a combat lane gap.
- `Braziers`: copies of the old torches just outside the frame, so only their flicker reaches the floor's edges. `TorchFlickerLight` drives the light from its **own** `customBaseIntensity`, not the Light's intensity: change both, or the flicker resets it (it was 4, invisible in the big areas and glaring in the small one). 140 reads as a warm edge; 900 floods the frame.

The market has no altar to measure: its height (1.64, just under the lyre's base; the banded mat `Carpet2` was a draped cloth the items sank into) and scale are in the builder's `Fixed` table, its pool is aimed at the items (x -0.2, z 1.35) and its braziers stand at x ±3.4 because its low camera sees further out.

The old marble altar, pottery carpets (and the market's `Carpet2` and the carved `Loom` frame under it), floor and lights are still under each area, inactive. **Tools → Reward Stage → Use New Reward Stage / Use Old Reward Altars** swaps them. **Build Reward Stage** creates missing stages (measured from the old altar, so it must be active: Use Old first) and refits every floor and its material; it leaves existing lights and braziers alone, so scene edits survive. Delete a `RewardStage` to rebuild its lights.

Tried and dropped: braziers in frame at the temple (this close to its camera they loom as dark rims behind the title). Flagstone joints (`reward_floor.py --slabs`). Even irregular, they read as brickwork or bathroom tiles at this camera angle (`Claude/RewardStage/card_slabs_b140.png`).
