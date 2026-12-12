#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UI;

/// <summary>
/// Records short clips (Steam GIFs, trailer bits) with a scripted pointer: a <see cref="Take"/> is a list of
/// steps (move the pointer, press, release, wait, call code, start/stop recording) run in game time.
/// While a take runs, the pointer is scripted (<see cref="PointerInput"/>) and a drawn cursor stands in for the
/// mouse. Steps run in real (unscaled) time. Recording captures real-time frames with their timestamps to
/// Claude/Clips/&lt;name&gt;/ (JPGs + times.txt); Tools/Clips/make_gifs.py resamples and turns them into GIFs.
/// Start one from MCP execute_code: <c>ClipDirector.Play(new ClipDirector.Take().Record("x").MoveTo(...)...)</c>,
/// then poll <see cref="Status"/>.
/// </summary>
public class ClipDirector : MonoBehaviour
{
    public static ClipDirector Instance { get; private set; }
    public static bool Busy => Instance != null && Instance.current != null;
    /// <summary>Last step started, errors, and recording state; poll this from MCP.</summary>
    public static string Status { get; private set; } = "idle";
    /// <summary>Draw the stand-in cursor into captures.</summary>
    public static bool ShowCursor = true;
    /// <summary>Cursor height as a fraction of the screen height (48 px at 1080p, the real cursor's size).</summary>
    public static float CursorScreenFraction = 48f / 1080f;

    const string CursorPath = "Images/UI/cursors/cursor1";
    const string PressedCursorPath = "Images/UI/cursors/cursor2";
    static readonly Vector2 CursorHotspot = new Vector2(2f, 1f); // source pixels from the top-left, as CursorHandler

    Coroutine current;
    Take currentTake;
    RectTransform cursorRect;
    Image cursorImage;
    Sprite cursorSprite, pressedSprite;

    // Recording.
    string recordFolder;
    int recordFrame;
    int pendingWrites;
    bool recording;
    readonly List<string> log = new List<string>();

    // ------------------------------------------------------------------ public API

    /// <summary>Runs a take. Returns false if one is already running.</summary>
    public static bool Play(Take take)
    {
        EnsureInstance();
        if (Instance.current != null) { Status = "busy: " + Status; return false; }
        Instance.currentTake = take;
        Instance.current = Instance.StartCoroutine(Instance.Run(take));
        return true;
    }

    /// <summary>Stops the running take, stops recording and hands the mouse back.</summary>
    public static void Abort()
    {
        if (Instance == null) return;
        if (Instance.current != null) Instance.StopCoroutine(Instance.current);
        Instance.Finish("aborted");
    }

    /// <summary>Screen position of a world point seen by a camera (default: main).</summary>
    public static Vector2 ScreenOf(Vector3 world, Camera camera = null)
    {
        camera = camera != null ? camera : Camera.main;
        return camera.WorldToScreenPoint(world);
    }

