using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class OfferingLabel : MonoBehaviour
{
    public TextMeshPro OfferingName;
    public TextMeshPro OfferingAmount;
    public SpriteRenderer Icon;
    [SerializeField]
    public Light Spotlight;
    [Tooltip("The \"+X\" that floats up when some is gained. Only the Gold counter has one.")]
    public FloatingGainText GainText;

    [Tooltip("Which side of this offering the hover summary popup appears on.")]
    public PopupPosition SummaryPosition = PopupPosition.Above;

    [Header("Collect Pulse")]
    public float CollectPeakIntensity = 100f;
    public float CollectPeakScale = 1.2f;
    public float CollectAttackDuration = 0.1f;
    public float CollectDecayDuration = 2f;

    [Header("Shortfall (you tried something you can't pay for)")]
    [Tooltip("The amount flushes this colour and fades back.")]
    public Color ShortfallColor = new Color(0.9f, 0.16f, 0.12f);
    [Tooltip("How far the counter shakes sideways, in its own units.")]
    public float ShortfallShake = 0.16f;
    public float ShortfallDuration = 0.6f;
    [Tooltip("Shakes per second.")]
    public float ShortfallRate = 9f;

    readonly List<FloatingGainText> gainTexts = new List<FloatingGainText>();
    System.Func<string> summaryDescription;
    float baseSpotlightIntensity;
    Vector3 baseScale;
    Coroutine collectPulseRoutine;
    Coroutine shortfallRoutine;
    Vector3 shortfallRestPosition;
    Color shortfallRestColor;
    bool hoverEnabled = true;

    public void SetHoverEnabled(bool enabled)
    {
        hoverEnabled = enabled;
        if (!hoverEnabled)
            HideHoverSummary();
    }

    public void SetSummaryText(string text)
    {
        SetSummaryText(() => text);
    }

    /// <summary>For text that can change: it's asked for each time the summary opens.</summary>
    public void SetSummaryText(System.Func<string> text)
    {
        summaryDescription = text;
    }

    void Awake()
    {
        baseScale = transform.localScale;
        if (Spotlight != null)
            baseSpotlightIntensity = Spotlight.intensity;
    }

    public void PlayCollectPulse()
    {
        if (!isActiveAndEnabled)
        {
            SetCollectPulse(1f);
            return;
        }

        if (collectPulseRoutine != null)
            StopCoroutine(collectPulseRoutine);

        collectPulseRoutine = StartCoroutine(CollectPulseRoutine());
    }

    IEnumerator CollectPulseRoutine()
    {
        float t = GetCollectPulseT();
        float attackTime = Mathf.Max(0.01f, CollectAttackDuration * (1f - t));

        float elapsed = 0f;
        float startT = t;
        while (elapsed < attackTime)
        {
            elapsed += Time.deltaTime;
            float raw = Mathf.Clamp01(elapsed / attackTime);
            float eased = 1f - (1f - raw) * (1f - raw);
            SetCollectPulse(Mathf.Lerp(startT, 1f, eased));
            yield return null;
        }

        SetCollectPulse(1f);

        elapsed = 0f;
        while (elapsed < CollectDecayDuration)
        {
            elapsed += Time.deltaTime;
            float decayT = 1f - Mathf.Clamp01(elapsed / CollectDecayDuration);
            decayT = decayT * decayT * decayT;
            SetCollectPulse(decayT);
            yield return null;
        }

        SetCollectPulse(0f);
        collectPulseRoutine = null;
    }

    /// <summary>
    /// A "+X" floats up off the counter. A gain right behind another adds to its number; a later one gets its own text
    /// (a copy of GainText), so neither cuts the other off.
    /// </summary>
    public void PlayGain(int amount)
    {
        if (GainText == null || amount <= 0 || !isActiveAndEnabled)
            return;

        if (gainTexts.Count == 0)
            gainTexts.Add(GainText);

        FloatingGainText free = null;
        foreach (FloatingGainText text in gainTexts)
        {
            if (text.TryAdd(amount))
                return;
            if (free == null && !text.IsPlaying)
                free = text;
        }

        if (free == null)
        {
            free = GainText.MakeCopy();
            gainTexts.Add(free);
        }
        free.Play(amount);
    }

    /// <summary>Shakes the counter and flushes its amount: this is what you're short of.</summary>
    public void PlayShortfall()
    {
        if (!isActiveAndEnabled)
            return;

        EndShortfall();
        shortfallRestPosition = transform.localPosition;
        if (OfferingAmount != null)
            shortfallRestColor = OfferingAmount.color;
        shortfallRoutine = StartCoroutine(ShortfallRoutine());
    }

    IEnumerator ShortfallRoutine()
    {
        for (float elapsed = 0f; elapsed < ShortfallDuration; elapsed += Time.deltaTime)
        {
            float fade = 1f - elapsed / ShortfallDuration;
            float shake = ShortfallShake * fade * fade * Mathf.Sin(elapsed * ShortfallRate * Mathf.PI * 2f);
            transform.localPosition = shortfallRestPosition + transform.localRotation * new Vector3(shake, 0f, 0f);
            if (OfferingAmount != null)
                OfferingAmount.color = Color.Lerp(shortfallRestColor, ShortfallColor, Mathf.Clamp01(fade * 2f));
            yield return null;
        }
        EndShortfall();
    }

    void EndShortfall()
    {
        if (shortfallRoutine == null)
            return;
        StopCoroutine(shortfallRoutine);
        shortfallRoutine = null;
        transform.localPosition = shortfallRestPosition;
        if (OfferingAmount != null)
            OfferingAmount.color = shortfallRestColor;
    }

    float GetCollectPulseT()
    {
        if (Spotlight != null && !Mathf.Approximately(CollectPeakIntensity, baseSpotlightIntensity))
            return Mathf.InverseLerp(baseSpotlightIntensity, CollectPeakIntensity, Spotlight.intensity);

        if (Mathf.Approximately(CollectPeakScale, 1f) || baseScale.x <= 0.0001f)
            return 0f;

        return Mathf.InverseLerp(1f, CollectPeakScale, transform.localScale.x / baseScale.x);
    }

    void SetCollectPulse(float t)
    {
        t = Mathf.Clamp01(t);
        if (Spotlight != null)
            Spotlight.intensity = Mathf.Lerp(baseSpotlightIntensity, CollectPeakIntensity, t);

        float scaleMul = Mathf.Lerp(1f, CollectPeakScale, t);
        transform.localScale = new Vector3(baseScale.x * scaleMul, baseScale.y * scaleMul, baseScale.z);
    }

    void OnMouseEnter()
    {
        // Covers (deck viewer, map, pause, the fight-intro darkness) are handled by PopupScreenHandler/HoverGate.
        if (!hoverEnabled)
            return;

        ShowHoverSummary();
    }

    void OnMouseExit()
    {
        HideHoverSummary();
    }

    void OnDisable()
    {
        if (collectPulseRoutine != null)
        {
            StopCoroutine(collectPulseRoutine);
            collectPulseRoutine = null;
        }

        SetCollectPulse(0f);
        EndShortfall();
        HideHoverSummary();
    }

    void ShowHoverSummary()
    {
        if (!hoverEnabled)
            return;

        string summary = summaryDescription?.Invoke();
        if (string.IsNullOrEmpty(summary))
            return;

        PopupScreenHandler.Instance?.ShowTextPopup(summary, transform, SummaryPosition);
    }

    void HideHoverSummary()
    {
        PopupScreenHandler.Instance?.HideTextPopup(transform);
    }
}
