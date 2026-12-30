using TMPro;
using UnityEngine;

/// <summary>
/// A small "+X" that pops in over a counter, floats up and fades out. Lives switched off in the counter's prefab
/// (OfferingLabelGold), where its place, size and colour are authored; it switches itself off again when it's done.
/// </summary>
public class FloatingGainText : MonoBehaviour
{
    public TextMeshPro Text;

    [Tooltip("Seconds from appearing to gone.")]
    public float Duration = 1.4f;
    [Tooltip("How far it floats up, in the counter's own units.")]
    public float Rise = 2.2f;
    [Tooltip("Seconds it takes to pop in.")]
    public float PopDuration = 0.15f;
    [Tooltip("When it starts to fade, as a share of the duration.")]
    [Range(0f, 0.95f)] public float FadeStart = 0.4f;

    Vector3 restPosition;
    Vector3 restScale;
    float elapsed;

    // Runs the first time Play switches the object on, before anything has moved it.
    void Awake()
    {
        restPosition = transform.localPosition;
        restScale = transform.localScale;
    }

    public void Play(int amount)
    {
        if (amount <= 0)
            return;

        gameObject.SetActive(true);
        Text.text = "+" + amount;
        elapsed = 0f;
        Apply();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= Duration)
        {
            gameObject.SetActive(false);
            return;
        }
        Apply();
    }

    void Apply()
    {
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, Duration));
        float pop = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, PopDuration));
        float eased = 1f - (1f - t) * (1f - t);

        transform.localPosition = restPosition + Vector3.up * (Rise * eased);
        transform.localScale = restScale * Mathf.Lerp(0.6f, 1f, 1f - (1f - pop) * (1f - pop));
        Text.alpha = pop * (1f - Mathf.InverseLerp(FadeStart, 1f, t));
    }

    void OnDisable()
    {
        // Hidden along with its counter partway through: when the counter comes back, this is already over.
        elapsed = Duration;
        Text.alpha = 0f;
    }
}
