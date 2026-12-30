using TMPro;
using UnityEngine;

/// <summary>
/// One landing on the stair under the menu altar (<see cref="DescentStair"/>): a Descent's name laid in the stone between
/// two fires. The fires say what can be chosen, like the shrines of the starting devotion: they burn low while it waits and
/// high under the pointer. A locked landing has no fire, only its words, barely there, saying what opens it. All its text is
/// in the scene, on three sides like DescentMenu's plaques: open, locked, and (in the demo) in the full game.
/// </summary>
public class DescentLanding : MonoBehaviour
{
    public Descent Descent;

    [Header("Words")]
    public GameObject OpenSide;
    [Tooltip("Shown while it's locked: how to open it.")]
    public GameObject LockedSide;
    [Tooltip("Shown in a demo build instead of the locked side. Empty on the one the demo has.")]
    public GameObject FullGameSide;

    [Header("Fire")]
    public FlickeringFireEffect[] Fires;
    public Light[] Lights;
    [Tooltip("What the pointer finds: the landing and its fires.")]
    public Collider ClickArea;

    [Header("How bright (0 = out, 1 = full)")]
    [Range(0f, 1f)] public float WaitingLevel = 0.2f;
    [Tooltip("The words' own light on a landing with no fire. Keep it under WaitingLevel, or a locked landing outshines an open one.")]
    [Range(0f, 1f)] public float LockedWords = 0.12f;
    [Range(0f, 1f)] public float LockedHover = 0.4f;
    [Tooltip("What's left of the other landings' fires once one is chosen.")]
    [Range(0f, 1f)] public float PassedOverLevel = 0f;
    public float RiseTime = 0.35f;
    public float FallTime = 0.6f;

    [Header("Full strength")]
    public float FireIntensity = 900f;
    [Tooltip("How high the flames stand when the fire is nearly out.")]
    [Range(0f, 1f)] public float EmberFire = 0.18f;
    [Range(0f, 1f)] public float Flicker = 0.16f;
    [Tooltip("The lettering, nearly in the dark and fully lit.")]
    public Color LetterDim = new Color(0.36f, 0.32f, 0.27f, 1f);
    public Color LetterLit = new Color(0.91f, 0.863f, 0.761f, 1f);

    public bool IsOpen { get; private set; }
    public Vector3 Centre => ClickArea != null ? ClickArea.bounds.center : transform.position;

    TMP_Text[] words;
    float[] wordAlpha;
    bool kindled, hovered, settled, taken, wordsGone;
    float level;     // the fires
    float reading;   // the words
    float flare;
    float seed;

    /// <summary>Picks the side to show and starts in the dark.</summary>
    public void Prepare()
    {
        IsOpen = Descents.IsOpen(Descent);
        bool fullGame = !IsOpen && Descents.Demo && FullGameSide != null;
        if (OpenSide != null) OpenSide.SetActive(IsOpen);
        if (FullGameSide != null) FullGameSide.SetActive(fullGame);
        if (LockedSide != null) LockedSide.SetActive(!IsOpen && !fullGame);

        words = GetComponentsInChildren<TMP_Text>();
        if (wordAlpha == null || wordAlpha.Length != words.Length) wordAlpha = new float[words.Length];
        for (int i = 0; i < words.Length; i++) wordAlpha[i] = words[i].fontStyle == FontStyles.Italic ? 0.85f : 1f;

        seed = transform.position.z * 0.37f + 11f;
        kindled = hovered = settled = taken = wordsGone = false;
        level = reading = flare = 0f;
        Apply();
    }

    /// <summary>The fires catch, or, locked, the words come up out of the dark.</summary>
    public void Kindle()
    {
        if (kindled) return;
        kindled = true;
        if (!IsOpen) return;
        flare = 1f;
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayDevotionFire(0.7f);
    }

    public void SetHovered(bool isHovered) => hovered = isHovered;

    /// <summary>A Descent is chosen: this one flares, or its light sinks.</summary>
    public void Settle(bool isTaken)
    {
        settled = true;
        taken = isTaken;
        if (taken) flare = 1f;
    }

    /// <summary>The chosen landing's words sink and its fires burn on, so nothing reads through what's shown over it.</summary>
    public void FadeWords() => wordsGone = true;

    public void Douse()
    {
        kindled = hovered = false;
    }

    void Update()
    {
        float fire = !kindled || !IsOpen ? 0f : settled ? (taken ? 1f : PassedOverLevel) : hovered ? 1f : WaitingLevel;
        float word = !kindled || wordsGone || (settled && !taken) ? 0f : IsOpen ? fire : hovered ? LockedHover : LockedWords;
        float dt = Time.unscaledDeltaTime;
        level = Toward(level, fire, dt);
        reading = Toward(reading, word, dt);
        flare = Mathf.MoveTowards(flare, 0f, dt / 0.6f);
        Apply();
    }

    float Toward(float from, float to, float dt) =>
        Mathf.Lerp(from, to, 1f - Mathf.Exp(-3f * dt / Mathf.Max(0.01f, to > from ? RiseTime : FallTime)));

    void Apply()
    {
        float t = Time.unscaledTime;
        for (int i = 0; i < Fires.Length; i++)
            if (Fires[i] != null)
                Fires[i].Strength = level < 0.02f ? 0f : Mathf.Lerp(EmberFire, 1f, level) * (1f + 0.35f * flare * flare);
        for (int i = 0; i < Lights.Length; i++)
        {
            if (Lights[i] == null) continue;
            float s = seed + i * 5.3f;
            float breath = 1f + Flicker * (Mathf.PerlinNoise(s, t * 2.3f) * 1.3f + Mathf.PerlinNoise(s + 5f, t * 7f) * 0.7f - 1f);
            Lights[i].intensity = FireIntensity * level * breath * (1f + 0.5f * flare * flare);
            Lights[i].enabled = level > 0.01f;
        }
        if (words == null) return;
        Color letters = Color.Lerp(LetterDim, LetterLit, reading);
        for (int i = 0; i < words.Length; i++)
        {
            letters.a = wordAlpha[i] * Mathf.Clamp01(reading * 4f);
            words[i].color = letters;
        }
    }
}
