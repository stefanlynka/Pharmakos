using UnityEngine;

/// <summary>
/// On the End Turn button: once a turn, when the player has nothing left to play, attack with or offer, the button
/// nudges (<see cref="ButtonFeedback.PlayNudge"/>). Only a hint: cards may still be worth discarding. The tutorial
/// points at the button itself, so it's off there.
/// </summary>
[RequireComponent(typeof(ButtonFeedback))]
public class EndTurnNudge : MonoBehaviour
{
    [Tooltip("Seconds the board has to sit idle with nothing left to do before the nudge.")]
    public float Delay = 1f;

    ButtonFeedback feedback;
    float idleTime;
    bool nudgedThisTurn;

    void Awake() => feedback = GetComponent<ButtonFeedback>();

    void OnEnable() => idleTime = 0f;

    void Update()
    {
        if (View.Instance == null || Controller.Instance == null || !View.Instance.IsInteractible)
        {
            nudgedThisTurn = false;
            idleTime = 0f;
            return;
        }
        if (nudgedThisTurn || Controller.Instance.GamePaused)
            return;

        if (!IsIdle() || HasAnythingToDo(Controller.Instance.Player1))
        {
            idleTime = 0f;
            return;
        }

        idleTime += Time.deltaTime;
        if (idleTime < Delay)
            return;
        nudgedThisTurn = true;
        feedback.PlayNudge();
    }

    static bool IsIdle()
    {
        SelectionHandler selection = View.Instance.SelectionHandler;
        return !Controller.Instance.IsTutorialRun
            && !AnimationHandler.IsAnimating
            && !InputGuard.IsBlocked
            && !HoverGate.WorldCovered
            && selection.HeldCard == null
            && !selection.IsSelectingTarget();
    }

    static bool HasAnythingToDo(Player player)
    {
        if (player == null || !player.IsMyTurn)
            return true;

        foreach (Card card in player.Hand)
            if (card.CanPlay())
                return true;
        foreach (Follower follower in player.BattleRow.Followers)
            if (follower.CanAttack() && follower.GetAttackTargets().Count > 0)
                return true;
        return IsUsable(player.MajorRitual) || IsUsable(player.MinorRitual);
    }

    static bool IsUsable(Ritual ritual) => ritual != null && ritual.CanPlay();
}
