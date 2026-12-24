using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The haze on one Sick follower. Shown by <see cref="FallSickAnimation"/>, so it keeps time with the animations rather
/// than the model; follows the card and clears when the card leaves the board. Prefab: Resources/Hubris/SickHaze.
/// </summary>
public class SickHaze : MonoBehaviour
{
    const string PrefabPath = "Hubris/SickHaze";
    static readonly Dictionary<ViewFollower, SickHaze> showing = new Dictionary<ViewFollower, SickHaze>();

    [Tooltip("The painted layers, faded in and out together")]
    [SerializeField] AmbientStrokes[] layers;
    [Tooltip("From the card's centre, in world units (a card on the board is about 6.6 wide and 9.1 tall)")]
    [SerializeField] Vector3 offset = new Vector3(0f, 2.6f, -1.5f);
    [SerializeField] float fadeIn = 0.5f;
    [SerializeField] float fadeOut = 0.35f;
    [Tooltip("How much thicker it gets as the sickness burns, and for how long")]
    [SerializeField] float surgeStrength = 0.8f;
    [SerializeField] float surgeSeconds = 0.7f;

    ViewFollower view;
    int followerID;
    float strength;
    float surge;

    public static void Show(ViewFollower view)
    {
        if (showing.TryGetValue(view, out SickHaze old) && old != null && old.followerID == view.Follower.GetID())
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("SickHaze: no prefab at Resources/" + PrefabPath);
            return;
        }
        SickHaze haze = Instantiate(prefab).GetComponent<SickHaze>();
        haze.view = view;
        haze.followerID = view.Follower.GetID();
        showing[view] = haze;
        haze.LateUpdate();
    }

    /// <summary>The sickness burns: every haze on these followers thickens for a moment. False if none is showing.</summary>
    public static bool Surge(List<Follower> followers)
    {
        bool any = false;
        foreach (SickHaze haze in showing.Values)
            if (haze != null && followers.Exists(f => f.GetID() == haze.followerID))
            {
                haze.surge = 1f;
                any = true;
            }
        return any;
    }

    /// <summary>The followers of this player that show as Sick (which keeps time with the animations).</summary>
    public static List<ViewFollower> Showing(Player owner)
    {
        var views = new List<ViewFollower>();
        foreach (KeyValuePair<ViewFollower, SickHaze> pair in showing)
            if (pair.Key != null && pair.Value != null && pair.Key.isActiveAndEnabled && pair.Key.Follower != null
                && pair.Key.Follower.Owner == owner && pair.Key.Follower.GetID() == pair.Value.followerID)
                views.Add(pair.Key);
        return views;
    }

    void LateUpdate()
    {
        // Card views are pooled: the same view with another follower is another card.
        bool here = view != null && view.isActiveAndEnabled && view.Follower != null && view.Follower.GetID() == followerID
            && HubrisHud.InCombat();
        strength = Mathf.MoveTowards(strength, here ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, here ? fadeIn : fadeOut));
        foreach (AmbientStrokes layer in layers)
            layer.Strength = Mathf.SmoothStep(0f, 1f, strength) * (1f + surge * surgeStrength);
        surge = Mathf.MoveTowards(surge, 0f, Time.deltaTime / Mathf.Max(0.05f, surgeSeconds));
        transform.localScale = Vector3.one * (1f + 0.25f * surge * surge);
        if (here)
            transform.position = view.transform.position + offset;
        else if (strength <= 0f)
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (!ReferenceEquals(view, null) && showing.TryGetValue(view, out SickHaze haze) && ReferenceEquals(haze, this))
            showing.Remove(view);
    }
}
