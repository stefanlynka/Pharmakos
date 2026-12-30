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
    [Tooltip("Seconds during which another gain adds to this number instead of getting a text of its own.")]
    public float MergeWindow = 0.5f;

    Vector3 restPosition;
    Vector3 restScale;
    float elapsed;
    float popElapsed;
    int amount;

    public bool IsPlaying => gameObject.activeSelf && elapsed < Duration;

    // Runs the first time Play switches the object on, before anything has moved it.
    void Awake()
    {
        restPosition = transform.localPosition;
        restScale = transform.localScale;
    }

    public void Play(int gained)
    {
        if (gained <= 0)
            return;

        gameObject.SetActive(true);
        elapsed = 0f;
        amount = 0;
        Add(gained);
    }

    /// <summary>Adds a gain to the number on show, if it only just appeared. False if it needs a text of its own.</summary>
    public bool TryAdd(int gained)
    {
        if (!IsPlaying || elapsed > MergeWindow)
            return false;

        Add(gained);
        return true;
    }

    void Add(int gained)
    {
        amount += gained;
        Text.text = "+" + amount;
        popElapsed = 0f;
        Apply();
    }

    /// <summary>Another text like this one, for a gain that comes while this is still floating.</summary>
    public FloatingGainText MakeCopy()
    {
        FloatingGainText copy = Instantiate(this, transform.parent);
        copy.name = name;
        copy.restPosition = restPosition;
        copy.restScale = restScale;
        return copy;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        popElapsed += Time.deltaTime;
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
        float pop = Mathf.Clamp01(popElapsed / Mathf.Max(0.01f, PopDuration));
        float appear = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, PopDuration));
        float eased = 1f - (1f - t) * (1f - t);

        transform.localPosition = restPosition + Vector3.up * (Rise * eased);
        transform.localScale = restScale * Mathf.Lerp(0.6f, 1f, 1f - (1f - pop) * (1f - pop));
        Text.alpha = appear * (1f - Mathf.InverseLerp(FadeStart, 1f, t));
    }

    void OnDisable()
    {
        // Hidden along with its counter partway through: when the counter comes back, this is already over.
        elapsed = Duration;
        Text.alpha = 0f;
    }
}
