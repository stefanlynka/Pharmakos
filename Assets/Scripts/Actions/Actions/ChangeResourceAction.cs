using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeResourceAction : GameAction
{
    Player owner;
    OfferingType offeringType;
    int amount = 0;
    int made; // Amount after doubling (Dionysus Major) and the Gold limit

    public OfferingType OfferingType => offeringType;
    public int Amount => amount;

    public ChangeResourceAction(Player owner, OfferingType offeringType, int amount)
    {
        this.owner = owner;
        this.offeringType = offeringType;
        this.amount = amount;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        ChangeResourceAction copy = (ChangeResourceAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());

        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        made = owner.Collects(offeringType) ? owner.RoomFor(offeringType, owner.MultipliedOffering(offeringType, amount)) : 0;
        owner.ChangeOffering(offeringType, made);

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>();
        if (offeringType == OfferingType.Gold && made > 0)
            animationActions.Add(new GainGoldAnimation(this, owner, made));
        return animationActions;
    }
}
