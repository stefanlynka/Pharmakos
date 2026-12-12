using System.Collections;
using UnityEngine;

/// <summary>
/// The Ninefold studio splash (prototype). The camera starts inside the labyrinth at its entrance, walks north up the
/// first corridor while a golden thread runs ahead along the floor lighting the fire pits, then rises and tilts down at
/// the top turn as the thread races through the rest of the maze. It ends straight overhead with a narrow field of
/// view, so the 3D maze flattens into the logo (walls = the N's wedges, fire pits = the nine dots), and the wordmark
/// fades in beneath. Any key or click skips.
///
/// Built by Tools → Studio Splash → Build Area (Editor/StudioSplashBuilder.cs), which lays the maze out in this
/// object's local space: x east, z north, y up, the maze's south-west corner at the origin. Its own base camera
/// (depth 50) draws over every other camera while it plays; its own overlay canvas holds the wordmark and the black
/// cover. Plays on boot only when Play On Boot is ticked; Ctrl+Shift+N replays it in the editor and dev builds.
/// </summary>
public class StudioSplash : MonoBehaviour
{
    public static StudioSplash Instance { get; private set; }
    public static bool IsPlaying { get; private set; }

    /// <summary>The splash's clock: unscaled time, or the fixed capture step when Time.captureDeltaTime is set
    /// (frame-by-frame recording), so a recording plays at the authored speed. SplashFlame reads it too.</summary>
    public static float Now { get; private set; }

    private static float Step => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;

    [Header("Scene (filled by the builder)")]
    [SerializeField] private Camera splashCamera;
    [SerializeField] private GameObject sceneRoot;
    [Tooltip("The fire pits, in the order the thread reaches them.")]
    [SerializeField] private SplashFlame[] flames;
    [SerializeField] private LineRenderer thread;
    [Tooltip("The thread's route, in this object's local space, from the entrance to the last fire pit.")]
    [SerializeField] private Vector3[] threadPath;
    [SerializeField] private Light overheadLight;
    [SerializeField] private GameObject canvasRoot;
    [SerializeField] private CanvasGroup cover;
    [SerializeField] private CanvasGroup wordmark;

    [Header("Playback")]
    [Tooltip("Play when the game boots, before the main menu is revealed. Off while this is a prototype.")]
    [SerializeField] private bool playOnBoot;
    [Tooltip("Seconds of black before the first fire pit lights.")]
    [SerializeField] private float darkBeat = 0.35f;
    [Tooltip("Seconds the opening black takes to lift.")]
    [SerializeField] private float coverFade = 0.8f;
    [Tooltip("Seconds walking up the first corridor.")]
    [SerializeField] private float walkDuration = 1.8f;
    [Tooltip("Seconds rising from the corridor to straight overhead.")]
    [SerializeField] private float craneDuration = 2.0f;
    [Tooltip("Seconds the wordmark takes to appear (starts as the camera settles).")]
    [SerializeField] private float wordmarkFade = 0.6f;
    [Tooltip("Seconds the finished logo holds.")]
    [SerializeField] private float hold = 1.0f;
    [Tooltip("Seconds to black at the end (and after a skip).")]
    [SerializeField] private float fadeOut = 0.5f;
    [Tooltip("Seconds the black takes to lift off the main menu.")]
    [SerializeField] private float reveal = 0.6f;

    [Header("Camera (local to this object)")]
    [Tooltip("Where the walk starts: in the doorway, so the first fire pit lights a few metres ahead.")]
    [SerializeField] private Vector3 walkStart = new Vector3(1.5f, 1.6f, -1.6f);
    [SerializeField] private Vector3 walkEnd = new Vector3(1.5f, 1.6f, 4.8f);
    [Tooltip("Degrees the walking camera looks down, so it sees the fire pits ahead.")]
    [SerializeField] private float walkPitch = 8f;
    [SerializeField] private float walkFov = 60f;
    [Tooltip("Fraction of the rise spent going straight up (looking ahead) before the camera tilts down onto the maze.")]
    [SerializeField] [Range(0f, 0.8f)] private float tiltDelay = 0.25f;
    [Tooltip("Below 1 the camera climbs faster early in the rise (0.55 clears the walls in about a fifth of it).")]
    [SerializeField] [Range(0.3f, 1f)] private float riseFrontLoad = 0.55f;
    [Tooltip("Ground point at the centre of the final frame (a little south of the maze's centre leaves room for the wordmark).")]
    [SerializeField] private Vector3 overheadTarget = new Vector3(4.5f, 0f, 3.2f);
    [Tooltip("Metres of ground the final frame shows top to bottom.")]
    [SerializeField] private float overheadView = 15f;
    [Tooltip("Field of view at the end. Narrow + far = nearly flat, so the maze reads as the logo.")]
    [SerializeField] private float overheadFov = 12f;

