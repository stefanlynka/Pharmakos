using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A chapter or page line in the compendium's contents list (style guide: Contents list). The label is terracotta
/// because it's touchable, warms on hover like a button label, and the open chapter/page is Bone with a terracotta
/// marker beside it and stops taking clicks.
/// </summary>
public class CompendiumContentsEntry : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public TMP_Text Label;
    [Tooltip("Shown beside the open chapter/page.")]
    public Graphic Marker;

    public Color NormalColor = new Color(0.851f, 0.451f, 0.247f, 1f);   // Terracotta #D9733F
    public Color HoverColor = new Color(1f, 0.863f, 0.655f, 1f);        // button label hover #FFDCA7
    public Color SelectedColor = new Color(0.910f, 0.863f, 0.761f, 1f); // Bone #E8DCC2
    public float HoverNudge = 6f;
    public float Speed = 18f;

    Action onClick;
    bool selected;
    bool hovered;
    float hoverAmount;
    Vector2 labelBasePosition;

    void Awake()
    {
        if (Label != null) labelBasePosition = Label.rectTransform.anchoredPosition;
    }

    public void Set(string label, bool isSelected, Action click)
    {
        if (Label != null) Label.text = label;
        selected = isSelected;
        onClick = click;
        hovered = false;
        hoverAmount = 0f;
        if (Marker != null) Marker.enabled = selected;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (selected || eventData.button != PointerEventData.InputButton.Left) return;
        onClick?.Invoke();
    }

    void Update()
    {
        float target = hovered && !selected ? 1f : 0f;
        if (Mathf.Approximately(hoverAmount, target)) return;
        hoverAmount = Mathf.MoveTowards(hoverAmount, target, Time.unscaledDeltaTime * Speed * 0.5f);
        Apply();
    }

    void Apply()
    {
        if (Label == null) return;
        Label.color = selected ? SelectedColor : Color.Lerp(NormalColor, HoverColor, hoverAmount);
        Label.rectTransform.anchoredPosition = labelBasePosition + new Vector2(HoverNudge * hoverAmount, 0f);
    }
}
