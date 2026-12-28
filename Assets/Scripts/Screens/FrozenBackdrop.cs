using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The game as the player left it, dimmed and drained, behind the Pause and Options menus: the still BugReport takes as
/// the game pauses. The look is the image's material (Content/EndScreens/PauseBackdrop). With no still it stays black.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class FrozenBackdrop : MonoBehaviour
{
    RawImage image;

    void Awake()
    {
        image = GetComponent<RawImage>();
    }

    void LateUpdate()
    {
        Texture2D shot = BugReport.PauseScreenshot;
        if (image.texture != shot) image.texture = shot;
        image.color = shot != null ? Color.white : Color.black;
    }
}
