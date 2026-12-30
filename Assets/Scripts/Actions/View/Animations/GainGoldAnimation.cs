using System;
using UnityEngine;

/// <summary>
/// Gold that arrives at once, without tokens flying in (a turn's Gold, a trinket's): the counter goes up and a "+X"
/// floats off it. Takes no time, so it never holds the queue. The counter leaves the Gold out until this plays.
/// </summary>
public class GainGoldAnimation : AnimationAction
{
    public readonly Player Owner;
    public readonly int Amount;
    /// <summary>A turn's Gold: the turn banner shows it as it appears (ShowBannerAnimation) instead of after.</summary>
    public readonly bool ForTurn;

    bool shown;

    public GainGoldAnimation(GameAction gameAction, Player owner, int amount, bool forTurn = false) : base(gameAction)
    {
        Stackable = true;
        Owner = owner;
        Amount = amount;
        ForTurn = forTurn;
        Hold();
    }

    ViewResources Resources
    {
        get
        {
            ViewPlayer viewPlayer = View.Instance != null ? View.Instance.GetViewPlayer(Owner) : null;
            return viewPlayer != null ? viewPlayer.ViewResources : null;
        }
    }

    /// <summary>Keeps this Gold out of the counter until it's shown (again after the counters were synced to the totals).</summary>
    public void Hold()
    {
        if (!shown && Resources != null)
            Resources.QueuePendingCollect(OfferingType.Gold, Amount);
    }

    public void Show()
    {
        if (shown)
            return;
        shown = true;
        if (Resources != null)
            Resources.RevealGold(Amount);
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        Show();
        CallCallback();
    }

    protected override void Log()
    {
        Debug.LogWarning("GainGoldAnimation: " + Amount + " Gold");
    }
}
