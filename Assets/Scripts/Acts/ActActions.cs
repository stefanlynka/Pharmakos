using System;
using System.Collections.Generic;
using UnityEngine;

// Game actions the act content adds (ActCards.cs, BossRules.cs). All of them run in the AI's simulation.

/// <summary>
/// A follower becomes a different one, in place (Circe). It doesn't die: no On Death effects, death triggers or Bone,
/// and the new one makes no Crop. Leaves the row the way the god's sweep does (GodSweepAction), so auras re-target.
/// </summary>
public class TransformFollowerAction : GameAction
{
    Follower follower;
    readonly Type into;
    bool changed;

    public TransformFollowerAction(Follower follower, Type into)
    {
        this.follower = follower;
        this.into = into;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        TransformFollowerAction copy = (TransformFollowerAction)MemberwiseClone();
        copy.follower = follower != null ? newOwner.GameState.GetTargetByID<Follower>(follower.GetID()) : null;
        return copy;
    }

    public override void AddPlayHistoryResults(TriggeredEffectPlayHistory record) => record.AddResult(follower);

    public override void Execute(bool simulated = false, bool successful = true)
    {
        changed = follower != null && follower.Alive && follower.Owner != null && follower.GetType() != into;
        if (changed)
        {
            Player owner = follower.Owner;
            GameState state = owner.GameState;
            int index = owner.BattleRow.GetIndexOfFollower(follower);

            follower.Alive = false;
            owner.BattleRow.RemoveFollower(follower);
            state.TargetsByID.Remove(follower.ID);
            follower.RemoveEffects();
            state.FireFollowerLeaves(follower);

            Follower replacement = (Follower)Activator.CreateInstance(into);
            replacement.Init(owner);
            state.ActionHandler.AddAction(new SummonFollowerAction(replacement, index, false), true, true);
        }
        base.Execute(simulated, successful && changed);
    }

    public override List<AnimationAction> GetAnimationActions() =>
        changed ? new List<AnimationAction> { new FollowerDeathAnimation(this, follower) } : new List<AnimationAction>();

    public override void LogAction() => Debug.LogWarning("TransformFollowerAction: " + follower?.GetName() + " into " + into.Name);
}

/// <summary>Hypnos: the player's follower with the most Attack that isn't already Immobile is Immobile until its owner's turn ends.</summary>
public class PutToSleepAction : GameAction
{
    Player player;
    Follower sleeper;

    public PutToSleepAction(Player player)
    {
        this.player = player;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        PutToSleepAction copy = (PutToSleepAction)MemberwiseClone();
        copy.player = newOwner.GameState.GetTargetByID<Player>(player.GetID());
        copy.sleeper = null;
        return copy;
    }

    public override void AddPlayHistoryResults(TriggeredEffectPlayHistory record) => record.AddResult(sleeper);

    public override void Execute(bool simulated = false, bool successful = true)
    {
        sleeper = null;
        foreach (Follower follower in player.BattleRow.Followers)
        {
            if (!follower.Alive || follower.CurrentHealth <= 0 || follower.HasStaticEffect(StaticEffect.Immobile)) continue;
            if (sleeper == null || follower.GetCurrentAttack() >= sleeper.GetCurrentAttack()) sleeper = follower;
        }
        if (sleeper != null)
        {
            player.GameState.ActionHandler.AddAction(new GiveFollowerStaticEffectAction(sleeper, StaticEffect.Immobile));
            player.EndOfTurnActions.Add(new DelayedGameAction(new RemoveFollowerStaticEffectAction(sleeper, StaticEffect.Immobile)));
        }
        base.Execute(simulated, successful && sleeper != null);
    }

    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction>();

    public override void LogAction() => Debug.LogWarning("PutToSleepAction: " + sleeper?.GetName());
}
