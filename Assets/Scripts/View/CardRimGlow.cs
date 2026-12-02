using UnityEngine;

/// <summary>
/// The cards' highlight: a tight rim of light round the card (a thin line plus a short soft halo) that also lights the
/// card's own outer edge, in the highlight preset's colour and at its pulse rate. Replaces the mist glow on cards;
/// <see cref="CardHighlightEffect"/> drives it when this is assigned (trinkets and bundles keep the mist).
/// Sprites come from Tools/Cards/card_rim_glow.py.
/// </summary>
[DisallowMultipleComponent]
public class CardRimGlow : MonoBehaviour
{
    [Tooltip("The halo round the card: behind the card body, Default sorting layer.")]
    [SerializeField] SpriteRenderer halo;
    [Tooltip("The card's own outer edge band: on top of the card face (CardLayer), under the text.")]
    [SerializeField] SpriteRenderer edge;
    [SerializeField] Sprite haloSprite;
    [Tooltip("Target and Choice: a wider halo so warm colours still read against warm surroundings.")]
    [SerializeField] Sprite wideHaloSprite;
    [Tooltip("Light the card's edge as well as the halo. Makes a card that can act read apart from one that can't.")]
    [SerializeField] bool lightEdge = true;

    [Header("Breath (the preset's pulse rate)")]
    [Tooltip("The halo's strength at the bottom of each breath (1 = steady).")]
    [Range(0f, 1f)] [SerializeField] float breathMin = 0.4f;
    [Range(0f, 1f)] [SerializeField] float breathMax = 1f;
    [Tooltip("The lit edge breathes less than the halo, so a card that can act still reads at the bottom of a breath.")]
    [Range(0f, 1f)] [SerializeField] float edgeBreathMin = 0.75f;

    [Header("Selected and flares")]
    [Tooltip("Selected (IntensityScale > 1) multiplies the breath by this.")]
    [SerializeField] float selectedBoost = 1.35f;
    [Tooltip("How far a flare (trigger flash) pushes the colour toward white at its peak.")]
    [Range(0f, 1f)] [SerializeField] float flareWhiten = 0.35f;
    [Tooltip("How much the halo grows at a flare's peak.")]
    [SerializeField] float flareGrow = 0.03f;

    Vector3 haloScale = Vector3.one;
    bool scaleRead;

    public void SetVisible(bool visible)
    {
        if (halo != null)
            halo.enabled = visible;
        if (edge != null)
            edge.enabled = visible && lightEdge;
    }

    /// <param name="color">The preset's glow colour (alpha ignored).</param>
    /// <param name="resting">1 while the card is highlighted, 0 when only a flare is playing.</param>
    /// <param name="pulse">Pulse phase, 0..1.</param>
    /// <param name="flare">Flare envelope, 0..1.</param>
    /// <param name="intensityScale">CardHighlightEffect.IntensityScale (Selected &gt; 1).</param>
    /// <param name="wide">Use the wide halo (Target, Choice).</param>
    public void Apply(Color color, float resting, float pulse, float flare, float intensityScale, bool wide)
    {
        if (!scaleRead && halo != null)
        {
            haloScale = halo.transform.localScale;
            scaleRead = true;
        }

        float boost = intensityScale > 1.01f ? selectedBoost : 1f;
        Color c = Color.Lerp(color, Color.white, flare * flareWhiten);
        c.a = Strength(breathMin, pulse, resting, boost, flare);

        if (halo != null)
        {
            Sprite sprite = wide && wideHaloSprite != null ? wideHaloSprite : haloSprite;
            if (halo.sprite != sprite)
                halo.sprite = sprite;
            halo.color = c;
            halo.transform.localScale = haloScale * (1f + flare * flareGrow);
        }

        if (edge != null)
        {
            c.a = Strength(edgeBreathMin, pulse, resting, boost, flare);
            edge.color = c;
        }
    }

    float Strength(float min, float pulse, float resting, float boost, float flare) =>
        Mathf.Clamp01(Mathf.Max(Mathf.Lerp(min, breathMax, pulse) * resting * boost, flare));
}
