using UnityEngine;

/// <summary>
/// One of the studio splash's nine fire pits: a basin of dark charcoal until <see cref="Ignite"/>, then the coals catch
/// (Pharmakos/BrazierCoals, its heat raised) and painted flame tongues (Pharmakos/PaintedFlame) leap up, flare and
/// settle into a flicker, with a point light following them. Heat, flame size and brightness go through a
/// MaterialPropertyBlock, so the shared materials are untouched. Runs on the splash's clock (StudioSplash.Now).
/// </summary>
public class SplashFlame : MonoBehaviour
{
    [SerializeField] private Light flameLight;
    [Tooltip("The bed of coals (Pharmakos/BrazierCoals).")]
    [SerializeField] private Renderer coals;
    [Tooltip("The flame tongues (Pharmakos/PaintedFlame). Scaled from this object's pivot as they grow.")]
    [SerializeField] private Renderer fire;

    [Tooltip("Light intensity once settled.")]
    [SerializeField] private float intensity = 1.6f;
    [Tooltip("Coal heat once settled (0 = cold charcoal).")]
    [SerializeField] private float coalHeat = 1.1f;
    [Tooltip("Coal heat before the pit is lit: banked embers, a faint glow in the seams, so the cold pits read as fire pits in the dark.")]
    [SerializeField] private float bankedHeat = 0.18f;
    [Tooltip("Extra coal heat straight overhead, so each bed glows as one of the logo's dots.")]
    [SerializeField] private float overheadHeat = 1.5f;
    [Tooltip("Seconds from dark to the top of the flare.")]
    [SerializeField] private float igniteTime = 0.18f;
    [Tooltip("How much brighter than settled the flare peaks.")]
    [SerializeField] private float flare = 0.6f;
    [Tooltip("Seconds the flare takes to settle.")]
    [SerializeField] private float settleTime = 0.5f;
    [Tooltip("How far the flicker swings below and above settled (0.2 = 0.8-1.2).")]
    [SerializeField] [Range(0f, 0.5f)] private float flicker = 0.18f;
    [Tooltip("Seconds the coals take to come up to heat (they lag the flames).")]
    [SerializeField] private float coalCatch = 0.6f;
    [Tooltip("Seen from overhead the flames face the camera, i.e. lie flat: they rise this far (metres) above the basin's rim...")]
    [SerializeField] private float overheadLift = 0.45f;
    [Tooltip("...and shift this far south, so each flame sits centred over its coals (it points up the screen, north).")]
    [SerializeField] private float overheadShift = 0.3f;

    /// <summary>Flame height multiplier, set by the splash (the flames die down as the camera reaches overhead).</summary>
    public float Height { get; set; } = 1f;

    /// <summary>0 while the camera looks along the corridors, 1 straight overhead (set by the splash).</summary>
    public float Overhead { get; set; }

    private Vector3 fireRest;
    private bool fireRestKnown;

    private static readonly int HeatId = Shader.PropertyToID("_Heat");
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private MaterialPropertyBlock block;
    private float litAt = -1f;
    private float seed;

    public bool IsLit => litAt >= 0f;

    private void Awake()
    {
        Vector3 p = transform.position;
        seed = Mathf.Repeat(p.x * 0.731f + p.z * 0.917f, 97f);
    }

    public void ResetUnlit()
    {
        litAt = -1f;
        Height = 1f;
        Overhead = 0f;
        Apply(0f, 0f);
    }

    public void Ignite()
    {
        if (litAt < 0f)
            litAt = StudioSplash.Now;
    }

    private void Update()
    {
        if (litAt < 0f)
            return;

        float age = StudioSplash.Now - litAt;
        float k;
        if (age < igniteTime)
        {
            float a = age / igniteTime;
            k = (1f - (1f - a) * (1f - a)) * (1f + flare);
        }
        else
        {
            k = Mathf.Lerp(1f + flare, 1f, Mathf.SmoothStep(0f, 1f, (age - igniteTime) / Mathf.Max(settleTime, 0.01f)));
        }

        float t = StudioSplash.Now;
        float n = Mathf.PerlinNoise(t * 2.3f, seed) * 0.6f + Mathf.PerlinNoise(t * 7.1f, seed + 13f) * 0.4f;
        k *= Mathf.Lerp(1f - flicker, 1f + flicker, n);
        float heat = Mathf.SmoothStep(0f, 1f, age / Mathf.Max(coalCatch, 0.01f));
        Apply(k, heat);
    }

    private void Apply(float k, float heat)
    {
        if (flameLight != null)
        {
            flameLight.intensity = intensity * k;
            flameLight.enabled = k > 0.001f;
        }

        block ??= new MaterialPropertyBlock();
        if (coals != null)
        {
            coals.GetPropertyBlock(block);
            float lit = coalHeat * heat * Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01(k - 0.5f)) * Mathf.Lerp(1f, overheadHeat, Overhead);
            block.SetFloat(HeatId, Mathf.Max(bankedHeat, lit));
            block.SetFloat(SeedId, seed);
            coals.SetPropertyBlock(block);
        }

        if (fire != null)
        {
            fire.enabled = k > 0.01f;
            // Tongues leap up out of the coals: size follows the flare (with the splash's Height on top),
            // brightness a little behind it
            float size = Mathf.Clamp(k, 0f, 1.15f) * Height;
            fire.transform.localScale = Vector3.one * Mathf.Max(size, 0.001f);
            if (!fireRestKnown)
            {
                fireRest = fire.transform.localPosition;
                fireRestKnown = true;
            }
            fire.transform.localPosition = fireRest + new Vector3(0f, overheadLift, -overheadShift * Height) * Overhead;
            fire.GetPropertyBlock(block);
            block.SetFloat(IntensityId, Mathf.Clamp(k, 0f, 1.4f));
            block.SetFloat(SeedId, seed);
            fire.SetPropertyBlock(block);
        }
    }
}
