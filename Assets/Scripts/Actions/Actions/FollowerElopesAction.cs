using System.Collections.Generic;

/// <summary>
/// Aphrodite's Minor ritual: a follower runs away with its closest enemy. Both leave the board together; neither dies,
/// so no On Death effects, death triggers, death counts or Bone offering. Their rows close up and auras re-target
/// through GameState.FollowerLeaves.
/// </summary>
public class FollowerElopesAction : GameAction
{
    public Follower Follower;
    // The enemy it ran away with; set when the action executes
    public Follower Partner;

    public FollowerElopesAction(Follower follower)
    {
        Follower = follower;
    }

    public override void AddPlayHistoryResults(TriggeredEffectPlayHistory record)
    {
        record.AddResult(Follower);
        if (Partner != null)
            record.AddResult(Partner);
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        FollowerElopesAction copy = (FollowerElopesAction)MemberwiseClone();
        copy.Follower = newOwner.GameState.GetTargetByID<Follower>(Follower.GetID());
        copy.Partner = Partner != null ? newOwner.GameState.GetTargetByID<Follower>(Partner.GetID()) : null;

        return copy;
    }

    public override void Execute(bool simulated = false, bool success = true)
    {
        Follower target = Follower.Alive ? Follower.GetClosestEnemy() : null;

        if (target != null && target.Alive)
        {
            Partner = target;
            Leave(Follower);
            Leave(target);
            Follower.Owner.GameState.FireFollowerEloped(Follower, target);
        }

        base.Execute(simulated);
    }

    static void Leave(Follower follower)
    {
        Player owner = follower.Owner;
        GameState gameState = owner.GameState;

        follower.Alive = false;
        owner.BattleRow.RemoveFollower(follower);
        gameState.TargetsByID.Remove(follower.ID);
        // Its own auras go with it before the others re-target
        follower.RemoveEffects();
        gameState.FireFollowerLeaves(follower);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        if (Partner == null)
            return new List<AnimationAction>();

        return new List<AnimationAction>()
        {
            new FollowerElopeAnimation(this, Follower, Partner),
        };
    }

    public override void LogAction()
    {
        UnityEngine.Debug.LogWarning("FollowerElopesAction: " + Follower.GetName() + " runs away with "
            + (Partner != null ? Partner.GetName() : "nobody"));
    }
}
