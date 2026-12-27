using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One card tile in a <see cref="CompendiumCardGridView"/>.</summary>
public class CompendiumCardTile : MonoBehaviour
{
    public Image Edge;
    [Tooltip("The card's art, cropped to fill this rect (centred, biased toward the top, where the faces are).")]
    public RawImage Art;
    public TMP_Text Name;
    public TMP_Text Cost;
    [Tooltip("Small line under the name (e.g. \"deeper\"); hidden when empty.")]
    public TMP_Text Note;
    [Tooltip("Optional: something behind the note, shown and hidden with it.")]
    public GameObject NoteBackground;

    public void Set(Card card, Color edge, string note)
    {
        if (Edge != null) Edge.color = edge;
        if (Art != null) SetArt(CardHandler.GetSprite(card));
        if (Name != null) Name.text = card.GetName();
        if (Cost != null) Cost.text = LibraryCatalog.Cost(card).ToString();
        if (Note != null)
        {
            Note.text = note ?? "";
            Note.gameObject.SetActive(!string.IsNullOrEmpty(note));
        }
        if (NoteBackground != null) NoteBackground.SetActive(!string.IsNullOrEmpty(note));
    }

    void SetArt(Sprite sprite)
    {
        Art.enabled = sprite != null;
        if (sprite == null) return;

        Texture2D texture = sprite.texture;
        Rect r = sprite.textureRect;
        Rect uv = new Rect(r.x / texture.width, r.y / texture.height, r.width / texture.width, r.height / texture.height);

        Rect target = Art.rectTransform.rect;
        float targetAspect = target.height > 0f ? target.width / target.height : 1f;
        float spriteAspect = r.width / Mathf.Max(1f, r.height);
        if (spriteAspect > targetAspect)
        {
            float keep = targetAspect / spriteAspect;
            uv.x += uv.width * (1f - keep) * 0.5f;
            uv.width *= keep;
        }
        else
        {
            float keep = spriteAspect / targetAspect;
            // Keep the upper part of tall art (UV y grows upward, so drop mostly from the bottom).
            uv.y += uv.height * (1f - keep) * 0.8f;
            uv.height *= keep;
        }

        Art.texture = texture;
        Art.uvRect = uv;
    }
}
