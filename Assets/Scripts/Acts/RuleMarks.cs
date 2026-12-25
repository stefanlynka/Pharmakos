using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hangs a rule's icon over every Follower of the player's it would take at the end of this turn (IMarksFollowers: the
/// Serpent's bite, the Judges' scales, Poseidon's tide...). Reads the model, so like Zeus's clouds it only moves on the
/// player's turn once every animation has played. Prefab: Resources/Acts/RuleMark, one instance per mark on show.
/// </summary>
public class RuleMarks : MonoBehaviour
{
    const string PrefabPath = "Acts/RuleMark";
    static RuleMarks instance;

    GameObject prefab;
    readonly List<RuleMark> marks = new List<RuleMark>();
    readonly List<Follower> followers = new List<Follower>();
    readonly List<Follower> ofRule = new List<Follower>();
    readonly List<Sprite> sprites = new List<Sprite>();

    /// <summary>Called as a fight loads (Controller.LoadLevel).</summary>
    public static void Ensure()
    {
        if (instance != null) return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("RuleMarks: no prefab at Resources/" + PrefabPath);
            return;
        }
        instance = new GameObject("RuleMarks").AddComponent<RuleMarks>();
        instance.prefab = prefab;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void LateUpdate()
    {
        bool fighting = HubrisHud.InCombat() && View.Instance != null;
        if (fighting && !ZeusStormMarker.PlayersTurnSettled()) return; // the enemy's turn: what was marked stays marked

        followers.Clear();
        sprites.Clear();
        if (fighting)
        {
            foreach (PlayerEffect effect in Controller.Instance.CanonGameState.AI.PlayerEffects)
            {
                if (!(effect is IMarksFollowers rule)) continue;
                ofRule.Clear();
                rule.Marked(ofRule);
                foreach (Follower follower in ofRule)
                {
                    followers.Add(follower);
                    sprites.Add(rule.MarkSprite);
                }
            }
        }

        for (int i = 0; i < Mathf.Max(followers.Count, marks.Count); i++)
        {
            if (i == marks.Count) marks.Add(Instantiate(prefab, transform).GetComponent<RuleMark>());
            ViewFollower view = null;
            if (i < followers.Count) View.Instance.TryGetViewFollower(followers[i], out view);
            marks[i].Mark(view, view != null ? sprites[i] : null);
        }
    }
}
