using UnityEngine;

/// <summary>
/// Ares's row smoulders brighter as Bloodlust grows (Docs/Design/GodFights.md G3): flames lick from behind his followers
/// and light the ground by the Attack they've gained. Reads the numbers on the cards, not the model, so it keeps time
/// with the animations. On the Ares Set of the GodStage prefab.
/// </summary>
public class RowSmoulder : MonoBehaviour
{
    [SerializeField] GodSet set;
    [SerializeField] AmbientStrokes flames;
    [SerializeField] Light glow;
    [Tooltip("Attack gained across the row at which it burns brightest")]
    [SerializeField] float fullAt = 14f;
    [Tooltip("The least it shows once anything has been gained")]
    [SerializeField, Range(0f, 1f)] float least = 0.25f;
    [Tooltip("Width of row each follower sets alight, world units")]
    [SerializeField] float perFollower = 7.6f;
    [SerializeField] float seconds = 0.8f;

    float peak;
    float heat;

    void Awake()
    {
        peak = glow.intensity;
        Apply(0f);
    }

    void LateUpdate()
    {
        float gained = 0f;
        ViewBattleRow row = set.Strength >= 0.99f && HubrisHud.InCombat() ? Row() : null;
        if (row != null)
        {
            foreach (ViewFollower view in row.Followers)
                if (view != null && view.Follower != null)
                    gained += Mathf.Max(0, view.DisplayedAttack - view.Follower.BaseAttack);
            flames.AreaSize = new Vector3(perFollower * Mathf.Max(1, row.Followers.Count), flames.AreaSize.y, flames.AreaSize.z);
        }
        float want = gained > 0f ? Mathf.Lerp(least, 1f, gained / Mathf.Max(1f, fullAt)) : 0f;
        heat = Mathf.MoveTowards(heat, want, Time.deltaTime / Mathf.Max(0.05f, seconds));
        Apply(heat);
    }

    static ViewBattleRow Row()
    {
        ViewPlayer enemy = View.Instance != null ? View.Instance.GetViewPlayer(Controller.Instance.CanonGameState.AI) : null;
        return enemy != null ? enemy.BattleRow : null;
    }

    void Apply(float strength)
    {
        bool on = strength > 0.005f;
        if (flames.gameObject.activeSelf != on)
            flames.gameObject.SetActive(on);
        flames.Strength = strength;
        glow.enabled = on;
        glow.intensity = peak * strength * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 5f, 0f));
    }
}
