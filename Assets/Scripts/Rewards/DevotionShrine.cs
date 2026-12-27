using TMPro;
using UnityEngine;

/// <summary>
/// One god's shrine in the starting devotion area: the statue on its pedestal, the fire at its feet, and the god's name
/// painted on the step. The fire says what's chosen: it burns high at the chosen shrine and sinks to embers at the
/// others. <see cref="StarterBundleBucket"/> on the same object holds what the god offers.
/// </summary>
public class DevotionShrine : MonoBehaviour
{
    public enum Mood { Dark, Waiting, Chosen, PassedOver }

    [Header("The god")]
    public GodStatues Statues;
    [Tooltip("The statue is placed here, standing on this point.")]
    public Transform StatueStand;
    public TextMeshPro GodName;
    [Tooltip("How the god plays, in a few words.")]
    public TextMeshPro HowItPlays;

    [Header("Fire")]
    public FlickeringFireEffect Fire;
    public Light FireLight;
    [Tooltip("Picks the statue out of the dark, as if from the fire below it.")]
    public Light StatueLight;
    [Tooltip("Lights the cards, the ritual and the trinket.")]
    public Light OfferLight;
    [Tooltip("The painted glow in the air behind the statue.")]
    public Renderer Glow;

    [Header("How bright each mood is (0 = out, 1 = full)")]
    [Range(0f, 1f)] public float WaitingLevel = 0.62f;
    [Range(0f, 1f)] public float PassedOverLevel = 0.12f;
    [Tooltip("Added while the pointer is over a shrine that isn't chosen.")]
    [Range(0f, 1f)] public float HoverLevel = 0.28f;
    [Tooltip("Seconds for the fire to catch, and to die down.")]
    public float RiseTime = 0.35f;
    public float FallTime = 0.8f;

    [Header("Full strength")]
    [Tooltip("How high the flames still stand when the fire is all but out (1 = the chosen shrine's).")]
    [Range(0f, 1f)] public float EmberFire = 0.18f;
    public float FireIntensity = 700f;
    public float StatueIntensity = 160f;
    public float OfferIntensity = 900f;
    [Tooltip("What's left of the offer light when the fire is out, so the cards of a god you passed over can still be read.")]
    [Range(0f, 1f)] public float OfferFloor = 0.3f;
    public Color GlowColor = new Color(0.5f, 0.2f, 0.08f, 1f);
    [Range(0f, 1f)] public float Flicker = 0.16f;
    [Tooltip("The step's lettering, unlit and lit.")]
    public Color LetterDim = new Color(0.5f, 0.45f, 0.37f, 1f);
    public Color LetterLit = new Color(0.91f, 0.863f, 0.761f, 1f);

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Mood mood = Mood.Dark;
    bool hovered;
    float level;
    float flare;
    float seed;
    GameObject statue;
    MaterialPropertyBlock glowBlock;

    /// <summary>How far up the fire is now (0 to 1).</summary>
    public float Level => level;

    void Awake() => seed = transform.position.x * 0.37f + 11f;

    public void ShowGod(Ritual ritual, string line)
    {
        GodStatues.Entry entry = Statues != null ? Statues.For(ritual.God) : null;
        if (GodName != null) GodName.text = entry != null && !string.IsNullOrEmpty(entry.Title) ? entry.Title : ritual.God;
        if (HowItPlays != null) HowItPlays.text = line;

        if (statue != null) Destroy(statue);
        statue = null;
        if (entry == null || entry.Statue == null || StatueStand == null) return;
        statue = Instantiate(entry.Statue, StatueStand);
        statue.transform.localPosition = entry.Offset;
        statue.transform.localRotation = Quaternion.Euler(0f, entry.Turn, 0f);
        statue.transform.localScale = Vector3.one * entry.Height;
    }

    public void SetMood(Mood next)
    {
        if (next == Mood.Chosen && mood != Mood.Chosen) flare = 1f;
        mood = next;
    }

    public void SetHovered(bool isHovered) => hovered = isHovered;

    /// <summary>Puts the fire out at once, for the start of the screen.</summary>
    public void Douse()
    {
        mood = Mood.Dark;
        hovered = false;
        level = flare = 0f;
        Apply();
    }

    float TargetLevel()
    {
        switch (mood)
        {
            case Mood.Chosen: return 1f;
            case Mood.Waiting: return Mathf.Min(1f, WaitingLevel + (hovered ? HoverLevel : 0f));
            case Mood.PassedOver: return Mathf.Min(1f, PassedOverLevel + (hovered ? HoverLevel : 0f));
            default: return 0f;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float target = TargetLevel();
        float time = target > level ? RiseTime : FallTime;
        level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-3f * dt / Mathf.Max(0.01f, time)));
        flare = Mathf.MoveTowards(flare, 0f, dt / 0.6f);
        Apply();
    }

    void Apply()
    {
        float t = Time.unscaledTime;
        float breath = 1f + Flicker * (Mathf.PerlinNoise(seed, t * 2.3f) * 1.3f + Mathf.PerlinNoise(seed + 5f, t * 7f) * 0.7f - 1f);
        float burst = 1f + 0.5f * flare * flare;

        if (Fire != null) Fire.Strength = level < 0.02f ? 0f : Mathf.Lerp(EmberFire, 1f, level) * (1f + 0.35f * flare * flare);
        if (FireLight != null) FireLight.intensity = FireIntensity * level * breath * burst;
        if (StatueLight != null) StatueLight.intensity = StatueIntensity * level * breath * burst;
        if (OfferLight != null) OfferLight.intensity = OfferIntensity * Mathf.Lerp(OfferFloor, 1f, level) * (mood == Mood.Dark ? level : 1f);

        Color letters = Color.Lerp(LetterDim, LetterLit, level);
        if (mood == Mood.Dark) letters *= new Color(1f, 1f, 1f, Mathf.Clamp01(level * 4f));
        if (GodName != null) GodName.color = letters;
        if (HowItPlays != null) HowItPlays.color = letters;

        if (Glow == null) return;
        if (glowBlock == null) glowBlock = new MaterialPropertyBlock();
        glowBlock.SetColor(BaseColorId, GlowColor * (level * breath * burst));
        Glow.SetPropertyBlock(glowBlock);
    }
}
