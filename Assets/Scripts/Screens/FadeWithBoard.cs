using UnityEngine;

/// <summary>
/// Keeps a corner button or counter dark while the combat board is (the fight's title card, the defeat fade), so it comes
/// up with the board instead of hanging over the black. Needs a CanvasGroup of its own: a Screen's drives its own fade.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class FadeWithBoard : MonoBehaviour
{
    CanvasGroup group;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
    }

    void LateUpdate()
    {
        float alpha = 1f - Mathf.Clamp01(HoverGate.BoardDarkness);
        if (!Mathf.Approximately(group.alpha, alpha))
        {
            group.alpha = alpha;
            group.interactable = group.blocksRaycasts = alpha > 0.5f;
        }
    }
}
