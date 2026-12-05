using UnityEngine;

/// <summary>
/// One of the studio splash's nine fire pits: dark until <see cref="Ignite"/>, then it flares up and settles into a
/// flicker. Drives its point light and the emission of its core (a MaterialPropertyBlock, so the shared material is
/// untouched). Runs on the splash's clock (StudioSplash.Now).
/// </summary>
public class SplashFlame : MonoBehaviour
{
    [SerializeField] private Light flameLight;
    [SerializeField] private Renderer core;

    [Tooltip("Light intensity once settled.")]
    [SerializeField] private float intensity = 1.6f;
    [Tooltip("Core emission colour once settled (HDR: above 1 blooms).")]
    [ColorUsage(false, true)]
    [SerializeField] private Color emission = new Color(1.9f, 1.05f, 0.38f);
    [Tooltip("Seconds from dark to the top of the flare.")]
    [SerializeField] private float igniteTime = 0.18f;
    [Tooltip("How much brighter than settled the flare peaks.")]
    [SerializeField] private float flare = 0.6f;
    [Tooltip("Seconds the flare takes to settle.")]
    [SerializeField] private float settleTime = 0.5f;
    [Tooltip("How far the flicker swings below and above settled (0.2 = 0.8-1.2).")]
    [SerializeField] [Range(0f, 0.5f)] private float flicker = 0.18f;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock block;
    private float litAt = -1f;
    private float seed;

    public bool IsLit => litAt >= 0f;

    private void Awake()
    {
        seed = Random.value * 100f;
    }

    public void ResetUnlit()
    {
        litAt = -1f;
        Apply(0f);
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
        Apply(k);
    }

    private void Apply(float k)
    {
        if (flameLight != null)
        {
            flameLight.intensity = intensity * k;
            flameLight.enabled = k > 0.001f;
        }

        if (core != null)
        {
            block ??= new MaterialPropertyBlock();
            core.GetPropertyBlock(block);
            block.SetColor(EmissionId, emission * k);
            core.SetPropertyBlock(block);
        }
    }
}
