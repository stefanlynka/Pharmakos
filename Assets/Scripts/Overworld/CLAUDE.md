# Overworld notes

- `OverworldMapController.CurrentNode` is the last **completed** node. While an encounter is being played, the node the player entered is `Controller._lastOverworldNodeEntered`; `ReturnToMap` makes it current (and cleared) only when the encounter ends.
- `OverworldScreen.Enter/Exit` swap cameras: Enter deactivates Main Camera and activates the overworld camera; Exit does the reverse. `ScreenHandler.ShowScreen(..., hideOthers: true)` calls Exit on every screen, so any screen change reactivates Main Camera; encounter starters turn it off again with `SetMainCombatCameraActive(false)`.

## Map view (Map button)

- The Map button (`UniversalCanvas/MapButtonScreen`, `ScreenName.MapButton`, `MapButtonScreen` component) sits under the Status button. It shows/hides itself every frame from `Controller.ShouldShowMapButton()` (Status button visible, current screen in `MapButtonScreens`, Status not open) and calls `Controller.ToggleMapView`. Its Screen is `ManualHide`, so `HideAll` doesn't touch it.
- `OverworldMapView.Open` doesn't change screens: it suppresses the visible screens' UI (`Screen.SetSuppressed(..., instant: true)`: hides the CanvasGroup at once but keeps the screen entered; open/close never fade) and calls `OverworldScreen.EnterMapView`, which raises the overworld camera's depth to `MapViewCameraDepth` (above Main/Event/Altar/Shop cameras, below Status at 10) instead of touching other cameras. `ShowMapViewOnly` centres on the focus node, puts the lyre there and highlights the next nodes from it; `IsViewOnly` skips hover and node entry; a click on any node (not over UI) calls `OverworldMapView.NotifyNodeClicked`, and `MapButtonScreen` answers with `ButtonFeedback.PlayNudge` on the Return button (its `Feedback` field).
- While it's open, `Controller.Update` skips player updates and `AnimationUpdate`, so combat and queued transitions are frozen until it closes. Direct-mouse code (`MenuSelectionHandler`, `ViewBuff`, `OfferingLabel`) checks `OverworldMapView.BlocksGameInput`; new direct-mouse code on screens that show the Map button should too.
- Escape closes it (after Status/deck viewers). If something enters/exits the overworld screen for real while it's open, `OverworldScreen` closes the view and calls `OverworldMapView.NotifyClosedExternally`.

## Hex meshes

- `Resources/Overworld/Hexes/Meshes/*.fbx` (one per node type, loaded by name in `OverworldMapNode.ApplyEncounter`) are low-poly versions of the Meshy hexes. They were ~380K triangles each (Event ~709K) and the map drew ~80M triangles a frame; now they're 15–68K and the map draws ~10M.
- **Built by `Tools/Blender/hex_lowpoly.py`** (usage in its header), from the originals in git history before the commit that added it. How it works:
  - It keeps one connected mesh (so no cracks) and preserves the emblem slots and the body under them.
  - It collapses the rest of the body to ~15K triangles.
  - It copies custom normals back from the original (`NEAREST_POLYNOR`; Event uses `POLYINTERP_NEAREST` with its eye thinned to 50%).
- **Gotchas found the hard way:**
  - Unity reads Blender's FBX mirrored on Z compared to Meshy's (the script mirrors the source first).
  - The FBX must keep the original object names (`Combat`, `Temple`, `Market`, `Boss`, `None` for Styx and None, `EventHex`) so the sub-asset fileIDs, and the Node prefab's and scene's references, stay valid.
  - Blender's collapse decimation keeps a vertex group's verts only when the group is **inverted**.
  - Replace the `.fbx` in place and keep its `.meta`.

## Encounter layout

- `OverworldMapNode.AssignEncountersByFloorRules` decides each floor's mix (shops on R=0/4/7, temples, events, the rest combat). Node encounters are saved per node in `RunSaveData.nodes`, so changing these rules doesn't alter existing saves.
- The legend (`Resources/Prefabs/Overworld/OverworldLegend.prefab`) carries the map's compendium ? button, so its CanvasGroup is interactable, `3DAreas/OverworldScreen` has a GraphicRaycaster, and every other legend graphic has Raycast Target off. Map clicks are physics raycasts that ignore UI, so keep Raycast Target off on any new legend graphic.
