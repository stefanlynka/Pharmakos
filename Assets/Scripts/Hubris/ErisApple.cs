using UnityEngine;

/// <summary>
/// The golden apple over the follower Eris will set on its neighbour at the start of her owner's turn. Reads the model,
/// so like Zeus's clouds it only moves on the player's turn once every animation has played. One for each side Eris can
/// be on. Prefab: Resources/Hubris/ErisApple, loaded by HubrisHud.Ensure.
/// </summary>
public class ErisApple : MonoBehaviour
{
    const string PrefabPath = "Hubris/ErisApple";
    static ErisApple instance;

    [SerializeField] SpriteRenderer apple;
    [Tooltip("From the marked card's centre, in world units")]
    [SerializeField] Vector3 offset = new Vector3(0f, 5.4f, -1.5f);
    [SerializeField] float bob = 0.25f;
    [SerializeField] float fadeSeconds = 0.4f;

    ErisApple other;
    bool overHuman = true;
    ViewFollower marked;
    float alpha;

    public static void Ensure()
    {
        if (instance != null)
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("ErisApple: no prefab at Resources/" + PrefabPath);
            return;
        }
        instance = Instantiate(prefab).GetComponent<ErisApple>();
        instance.other = Instantiate(prefab).GetComponent<ErisApple>();
        instance.other.overHuman = false;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void LateUpdate()
    {
        bool fighting = HubrisHud.InCombat() && View.Instance != null;
        if (!fighting)
            marked = null;
        else if (ZeusStormMarker.PlayersTurnSettled())
            marked = Target();
        // Otherwise it holds still: on the enemy's turn the model runs ahead of what's on screen.

        bool show = marked != null && marked.isActiveAndEnabled;
        if (show)
        {
            Vector3 place = marked.transform.position + offset + Vector3.up * (bob * Mathf.Sin(Time.time * 2.2f));
            transform.position = alpha <= 0f ? place : Vector3.Lerp(transform.position, place, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (Camera.main != null)
                transform.rotation = Camera.main.transform.rotation;
        }
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
        apple.color = new Color(1f, 1f, 1f, alpha);
        apple.enabled = alpha > 0f;
    }

    ViewFollower Target()
    {
        GameState state = Controller.Instance.CanonGameState;
        Player owner = overHuman ? state.AI : state.Human;
        if (!owner.BattleRow.Followers.Exists(f => f is Eris))
            return null;
        Follower provoked = Discord.Provoked(owner.GetOtherPlayer());
        return provoked != null && View.Instance.TryGetViewFollower(provoked, out ViewFollower view) ? view : null;
    }
}
