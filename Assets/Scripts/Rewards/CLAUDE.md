# Rewards notes

- Ritual reward offers (`RitualRewardHandler.Load`) prefer rituals not yet seen this run: `ProgressionHandler.MarkRitualSeen/HasSeenRitual`, filled with the player's current rituals and every pair offered (including fixed event/tutorial offers). When unseen ones run out it falls back to seen ones, so two are always offered.
- The seen-set is saved as `RunSaveData.seenRituals` (class names, via `ProgressionHandler.Write/ReadRunProgress`). A new run gets a fresh `ProgressionHandler`, so it resets per run; saves from before the field load with an empty set.

## Reward altar (2026-12-09)

The card reward screen (`3DAreas/CardRewardArea`) hands its cards out on an altar standing on the board of the fight just won:
- `RewardAltar/Model`: `Assets/MeshyImports/RewardAltar/RewardAltar.fbx` (Meshy 7.5 through fal, from the concept `Claude/AltarDesign/AltarStyled_NB_Procession.png`, which was generated with the combat pieces as the style reference). fal returns GLB only and the project has no GLB importer: convert with `Tools/Blender/meshy_glb_to_fbx.py`. Material `RewardAltar.mat` uses the terracotta pieces' warm base tint (0.6, 0.4, 0.31), smoothness 0.12, no environment reflections. The parent's scale (21.2, 21.2, 24.8) fits the panel inside the key band round the six cards; the top panel sits at local y 28.69, just under the cards.
- The two card rows (`CardRewardBucket (1)` / `(3)`) are 10.6 apart (they were 17.7), so the altar fits the cards without stretching its rosettes.
- `RewardGround`: a quad laid over the camera's view at the altar's foot, like the combat ground covers the combat camera's (2:1, 1.1x the far edge's width). `RewardGround` swaps in `View.CurrentBoardStyle.Ground` at runtime (fallback: Hunt) and resets the tiling to 1x1, because board materials carry tiling for the combat plane. If you move the camera, refit the quad to the new view.
- Camera: 70 degrees (the combat angle, so the board's painted composition reads as in the fight), 36 units from the centre of the cards. Code only switches it on and off.
- Light: `Lights/OverworldMainLight` tinted like combat's main light (1, 0.76, 0.76), 9500. The torches stand out of frame at x ±78; their flame particles are big flat sprites that show even when the brazier itself is out of frame.
- The old marble `Altar`, `Carpets` and `BackgroundFloor` are inactive, not deleted.
- To reach the screen in play mode: `ContinueRun()`, set `ProgressionHandler.CurrentEnemy` (a field) to an enemy, `View.Instance.ShowBoard(...)`, `GoToCardGainRewardScreen()`. Arriving from the map leaves `OverworldCamera` on (same depth), so disable it before a capture, and wait a call or two for the transition to finish.
