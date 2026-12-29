using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Display > Add Aspect Fit To Screen Cameras: adds AspectFitCamera to the combat cameras and every 3D screen
/// camera in GameScene, events included (so 16:10 screens such as the Steam Deck keep the 16:9 width instead of cutting off the board's
/// sides), and makes them clear to black instead of the default skybox (which showed light blue in the corners
/// at 21:9). Undoable; marks the scene dirty but doesn't save it. Run once, check, save.
/// Skipped on purpose: render-texture cameras (deck viewers, popups) and the main menu's
/// overlay altar camera (the menu already fits better at 16:10).
/// </summary>
public static class AspectFitSetup
{
    static readonly string[] CameraPaths =
    {
        "Main Camera",
        "Main Camera/UICamera",
        "3DAreas/StatusArea/StatusCamera",
        "3DAreas/StarterBundleArea/StarterBundleCamera",
        "3DAreas/TempleArea/AltarCamera",
        "3DAreas/OverworldScreen/OverworldMapController/OverworldCamera",
        "3DAreas/CardRewardArea/CardRewardCamera",
        "3DAreas/ShopArea/ShopCamera",
        "3DAreas/RitualRewardArea/RitualRewardCamera",
        "3DAreas/TrinketRewardArea/AltarCamera",
        "3DAreas/StyxArea/StyxCamera",
        "3DAreas/StyxTrinketArea/AltarCamera",
        "3DAreas/StyxTrinketUnlockArea/AltarCamera",
        "3DAreas/EventArea/Camera",
        "3DAreas/EventArea/KraterStage/KraterCamera",
    };

    [MenuItem("Tools/Display/Add Aspect Fit To Screen Cameras")]
    static void Apply()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Aspect fit setup: leave play mode first.");
            return;
        }

        Dictionary<string, Camera> cameras = new Dictionary<string, Camera>();
        foreach (Camera cam in Resources.FindObjectsOfTypeAll<Camera>())
        {
            if (!cam.gameObject.scene.IsValid() || cam.gameObject.scene.name != "GameScene") continue;
            cameras[PathOf(cam.transform)] = cam;
        }

        int added = 0;
        foreach (string path in CameraPaths)
        {
            if (!cameras.TryGetValue(path, out Camera cam))
            {
                Debug.LogWarning("Aspect fit setup: no camera at " + path);
                continue;
            }
            ClearToBlack(cam);
            if (cam.GetComponent<AspectFitCamera>() != null) continue;
            Undo.AddComponent<AspectFitCamera>(cam.gameObject);
            added++;
        }

        Debug.Log($"Aspect fit setup: added AspectFitCamera to {added} cameras; none of them clears to the sky. "
            + "Check at 16:10 and 21:9 (Tools > Display > Capture Screen Shapes), then save the scene.");
    }

    // On a wide screen the edges of a place come into view, and past them the default sky's blue.
    static void ClearToBlack(Camera cam)
    {
        if (cam.clearFlags != CameraClearFlags.Skybox) return;
        Undo.RecordObject(cam, "Camera clears to black");
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        EditorUtility.SetDirty(cam);
        PrefabUtility.RecordPrefabInstancePropertyModifications(cam);
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
    }

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent)
            path = p.name + "/" + path;
        return path;
    }
}
