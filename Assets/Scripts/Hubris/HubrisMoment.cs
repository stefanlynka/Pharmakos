using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The two big Hubris moments' words, on the HubrisHUD prefab. HECATOMB: the lights go out, the word lands at the top of
/// the screen letter by letter like a row of blows, then two eye-shaped pools of light open over the player's portrait
/// and the god's name comes in; a beat, and the light is back (now the Ire's). The arrival: the god's name across the
/// board. Copy, sizes, colours and timing are on the prefab; the eyes are the HubrisEyes material. View only.
/// </summary>
public class HubrisMoment : MonoBehaviour
{
    public static HubrisMoment Instance { get; private set; }

    [SerializeField] CanvasGroup group;

    [Header("Hecatomb")]
    [Tooltip("Full screen, with the HubrisEyes material: the dark and the eyes in it")]
    [SerializeField] Image eyes;
    [SerializeField] TMP_Text hecatombText;
    [SerializeField] TMP_Text comingText;
    [SerializeField] string hecatombTitle = "Hecatomb";
    [Tooltip("{0} is the god who is coming")]
    [SerializeField] string comingCopy = "{0} is coming";
    [SerializeField, Range(0f, 1f)] float hecatombDarkness = 0.97f;
    [SerializeField] float darkenSeconds = 0.35f;
    [Tooltip("From one letter's impact to the next")]
    [SerializeField] float letterGap = 0.17f;
    [SerializeField] float letterFallSeconds = 0.12f;
    [Tooltip("How far above its place a letter starts")]
    [SerializeField] float letterDrop = 85f;
    [SerializeField] float letterShake = 0.35f;
    [Tooltip("The pause between the last letter and the eyes")]
    [SerializeField] float beforeEyes = 0.3f;
    [SerializeField] float eyesOpenSeconds = 0.55f;
    [SerializeField] float eyesTremble = 0.3f;
    [Tooltip("The beat after the eyes are open")]
    [SerializeField] float watchSeconds = 0.8f;
    [SerializeField] float lightsBackSeconds = 0.35f;

    [Header("Arrival")]
    [SerializeField] Image dark;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text subtitle;
    [SerializeField] string arrivalTitle = "{0}";
    [SerializeField] string arrivalSubtitle = "You have angered the gods";
    [SerializeField, Range(0f, 1f)] float arrivalDarkness = 0.45f;
    [SerializeField] float arrivalSeconds = 1.3f;

    static readonly int DarkID = Shader.PropertyToID("_Dark"), OpenID = Shader.PropertyToID("_Open"),
        CenterID = Shader.PropertyToID("_Center"), AspectID = Shader.PropertyToID("_Aspect"), TintID = Shader.PropertyToID("_Tint");
    Material eyesMaterial;

    void Awake()
    {
        Instance = this;
        eyesMaterial = new Material(eyes.material); // a copy: the asset keeps its authored values
        eyes.material = eyesMaterial;
        Hide();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (eyesMaterial != null) Destroy(eyesMaterial);
    }

