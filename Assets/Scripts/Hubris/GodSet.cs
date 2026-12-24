using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// One god's own dressing on the GodStage prefab (Docs/Design/GodFights.md G3): what kills the old enemy, what stands
/// round the board while the god fights, and the paint and light in the air. Every spear and arrow is an object in the
/// prefab, standing where it lands (see Missiles), so the look is edited there. GodStage drives it. Zeus has none: his
/// bolts are in GodStage. View only.
/// </summary>
public class GodSet : MonoBehaviour
{
    [Serializable]
    public class Sound
    {
        public AudioClip Clip;
        [Range(0f, 1.5f)] public float Volume = 0.7f;
        [Tooltip("Picked between x and y")]
        public Vector2 Pitch = Vector2.one;

        public void Play()
        {
            AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
            if (audio != null && Clip != null)
                audio.PlayPitched(Clip, Volume, UnityEngine.Random.Range(Pitch.x, Pitch.y));
        }
    }

    /// <summary>A flight: from how far, how fast, and the paint behind it.</summary>
    [Serializable]
    public class Flight
    {
        [Tooltip("World units back along the shaft")]
        public float Distance = 50f;
        public float Seconds = 0.18f;
        [Tooltip("Stroke set of the streak (Images/Particles/<name>), empty for none")]
        public string Streak = "Gold";
        public float StreakSize = 0.25f;
    }

    [Tooltip("The god's key (Ares, Apollo)")]
    [SerializeField] string god;

    [Header("In the air")]
    [Tooltip("Painted layers that fade in with the god")]
    [SerializeField] AmbientStrokes[] layers = new AmbientStrokes[0];
    [Tooltip("Lights that come up with the god, at the brightness set on them")]
    [SerializeField] Light[] lights = new Light[0];
    [Tooltip("How much of it shows while the god is still coming")]
    [SerializeField, Range(0f, 1f)] float whileComing = 0.4f;
    [SerializeField] float fadeSeconds = 1f;

    [Header("What kills the enemy")]
    [Tooltip("In the order they fly; the last is the blow that breaks the holder. They stand in the ruin until the god lands on them.")]
    [SerializeField] Transform[] strike = new Transform[0];
    [SerializeField] Flight strikeFlight = new Flight();
    [Tooltip("Silence before the first")]
    [SerializeField] float strikeHush;
    [Tooltip("From one to the next")]
    [SerializeField] float strikeGap = 0.25f;
    [Tooltip("Extra wait before the last")]
    [SerializeField] float lastPause = 0.3f;
    [Tooltip("Heard once, as the first is loosed")]
    [SerializeField] Sound[] loosed = new Sound[0];
    [Tooltip("Heard at every hit but the last (the last has the stage's own blow)")]
    [SerializeField] Sound[] hits = new Sound[0];
    [SerializeField] Sound[] lastHit = new Sound[0];
    [SerializeField] float hitShake = 0.6f;
    [Tooltip("How far each hit lights the board (the last has the stage's own flash)")]
    [SerializeField] float hitFlash = 0.5f;
    [Tooltip("Stroke set flung from each hit, empty for none")]
    [SerializeField] string hitPaint = "";

    [Header("Planted round the board as the god lands")]
    [SerializeField] Transform[] planted = new Transform[0];
    [SerializeField] Flight plantFlight = new Flight();
    [SerializeField] float plantGap = 0.07f;
    [SerializeField] Sound[] plants = new Sound[0];
    [Tooltip("How many of them are heard, spread through the fall")]
    [SerializeField] int plantsHeard = 4;
    [SerializeField] Sound[] landing = new Sound[0];

    struct Pose { public Transform Of; public Vector3 Position; public Quaternion Rotation; }
    Pose[] poses;
    float[] peaks;
    float target;

    public string God => god;
    /// <summary>How far the set has come up, 0 to 1.</summary>
    public float Strength { get; private set; }

    /// <summary>GodStage's Awake: remember every place, then clear the board.</summary>
    public void Prepare()
    {
        poses = new Pose[strike.Length + planted.Length];
        for (int i = 0; i < poses.Length; i++)
        {
            Transform missile = i < strike.Length ? strike[i] : planted[i - strike.Length];
            poses[i] = new Pose { Of = missile, Position = missile.localPosition, Rotation = missile.localRotation };
        }
        peaks = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            peaks[i] = lights[i].intensity;
        Clear();
    }

    /// <summary>The fight is over, or a new one starts: nothing of the god is left.</summary>
    public void Clear()
    {
        StopAllCoroutines();
        foreach (Pose pose in poses)
        {
            pose.Of.localPosition = pose.Position;
            pose.Of.localRotation = pose.Rotation;
            pose.Of.gameObject.SetActive(false);
        }
        target = Strength = 0f;
        Apply();
    }

    public void Coming() => target = whileComing;

    /// <summary>The volley that kills the old enemy. Ends as the last one lands.</summary>
    public IEnumerator Strike(Action<float> flash)
    {
        if (strike.Length == 0)
            yield break;
        yield return new WaitForSeconds(strikeHush);
        foreach (Sound sound in loosed) sound.Play();
        bool struck = false;
        for (int i = 0; i < strike.Length; i++)
        {
            bool last = i == strike.Length - 1;
            Transform missile = strike[i];
            StartCoroutine(Missiles.Fly(missile, strikeGap * i + (last ? lastPause : 0f), strikeFlight.Distance, strikeFlight.Seconds,
                strikeFlight.Streak, strikeFlight.StreakSize, () =>
                {
                    foreach (Sound sound in last ? lastHit : hits) sound.Play();
                    Splash(missile);
                    if (last)
                    {
                        struck = true;
                        return;
                    }
                    ScreenShakeHandler.Shake(hitShake, 0.16f);
                    flash(hitFlash);
                }));
        }
        while (!struck)
            yield return null;
    }

    void Splash(Transform missile)
    {
        StrokeProjectileView painter = string.IsNullOrEmpty(hitPaint) ? null : StrokeProjectileView.Create("Images/Particles/" + hitPaint, false);
        if (painter != null)
            painter.Burst(missile.position - missile.forward, missile.up, 9, 0.55f, 0.35f, 2.2f);
    }

    /// <summary>The god has landed: what stood in the ruin is under it, the air fills and the rest comes down round the board.</summary>
    public void Land()
    {
        foreach (Transform missile in strike)
            missile.gameObject.SetActive(false);
        target = 1f;
        foreach (Sound sound in landing) sound.Play();
        int every = Mathf.Max(1, planted.Length / Mathf.Max(1, plantsHeard));
        for (int i = 0; i < planted.Length; i++)
        {
            bool heard = i % every == 0;
            StartCoroutine(Missiles.Fly(planted[i], 0.12f + plantGap * i, plantFlight.Distance, plantFlight.Seconds,
                plantFlight.Streak, plantFlight.StreakSize, () =>
                {
                    if (!heard) return;
                    foreach (Sound sound in plants) sound.Play();
                    ScreenShakeHandler.Shake(0.3f, 0.1f);
                }));
        }
    }

    void Update()
    {
        if (poses == null || Mathf.Approximately(Strength, target))
            return;
        Strength = Mathf.MoveTowards(Strength, target, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
        Apply();
    }

    void Apply()
    {
        bool on = Strength > 0.005f;
        foreach (AmbientStrokes layer in layers)
        {
            if (layer.gameObject.activeSelf != on)
                layer.gameObject.SetActive(on);
            layer.Strength = Mathf.SmoothStep(0f, 1f, Strength);
        }
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i].enabled = on;
            lights[i].intensity = peaks[i] * Strength;
        }
    }
}
