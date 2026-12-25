#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UI;

/// <summary>
/// Records short clips (Steam GIFs, trailer bits) with a scripted pointer: a <see cref="Take"/> is a list of
/// steps (move the pointer, press, release, wait, call code, start/stop recording) run in game time.
/// While a take runs, the pointer is scripted (<see cref="PointerInput"/>) and a drawn cursor stands in for the
/// mouse. Steps run in real (unscaled) time. Recording captures real-time frames with their timestamps to
/// Claude/Clips/&lt;name&gt;/ (JPGs + times.txt), plus the final audio mix (audio.wav), the pointer and camera focus
/// per frame (track.txt) and the time each step started (markers.txt). Tools/Clips/make_gifs.py turns recordings
/// into GIFs; Tools/Shorts/make_short.py into vertical shorts (see Tools/Shorts/README.md).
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
    /// <summary>Diagnostics: false records sound, markers and the track but no frames.</summary>
    public static bool CaptureFrames = true;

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
    double recordStart;
    Func<Vector2> focus;
    ClipAudioTap audioTap;
    long recordStartTicks;
    readonly List<(double time, string label)> markers = new List<(double, string)>();
    readonly List<string> track = new List<string>();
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

    /// <summary>Adds a line to the running take's log (shown in Status when it finishes) and the console.</summary>
    public static void LogLine(string line)
    {
        Debug.LogWarning("ClipDirector: " + line);
        if (Instance != null) Instance.log.Add(line);
    }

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
        /// <summary>A named point in the recording (markers.txt), for cutting by name instead of by seconds.</summary>
        public Take Mark(string label) => Add("mark " + label, d => Once(() => d.AddMarker("mark:" + label)));
        /// <summary>What the shorts camera should look at from here on (track.txt); null: back to following the pointer.</summary>
        public Take Focus(Func<Vector2> target) => Add("focus", d => Once(() => d.focus = target));
        public Take Focus(Transform target) => Focus(target == null ? null : (Func<Vector2>)(() => ScreenOf(target)));
        /// <summary>Shows or hides the drawn cursor from here on.</summary>
        public Take Cursor(bool visible) => Add("cursor " + visible, d => Once(() => { ShowCursor = visible; d.SetCursorVisible(true); }));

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
        focus = null;
        PointerInput.SetScripted(true);
        SetCursorVisible(true);
        int index = 0;
        foreach (var step in take.Steps)
        {
            index++;
            if (recording) AddMarker($"step {index}: {step.name}");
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
        if (recording) { recording = false; StopAudio(); WriteInfo(); }
        TakeCamera.Home();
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
            foreach (string extra in new[] { "track.txt", "markers.txt", "audio.wav" })
                File.Delete(Path.Combine(recordFolder, extra));
        }
        Directory.CreateDirectory(recordFolder);
        recordFrame = 0;
        droppedFrames = 0;
        lock (stamps) stamps.Clear();
        markers.Clear();
        track.Clear();
        recordStart = Time.realtimeSinceStartupAsDouble;
        recordStartTicks = System.Diagnostics.Stopwatch.GetTimestamp();
        StartAudio();
        recording = true;
        StartCoroutine(CaptureLoop());
        yield break;
    }

    IEnumerator StopRecordingRoutine()
    {
        if (!recording) yield break;
        recording = false;
        StopAudio();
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
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (audioTap != null && audioTap.FirstTicks >= 0)
        {
            WriteWav(Path.Combine(recordFolder, "audio.wav"), audioTap.TakeSamples(AudioSettings.outputSampleRate), audioTap.Channels, AudioSettings.outputSampleRate);
            sb.Append($"audio_gaps={audioTap.Gaps}\naudio_gap_seconds={audioTap.GapSeconds.ToString("0.000", inv)}\n");
            File.WriteAllText(Path.Combine(recordFolder, "audio_chunks.txt"), audioTap.ChunkLog);
            // Seconds from the first frame's clock to the first audio sample (both real time).
            double offset = (audioTap.FirstTicks - recordStartTicks) / (double)System.Diagnostics.Stopwatch.Frequency;
            sb.Append("audio_offset=").Append(offset.ToString("0.0000", inv)).Append('\n');
        }
        if (audioTap != null) { Destroy(audioTap); audioTap = null; }
        File.WriteAllText(Path.Combine(recordFolder, "track.txt"), string.Join("\n", track) + "\n");
        var markerLines = new System.Text.StringBuilder();
        foreach (var (time, label) in markers) markerLines.Append(time.ToString("0.0000", inv)).Append('\t').Append(label).Append('\n');
        File.WriteAllText(Path.Combine(recordFolder, "markers.txt"), markerLines.ToString());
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
    // On a 60 Hz display 50 takes every second frame (an even 30 fps): set it to 62 for true 60 fps footage.
    public static float MaxCaptureRate = 50f;
    const int MaxPendingFrames = 30;
    const int JpgQuality = 95;
    int droppedFrames;
    readonly List<(int index, double time)> stamps = new List<(int, double)>();

    // JPG encoding runs on a few below-normal-priority threads of its own. On the thread pool it took every core at
    // 1440p, and the audio mixer thread starved: the recorded sound (and the editor's own) dropped buffers.
    // Five keep up with 4K at ~30 fps on 16 cores without starving the audio thread; fewer on small machines.
    static readonly int EncodeThreads = Mathf.Clamp(SystemInfo.processorCount / 3, 2, 5);
    static System.Collections.Concurrent.BlockingCollection<Action> encodeQueue;
    static System.Collections.Concurrent.BlockingCollection<Action> EncodeQueue
    {
        get
        {
            if (encodeQueue != null) return encodeQueue;
            encodeQueue = new System.Collections.Concurrent.BlockingCollection<Action>();
            for (int i = 0; i < EncodeThreads; i++)
            {
                var thread = new Thread(() => { foreach (Action job in encodeQueue.GetConsumingEnumerable()) job(); })
                { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "ClipDirector encode " + i };
                thread.Start();
            }
            return encodeQueue;
        }
    }

    IEnumerator CaptureLoop()
    {
        var endOfFrame = new WaitForEndOfFrame();
        double start = recordStart;
        double lastShot = double.NegativeInfinity;
        while (recording)
        {
            yield return endOfFrame;
            if (!recording) break;
            double now = Time.realtimeSinceStartupAsDouble - start;
            if (now - lastShot < 1.0 / MaxCaptureRate - 0.002) continue;
            if (!CaptureFrames) continue;
            if (Volatile.Read(ref pendingWrites) >= MaxPendingFrames) { droppedFrames++; continue; }
            lastShot = now;

            int width = UnityEngine.Screen.width, height = UnityEngine.Screen.height;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
            int index = recordFrame++;
            double stamp = now;
            Vector2 pointer = PointerInput.Position;
            Vector2 focusPoint = new Vector2(-1f, -1f);
            if (focus != null)
            {
                try { focusPoint = focus(); } catch (Exception) { focus = null; }
            }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            track.Add(string.Format(inv, "{0} {1:0.0} {2:0.0} {3} {4:0.0} {5:0.0}", index, pointer.x, pointer.y,
                PointerInput.GetButton(0) ? 1 : 0, focusPoint.x, focusPoint.y));
            string path = Path.Combine(recordFolder, $"frame_{index:D5}.jpg");
            Interlocked.Increment(ref pendingWrites);
            // No managed allocations per frame: at 1440p a fresh 15 MB array a frame made the GC pause often enough
            // to starve the audio callback (OnAudioFilterRead is managed), so the recorded sound lost buffers.
            // Readbacks land in pooled native arrays, and JPGs are encoded into native memory.
            NativeArray<byte> pixels = RentPixels(width * height * 4);
            UnityEngine.Rendering.AsyncGPUReadback.RequestIntoNativeArray(ref pixels, target, 0, TextureFormat.RGBA32, request =>
            {
                RenderTexture.ReleaseTemporary(target);
                if (request.hasError) { ReturnPixels(pixels); Interlocked.Decrement(ref pendingWrites); droppedFrames++; return; }
                lock (stamps) stamps.Add((index, stamp));
                EncodeQueue.Add(() =>
                {
                    try
                    {
                        using (NativeArray<byte> jpg = ImageConversion.EncodeNativeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height, 0, JpgQuality))
                        {
                            byte[] buffer = WriteBuffer(jpg.Length);
                            NativeArray<byte>.Copy(jpg, 0, buffer, 0, jpg.Length);
                            using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                                file.Write(buffer, 0, jpg.Length);
                        }
                    }
                    catch (Exception e) { Debug.LogWarning("ClipDirector: frame write failed: " + e.Message); }
                    finally { ReturnPixels(pixels); Interlocked.Decrement(ref pendingWrites); }
                });
            });
        }
    }

    static readonly System.Collections.Concurrent.ConcurrentBag<NativeArray<byte>> pixelPool = new System.Collections.Concurrent.ConcurrentBag<NativeArray<byte>>();
    [ThreadStatic] static byte[] writeBuffer;

    static NativeArray<byte> RentPixels(int length)
    {
        while (pixelPool.TryTake(out NativeArray<byte> pooled))
        {
            if (pooled.Length == length) return pooled;
            pooled.Dispose(); // the resolution changed
        }
        return new NativeArray<byte>(length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
    }

    static void ReturnPixels(NativeArray<byte> pixels) => pixelPool.Add(pixels);

    static byte[] WriteBuffer(int length)
    {
        if (writeBuffer == null || writeBuffer.Length < length) writeBuffer = new byte[Math.Max(length, 4 << 20)];
        return writeBuffer;
    }

    // ------------------------------------------------------------------ markers and audio

    void AddMarker(string label)
    {
        if (!recording) return;
        markers.Add((Time.realtimeSinceStartupAsDouble - recordStart, label));
    }

    /// <summary>Taps the final mix: a filter added after everything on the AudioListener (MasterLimiter included).</summary>
    void StartAudio()
    {
        AudioListener listener = FindObjectOfType<AudioListener>();
        if (listener == null) { log.Add("no AudioListener: recording without sound"); return; }
        audioTap = listener.gameObject.AddComponent<ClipAudioTap>();
        audioTap.Active = true;
    }

    void StopAudio()
    {
        if (audioTap != null) audioTap.Active = false;
    }

    static void WriteWav(string path, float[] samples, int channels, int rate)
    {
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            int bytes = samples.Length * 4;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + bytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)3); // IEEE float
            writer.Write((short)channels);
            writer.Write(rate);
            writer.Write(rate * channels * 4);
            writer.Write((short)(channels * 4));
            writer.Write((short)32);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(bytes);
            foreach (float sample in samples) writer.Write(sample);
        }
    }
}

