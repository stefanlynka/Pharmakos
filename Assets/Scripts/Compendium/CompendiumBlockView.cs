using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One block template on the compendium page (text, heading, picture, picture beside text, icon row, keyword row).
/// The templates live in the CompendiumScreen prefab; <see cref="CompendiumScreen"/> clones one per block and fills it.
/// Leave a field empty when the template doesn't have that part.
/// </summary>
public class CompendiumBlockView : MonoBehaviour
{
    public TMP_Text Text;
    [Tooltip("Keyword rows: the keyword's name.")]
    public TMP_Text Title;
    public Image Picture;
    [Tooltip("Sizes the picture: its preferred height is set from the block (or DefaultImageHeight) and its width from the sprite's aspect.")]
    public LayoutElement PictureLayout;
    public TMP_Text Caption;
    [Tooltip("Picture height in reference pixels when the block doesn't set one.")]
    public float DefaultImageHeight = 360f;
    [Tooltip("Pictures never get wider than this (reference pixels); taller sprites are scaled down to fit.")]
    public float MaxImageWidth = 1200f;

    public void Set(CompendiumBlock block)
    {
        if (Text != null)
        {
            CompendiumTextLinks links = Text.GetComponent<CompendiumTextLinks>();
            if (links != null) links.SetText(block.Text);
            else Text.text = block.Text ?? "";
        }
        if (Caption != null)
        {
            Caption.text = block.Caption ?? "";
            Caption.gameObject.SetActive(!string.IsNullOrEmpty(block.Caption));
        }
        SetPicture(block.Image, block.ImageHeight > 0f ? block.ImageHeight : DefaultImageHeight);
    }

    public void SetKeyword(string name, string description)
    {
        if (Title != null) Title.text = name;
        if (Text != null) Text.text = description;
    }

    void SetPicture(Sprite sprite, float height)
    {
        if (Picture == null) return;
        Picture.sprite = sprite;
        Picture.preserveAspect = true;
        GameObject holder = PictureLayout != null ? PictureLayout.gameObject : Picture.gameObject;
        holder.SetActive(sprite != null);
        if (sprite == null || PictureLayout == null) return;

        float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        float width = height * aspect;
        if (width > MaxImageWidth)
        {
            width = MaxImageWidth;
            height = width / aspect;
        }
        PictureLayout.preferredWidth = width;
        PictureLayout.preferredHeight = height;
        PictureLayout.minWidth = width;
        PictureLayout.minHeight = height;
    }
}
