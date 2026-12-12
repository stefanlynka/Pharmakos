using UnityEngine;

/// <summary>
/// Makes a bed of embers breathe: each listed material slot of the renderer glows at its own slow, uneven pace
/// (Perlin noise with a faster shimmer on top), between Range.x and Range.y times the material's own emission colour.
/// The materials keep their authored emission; only a property block changes. Unscaled time, so it glows on behind
/// a paused game. With FollowLight set, each slot also pulses with that light's flicker (by its Follow share), so the
/// coals brighten and dim with the light they cast. Used by the main menu altar's groove (MenuTemple/MenuAltarTop/EmberBed).
/// </summary>
public class EmberGlow : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        [Tooltip("Which material of the renderer.")]
        public int MaterialIndex;
        [Tooltip("Emission multiplier: from dim to bright over a breath.")]
        public Vector2 Range = new Vector2(0.6f, 1.1f);
        [Tooltip("How fast it breathes (noise steps per second).")]
        public float Speed = 0.35f;
        [Tooltip("A faster shimmer on top of the breathing, as a fraction of the emission.")]
        public float Shimmer = 0.08f;
        [Tooltip("How much it pulses with FollowLight's flicker: 0 = not at all, 1 = fully.")]
        [Range(0f, 1f)] public float Follow = 1f;
    }

    public Renderer Renderer;
    public Slot[] Slots;
    [Tooltip("Optional: a flickering light the embers pulse with (its flicker multiplier scales each slot by the slot's Follow).")]
    public TorchFlickerLight FollowLight;

    MaterialPropertyBlock block;
    Color[] baseEmission;
    float seed;
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        if (Renderer == null) Renderer = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        seed = Random.value * 100f;   // view-only flicker: not gameplay, so the unseeded generator is fine
        baseEmission = new Color[Slots != null ? Slots.Length : 0];
        Material[] mats = Renderer != null ? Renderer.sharedMaterials : new Material[0];
        for (int i = 0; i < baseEmission.Length; i++)
        {
            int m = Slots[i].MaterialIndex;
            if (m >= 0 && m < mats.Length && mats[m] != null && mats[m].HasProperty(EmissionColorId))
                baseEmission[i] = mats[m].GetColor(EmissionColorId);
        }
    }

    void Update()
    {
        if (Renderer == null || !Renderer.isVisible) return;
        float t = Time.unscaledTime;
        float flicker = FollowLight != null && FollowLight.isActiveAndEnabled ? FollowLight.CurrentMultiplier : 1f;
        for (int i = 0; i < baseEmission.Length; i++)
        {
            Slot s = Slots[i];
            float n = Mathf.PerlinNoise(seed + i * 13.7f, t * s.Speed);
            float shimmer = (Mathf.PerlinNoise(seed + i * 5.3f + 40f, t * s.Speed * 6f) - 0.5f) * 2f * s.Shimmer;
            float m = Mathf.Lerp(s.Range.x, s.Range.y, Mathf.Clamp01(n)) * (1f + shimmer) * Mathf.Lerp(1f, flicker, s.Follow);
            Renderer.GetPropertyBlock(block, s.MaterialIndex);
            block.SetColor(EmissionColorId, baseEmission[i] * m);
            Renderer.SetPropertyBlock(block, s.MaterialIndex);
        }
    }

    void OnDisable()
    {
        if (Renderer == null || Slots == null) return;
        foreach (Slot s in Slots) Renderer.SetPropertyBlock(null, s.MaterialIndex);
    }
}
