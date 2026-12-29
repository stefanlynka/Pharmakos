using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The main menu's opening: the first time the Start screen comes up in a session, the altar camera flies from the dark
/// plaza in front of the temple, up the steps and through the door, down the nave toward the altar between its two
/// braziers. Lightning flashes through the clerestory and, for a moment, shows the eleven gods seated round the dais in
/// silhouette, and Hades' bone throne among them, empty. The camera comes on to the altar and settles in its usual
/// framing, and only then is the hand dealt. Any key or click skips to the end.
///
/// The path is <see cref="Keys"/>: scene transforms (move and rotate them in the scene view; each one's forward is where
/// the camera looks), each with its time. The camera's own resting pose is the last key, so the menu framing stays
/// whatever the camera is set to. Lights in <see cref="LightningLights"/> are authored at their peak and dark otherwise.
/// While <see cref="IsHolding"/>, <see cref="MainMenuAltar"/> keeps the hand back.
/// </summary>
public class MenuIntro : MonoBehaviour
{
    [System.Serializable]
    public class Key
    {
        public Transform Point;
        [Tooltip("Seconds from the start of the intro.")]
        public float Time;
        [Tooltip("Field of view at this key, eased between keys. 0 keeps the camera's own (its resting one).")]
        public float Fov;
    }

    [System.Serializable]
    public class Bolt
    {
        [Tooltip("A quad behind a clerestory window with an additive material; its _BaseColor is driven.")]
        public Renderer Renderer;
        [Tooltip("When it shows, as fractions of the flash's duration; in between it follows the flash's flicker.")]
        public Vector2 Window = new Vector2(0f, 0.2f);
    }

    /// <summary>True from launch until the intro has played (or been skipped): the menu holds its hand back.</summary>
    public static bool IsHolding { get; private set; }

    static bool playedThisSession;

    // Statics survive play mode in the editor when domain reload is off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsHolding = false;
        playedThisSession = false;
    }

    [Header("Scene")]
    public Screen StartScreen;
    public Camera Camera;
    [Tooltip("The flight, in order. The camera's resting pose (as set in the scene) follows the last key.")]
    public List<Key> Keys = new List<Key>();
    [Tooltip("When the camera arrives at its resting pose.")]
    public float Duration = 13.5f;
    [Tooltip("Far clip while the intro plays (the camera's own is short, for the altar alone).")]
    public float FarClip = 1800f;
    [Tooltip("Play on launch. Off: the menu opens on the altar, as before.")]
    public bool PlayOnLaunch = true;
    [Tooltip("Seconds before a key or click can skip (so a click that started the game doesn't).")]
    public float SkipAfter = 0.4f;
    [Tooltip("Shown only while the flight plays: the night round the temple (the altar camera is an overlay, so "
        + "without it the Main Camera's view shows through the sky). Leave them inactive in the scene.")]
    public GameObject[] IntroOnly;

    [Header("Lightning")]
    [Tooltip("Seconds into the intro.")]
    public float LightningTime = 9.2f;
    public float LightningDuration = 1.2f;
    [Tooltip("Brightness of the flash over its duration (0..1).")]
    public AnimationCurve LightningCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.025f, 1f), new Keyframe(0.08f, 0.12f), new Keyframe(0.13f, 0.9f),
        new Keyframe(0.24f, 0.25f), new Keyframe(0.32f, 0.55f), new Keyframe(1f, 0f));
    [Tooltip("Authored at their peak; dark outside the flash.")]
    public Light[] LightningLights;
    [Tooltip("The clerestory sky: flashes from its material's colour to this.")]
    public Renderer[] SkyRenderers;
    [ColorUsage(false, true)] public Color SkyFlashColor = new Color(1.6f, 1.8f, 2.4f);
    [Tooltip("The walls behind the gods glow with the flash (an even wash, so the gods stand dark against it). Their "
        + "material needs emission on, with its albedo as the emission map.")]
    public Renderer[] WallRenderers;
    [ColorUsage(false, true)] public Color WallFlashColor = new Color(0.55f, 0.62f, 0.8f);
    [Tooltip("Painted light in the air behind the throne (additive quads). It dies to black before the corners, so the "
        + "gods and the throne stand dark against it and the room's edges stay unseen.")]
    public Renderer[] GlowRenderers;
    [ColorUsage(false, true)] public Color GlowColor = new Color(1.1f, 1.25f, 1.6f);
    [Tooltip("How much of the glow is there before and after the flash.")]
    [Range(0f, 1f)] public float GlowRest = 0.05f;
    [Tooltip("The cold light on Hades' throne: always on, this many times brighter at the flash's peak.")]
    public Light ThroneLight;
    public float ThroneFlashBoost = 5f;
    [Tooltip("Bolts seen through the clerestory windows. Hidden outside their part of the flash.")]
    public Bolt[] Bolts;
    [ColorUsage(false, true)] public Color BoltColor = new Color(3f, 3.2f, 4f);
    public AudioClip Thunder;
    public float ThunderDelay = 0.35f;
    [Range(0f, 2f)] public float ThunderVolume = 0.9f;
    [Range(0.5f, 1.5f)] public float ThunderPitch = 0.72f;