    static float EaseOut(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    public void Hide()
    {
        StopAllCoroutines();
        group.alpha = 0f;
        ShowOnly(hecatomb: false, arrival: false);
    }

    void ShowOnly(bool hecatomb, bool arrival)
    {
        eyes.gameObject.SetActive(hecatomb);
        hecatombText.gameObject.SetActive(hecatomb);
        comingText.gameObject.SetActive(hecatomb);
        dark.gameObject.SetActive(arrival);
        title.gameObject.SetActive(arrival);
        subtitle.gameObject.SetActive(arrival);
    }

    // ------------------------------------------------------------------------------------- hecatomb ---
    /// <summary>onIre runs in the dark, just before the light comes back: the moment to change the board.</summary>
    public void PlayHecatomb(string rival, Action onIre, Action onDone)
    {
        Hide();
        StartCoroutine(HecatombRoutine(rival, onIre, onDone));
    }

    IEnumerator HecatombRoutine(string rival, Action onIre, Action onDone)
    {
        ShowOnly(hecatomb: true, arrival: false);
        group.alpha = 1f;
        hecatombText.text = hecatombTitle;
        comingText.text = string.Format(comingCopy, HubrisRules.DisplayName(rival));
        comingText.alpha = 0f;
        eyesMaterial.SetColor(TintID, HubrisRules.ColourOf(rival));
        SetEyes(0f, 0f);
        PlaceLetters(-1f);

        yield return Run(darkenSeconds, p => { SetEyes(hecatombDarkness * p, 0f); PlaceLetters(-1f); });

        // The word lands, one blow per letter.
        int letters = hecatombTitle.Length;
        float end = letterFallSeconds + letterGap * (letters - 1);
        int landed = 0;
        for (float t = 0f; landed < letters; t += Time.deltaTime)
        {
            PlaceLetters(t);
            while (landed < letters && t >= letterFallSeconds + letterGap * landed)
            {
                landed++;
                float progress = landed / (float)letters;
                HubrisSounds.Letter(progress);
                ScreenShakeHandler.Shake(letterShake * Mathf.Lerp(0.6f, landed == letters ? 2f : 1.2f, progress), 0.12f);
            }
            yield return null;
        }
        yield return Run(beforeEyes, p => PlaceLetters(end + 0.2f + p));

        // The eyes open on the player.
        HubrisSounds.Hecatomb();
        ScreenShakeHandler.Shake(eyesTremble, eyesOpenSeconds + 0.35f);
        yield return Run(eyesOpenSeconds, p =>
        {
            SetEyes(hecatombDarkness, EaseOut(p));
            comingText.alpha = Mathf.Clamp01(p * 1.6f - 0.4f);
        });
        yield return Run(watchSeconds, p => SetEyes(hecatombDarkness, 1f - 0.12f * Mathf.SmoothStep(0f, 1f, p * 1.4f)));
        onIre?.Invoke();

        yield return Run(lightsBackSeconds, p =>
        {
            SetEyes(hecatombDarkness * (1f - p), 0.88f);
            group.alpha = 1f - p * p;
        });
        Hide();
        onDone?.Invoke();
    }

    /// <summary>The dark, and how far the eyes in it are open. They sit on the player's portrait.</summary>
    void SetEyes(float darkness, float open)
    {
        eyesMaterial.SetFloat(DarkID, darkness);
        eyesMaterial.SetFloat(OpenID, open);
        eyesMaterial.SetFloat(AspectID, UnityEngine.Screen.width / (float)UnityEngine.Screen.height);
        Camera cam = Camera.main;
        ViewPlayer player = View.Instance != null ? View.Instance.Player1 : null;
        if (cam != null && player != null && player.ViewPlayerPortrait != null)
            eyesMaterial.SetVector(CenterID, cam.WorldToViewportPoint(player.ViewPlayerPortrait.PortraitContainer.position));
    }

    /// <summary>Each letter falls into place in its turn (time is seconds since the first began; negative: none yet).</summary>
    void PlaceLetters(float time)
    {
        hecatombText.ForceMeshUpdate();
        TMP_TextInfo info = hecatombText.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo letter = info.characterInfo[i];
            if (!letter.isVisible) continue;
            float t = time < 0f ? 0f : Mathf.Clamp01((time - letterGap * i) / letterFallSeconds);
            float since = time - letterGap * i - letterFallSeconds;
            float y = letterDrop * (1f - t * t);
            if (since > 0f && since < 0.12f)
                y -= 7f * Mathf.Sin(since / 0.12f * Mathf.PI); // it bites in, and settles
            byte alpha = (byte)(255 * Mathf.Clamp01(t * 2f));
            Vector3[] vertices = info.meshInfo[letter.materialReferenceIndex].vertices;
            Color32[] colours = info.meshInfo[letter.materialReferenceIndex].colors32;
            for (int k = 0; k < 4; k++)
            {
                vertices[letter.vertexIndex + k] += Vector3.up * y;
                colours[letter.vertexIndex + k].a = alpha;
            }
        }
        hecatombText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    // -------------------------------------------------------------------------------------- arrival ---
    public void PlayArrival(string god, Action onDone)
    {
        Hide();
        StartCoroutine(ArrivalRoutine(god, onDone));
    }

    IEnumerator ArrivalRoutine(string god, Action onDone)
    {
        ShowOnly(hecatomb: false, arrival: true);
        title.text = string.Format(arrivalTitle, HubrisRules.DisplayName(god));
        subtitle.text = arrivalSubtitle;
        group.alpha = 1f;
        yield return Run(0.3f, p =>
        {
            float shown = EaseOut(p);
            title.alpha = shown;
            title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, shown);
            subtitle.alpha = p;
            Color c = dark.color;
            c.a = arrivalDarkness * p;
            dark.color = c;
        });
        yield return Run(arrivalSeconds, p => { });
        yield return Run(0.35f, p => group.alpha = 1f - p);
        Hide();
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
}
