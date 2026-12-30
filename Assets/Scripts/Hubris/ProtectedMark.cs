using UnityEngine;

/// <summary>
/// Athena's owl on one Protected follower (Pallas's Shield), on the top corner of its card. Placed by
/// <see cref="ProtectedMarks"/>; its look and place are in the prefab, Resources/Hubris/ProtectedMark.
/// </summary>
public class ProtectedMark : MonoBehaviour
{
    [SerializeField] SpriteRenderer icon;
    [Tooltip("The owl's width on the board, in world units (a card on the board is about 6.6 wide and 9.1 tall)")]
    [SerializeField] float size = 2.4f;
    [Tooltip("From the card's centre, in world units")]
    [SerializeField] Vector3 offset = new Vector3(2.9f, 4.1f, -1.5f);
    [Tooltip("It lands on the card: starts this much bigger")]
    [SerializeField] float landScale = 1.8f;
    [SerializeField] float fadeIn = 0.25f;
    [SerializeField] float fadeOut = 0.4f;

    ViewFollower view;
    int followerID;
    bool wanted;
    float strength;

    /// <summary>Gone from the card: it can go on another.</summary>
    public bool Free => !wanted && strength <= 0f;

    public bool IsOn(Follower follower) => followerID == follower.GetID() && strength > 0f;

    public void Show(ViewFollower on)
    {
        view = on;
        followerID = on.Follower.GetID();
        wanted = true;
    }

    public void Hide() => wanted = false;

    void LateUpdate()
    {
        // Card views are pooled: the same view with another follower is another card.
        bool onCard = view != null && view.isActiveAndEnabled && view.Follower != null && view.Follower.GetID() == followerID;
        if (!onCard)
        {
            wanted = false;
            strength = 0f;
        }
        strength = Mathf.MoveTowards(strength, wanted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, wanted ? fadeIn : fadeOut));

        icon.enabled = strength > 0f;
        if (!icon.enabled)
            return;
        transform.position = view.transform.position + offset;
        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;
        float eased = Mathf.SmoothStep(0f, 1f, strength);
        float land = wanted ? Mathf.Lerp(landScale, 1f, eased) : 1f;
        icon.transform.localScale = Vector3.one * (land * size / Mathf.Max(0.01f, icon.sprite.bounds.size.x));
        icon.color = new Color(1f, 1f, 1f, eased);
    }
}
