using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ViewCostItem : MonoBehaviour
{
    public TextMeshPro CostText;
    public SpriteRenderer OutlineRenderer;

    [Header("Shortfall (you tried to play this and can't pay)")]
    [Tooltip("The cost flushes this colour and fades back, together with the counter you're short on.")]
    public Color ShortfallColor = new Color(1f, 0.2f, 0.14f);
    [Tooltip("How much bigger the cost gets at the start of the flush.")]
    public float ShortfallScale = 1.8f;
    public float ShortfallDuration = 0.6f;

    OfferingType offeringType;
    int offeringCost;
    Coroutine shortfallRoutine;
    Color shortfallRestColor;
    VertexGradient shortfallRestGradient;
    Vector3 shortfallRestScale;

    public OfferingType OfferingType => offeringType;

    public void Load(OfferingType type, int cost)
    {
        offeringType = type;
        offeringCost = cost;

        OutlineRenderer.sprite = OfferingHandler.Instance.GetOfferingSprite(type);
        CostText.text = cost.ToString();
    }

    /// <summary>Flushes the cost: this is what you can't pay. The counter you're short on does the same (<see cref="OfferingLabel.PlayShortfall"/>).</summary>
    public void PlayShortfall()
    {
        if (!isActiveAndEnabled || CostText == null)
            return;

        EndShortfall();
        shortfallRestColor = CostText.color;
        shortfallRestGradient = CostText.colorGradient;
        shortfallRestScale = CostText.transform.localScale;
        shortfallRoutine = StartCoroutine(ShortfallRoutine());
    }

    IEnumerator ShortfallRoutine()
    {
        for (float elapsed = 0f; elapsed < ShortfallDuration; elapsed += Time.deltaTime)
        {
            float fade = 1f - elapsed / ShortfallDuration;
            float flush = Mathf.Clamp01(fade * 2f);
            CostText.color = Color.Lerp(shortfallRestColor, ShortfallColor, flush);
            // The cost's gold gradient multiplies its colour, which would muddy the flush.
            CostText.colorGradient = Whiten(shortfallRestGradient, flush);
            CostText.transform.localScale = shortfallRestScale * Mathf.Lerp(1f, ShortfallScale, fade * fade);
            yield return null;
        }
        EndShortfall();
    }

    static VertexGradient Whiten(VertexGradient gradient, float amount)
    {
        return new VertexGradient(
            Color.Lerp(gradient.topLeft, Color.white, amount),
            Color.Lerp(gradient.topRight, Color.white, amount),
            Color.Lerp(gradient.bottomLeft, Color.white, amount),
            Color.Lerp(gradient.bottomRight, Color.white, amount));
    }

    void EndShortfall()
    {
        if (shortfallRoutine == null)
            return;
        StopCoroutine(shortfallRoutine);
        shortfallRoutine = null;
        CostText.color = shortfallRestColor;
        CostText.colorGradient = shortfallRestGradient;
        CostText.transform.localScale = shortfallRestScale;
    }

    void OnDisable()
    {
        EndShortfall();
    }

}
