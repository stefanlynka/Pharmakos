using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The map legend's last row names the Styx: it goes, and the frame shrinks, in a run that never gets there (Descents).
/// </summary>
public class OverworldLegend : MonoBehaviour
{
    public GameObject StyxLabel;
    [Tooltip("The Boss and Styx icons, which are one picture: Image Type Filled, Vertical, from the top.")]
    public Image BossAndStyxIcons;
    [Tooltip("How much of that picture shows without the Styx.")]
    [Range(0f, 1f)] public float BossIconPart = 0.5f;
    public RectTransform Frame;
    [Tooltip("How much shorter the frame is without the Styx row.")]
    public float RowHeight = 38.67f;

    bool styxShown = true;

    void LateUpdate()
    {
        if (styxShown == Descents.HasStyx) return;
        styxShown = Descents.HasStyx;

        if (StyxLabel != null) StyxLabel.SetActive(styxShown);
        if (BossAndStyxIcons != null) BossAndStyxIcons.fillAmount = styxShown ? 1f : BossIconPart;
        // The frame's bottom edge moves; its top stays (offsetMin is the lower left corner).
        if (Frame != null) Frame.offsetMin += new Vector2(0f, styxShown ? -RowHeight : RowHeight);
    }
}
