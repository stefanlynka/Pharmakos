using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A combat title painted across the board: whose turn it is, the fight's name, a god relenting. A wide brush drags the
/// stroke in, the lettering comes up in its wake, the side's emblem is stamped beside it, and the paint chars away the
/// way it came. Layout, copy, colours (the stroke's material) and timing are authored on the GameScreen prefab; the
/// banners rest with their CanvasGroup at alpha 0 (raise it to see one while editing). View only.
/// </summary>
public class FightBanner : MonoBehaviour
{
    public RectTransform RectTransform;
    public TextMeshProUGUI BannerText;

    [SerializeField] CanvasGroup group;
    [SerializeField] Image stroke;
    [Tooltip("Stamped as the brush passes it. Optional")]
    [SerializeField] Image emblem;

    [Header("Timing (seconds)")]
    [SerializeField] float paintSeconds = 0.35f;
    [SerializeField] float holdSeconds = 0.65f;
    [SerializeField] float wipeSeconds = 0.35f;

    [Header("Motion")]
    [Tooltip("How far the lettering drifts along the stroke while it's up")]
    [SerializeField] float textDrift = 14f;
    [SerializeField] float emblemStampScale = 1.45f;

    public float PaintSeconds => paintSeconds;
    public float HoldSeconds => holdSeconds;
    public float WipeSeconds => wipeSeconds;

    // How much of the stroke's length the lettering's edge fades over, and how far it trails the brush
    const float TextFade = 0.10f;
    const float TextLag = 0.08f;

    static readonly int RevealID = Shader.PropertyToID("_Reveal"), EraseID = Shader.PropertyToID("_Erase"),
        FlipID = Shader.PropertyToID("_Flip");

    Material strokeMaterial;
    bool fromRight;
    Vector2 textHome;
    Vector2 home;
    int showing; // a newer Show takes the banner over from an older one

    void Awake()
    {
        strokeMaterial = new Material(stroke.material); // a copy: the asset keeps its authored values
        stroke.material = strokeMaterial;
        fromRight = strokeMaterial.GetFloat(FlipID) > 0.5f;
        textHome = BannerText.rectTransform.anchoredPosition;
        home = RectTransform.anchoredPosition;
        group.alpha = 0f;
    }

    void OnDestroy()
    {
        if (strokeMaterial != null) Destroy(strokeMaterial);
    }

    public void SetText(string text)
    {
        BannerText.text = text;
    }

    /// <summary>
    /// Paints the banner in, holds it and chars it away. onShown runs once it's fully up, onDone once it's gone.
    /// hold and y (its place, from the top of the screen) replace the authored ones.
    /// </summary>
    public void Show(Action onDone, Action onShown = null, float? hold = null, float? y = null)
    {
        int mine = ++showing;
        RectTransform.anchoredPosition = y.HasValue ? new Vector2(home.x, y.Value) : home;
        float held = hold ?? holdSeconds;
        float total = paintSeconds + held + wipeSeconds;

        void Pose(float reveal, float erase, float time)
        {
            if (mine == showing) SetPose(reveal, erase, time / total);
        }

        Pose(0f, 0f, 0f);
        group.alpha = 1f;

        Sequence sequence = new Sequence();
        sequence.Add(new Tween(p => Pose(EaseOut(p), 0f, p * paintSeconds), 0, 1, paintSeconds));
        sequence.Add(new SequenceAction(() => onShown?.Invoke()));
        sequence.Add(new Tween(p => Pose(1f, 0f, paintSeconds + p * held), 0, 1, held));
        sequence.Add(new Tween(p => Pose(1f, p * p * (3f - 2f * p), paintSeconds + held + p * wipeSeconds), 0, 1, wipeSeconds));
        sequence.Add(new SequenceAction(() =>
        {
            if (mine == showing) group.alpha = 0f;
            onDone?.Invoke();
        }));
        sequence.Start();
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    void SetPose(float reveal, float erase, float life)
    {
        strokeMaterial.SetFloat(RevealID, reveal);
        strokeMaterial.SetFloat(EraseID, erase);

        float direction = fromRight ? -1f : 1f;
        BannerText.rectTransform.anchoredPosition = textHome + Vector2.right * (direction * textDrift * (life - 0.5f));
        FadeLetters(reveal, erase);

        if (emblem != null)
        {
            float shown = Uncovered(AlongStroke(emblem.rectTransform, Vector3.zero), reveal, erase);
            Color colour = emblem.color;
            colour.a = shown;
            emblem.color = colour;
            emblem.rectTransform.localScale = Vector3.one * (erase > 0f ? 1f : Mathf.Lerp(emblemStampScale, 1f, shown * shown));
        }
    }

    /// <summary>Where a point of a child sits along the stroke: 0 where the brush touched down, 1 where it left.</summary>
    float AlongStroke(RectTransform child, Vector3 local)
    {
        Rect rect = stroke.rectTransform.rect;
        float x = Mathf.InverseLerp(rect.xMin, rect.xMax, stroke.rectTransform.InverseTransformPoint(child.TransformPoint(local)).x);
        return fromRight ? 1f - x : x;
    }

    static float Uncovered(float along, float reveal, float erase)
    {
        const float reach = 1f + TextFade + TextLag;
        float painted = Mathf.Clamp01((reveal * reach - TextLag - along) / TextFade);
        float wiped = Mathf.Clamp01((erase * reach - along) / TextFade);
        return painted * (1f - wiped);
    }

    void FadeLetters(float reveal, float erase)
    {
        BannerText.ForceMeshUpdate();
        TMP_TextInfo info = BannerText.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo letter = info.characterInfo[i];
            if (!letter.isVisible) continue;
            Vector3[] vertices = info.meshInfo[letter.materialReferenceIndex].vertices;
            Color32[] colours = info.meshInfo[letter.materialReferenceIndex].colors32;
            for (int k = letter.vertexIndex; k < letter.vertexIndex + 4; k++)
                colours[k].a = (byte)(colours[k].a * Uncovered(AlongStroke(BannerText.rectTransform, vertices[k]), reveal, erase));
        }
        BannerText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }
}
