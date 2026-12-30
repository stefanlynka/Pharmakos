using System.Collections.Generic;
using UnityEngine;

/// <summary>A player's Gold for the turn (GoldPerTurn, up to MaxGold), gained as their turn starts.</summary>
public class GainTurnGoldAction : GameAction
{
    Player owner;
    int gained;

    public GainTurnGoldAction(Player owner)
    {
        this.owner = owner;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        GainTurnGoldAction copy = (GainTurnGoldAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        gained = owner.RoomFor(OfferingType.Gold, owner.GoldPerTurn);
        owner.ChangeOffering(OfferingType.Gold, gained);

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>();
        if (gained > 0) animationActions.Add(new GainGoldAnimation(this, owner, gained, true));
        return animationActions;
    }

    public override void LogAction()
    {
        Debug.LogWarning("GainTurnGoldAction: " + owner.Name + " gains " + gained + " Gold");
    }
}
