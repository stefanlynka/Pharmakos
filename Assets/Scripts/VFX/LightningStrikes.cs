using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays a lightning bolt from an origin to one or more targets (Smite, Lightning, Zeus Major's storm).
/// A multi-target call strikes every target at once, with one thunder clap and one light flash.
/// Painted by default (the painted language of Docs/StyleGuide.md "Effects (VFX)"): a jagged chain of pale-gold strokes
/// cracks down onto the target and splashes there; the light flash and the thunder are real. Untick `painted` for the
/// old particle bolt (lightningPrefab).
/// </summary>
public class LightningStrikes : MonoBehaviour
{
    public static LightningStrikes Instance;

    [SerializeField] GameObject lightningPrefab;
    [SerializeField] Vector3 strikePoint = new Vector3(0f, 10f, 37f);
    [SerializeField] float duration = 0.5f;
    [SerializeField] AudioClip thunderClip;
    [SerializeField] TorchFlickerLight mainLight;
    [SerializeField] float lightFlashExtra = 700f;
    [Tooltip("Paint the bolt in brush strokes (the game's painted VFX language). Off: the particle bolt prefab above.")]
    [SerializeField] bool painted = true;
    const string ThunderResourcePath = "Audio/SFX/Thunder";

    void Awake()
    {
        Instance = this;
    }

    public void Strike(Vector3 boltOrigin, Vector3 target)
    {
        Strike(boltOrigin, new Vector3[] { target });
    }

    public void Strike(Vector3 boltOrigin, IList<Vector3> targets)
    {
        Strike(boltOrigin, targets, true, 1f);
    }

    /// <summary>
    /// Strikes every target at once. thunder = false leaves the clap to the caller's own sound (Zeus Major's storm
    /// bolts and re-strikes are in its invocation clip); flashScale scales the light flash.
    /// </summary>
    public void Strike(Vector3 boltOrigin, IList<Vector3> targets, bool thunder, float flashScale)
    {
        if (lightningPrefab == null && !painted)
        {
            Debug.LogWarning("LightningStrikes has no lightning prefab assigned.");
            return;
        }

        if (targets == null || targets.Count == 0)
            return;

        bool struck = false;
        for (int i = 0; i < targets.Count; i++)
        {
            if (PlayBolt(boltOrigin, targets[i]))
                struck = true;
        }

        if (!struck)
            return;

        if (thunder)
            PlayThunder();
        if (mainLight != null && flashScale > 0f)
            mainLight.Flash(lightFlashExtra * flashScale, duration);
    }

    bool PlayBolt(Vector3 boltOrigin, Vector3 target)
    {
        Vector3 alongBolt = boltOrigin - target;
        float distance = alongBolt.magnitude;
        if (distance < 0.01f)
            return false;
        if (painted)
            return PaintedBolt.Strike(boltOrigin, target);

        Vector3 direction = alongBolt / distance;
        GameObject instance = Instantiate(lightningPrefab, target, Quaternion.identity);

        ParticleSystem[] systems = instance.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // The visible bolt runs opposite the cone axis, so aim that opposite direction at the origin.
        Vector3 emission = BoltEmissionDirection(systems);
        instance.transform.rotation = Quaternion.FromToRotation(-emission, direction);

        for (int i = 0; i < systems.Length; i++)
            ClampToDuration(systems[i], duration);

        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i].gameObject.activeInHierarchy)
                systems[i].Play(false);
        }

        Destroy(instance, duration);
        return true;
    }

    static Vector3 BoltEmissionDirection(ParticleSystem[] systems)
    {
        for (int i = 0; i < systems.Length; i++)
        {
            if (!IsBolt(systems[i])) continue;

            ParticleSystem.ShapeModule shape = systems[i].shape;
            Vector3 emission = Quaternion.Euler(shape.rotation) * Vector3.forward;
            if (emission.sqrMagnitude > 0.0001f)
                return emission.normalized;
        }

        return Vector3.up;
    }

    static bool IsBolt(ParticleSystem ps)
    {
        ParticleSystem.ShapeModule shape = ps.shape;
        if (!shape.enabled || shape.shapeType != ParticleSystemShapeType.Cone)
            return false;

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        return renderer != null && renderer.renderMode == ParticleSystemRenderMode.Stretch;
    }

    static void ClampToDuration(ParticleSystem ps, float duration)
    {
        ParticleSystem.MainModule main = ps.main;
        if (main.duration > duration)
            main.duration = duration;

        ParticleSystem.MinMaxCurve life = main.startLifetime;
        switch (life.mode)
        {
            case ParticleSystemCurveMode.Constant:
                if (life.constant > duration)
                    main.startLifetime = duration;
                break;
            case ParticleSystemCurveMode.TwoConstants:
                float min = life.constantMin;
                float max = life.constantMax;
                if (min > duration || max > duration)
                    main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Min(min, duration), Mathf.Min(max, duration));
                break;
            default:
                if (life.curveMultiplier > duration)
                {
                    life.curveMultiplier = duration;
                    main.startLifetime = life;
                }
                break;
        }
    }

    void PlayThunder()
    {
        AudioClip clip = thunderClip != null ? thunderClip : Resources.Load<AudioClip>(ThunderResourcePath);
        if (clip == null)
        {
            Debug.LogWarning("LightningStrikes could not find the Thunder sound effect.");
            return;
        }

        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayOneShot(clip, View.Instance.AudioHandler.ThunderVolume);
        else
            AudioSource.PlayClipAtPoint(clip, strikePoint);
    }
}

