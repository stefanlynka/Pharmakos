using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class CreateOfferingAction : GameAction
{
    public Player Owner;
    public OfferingType Offering;
    public int Amount;
    public int SourceID;
    public int DestinationID;
    public bool Animate;
    int made; // Amount after doubling (Dionysus Major) and the Gold limit, for the tokens

    public CreateOfferingAction(Player owner, OfferingType offering, int amount, int sourceID, int destinationID, bool animate = true)
    {
        Owner = owner;
        Offering = offering;
        Amount = amount;
        SourceID = sourceID;
        DestinationID = destinationID;
        Animate = animate;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        CreateOfferingAction copy = (CreateOfferingAction)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.Offering = Offering;
        copy.Amount = Amount;
        copy.SourceID = SourceID;
        copy.DestinationID = DestinationID;
        copy.Animate = Animate;

        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        if (Owner != null)
        {
            made = Owner.Collects(Offering) ? Owner.RoomFor(Offering, Owner.MultipliedOffering(Offering, Amount)) : 0;
            Owner.ChangeOffering(Offering, made);
        }

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>(){};
        if (Animate && made > 0) animationActions.Add(new CreateOfferingAnimation(this, Owner, Offering, made, SourceID, DestinationID));

        return animationActions;
    }
    public override void LogAction()
    {
        Debug.LogWarning("CreateOfferingAction: Create " + Amount + " " + Offering.ToString());
    }
}
