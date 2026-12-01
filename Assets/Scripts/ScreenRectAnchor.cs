using UnityEngine;

/// <summary>
/// A popup anchor for things that are not on any camera the popups can project from, such as items drawn by an
/// offscreen camera into a RawImage (the play history). PopupScreenHandler uses <see cref="ScreenRect"/> (screen
/// pixels) as the anchor's rectangle instead of projecting its transform.
/// </summary>
public class ScreenRectAnchor : MonoBehaviour
{
    public Rect ScreenRect;

    /// <summary>
    /// The UI the anchored item is drawn on (e.g. the RawImage view). The anchor itself may live outside any canvas,
    /// so <see cref="HoverGate"/> uses this to tell which screen it belongs to and whether something covers it.
    /// </summary>
    public RectTransform Surface;
}