/// <summary>
/// A painted lightning bolt: from the top of the screen down onto the target, a jagged chain
/// of strokes painted in a few hundredths of a second, a fork or two, and a splash of flecks where it lands, then it
/// chars away. All in the plane of the target, lifted along the camera rays so it keeps its place on screen and draws
/// in front of the cards. View code only.
/// </summary>
public static class PaintedBolt
{
    const string Strokes = "Images/Particles/Gold";
    const int Kinks = 7;                 // jagged segments from the top to the target
    const float Jag = 0.09f;             // sideways jitter, of the bolt's length
    const float StrokeSize = 0.32f;      // authoring units (CueVfxUtil.Unit)
    const float Spacing = 0.4f;          // of a stroke's painted length: well overlapped, one crack
    const float MaxLean = 0.12f;         // of the screen's width, toward the caster
    const float StrokeLength = 2.1f;     // world length of a stroke at size 1 (world), measured on the Gold set
    const float Crack = 0.07f;           // top to bottom
    const float Paint = 0.02f;
    const float Hold = 0.14f;
    const float Wipe = 0.3f;

    public static bool Strike(Vector3 origin, Vector3 target)
    {
        Camera cam = Camera.main;
        StrokeProjectileView painter = StrokeProjectileView.Create(Strokes, false);
        if (cam == null || painter == null)
            return false;

        // From the sky: the top of the screen above the target, leaning a little toward the side it came from
        Vector3 eye = cam.transform.position, forward = cam.transform.forward;
        Vector3 targetView = cam.WorldToViewportPoint(target);
        Vector3 originView = cam.WorldToViewportPoint(origin);
        float lean = Mathf.Clamp((originView.x - targetView.x) * 0.3f, -MaxLean, MaxLean) + Random.Range(-0.03f, 0.03f);
        Vector3 start = cam.ViewportToWorldPoint(new Vector3(targetView.x + lean, 1.06f, targetView.z));
        Vector3 along = Vector3.ProjectOnPlane(target - start, forward);
        float length = along.magnitude;
        if (length < 0.5f)
            return false;
        Vector3 across = Vector3.Cross(along, forward).normalized;

        // The kinks: random sideways steps, pinned at both ends
        Vector3[] points = new Vector3[Kinks + 1];
        for (int i = 0; i <= Kinks; i++)
        {
            float u = i / (float)Kinks;
            float jag = i == 0 || i == Kinks ? 0f : Random.Range(-1f, 1f) * Jag * length * Mathf.Sin(u * Mathf.PI * 0.9f + 0.3f);
            points[i] = start + along * u + across * jag;
        }

        float unit = CueVfxUtil.Unit;
        float lift = CueVfxUtil.Lift * unit;
        float travelled = 0f, total = 0f;
        for (int i = 0; i < Kinks; i++)
            total += Vector3.Distance(points[i], points[i + 1]);

        for (int i = 0; i < Kinks; i++)
        {
            Vector3 a = points[i], b = points[i + 1];
            float segment = Vector3.Distance(a, b);
            // Thicker toward the strike
            float size = StrokeSize * Mathf.Lerp(0.7f, 1.15f, (i + 1) / (float)Kinks);
            float step = StrokeLength * size * unit * Spacing;
            int n = Mathf.Max(1, Mathf.CeilToInt(segment / step));
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n;
                Vector3 point = Vector3.Lerp(a, b, t);
                float delay = Crack * (travelled + segment * t) / total;
                PaintAt(painter, eye, lift, delay, point, b - a, size * Random.Range(0.9f, 1.1f), 0f);
            }
            // A fork or two off the upper kinks, thin and short
            if (i > 0 && i < Kinks - 2 && Random.value < 0.35f)
            {
                Vector3 fork = Quaternion.AngleAxis(Random.Range(25f, 45f) * (Random.value < 0.5f ? -1f : 1f), forward) * (b - a).normalized;
                float forkLength = length * Random.Range(0.08f, 0.14f);
                int m = Mathf.Max(2, Mathf.CeilToInt(forkLength / (StrokeLength * StrokeSize * 0.55f * unit * Spacing)));
                for (int k = 0; k < m; k++)
                {
                    float t = (k + 0.5f) / m;
                    PaintAt(painter, eye, lift, Crack * travelled / total + 0.015f * k, a + fork * (forkLength * t), fork,
                        StrokeSize * 0.55f * (1f - 0.4f * t), 0f);
                }
            }
            travelled += segment;
        }

        // The strike splashes where it lands
        Vector3 hit = target + (eye - target).normalized * lift;
        Vector3 down = along.normalized;
        for (int i = 0; i < 9; i++)
        {
            Vector3 dir = Quaternion.AngleAxis(Random.Range(-80f, 80f), forward) * -down;
            painter.PaintLater(Crack + Random.Range(0f, 0.03f), hit + dir * (unit * Random.Range(0.15f, 0.4f)), dir,
                Random.Range(0.25f, 0.4f), 0.03f, 0.08f, 0.3f, Random.Range(4f, 7f));
        }
        return true;
    }

    static void PaintAt(StrokeProjectileView painter, Vector3 eye, float lift, float delay, Vector3 point, Vector3 direction, float size, float drift)
    {
        point += (eye - point).normalized * lift;
        painter.PaintLater(delay, point, direction, size, Paint, Hold, Wipe, drift);
    }
}
