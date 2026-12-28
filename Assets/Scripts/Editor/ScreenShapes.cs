using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Display > Capture Screen Shapes: in play mode, captures what's on screen at 16:10 (Steam Deck), 16:9 and 21:9
/// into Claude/Shapes, then puts the Game view back to 1920x1080. From code, <see cref="Capture"/> can also close and
/// reopen the screen at each size, since some layouts are only worked out as a screen opens.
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
