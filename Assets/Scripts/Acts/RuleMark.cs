using UnityEngine;

/// <summary>One icon over a Follower a rule has its eye on. Placed by <see cref="RuleMarks"/>; its look is in the prefab.</summary>
public class RuleMark : MonoBehaviour
{
    [SerializeField] SpriteRenderer icon;
    [Tooltip("The icon's width on the board, in world units, whatever the picture's size")]
    [SerializeField] float size = 2.2f;
    [Tooltip("From the marked card's centre, in world units")]
    [SerializeField] Vector3 offset = new Vector3(0f, 5.4f, -1.5f);
    [SerializeField] float bob = 0.25f;
    [SerializeField] float fadeSeconds = 0.3f;

    ViewFollower marked;
    float alpha;

    /// <summary>Hang over this follower, or fade away (null).</summary>
    public void Mark(ViewFollower follower, Sprite sprite)
    {
        if (follower != marked && follower != null && alpha > 0f && marked == null) alpha = 0f; // a new follower, not the old one's place
        marked = follower;
        if (sprite != null && icon.sprite != sprite)
        {
            icon.sprite = sprite;
            icon.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, sprite.bounds.size.x));
        }
    }

    void LateUpdate()
    {
        bool show = marked != null && marked.isActiveAndEnabled;
        if (show)
        {
            Vector3 place = marked.transform.position + offset + Vector3.up * (bob * Mathf.Sin(Time.time * 2.2f));
            transform.position = alpha <= 0f ? place : Vector3.Lerp(transform.position, place, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
        }
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
        icon.color = new Color(1f, 1f, 1f, alpha);
        icon.enabled = alpha > 0f;
    }
}
