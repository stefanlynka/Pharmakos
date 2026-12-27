using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TextPopup : MonoBehaviour
{
    public const float FrameInset = 35f;

    public TextMeshProUGUI Text;

    public RectTransform RectTransform => _rectTransform != null ? _rectTransform : _rectTransform = (RectTransform)transform;

    RectTransform _rectTransform;
    Vector2 _authoredSize;

    /// <summary>A size for this one text (a wide one for a paragraph, a low one for a name); null = as authored.</summary>
    public void SetSize(Vector2? size)
    {
        if (_authoredSize == Vector2.zero)
            _authoredSize = RectTransform.sizeDelta;
        RectTransform.sizeDelta = size ?? _authoredSize;
    }

    public void SetText(string text)
    {
        if (Text == null)
            return;

        Text.text = GameFonts.WithDisplayTitle(text ?? string.Empty);

        RectTransform textRect = Text.rectTransform;
        textRect.offsetMin = new Vector2(FrameInset, FrameInset);
        textRect.offsetMax = new Vector2(-FrameInset, -FrameInset);
    }

    public void SetRaycastTargets(bool enabled)
    {
        Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
            graphics[i].raycastTarget = enabled;
    }
}