    /// <summary>Screen position of a transform: UI rects through their canvas, 3D through the main camera.</summary>
    public static Vector2 ScreenOf(Transform target, Camera camera = null)
    {
        if (target is RectTransform rect)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Vector3 center = (corners[0] + corners[2]) * 0.5f;
                return RectTransformUtility.WorldToScreenPoint(uiCamera, center);
            }
            if (canvas != null && camera == null) camera = canvas.worldCamera;
        }
        if (camera == null)
        {
            // A 3D object under a camera other than main (UICamera, board cameras): use the one that renders its layer.
            int layerBit = 1 << target.gameObject.layer;
            foreach (Camera cam in Camera.allCameras)
                if ((cam.cullingMask & layerBit) != 0 && (camera == null || cam.depth > camera.depth)) camera = cam;
        }
        return ScreenOf(target.position, camera);
    }

    public static Vector2 ScreenOf(GameObject target) => ScreenOf(target.transform);

    /// <summary>A point given as fractions of the screen (0..1).</summary>
    public static Vector2 Viewport(float x, float y) => new Vector2(x * UnityEngine.Screen.width, y * UnityEngine.Screen.height);

    public static string Log => string.Join("\n", Instance != null ? Instance.log : new List<string>());

    // ------------------------------------------------------------------ take

    /// <summary>A scripted sequence. Every method adds a step and returns the take, so steps chain.</summary>
    public sealed class Take
    {
        internal readonly List<(string name, Func<ClipDirector, IEnumerator> run)> Steps = new List<(string, Func<ClipDirector, IEnumerator>)>();
        /// <summary>Frame rate the clip is meant to be played back at (written to clip.txt for the encoder).</summary>
        public int Fps = 25;

        public Take(int fps = 25) { Fps = fps; }

        Take Add(string name, Func<ClipDirector, IEnumerator> run) { Steps.Add((name, run)); return this; }

        /// <summary>Starts writing frames to Claude/Clips/name (cleared first).</summary>
        public Take Record(string name) => Add("record " + name, d => d.StartRecording(name));
        public Take StopRecording() => Add("stop recording", d => d.StopRecordingRoutine());

        /// <summary>Puts the pointer somewhere instantly.</summary>
        public Take Teleport(Func<Vector2> target) => Add("teleport", d => Once(() => PointerInput.ScriptMove(target())));
        public Take Teleport(Vector2 target) => Teleport(() => target);

        /// <summary>Glides the pointer to a target (re-read every frame, so it can follow something moving).</summary>
        public Take MoveTo(Func<Vector2> target, float seconds = 0.6f, float arc = 0.08f) =>
            Add("move", d => d.Move(target, seconds, arc));
        public Take MoveTo(Vector2 target, float seconds = 0.6f, float arc = 0.08f) => MoveTo(() => target, seconds, arc);
        public Take MoveTo(Transform target, float seconds = 0.6f, float arc = 0.08f) => MoveTo(() => ScreenOf(target), seconds, arc);

        public Take Press() => Add("press", d => Once(PointerInput.ScriptPress));
        public Take Release() => Add("release", d => Once(PointerInput.ScriptRelease));
        /// <summary>Press, hold a few frames, release.</summary>
        public Take Click(float hold = 0.08f) => Press().Wait(hold).Release().Wait(0.05f);

        /// <summary>Waits in game time.</summary>
        public Take Wait(float seconds) => Add("wait " + seconds, d => d.WaitSeconds(seconds));
        /// <summary>Waits until a condition holds (gives up after timeout game-seconds and logs it).</summary>
        public Take WaitUntil(Func<bool> condition, float timeout = 30f, string label = "condition") =>
            Add("wait until " + label, d => d.WaitFor(condition, timeout, label));
        public Take Do(Action action, string label = "do") => Add(label, d => Once(action));
        public Take Note(string text) => Add("note: " + text, d => Once(() => d.log.Add(text)));

        static IEnumerator Once(Action action) { action(); yield break; }
    }

    // ------------------------------------------------------------------ runner

    static void EnsureInstance()
    {
        if (Instance != null) return;
        var go = new GameObject("ClipDirector");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ClipDirector>();
    }

    IEnumerator Run(Take take)
    {
        log.Clear();
        PointerInput.SetScripted(true);
        SetCursorVisible(true);
        int index = 0;
        foreach (var step in take.Steps)
        {
            index++;
            Status = $"step {index}/{take.Steps.Count}: {step.name}" + (recording ? $" (recording, {recordFrame} frames)" : "");
            IEnumerator routine;
            try { routine = step.run(this); }
            catch (Exception e) { Fail(step.name, e); yield break; }
            while (true)
            {
                object yielded;
                try
                {
                    if (!routine.MoveNext()) break;
                    yielded = routine.Current;
                }
                catch (Exception e) { Fail(step.name, e); yield break; }
                yield return yielded;
            }
        }
        if (recording) yield return StopRecordingRoutine();
        Finish("done");
    }

    void Fail(string step, Exception e)
    {
        log.Add($"FAILED at '{step}': {e}");
        Debug.LogWarning($"ClipDirector: step '{step}' failed: {e}");
        if (recording) StartCoroutine(StopRecordingRoutine());
        Finish($"failed at '{step}': {e.Message}");
    }

    void Finish(string status)
    {
        if (mouseOver != null) mouseOver.SendMessage("OnMouseExit", SendMessageOptions.DontRequireReceiver);
        mouseOver = mousePressed = null;
        if (recording) { recording = false; WriteInfo(); }
        PointerInput.SetScripted(false);
        SetCursorVisible(false);
        current = null;
        currentTake = null;
        Status = status + (log.Count > 0 ? "\n" + string.Join("\n", log) : "");
    }

    void Update()
    {
        if (current == null) return;
#if UNITY_EDITOR
        // The UI input module ignores input while the editor isn't focused; scripted input doesn't care.
        if (EventSystem.current != null) HasFocusField?.SetValue(EventSystem.current, true);
#endif
        SendMouseMessages();
    }

    // Unity sends OnMouseEnter/Exit/Down/Up only for the real mouse (ViewBuff trinkets and OfferingLabel use them),
    // so while the pointer is scripted the same messages go out here: the collider under the pointer, through the
    // highest-depth camera that sees it, as Unity picks.
    GameObject mouseOver, mousePressed;

    void SendMouseMessages()
    {
        GameObject hit = ColliderUnderPointer();
        if (hit != mouseOver)
        {
            if (mouseOver != null) mouseOver.SendMessage("OnMouseExit", SendMessageOptions.DontRequireReceiver);
            mouseOver = hit;
            if (mouseOver != null) mouseOver.SendMessage("OnMouseEnter", SendMessageOptions.DontRequireReceiver);
        }
        if (mouseOver != null && PointerInput.GetButtonDown(0))
        {
            mousePressed = mouseOver;
            mouseOver.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
        }
        if (mousePressed != null && PointerInput.GetButtonUp(0))
        {
            mousePressed.SendMessage("OnMouseUp", SendMessageOptions.DontRequireReceiver);
            if (mousePressed == mouseOver) mousePressed.SendMessage("OnMouseUpAsButton", SendMessageOptions.DontRequireReceiver);
            mousePressed = null;
        }
    }

    static GameObject ColliderUnderPointer()
    {
        Vector3 pointer = PointerInput.Position;
        Camera[] cameras = Camera.allCameras;
        Array.Sort(cameras, (a, b) => b.depth.CompareTo(a.depth));
        foreach (Camera camera in cameras)
        {
            if (!camera.pixelRect.Contains(pointer)) continue;
            int mask = camera.cullingMask & camera.eventMask & ~(1 << 2); // not Ignore Raycast
            if (Physics.Raycast(camera.ScreenPointToRay(pointer), out RaycastHit hit, camera.farClipPlane, mask, QueryTriggerInteraction.Collide))
                return hit.collider.gameObject;
        }
        return null;
    }

    void LateUpdate()
    {
        if (current == null || cursorRect == null) return;
        Vector2 position = PointerInput.Position;
        cursorRect.anchoredPosition = position;
        cursorImage.sprite = PointerInput.GetButton(0) && pressedSprite != null ? pressedSprite : cursorSprite;
        float size = UnityEngine.Screen.height * CursorScreenFraction;
        Sprite sprite = cursorImage.sprite;
        if (sprite != null)
        {
            float scale = size / Mathf.Max(sprite.rect.width, sprite.rect.height);
            cursorRect.sizeDelta = sprite.rect.size * scale;
            cursorRect.pivot = new Vector2(CursorHotspot.x / sprite.rect.width, 1f - CursorHotspot.y / sprite.rect.height);
        }
    }

