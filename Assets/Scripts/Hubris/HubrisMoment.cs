using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The two full-screen Hubris titles, on the HubrisHUD prefab. HECATOMB: the board goes dark, a pair of painted eyes (the
/// eyes of Greek drinking cups) opens over it, looks about, finds the player and narrows; the word lands under them.
/// The arrival: the god's name across the board. Copy, sizes and colours are on the prefab. View only.
/// </summary>
public class HubrisMoment : MonoBehaviour
{
    public static HubrisMoment Instance { get; private set; }

    [Serializable]
    public class Eye
    {
        [Tooltip("The masked white of the eye: opened by its height")]
        public RectTransform Lid;
        public RectTransform Iris;
        [Tooltip("Tinted to the god's colour")]
        public Image Ring;
        public RectTransform Outline;
    }

    [SerializeField] CanvasGroup group;
    [SerializeField] Image dark;
    [SerializeField] CanvasGroup eyesGroup;
    [SerializeField] Eye[] eyes;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text subtitle;

    [Header("Copy")]
    [SerializeField] string hecatombTitle = "Hecatomb";
    [Tooltip("{0} is the god who is coming")]
    [SerializeField] string hecatombSubtitle = "The gods have turned their eyes on you.  {0} is coming.";
    [SerializeField] string arrivalTitle = "{0}";
    [SerializeField] string arrivalSubtitle = "You have angered the gods";

    [Header("Look")]
    [SerializeField, Range(0f, 1f)] float hecatombDarkness = 0.88f;
    [SerializeField, Range(0f, 1f)] float arrivalDarkness = 0.45f;
    [Tooltip("How far the irises travel as they look about, in the eye's own units")]
    [SerializeField] float lookDistance = 95f;
    [SerializeField] float watchSeconds = 1.5f;
    [SerializeField] float arrivalSeconds = 1.3f;

    void Awake()
    {
        Instance = this;
        group.alpha = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    static float Ease(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    public void Hide()
    {
        StopAllCoroutines();
        group.alpha = 0f;
    }

    public void PlayHecatomb(string rival, Action onDone)
    {
        StopAllCoroutines();
        StartCoroutine(HecatombRoutine(rival, onDone));
    }

    IEnumerator HecatombRoutine(string rival, Action onDone)
    {
        Color colour = HubrisRules.ColourOf(rival);
        foreach (Eye eye in eyes) eye.Ring.color = colour;
        eyesGroup.gameObject.SetActive(true);
        eyesGroup.alpha = 1f;
        title.text = hecatombTitle;
        subtitle.text = string.Format(hecatombSubtitle, HubrisRules.DisplayName(rival));
        group.alpha = 1f;
        SetText(0f, 0f);
        Look(0f, 0f, 1f);

        // The dark closes in, then the eyes open.
        yield return Run(0.3f, p => SetDark(hecatombDarkness * p));
        yield return Run(0.4f, p => Look(Ease(p), -0.75f, 1f));
        // They look about, find the player (below the middle), and narrow.
        yield return Run(0.42f, p => Look(1f, Mathf.Lerp(-0.75f, 0.75f, Mathf.SmoothStep(0f, 1f, p)), 1f));
        HubrisSounds.Found();
        yield return Run(0.16f, p => Look(Mathf.Lerp(1f, 0.74f, p), Mathf.Lerp(0.75f, 0f, Ease(p)), Mathf.Lerp(1f, 0.82f, p)));

        HubrisSounds.Hecatomb();
        ScreenShakeHandler.Shake(1.4f, 0.7f);
        PostFXPulse.Ritual(colour, 1f, 1.6f);
        yield return Run(0.3f, p => SetText(Ease(p), 0f));
        yield return Run(watchSeconds, p =>
        {
            SetText(1f, Mathf.Clamp01(p * 3f));
            Look(0.74f, 0f, 0.82f + 0.03f * Mathf.Sin(p * 14f));
        });
        yield return Run(0.4f, p =>
        {
            Look(0.74f * (1f - p), 0f, 0.82f);
            group.alpha = 1f - p * p;
        });
        group.alpha = 0f;
        onDone?.Invoke();
    }

    public void PlayArrival(string god, Action onDone)
    {
        StopAllCoroutines();
        StartCoroutine(ArrivalRoutine(god, onDone));
    }

    IEnumerator ArrivalRoutine(string god, Action onDone)
    {
        eyesGroup.gameObject.SetActive(false);
        title.text = string.Format(arrivalTitle, HubrisRules.DisplayName(god));
        subtitle.text = arrivalSubtitle;
        group.alpha = 1f;
        SetText(0f, 0f);
        yield return Run(0.3f, p => { SetText(Ease(p), p); SetDark(arrivalDarkness * p); });
        yield return Run(arrivalSeconds, p => SetText(1f, 1f));
        yield return Run(0.35f, p => group.alpha = 1f - p);
        group.alpha = 0f;
        onDone?.Invoke();
    }

    IEnumerator Run(float seconds, Action<float> step)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            step(t / seconds);
            yield return null;
        }
        step(1f);
    }

    void SetDark(float alpha)
    {
        Color c = dark.color;
        c.a = alpha;
        dark.color = c;
    }

    /// <summary>The word lands from large to its size; the line under it fades in.</summary>
    void SetText(float shown, float line)
    {
        title.alpha = shown;
        title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, shown);
        subtitle.alpha = line;
    }

    void Look(float open, float side, float irisScale)
    {
        foreach (Eye eye in eyes)
        {
            float y = Mathf.Max(0.001f, open);
            eye.Lid.localScale = new Vector3(1f, y, 1f);
            eye.Outline.localScale = new Vector3(1f, y, 1f);
            // The iris keeps its own shape while the lids open over it. The right eye is mirrored, so its side flips.
            float mirror = Mathf.Sign(eye.Lid.parent.localScale.x);
            eye.Iris.localScale = new Vector3(irisScale, irisScale / y, 1f);
            eye.Iris.anchoredPosition = new Vector2(side * lookDistance * mirror - 28f, 0f);
        }
        eyesGroup.alpha = open <= 0.001f ? 0f : 1f;
    }
}
