using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndTurnAction : GameAction
{
    Player owner;

    public EndTurnAction(Player owner)
    {
        this.owner = owner;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        EndTurnAction copy = (EndTurnAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());

        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        // A Hecatomb's god comes down as the player's turn ends (prototype, HubrisRules): its arrival is queued with
        // a fresh EndTurnAction after it, and this one stops here.
        if (!simulated && owner.Health > 0 && HubrisRules.TryQueueArrival(owner, simulated))
            return;
        // The Throne has fallen: the Unseen takes its place the same way, whoever's turn it is.
        if (BossPhases.TryQueueArrival(owner, simulated))
            return;

        // Check if either player has died
        if (Controller.Instance.CheckForPlayerDeath())
        {
            base.Execute(simulated);
            return;
        }


        owner.GameState.EndTurn();

        if (!simulated)
        {
            Controller.Instance.PlayHistoryHandler.ProgressPlayHistory();
        }

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>()
        {
            new ShowBannerAnimation(this, !owner.IsHuman)
        };
        return animationActions;
    }

    public override void LogAction()
    {
        Debug.LogWarning("EndTurnAction: " + owner.Name + " ends their turn");
    }
}
