using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Display > Capture Screen Shapes: in play mode, captures what's on screen at 16:10 (Steam Deck), 16:9 and 21:9
/// into Claude/Shapes, then puts the Game view back to 1920x1080. From code, <see cref="Capture"/> can also close and
/// reopen the screen at each size, since some layouts are only worked out as a screen opens.
/// Tools > Display > List Small Text: logs the text on screen whose capitals are under 9 pixels tall. Steam Deck Verified
/// wants nothing smaller at 1280x800, so set the Game view to that size first.
/// </summary>
public static class ScreenShapes
{
    static readonly Vector2Int[] Sizes = { new Vector2Int(1280, 800), new Vector2Int(2560, 1080), new Vector2Int(1920, 1080) };
    const string Folder = "Claude/Shapes";

    static readonly Queue<(double wait, Action act)> steps = new Queue<(double, Action)>();
    static double nextTime;

    public static bool Busy => steps.Count > 0;

    [MenuItem("Tools/Display/Capture Screen Shapes")]
    static void CaptureCurrent() => Capture("screen", null, null, 0);

    [MenuItem("Tools/Display/Capture Screen Shapes", true)]
    static bool CanCapture() => EditorApplication.isPlaying && !Busy;

    /// <param name="open">Run at each size before the capture; null to capture what's already showing.</param>
    /// <param name="close">Run after each capture.</param>
    /// <param name="settle">Seconds to wait after opening, and again after closing.</param>
    public static void Capture(string name, Action open, Action close, double settle)
    {
        Directory.CreateDirectory(Folder);
        if (!Busy) EditorApplication.update += Step;
        foreach (Vector2Int size in Sizes)
        {
            steps.Enqueue((0, () => GameViewSize.Set(size.x, size.y)));
            steps.Enqueue((1, () => open?.Invoke()));
            steps.Enqueue((settle, () => ScreenCapture.CaptureScreenshot($"{Folder}/{name}_{size.x}.png")));
            steps.Enqueue((0.6, () => close?.Invoke()));
            steps.Enqueue((close != null ? settle : 0, () => { }));
        }
    }

    [MenuItem("Tools/Display/List Small Text")]
    static void LogSmallText() => Debug.Log(SmallText("On screen", 9f));

    /// <summary>The visible text whose first capital or digit is under <paramref name="minPixels"/> tall, smallest first.</summary>
    public static string SmallText(string screenName, float minPixels)
    {
        int seen = 0;
        List<(float height, string line)> small = new List<(float, string)>();
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsOfType<TMP_Text>())
        {
            float height = CapitalHeight(text);
            if (height <= 0f) continue;
            seen++;
            if (height >= minPixels) continue;
            string words = text.text.Replace("\n", " / ");
            small.Add((height, $"{height:0.0} px  {text.transform.parent?.name}/{text.name}: {words.Substring(0, Mathf.Min(48, words.Length))}"));
        }
        return $"{screenName}: {small.Count} of {seen} texts under {minPixels} px at {GameViewSize.Current}\n"
            + string.Join("\n", small.OrderBy(s => s.height).Select(s => s.line).Distinct());
    }

    // Height on screen of the text's first visible capital or digit; 0 if the text can't be seen.
    static float CapitalHeight(TMP_Text text)
    {
        if (!text.isActiveAndEnabled || text.color.a < 0.2f) return 0f;
        float alpha = 1f;
        foreach (CanvasGroup group in text.GetComponentsInParent<CanvasGroup>()) alpha *= group.alpha;
        if (alpha < 0.2f) return 0f;

        Camera camera = null;
        if (text is TextMeshProUGUI label)
        {
            if (label.canvas == null || !label.canvas.enabled) return 0f;
            Canvas root = label.canvas.rootCanvas;
            if (root.renderMode != RenderMode.ScreenSpaceOverlay) camera = root.worldCamera;
        }
        else
        {
            camera = Camera.allCameras.Where(c => c.targetTexture == null && (c.cullingMask & (1 << text.gameObject.layer)) != 0)
                .OrderByDescending(c => c.depth).FirstOrDefault();
            if (camera == null) return 0f;
        }

        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            TMP_CharacterInfo letter = text.textInfo.characterInfo[i];
            if (!letter.isVisible || !(char.IsUpper(letter.character) || char.IsDigit(letter.character))) continue;
            Vector3 bottom = text.transform.TransformPoint(letter.bottomLeft);
            Vector3 top = text.transform.TransformPoint(letter.topLeft);
            if (camera != null)
            {
                bottom = camera.WorldToScreenPoint(bottom);
                top = camera.WorldToScreenPoint(top);
                if (bottom.z < 0f) return 0f;
            }
            bool onScreen = bottom.x >= 0f && bottom.x <= UnityEngine.Screen.width && bottom.y >= 0f && bottom.y <= UnityEngine.Screen.height;
            return onScreen ? Vector2.Distance(bottom, top) : 0f;
        }
        return 0f;
    }

    static void Step()
    {
        if (!EditorApplication.isPlaying) steps.Clear();
        if (steps.Count == 0)
        {
            EditorApplication.update -= Step;
            nextTime = 0;
            return;
        }

        (double wait, Action act) = steps.Peek();
        double now = EditorApplication.timeSinceStartup;
        if (nextTime == 0) nextTime = now + wait;
        if (now < nextTime) return;

        nextTime = 0;
        steps.Dequeue();
        // A step that throws mustn't stop the rest, or every other editor update callback with it.
        try { act(); }
        catch (Exception e) { Debug.LogException(e); }
    }
}
