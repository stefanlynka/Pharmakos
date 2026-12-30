using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps an owl (<see cref="ProtectedMark"/>) on every Protected follower, both sides. Reads the model, so like
/// <see cref="RuleMarks"/> it only changes on the player's turn once every animation has played: through the enemy's
/// turn the owls stay, then go as the protection ends. A follower that leaves the board takes its owl with it.
/// </summary>
public class ProtectedMarks : MonoBehaviour
{
    const string PrefabPath = "Hubris/ProtectedMark";
    static ProtectedMarks instance;

    GameObject prefab;
    readonly List<ProtectedMark> marks = new List<ProtectedMark>();

    /// <summary>Called as a fight loads (Controller.LoadLevel).</summary>
    public static void Ensure()
    {
        if (instance != null) return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("ProtectedMarks: no prefab at Resources/" + PrefabPath);
            return;
        }
        instance = new GameObject("ProtectedMarks").AddComponent<ProtectedMarks>();
        instance.prefab = prefab;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void LateUpdate()
    {
        bool fighting = HubrisHud.InCombat() && View.Instance != null;
        if (fighting && !ZeusStormMarker.PlayersTurnSettled()) return;

        foreach (ProtectedMark mark in marks)
            mark.Hide();
        if (!fighting) return;

        GameState state = Controller.Instance.CanonGameState;
        MarkRow(state.Human);
        MarkRow(state.AI);
    }

    void MarkRow(Player player)
    {
        foreach (Follower follower in player.BattleRow.Followers)
        {
            if (!follower.HasStaticEffect(StaticEffect.Protected) || !View.Instance.TryGetViewFollower(follower, out ViewFollower view))
                continue;
            ProtectedMark mark = marks.Find(m => m.IsOn(follower)) ?? marks.Find(m => m.Free);
            if (mark == null)
            {
                mark = Instantiate(prefab, transform).GetComponent<ProtectedMark>();
                marks.Add(mark);
            }
            mark.Show(view);
        }
    }
}