    [Header("Thread and light")]
    [Tooltip("How far ahead of the walking camera the thread runs (metres along the route).")]
    [SerializeField] private float threadLead = 2.6f;
    [Tooltip("Fire pits light this far before the thread reaches them.")]
    [SerializeField] private float flameLead = 0.4f;
    [Tooltip("Fraction of the rise by which the thread has reached the last fire pit.")]
    [SerializeField] [Range(0.3f, 1f)] private float threadFinish = 0.8f;
    [Tooltip("The overhead light fades up during the rise so the wall tops read as the logo's strokes.")]
    [SerializeField] private float overheadLightIntensity = 400f;
    [Tooltip("The flames die down to this fraction of their height as the camera tilts overhead, leaving the glowing coal beds as the logo's dots.")]
    [SerializeField] [Range(0.1f, 1f)] private float overheadFlameHeight = 0.6f;

    [Header("Sound (through AudioHandler: cue voices and mixer group)")]
    [Tooltip("One note per fire pit, in lighting order: three groups of three (up the first corridor, down the second, up the third).")]
    [SerializeField] private AudioClip[] pitNotes;
    [Tooltip("Playback pitch for each note (a sample played up or down to the wanted note; 1 = as recorded).")]
    [SerializeField] private float[] pitNotePitch;
    [SerializeField] [Range(0f, 1f)] private float noteVolume = 0.6f;
    [Tooltip("The first note of each group of three is this much louder than the other two, so the groups are heard.")]
    [SerializeField] [Range(1f, 2f)] private float groupAccent = 1.35f;
    [Tooltip("The fire catching, under each pit's note.")]
    [SerializeField] private AudioClip igniteClip;
    [SerializeField] [Range(0f, 1f)] private float igniteVolume = 0.3f;
    [Tooltip("Struck as the logo settles overhead.")]
    [SerializeField] private AudioClip settleClip;
    [SerializeField] [Range(0f, 1f)] private float settleVolume = 0.5f;
    [Tooltip("Dip the music while the splash plays.")]
    [SerializeField] private bool duckMusic = true;

    private float[] flameDistances;
    private float[] pathDistances;
    private float pathLength;
    private bool skipRequested;
    private bool settleStruck;
    private int litCount;
    private AudioSource[] voices;
    private AudioSource effects;
    private AudioSource settleVoice;
    private Coroutine running;

    private void Awake()
    {
        Instance = this;
        HideAll();
    }

    private void Update()
    {
        Now += Step;
    }

    private void Start()
    {
        if (playOnBoot)
            Play();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        IsPlaying = false;
    }

