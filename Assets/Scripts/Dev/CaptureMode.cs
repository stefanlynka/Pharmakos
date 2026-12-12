#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Dev-only tools for trailer footage and store screenshots (dev builds and the editor only; called from
/// Controller.HandleDevHotkeys).
/// F7 cycles the UI: everything / no buttons (End Turn, Status, Map, ?, Play History... hidden; plaques and popups stay)
/// / no UI at all (every screen-space canvas off). F6 cycles time: 1x, 0.5x, 0.25x, frozen. F8 saves a still at 2x
/// resolution (Shift+F8: 4x) to Claude/Captures in the editor, or Captures under persistentDataPath in a build.
/// F5 plays a slow camera push-in on the combat camera (press again to return).
/// Hiding is undone by cycling back to "everything"; nothing here is saved.
/// </summary>
public static class CaptureMode
{
    public enum UiLevel { All, NoButtons, NoUi }

    public static UiLevel Level { get; private set; } = UiLevel.All;

    /// <summary>True while capture mode hides UI or a ClipDirector take is playing, so dev overlays (bench labels, the
    /// test chamber legend) stay out of the shot.</summary>
    public static bool HideDevOverlays => Level != UiLevel.All || ClipDirector.Busy;

    static readonly List<GameObject> hiddenButtons = new List<GameObject>();
    static readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    static readonly float[] TimeSteps = { 1f, 0.5f, 0.25f, 0f };
    static int timeStep;

    public static void HandleHotkeys()
    {
        if (Input.GetKeyDown(KeyCode.F7)) CycleUi();
        if (Input.GetKeyDown(KeyCode.F6)) CycleTime();
        if (Input.GetKeyDown(KeyCode.F8))
            Capture(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 4 : 2);
        if (Input.GetKeyDown(KeyCode.F5)) CapturePushIn.Toggle();

        // Hidden buttons can come back when a screen re-shows them; keep hiding new ones while the mode is on.
        if (Level != UiLevel.All && Time.frameCount % 15 == 0)
            HideButtons();
    }

    public static void CycleUi()
    {
        SetLevel((UiLevel)(((int)Level + 1) % 3));
    }

    public static void SetLevel(UiLevel level)
    {
        RestoreAll();
        Level = level;
        if (level == UiLevel.All) { Debug.Log("Capture mode: UI shown"); return; }

        HideButtons();
        if (level == UiLevel.NoUi)
        {
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas.renderMode == RenderMode.WorldSpace) continue;
                canvas.enabled = false;
                hiddenCanvases.Add(canvas);
            }
        }
        Debug.Log("Capture mode: " + (level == UiLevel.NoUi ? "no UI" : "no buttons"));
    }

    static void HideButtons()
    {
        foreach (ButtonFeedback button in UnityEngine.Object.FindObjectsOfType<ButtonFeedback>())
        {
            GameObject go = button.gameObject;
            if (!go.activeSelf) continue;
            go.SetActive(false);
            hiddenButtons.Add(go);
        }
    }

    static void RestoreAll()
    {
        foreach (GameObject go in hiddenButtons)
            if (go != null) go.SetActive(true);
        hiddenButtons.Clear();
        foreach (Canvas canvas in hiddenCanvases)
            if (canvas != null) canvas.enabled = true;
        hiddenCanvases.Clear();
    }

    public static void CycleTime()
    {
        timeStep = (timeStep + 1) % TimeSteps.Length;
        Time.timeScale = TimeSteps[timeStep];
        Debug.Log("Capture mode: time x" + TimeSteps[timeStep] + " (card flares run on unscaled time and won't slow)");
    }

    /// <summary>Saves a supersampled still and returns its path.</summary>
    public static string Capture(int superSize = 2)
    {
        string folder = Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Claude", "Captures"))
            : Path.Combine(Application.persistentDataPath, "Captures");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "capture_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
        ScreenCapture.CaptureScreenshot(path, Mathf.Clamp(superSize, 1, 8));
        Debug.Log("Capture mode: saving " + path);
        return path;
    }
}
#endif