#if UNITY_EDITOR
    static readonly FieldInfo HasFocusField = typeof(EventSystem).GetField("m_HasFocus", BindingFlags.Instance | BindingFlags.NonPublic);
#endif

    IEnumerator Move(Func<Vector2> target, float seconds, float arc)
    {
        Vector2 start = PointerInput.Position;
        Vector2 end = target();
        // A slight bow, perpendicular to the path, so it reads like a hand rather than a robot.
        Vector2 path = end - start;
        Vector2 normal = new Vector2(-path.y, path.x) * arc;
        float t = 0f;
        while (t < 1f)
        {
            t = seconds <= 0f ? 1f : Mathf.Min(1f, t + Time.unscaledDeltaTime / seconds);
            end = target();
            float e = t * t * (3f - 2f * t); // smoothstep
            e = e * e * (3f - 2f * e);       // twice, for a softer start and landing
            Vector2 p = Vector2.LerpUnclamped(start, end, e) + normal * Mathf.Sin(e * Mathf.PI);
            PointerInput.ScriptMove(p);
            yield return null;
        }
        PointerInput.ScriptMove(target());
    }

    IEnumerator WaitSeconds(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    IEnumerator WaitFor(Func<bool> condition, float timeout, string label)
    {
        float t = 0f;
        while (!condition())
        {
            t += Time.unscaledDeltaTime;
            if (t > timeout) { log.Add($"timed out waiting for {label} after {timeout}s"); yield break; }
            yield return null;
        }
    }

    // ------------------------------------------------------------------ cursor

    void SetCursorVisible(bool visible)
    {
        if (visible && ShowCursor && cursorRect == null) BuildCursor();
        if (cursorRect != null) cursorRect.gameObject.SetActive(visible && ShowCursor);
    }

    void BuildCursor()
    {
        cursorSprite = LoadSprite(CursorPath);
        pressedSprite = LoadSprite(PressedCursorPath);
        var canvasObject = new GameObject("ClipCursorCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var image = new GameObject("Cursor", typeof(RectTransform), typeof(Image));
        image.transform.SetParent(canvasObject.transform, false);
        cursorRect = (RectTransform)image.transform;
        cursorRect.anchorMin = cursorRect.anchorMax = Vector2.zero;
        cursorImage = image.GetComponent<Image>();
        cursorImage.raycastTarget = false;
        cursorImage.sprite = cursorSprite;
    }

    static Sprite LoadSprite(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        if (texture == null) return null;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    // ------------------------------------------------------------------ recording

    public static string ClipsFolder => Application.isEditor
        ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Claude", "Clips"))
        : Path.Combine(Application.persistentDataPath, "Clips");

    IEnumerator StartRecording(string name)
    {
        if (recording) yield return StopRecordingRoutine();
        recordFolder = Path.Combine(ClipsFolder, name);
        // Clear the last take, its clip.txt and times.txt included: a stale clip.txt reads as "finished" to anything waiting on it.
        if (Directory.Exists(recordFolder))
        {
            foreach (string file in Directory.GetFiles(recordFolder, "frame_*.*")) File.Delete(file);
            File.Delete(Path.Combine(recordFolder, "clip.txt"));
            File.Delete(Path.Combine(recordFolder, "times.txt"));
        }
        Directory.CreateDirectory(recordFolder);
        recordFrame = 0;
        droppedFrames = 0;
        lock (stamps) stamps.Clear();
        recording = true;
        StartCoroutine(CaptureLoop());
        yield break;
    }

    IEnumerator StopRecordingRoutine()
    {
        if (!recording) yield break;
        recording = false;
        while (Volatile.Read(ref pendingWrites) > 0) yield return null;
        WriteInfo();
        log.Add($"recorded {recordFrame} frames ({droppedFrames} dropped) to {recordFolder}");
    }

    void WriteInfo()
    {
        if (recordFolder == null) return;
        var sb = new System.Text.StringBuilder();
        sb.Append($"fps={currentTake?.Fps ?? 25}\nframes={recordFrame}\ndropped={droppedFrames}\n");
        sb.Append($"width={UnityEngine.Screen.width}\nheight={UnityEngine.Screen.height}\nflipped={(SystemInfo.graphicsUVStartsAtTop ? 1 : 0)}\n");
        File.WriteAllText(Path.Combine(recordFolder, "clip.txt"), sb.ToString());
        lock (stamps)
        {
            stamps.Sort((a, b) => a.index.CompareTo(b.index));
            var lines = new System.Text.StringBuilder();
            foreach (var (index, time) in stamps) lines.Append(index).Append(' ').Append(time.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(Path.Combine(recordFolder, "times.txt"), lines.ToString());
        }
    }

    // Frames are captured in real time (UI and flares run on unscaled time, which Time.captureFramerate doesn't
    // slow), at most MaxCaptureRate a second, read back without stalling the GPU and encoded off the main thread.
    // Each frame's real time goes to times.txt; make_gifs.py resamples to an even frame rate from those.
    const float MaxCaptureRate = 50f;
    const int MaxPendingFrames = 24;
    const int JpgQuality = 95;
    int droppedFrames;
    readonly List<(int index, double time)> stamps = new List<(int, double)>();

    IEnumerator CaptureLoop()
    {
        var endOfFrame = new WaitForEndOfFrame();
        double start = Time.realtimeSinceStartupAsDouble;
        double lastShot = double.NegativeInfinity;
        while (recording)
        {
            yield return endOfFrame;
            if (!recording) break;
            double now = Time.realtimeSinceStartupAsDouble - start;
            if (now - lastShot < 1.0 / MaxCaptureRate - 0.002) continue;
            if (Volatile.Read(ref pendingWrites) >= MaxPendingFrames) { droppedFrames++; continue; }
            lastShot = now;

            int width = UnityEngine.Screen.width, height = UnityEngine.Screen.height;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
            int index = recordFrame++;
            double stamp = now;
            string path = Path.Combine(recordFolder, $"frame_{index:D5}.jpg");
            Interlocked.Increment(ref pendingWrites);
            UnityEngine.Rendering.AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, request =>
            {
                RenderTexture.ReleaseTemporary(target);
                if (request.hasError) { Interlocked.Decrement(ref pendingWrites); droppedFrames++; return; }
                byte[] raw = request.GetData<byte>().ToArray();
                lock (stamps) stamps.Add((index, stamp));
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        byte[] jpg = ImageConversion.EncodeArrayToJPG(raw, GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height, 0, JpgQuality);
                        File.WriteAllBytes(path, jpg);
                    }
                    catch (Exception e) { Debug.LogWarning("ClipDirector: frame write failed: " + e.Message); }
                    finally { Interlocked.Decrement(ref pendingWrites); }
                });
            });
        }
    }
}
#endif