    [ContextMenu("Play")]
    public void Play()
    {
        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    private void HideAll()
    {
        if (sceneRoot != null) sceneRoot.SetActive(false);
        if (splashCamera != null) splashCamera.enabled = false;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    private IEnumerator Run()
    {
        IsPlaying = true;
        skipRequested = false;
        settleStruck = false;
        litCount = 0;
        AudioHandler handler = Audio;
        if (duckMusic && handler != null)
            handler.FadeMusicOut();
        MeasurePath();

        sceneRoot.SetActive(true);
        splashCamera.enabled = true;
        canvasRoot.SetActive(true);
        foreach (SplashFlame flame in flames)
            flame.ResetUnlit();
        thread.positionCount = 0;
        overheadLight.intensity = 0f;
        wordmark.alpha = 0f;
        cover.alpha = 1f;

        float craneStart = darkBeat + walkDuration;
        float settled = craneStart + craneDuration;
        float end = settled + wordmarkFade + hold;
        float t = 0f;

        while (t < end && !skipRequested)
        {
            InputGuard.BlockFor(0.2f);
            Evaluate(t, craneStart);
            if (t > 0.3f && (Input.anyKeyDown || PointerInput.GetButtonDown(0) || PointerInput.GetButtonDown(1)))
                skipRequested = true;
            yield return null;
            t += Step;
        }

        // To black, drop the splash, then lift the black off whatever is underneath (the main menu).
        float from = cover.alpha;
        for (float f = 0f; f < fadeOut; f += Step)
        {
            InputGuard.BlockFor(0.2f);
            cover.alpha = Mathf.Lerp(from, 1f, f / fadeOut);
            yield return null;
        }
        cover.alpha = 1f;
        sceneRoot.SetActive(false);
        splashCamera.enabled = false;
        wordmark.alpha = 0f;

        for (float f = 0f; f < reveal; f += Step)
        {
            cover.alpha = 1f - Mathf.SmoothStep(0f, 1f, f / reveal);
            yield return null;
        }

        HideAll();
        if (duckMusic && handler != null)
            handler.FadeMusicIn();
        IsPlaying = false;
        running = null;
    }

    private void Evaluate(float t, float craneStart)
    {
        cover.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - darkBeat * 0.5f) / coverFade));

        float walk = Mathf.Clamp01((t - darkBeat) / walkDuration);
        float crane = Mathf.Clamp01((t - craneStart) / craneDuration);