#if UNITY_EDITOR
    // Editor-only test seam: holds the flight at this many seconds (for captures at fixed moments).
    [System.NonSerialized] public float? DebugTime;
#endif

    bool playing;
    bool pending;
    float startTime;
    bool thunderPlayed;
    Vector3 restPosition;
    Quaternion restRotation;
    float restFarClip;
    float restFov;
    float[] lightPeaks;
    float throneRest;
    MaterialPropertyBlock block;
    Color[] skyRest;

    const float LookDistance = 150f;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        pending = PlayOnLaunch && !playedThisSession && Camera != null && Keys.Count > 0;
        IsHolding = pending;

        lightPeaks = new float[LightningLights != null ? LightningLights.Length : 0];
        for (int i = 0; i < lightPeaks.Length; i++)
        {
            if (LightningLights[i] == null) continue;
            lightPeaks[i] = LightningLights[i].intensity;
            LightningLights[i].enabled = false;
        }
        if (ThroneLight != null) throneRest = ThroneLight.intensity;
        if (Bolts != null)
            foreach (Bolt b in Bolts)
                if (b != null && b.Renderer != null) b.Renderer.enabled = false;
        block = new MaterialPropertyBlock();
        skyRest = new Color[SkyRenderers != null ? SkyRenderers.Length : 0];
        for (int i = 0; i < skyRest.Length; i++)
            if (SkyRenderers[i] != null && SkyRenderers[i].sharedMaterial != null)
                skyRest[i] = SkyRenderers[i].sharedMaterial.GetColor(BaseColorId);
    }

    void Update()
    {
        if (pending && StartScreen != null && StartScreen.IsActive) Begin();
        if (!playing) return;

        float t = Time.unscaledTime - startTime;
#if UNITY_EDITOR
        if (DebugTime.HasValue) t = DebugTime.Value;
#endif
        if (t > SkipAfter && (Input.anyKeyDown || PointerInput.GetButtonDown(0) || PointerInput.GetButtonDown(1)))
        {
            Finish();
            return;
        }
        // Leaving the menu mid-flight (it can't, but in case): finish so the camera is back where it belongs.
        if (StartScreen == null || !StartScreen.IsActive)
        {
            Finish();
            return;
        }

        Pose(t);
        Flash(t - LightningTime);
        if (!thunderPlayed && t >= LightningTime + ThunderDelay)
        {
            thunderPlayed = true;
            PlayThunder();
        }
        if (t >= Duration) Finish();
    }

    /// <summary>Plays the flight again from the plaza, taking the hand back first (dev hotkey Ctrl+Shift+I).</summary>
    public void Replay()
    {
        if (playing || StartScreen == null || !StartScreen.IsActive || Camera == null || Keys.Count == 0) return;
        IsHolding = true;
        MainMenuAltar altar = FindObjectOfType<MainMenuAltar>();
        if (altar != null) altar.HoldHand();
        pending = true;
    }

    void Begin()
    {
        pending = false;
        playing = true;
        playedThisSession = true;
        startTime = Time.unscaledTime;
        thunderPlayed = false;
        restPosition = Camera.transform.position;
        restRotation = Camera.transform.rotation;
        restFarClip = Camera.farClipPlane;
        restFov = Camera.fieldOfView;
        Camera.farClipPlane = Mathf.Max(restFarClip, FarClip);
        SetIntroOnly(true);
        Pose(0f);
    }

    void Finish()
    {
        playing = false;
        pending = false;
        IsHolding = false;
        if (Camera != null)
        {
            Camera.transform.SetPositionAndRotation(restPosition, restRotation);
            Camera.farClipPlane = restFarClip;
            Camera.fieldOfView = restFov;
        }
        SetIntroOnly(false);
        Flash(-1f);
    }

    void SetIntroOnly(bool shown)
    {
        if (IntroOnly == null) return;
        foreach (GameObject go in IntroOnly)
            if (go != null && go.activeSelf != shown) go.SetActive(shown);
    }

    // ---------------------------------------------------------------- the flight ---

    int Count => Keys.Count + 1;

    Vector3 KeyPosition(int i)
    {
        i = Mathf.Clamp(i, 0, Count - 1);
        return i < Keys.Count ? Keys[i].Point.position : restPosition;
    }

    Vector3 KeyLook(int i)
    {
        i = Mathf.Clamp(i, 0, Count - 1);
        Vector3 p = KeyPosition(i);
        Vector3 f = i < Keys.Count ? Keys[i].Point.forward : restRotation * Vector3.forward;
        return p + f * LookDistance;
    }

    float KeyTime(int i) => i < Keys.Count ? Keys[i].Time : Duration;

    float KeyFov(int i)
    {
        i = Mathf.Clamp(i, 0, Count - 1);
        float f = i < Keys.Count ? Keys[i].Fov : 0f;
        return f > 0f ? f : restFov;
    }

    void Pose(float t)
    {
        int seg = 0;
        while (seg < Count - 2 && t >= KeyTime(seg + 1)) seg++;
        float t0 = KeyTime(seg), t1 = KeyTime(seg + 1);
        float u = Mathf.Clamp01((t - t0) / Mathf.Max(0.0001f, t1 - t0));
        // ease out of the first key and into the last (matching the next segment's speed roughly)
        if (seg == 0) u = 2f * u * u - u * u * u;
        if (seg == Count - 2) { float r = 1f - u; u = 1f - (2f * r * r - r * r * r); }

        Vector3 pos = CatmullRom(KeyPosition(seg - 1), KeyPosition(seg), KeyPosition(seg + 1), KeyPosition(seg + 2), u);
        Vector3 look = CatmullRom(KeyLook(seg - 1), KeyLook(seg), KeyLook(seg + 1), KeyLook(seg + 2), u);
        Quaternion rot;
        if (seg == Count - 2 && u >= 0.999f) rot = restRotation;
        else
        {
            // Roll-free look, blended into the resting rotation over the last segment (which may have roll or a pitch
            // the look point can't express exactly).
            rot = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
            if (seg == Count - 2) rot = Quaternion.Slerp(rot, restRotation, u * u);
        }
        Camera.transform.SetPositionAndRotation(pos, rot);
        Vector3 fov = CatmullRom(new Vector3(KeyFov(seg - 1), 0f, 0f), new Vector3(KeyFov(seg), 0f, 0f),
            new Vector3(KeyFov(seg + 1), 0f, 0f), new Vector3(KeyFov(seg + 2), 0f, 0f), u);
        Camera.fieldOfView = Mathf.Clamp(fov.x, 10f, 100f);
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
    {
        float u2 = u * u, u3 = u2 * u;
        return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3);
    }

    // ---------------------------------------------------------------- lightning ---

    void Flash(float since, float strength = 1f)
    {
        float k = since >= 0f && since <= LightningDuration ? strength * Mathf.Max(0f, LightningCurve.Evaluate(since / LightningDuration)) : 0f;
        for (int i = 0; i < lightPeaks.Length; i++)
        {
            Light l = LightningLights[i];
            if (l == null) continue;
            l.enabled = k > 0.001f;
            l.intensity = lightPeaks[i] * k;
        }
        for (int i = 0; i < skyRest.Length; i++)
        {
            Renderer r = SkyRenderers[i];
            if (r == null) continue;
            if (k <= 0.001f) { r.SetPropertyBlock(null); continue; }
            block.Clear();
            block.SetColor(BaseColorId, Color.LerpUnclamped(skyRest[i], SkyFlashColor, k));
            r.SetPropertyBlock(block);
        }
        if (WallRenderers != null)
            foreach (Renderer r in WallRenderers)
            {
                if (r == null) continue;
                if (k <= 0.001f) { r.SetPropertyBlock(null); continue; }
                block.Clear();
                block.SetColor(EmissionColorId, WallFlashColor * k);
                r.SetPropertyBlock(block);
            }
        if (GlowRenderers != null)
            foreach (Renderer r in GlowRenderers)
            {
                if (r == null) continue;
                block.Clear();
                block.SetColor(BaseColorId, GlowColor * Mathf.Lerp(GlowRest, 1f, k));
                r.SetPropertyBlock(block);
            }
        if (Bolts != null)
        {
            float u = since / LightningDuration;
            foreach (Bolt b in Bolts)
            {
                if (b == null || b.Renderer == null) continue;
                bool on = k > 0.001f && u >= b.Window.x && u <= b.Window.y;
                b.Renderer.enabled = on;
                if (!on) continue;
                block.Clear();
                // a bolt is there or it isn't: full strength through most of its flicker, fading only at the ends
                block.SetColor(BaseColorId, BoltColor * Mathf.Clamp01(k * 1.8f));
                b.Renderer.SetPropertyBlock(block);
            }
        }
        block.Clear();
        if (ThroneLight != null) ThroneLight.intensity = throneRest * (1f + (ThroneFlashBoost - 1f) * k);
    }

    void PlayThunder(float volume = 1f)
    {
        if (Thunder == null) return;
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayPitched(Thunder, ThunderVolume * volume, ThunderPitch);
    }

    /// <summary>
    /// The flight's lightning on its own (the victory screen's shot of the throne). <paramref name="since"/> is seconds
    /// since it struck, <paramref name="strength"/> scales it; past the end, or below 0, everything is dark again.
    /// </summary>
    public void PoseLightning(float since, float strength)
    {
        if (!playing && block != null) Flash(since, strength);
    }

    public void PlayThunderAt(float volume) => PlayThunder(volume);

    void OnDisable()
    {
        if (playing) Finish();
    }
}
