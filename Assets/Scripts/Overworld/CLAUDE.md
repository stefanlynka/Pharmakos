# Overworld notes

- `OverworldMapController.CurrentNode` is the last **completed** node. While an encounter is being played, the node the player entered is `Controller._lastOverworldNodeEntered`; `ReturnToMap` makes it current (and cleared) only when the encounter ends.
- `OverworldScreen.Enter/Exit` swap cameras: Enter deactivates Main Camera and activates the overworld camera; Exit does the reverse. `ScreenHandler.ShowScreen(..., hideOthers: true)` calls Exit on every screen, so any screen change reactivates Main Camera; encounter starters turn it off again with `SetMainCombatCameraActive(false)`.

## Map view (Map button)

- The Map button (`UniversalCanvas/MapButtonScreen`, `ScreenName.MapButton`, `MapButtonScreen` component) sits under the Status button. It shows/hides itself every frame from `Controller.ShouldShowMapButton()` (Status button visible, current screen in `MapButtonScreens`, Status not open) and calls `Controller.ToggleMapView`. Its Screen is `ManualHide`, so `HideAll` doesn't touch it.
- `OverworldMapView.Open` doesn't change screens: it suppresses the visible screens' UI (`Screen.SetSuppressed(..., instant: true)`: hides the CanvasGroup at once but keeps the screen entered; open/close never fade) and calls `OverworldScreen.EnterMapView`, which raises the overworld camera's depth to `MapViewCameraDepth` (above Main/Event/Altar/Shop cameras, below Status at 10) instead of touching other cameras. `ShowMapViewOnly` centres on the focus node, puts the lyre there and highlights the next nodes from it; `IsViewOnly` skips hover and node entry; a click on any node (not over UI) calls `OverworldMapView.NotifyNodeClicked`, and `MapButtonScreen` answers with `ButtonFeedback.PlayNudge` on the Return button (its `Feedback` field).
- While it's open, `Controller.Update` skips player updates and `AnimationUpdate`, so combat and queued transitions are frozen until it closes. Direct-mouse code (`MenuSelectionHandler`, `ViewBuff`, `OfferingLabel`) checks `OverworldMapView.BlocksGameInput`; new direct-mouse code on screens that show the Map button should too.
- Escape closes it (after Status/deck viewers). If something enters/exits the overworld screen for real while it's open, `OverworldScreen` closes the view and calls `OverworldMapView.NotifyClosedExternally`.

## Hex meshes

- `Resources/Overworld/Hexes/Meshes/*.fbx` (one per node type, loaded by name in `OverworldMapNode.ApplyEncounter`) are low-poly versions of the Meshy hexes. They were ~380K triangles each (Event ~709K) and the map drew ~80M triangles a frame; now they're 32–38K (Event 98K) and the map draws ~10–12M.
- **Built by `Tools/Blender/hex_lowpoly.py`** (usage and shipped settings in its header), from the originals in git at `6476a3c~1`. How it works:
  - It keeps one connected mesh (no cracks), and the emblem plus the whole recessed flat top (out to 64% of the half-width) at full detail.
  - It collapses the meander border, sides and underside to ~15K triangles, then copies the original's normals back.
- **Gotchas found the hard way:**
  - **Don't decimate the flat top.** The colour texture is mapped unevenly there, so big triangles shift it per triangle and show as soft wedges (seen on Event, blank and Boss; more triangles elsewhere and recomputed normals didn't help, a plain material hid it). The top is only ~17K triangles at full detail.
  - Unity reads Blender's FBX mirrored on Z compared to Meshy's (the script mirrors the source first).
  - The FBX must keep the original object names (`Combat`, `Temple`, `Market`, `Boss`, `None` for Styx and None, `EventHex`) so the sub-asset fileIDs, and the Node prefab's and scene's references, stay valid.
  - Blender's collapse decimation keeps a vertex group's verts only when the group is **inverted**.
  - Replace the `.fbx` in place and keep its `.meta`. Re-importing an original into another folder without copying all of its import settings shows the emblems flipped.

## Encounter layout

- **How far the road goes** is the run's Descent (`Assets/Scripts/Descents`): `SetRoad` shows act two, the river or the short
  map's end, and moves `EndTorch` behind the last boss.
- The floor tiles end at z 48.3, just inside the longest map's last view, so the map camera clears to black, not the skybox.
- `OverworldMapNode.AssignEncountersByFloorRules` decides each floor's mix (shops on R=0/4/7, a temple on every floor from R=2 and two on R=6, one event a floor but none on R=4 and two on R=5 and R=6, the rest combat; act two repeats it from its own first floor). Temples never touch each other, within a floor or across two, and events never sit side by side: `PickApart` chooses evenly among the placings that allow it. Node encounters are saved per node in `RunSaveData.nodes`, so changing these rules doesn't alter existing saves.
- The legend (`Resources/Prefabs/Overworld/OverworldLegend.prefab`) carries the map's compendium ? button, so its CanvasGroup is interactable, `3DAreas/OverworldScreen` has a GraphicRaycaster, and every other legend graphic has Raycast Target off. Map clicks are physics raycasts that ignore UI, so keep Raycast Target off on any new legend graphic.
- **The map holds still while something covers it** (`MapIsCovered`: status and deck viewers, compendium, pause): keys, screen-edge pan and wheel all stop. A new full-screen view that opens over the map belongs there too.
- **Opening view:** `CenterCameraOnCurrentNode` puts your hex at `CurrentNodeScreenHeight` (0.27 of the way up) so the road ahead fills the screen, and stops at the end of the road once the last row is at `LastRowScreenHeight`. The gold outline round every hex in the editor is `OverworldMapNode.DevMoveAnywhere`; set it to false at runtime for a true picture of the map.
- **Panning:** edge panning stays off after the map opens until the cursor has left the edge strip once (`_edgePanArmed`): Begin Run and Continue sit at the bottom of the screen, and the map used to slide away as it opened. Panning stops when the first or last row reaches `PanLimitScreenHeight`, inside Camera Min/Max Z.