        // Camera: walk north up the first corridor, pause a beat at the turn, then rise straight up still looking ahead
        // (the walls slide away below), and once clear of them tilt down onto the maze. Height climbs geometrically
        // (fast early, so it clears the walls) and the field of view narrows late, so it ends far away and nearly flat.
        Vector3 pos = Vector3.Lerp(walkStart, walkEnd, EaseInOut(walk));
        Quaternion rot = Quaternion.Euler(walkPitch, 0f, 0f);
        float fov = walkFov;
        float tilt = 0f;
        if (crane > 0f)
        {
            // Front-loaded: clears the 6 m walls in the first fifth of the rise instead of staring at the far wall.
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Pow(crane, riseFrontLoad));
            tilt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((crane - tiltDelay) / (1f - tiltDelay)));
            float zoom = EaseInOut(crane);
            fov = Mathf.Lerp(walkFov, overheadFov, zoom * zoom);
            float finalHeight = overheadView / (2f * Mathf.Tan(overheadFov * 0.5f * Mathf.Deg2Rad));
            float height = walkEnd.y * Mathf.Pow(finalHeight / walkEnd.y, rise);
            pos = new Vector3(Mathf.Lerp(walkEnd.x, overheadTarget.x, tilt), height,
                Mathf.Lerp(walkEnd.z, overheadTarget.z, tilt));

            // Look from where the walker was looking toward the final frame's centre; up turns from the sky to north
            // so the maze ends upright (north at the top of the screen).
            Vector3 gaze = walkEnd + Quaternion.Euler(walkPitch, 0f, 0f) * Vector3.forward * 12f;
            Vector3 target = Vector3.Lerp(gaze, overheadTarget, tilt);
            Vector3 up = Vector3.Slerp(Vector3.up, Vector3.forward, tilt);
            rot = Quaternion.LookRotation(target - pos, up);
        }
        splashCamera.transform.SetPositionAndRotation(transform.TransformPoint(pos), transform.rotation * rot);
        splashCamera.fieldOfView = fov;

        // Thread: just ahead of the walking camera (the first leg runs north from z = 0), then racing to the end.
        float tip;
        if (t < darkBeat)
            tip = 0f;
        else if (crane <= 0f)
            tip = pos.z + threadLead;
        else
            tip = Mathf.Lerp(walkEnd.z + threadLead, pathLength, EaseInOut(Mathf.Clamp01(crane / threadFinish)));
        DrawThread(tip);

        float flameHeight = Mathf.Lerp(1f, overheadFlameHeight, tilt);
        for (int i = 0; i < flames.Length; i++)
        {
            flames[i].Height = flameHeight;
            flames[i].Overhead = tilt;
            if (!flames[i].IsLit && t >= darkBeat && tip >= flameDistances[i] - flameLead)
            {
                flames[i].Ignite();
                PlayPitSound(litCount++);
            }
        }

        overheadLight.intensity = overheadLightIntensity * Mathf.SmoothStep(0f, 1f, crane);
        if (!settleStruck && t >= craneStart + craneDuration - 0.2f)
        {
            settleStruck = true;
            PlaySettle();
        }
        wordmark.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - (craneStart + craneDuration - 0.2f)) / wordmarkFade));
    }

    private static AudioHandler Audio => View.Instance != null ? View.Instance.AudioHandler : null;

    /// <summary>The n-th pit to light: its note (accented at the start of each group of three) and the fire catching.</summary>
    private void PlayPitSound(int n)
    {
        if (!EnsureVoices())
            return;
        if (pitNotes != null && n < pitNotes.Length && pitNotes[n] != null)
        {
            // Each note gets a voice of its own, so the harp rings on instead of being cut by the next sound
            AudioSource voice = voices[n % voices.Length];
            voice.Stop();
            voice.clip = pitNotes[n];
            voice.pitch = pitNotePitch != null && n < pitNotePitch.Length ? pitNotePitch[n] : 1f;
            voice.volume = Mathf.Clamp01(noteVolume * (n % 3 == 0 ? groupAccent : 1f));
            voice.Play();
        }
        if (igniteClip != null)
        {
            effects.pitch = 0.92f + 0.03f * (n % 3);
            effects.PlayOneShot(igniteClip, igniteVolume);
        }
    }

    private void PlaySettle()
    {
        if (settleClip != null && EnsureVoices())
            settleVoice.PlayOneShot(settleClip, settleVolume);
    }

    /// <summary>The splash's own audio sources (made on first use), routed like the game's cues so the sound settings
    /// apply. False when there's no AudioHandler to take the routing from.</summary>
    private bool EnsureVoices()
    {
        if (voices != null)
            return true;
        AudioHandler handler = Audio;
        if (handler == null)
            return false;
        AudioSource Make()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = handler.CuesGroup;
            return source;
        }
        voices = new AudioSource[9];
        for (int i = 0; i < voices.Length; i++)
            voices[i] = Make();
        effects = Make();
        settleVoice = Make();
        return true;
    }

    private void MeasurePath()
    {
        pathDistances = new float[threadPath.Length];
        pathLength = 0f;
        for (int i = 1; i < threadPath.Length; i++)
        {
            pathLength += Vector3.Distance(threadPath[i - 1], threadPath[i]);
            pathDistances[i] = pathLength;
        }

        // Each fire pit's distance along the route = the route distance of its closest point.
        flameDistances = new float[flames.Length];
        for (int f = 0; f < flames.Length; f++)
        {
            Vector3 p = transform.InverseTransformPoint(flames[f].transform.position);
            float best = float.MaxValue;
            for (int i = 1; i < threadPath.Length; i++)
            {
                Vector3 a = threadPath[i - 1], b = threadPath[i];
                Vector3 ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                Vector3 c = a + ab * u;
                float d = new Vector2(p.x - c.x, p.z - c.z).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    flameDistances[f] = pathDistances[i - 1] + ab.magnitude * u;
                }
            }
        }
    }

    private void DrawThread(float tip)
    {
        tip = Mathf.Clamp(tip, 0f, pathLength);
        int count = 1;
        while (count < threadPath.Length && pathDistances[count] <= tip)
            count++;

        bool partial = count < threadPath.Length;
        thread.positionCount = tip <= 0f ? 0 : count + (partial ? 1 : 0);
        if (thread.positionCount == 0)
            return;

        for (int i = 0; i < count; i++)
            thread.SetPosition(i, transform.TransformPoint(threadPath[i]));
        if (partial)
        {
            Vector3 a = threadPath[count - 1], b = threadPath[count];
            float u = (tip - pathDistances[count - 1]) / Mathf.Max(pathDistances[count] - pathDistances[count - 1], 1e-5f);
            thread.SetPosition(count, transform.TransformPoint(Vector3.Lerp(a, b, u)));
        }
    }

    private static float EaseInOut(float x)
    {
        return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
    }
}