/// <summary>
/// Collects what the AudioListener outputs (on the audio thread) while ClipDirector records, with the real time each
/// buffer was mixed. If the editor stalls the audio thread, buffers arrive late or not at all; TakeSamples lays each
/// buffer at its own time (silence fills a gap) so the sound stays in step with the frames.
/// </summary>
public class ClipAudioTap : MonoBehaviour
{
    public volatile bool Active;
    /// <summary>Stopwatch time of the first buffer mixed while recording: the audio clock the frames are matched to.</summary>
    public long FirstTicks = -1;
    public int Channels = 2;
    public int Gaps;
    public double GapSeconds;
    readonly List<(long ticks, float[] data)> chunks = new List<(long, float[])>();
    readonly object gate = new object();

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (!Active) return;
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        lock (gate)
        {
            if (FirstTicks < 0) FirstTicks = now;
            Channels = channels;
            chunks.Add((now, (float[])data.Clone()));
        }
    }

    /// <summary>Diagnostics: each buffer's arrival (ms after the first) and length in sample frames.</summary>
    public string ChunkLog = "";

    public float[] TakeSamples(int rate)
    {
        lock (gate)
        {
            var chunkLog = new System.Text.StringBuilder();
            foreach (var (ticks, data) in chunks)
                chunkLog.Append(((ticks - FirstTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))
                    .Append(' ').Append(data.Length / Math.Max(1, Channels)).Append('\n');
            ChunkLog = chunkLog.ToString();
            var all = new List<float>(chunks.Count * 2048);
            double frequency = System.Diagnostics.Stopwatch.Frequency;
            long written = 0; // sample frames
            foreach (var (ticks, data) in chunks)
            {
                int frames = data.Length / Math.Max(1, Channels);
                // Where this buffer belongs: its mix time, less one buffer (it was mixed for what follows it).
                long due = (long)Math.Round((ticks - FirstTicks) / frequency * rate);
                long behind = due - written;
                if (behind > frames + rate / 50) // more than a buffer and 20 ms late: buffers went missing
                {
                    long fill = behind - frames;
                    all.AddRange(new float[fill * Channels]);
                    written += fill;
                    Gaps++;
                    GapSeconds += fill / (double)rate;
                }
                all.AddRange(data);
                written += frames;
            }
            chunks.Clear();
            return all.ToArray();
        }
    }
}
#endif
