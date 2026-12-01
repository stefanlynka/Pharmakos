using UnityEngine;

/// <summary>
/// A soft shadow a hand card casts onto the card it overlaps (its left neighbour), just past its own left edge.
/// The glow is a translucent mist, so without this the lower card's busy art showed through the top card's halo and
/// read as being on top of it. Lives on a child of CardHolder, behind the card body (same depth as the glow), so the
/// card's own body hides everything but the strip outside its left edge. Colour and darkness are the SpriteRenderer's;
/// the authored transform is the widest shadow (its right edge on the card's left edge, pivot on the right).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CardOverlapShadow : MonoBehaviour
{
    SpriteRenderer shadowRenderer;
    Vector3 authoredScale;
    bool initialized;

    /// <summary>Distance from the card's centre to its left edge (card-local units), read from the authored position.</summary>
    public float CardHalfWidth
    {
        get
        {
            EnsureInitialized();
            return -transform.localPosition.x;
        }
    }

    void Awake()
    {
        EnsureInitialized();
        Hide();
    }

    void EnsureInitialized()
    {
        if (initialized)
            return;

        shadowRenderer = GetComponent<SpriteRenderer>();
        authoredScale = transform.localScale;
        initialized = true;
    }

    /// <summary>
    /// Shows the shadow over <paramref name="overlap"/> card-local units of the card underneath (measured from this
    /// card's left edge); it narrows when the cards barely overlap so it never falls on the board between them.
    /// </summary>
    public void Show(float overlap)
    {
        EnsureInitialized();
        if (overlap <= 0f)
        {
            Hide();
            return;
        }

        Vector3 scale = authoredScale;
        scale.x = Mathf.Min(authoredScale.x, overlap);
        transform.localScale = scale;
        shadowRenderer.enabled = true;
    }

    public void Hide()
    {
        EnsureInitialized();
        shadowRenderer.enabled = false;
        transform.localScale = authoredScale;
    }
}
