using System.Collections.Generic;
using UnityEngine;

// The Hubris system's game actions (see HubrisRules and Docs/Hubris.md). The Ire itself is state in
// HubrisRules; these only exist in the real game, never in an AI simulation (the human makes Hecatombs, and the
// arrival runs between the human's turn and the god's).

/// <summary>HECATOMB: the line is crossed. Changes nothing (HubrisRules already holds the Ire); its animation is the moment.</summary>
public class HecatombCrossAction : GameAction
{
    readonly string fedGod;
    readonly string rival;

    public HecatombCrossAction(string fedGod, string rival)
    {
        this.fedGod = fedGod;
        this.rival = rival;
    }

    public override GameAction DeepCopy(Player newOwner) => (HecatombCrossAction)MemberwiseClone();

    public override List<AnimationAction> GetAnimationActions()
    {
        return new List<AnimationAction> { new HecatombMomentAnimation(this, fedGod, rival) };
    }

    public override void LogAction() => Debug.LogWarning("HecatombCrossAction: " + fedGod + " fed, " + rival + " comes");
}

/// <summary>The rival comes down on the enemy: its portrait burns and the god's name is called. Changes nothing itself.</summary>
public class GodStrikesAction : GameAction
{
    Player enemy;
    readonly string god;

    public GodStrikesAction(Player enemy, string god)
    {
        this.enemy = enemy;
        this.god = god;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        GodStrikesAction copy = (GodStrikesAction)MemberwiseClone();
        copy.enemy = newOwner.GameState.GetTargetByID<Player>(enemy.GetID());
        return copy;
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        return new List<AnimationAction> { new GodStrikeAnimation(this, enemy, god) };
    }

    public override void LogAction() => Debug.LogWarning("GodStrikesAction: " + god + " strikes the enemy");
}

/// <summary>
/// The god sweeps the enemy's row off the board, all at once. The followers don't die: no On Death effects, death
/// triggers, death counts or Bone (so the god's sweep can't set off the old enemy's death effects). Like Aphrodite's
/// elopement, each leaves through GameState.FollowerLeaves so auras re-target.
/// </summary>
public class GodSweepAction : GameAction
{
    List<Follower> followers;
    const float SweepHandOverSeconds = 1.3f;

    public GodSweepAction(List<Follower> followers)
    {
        this.followers = new List<Follower>(followers);
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        GodSweepAction copy = (GodSweepAction)MemberwiseClone();
        copy.followers = new List<Follower>();
        foreach (Follower follower in followers)
        {
            Follower mapped = newOwner.GameState.GetTargetByID<Follower>(follower.GetID());
            if (mapped != null)
                copy.followers.Add(mapped);
        }
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        var swept = new List<Follower>();
        foreach (Follower follower in followers)
        {
            if (follower == null || !follower.Alive || follower.Owner == null)
                continue;
            Player owner = follower.Owner;
            GameState state = owner.GameState;
            follower.Alive = false;
            owner.BattleRow.RemoveFollower(follower);
            state.TargetsByID.Remove(follower.ID);
            follower.RemoveEffects();
            state.FireFollowerLeaves(follower);
            swept.Add(follower);
        }
        followers = swept;
        base.Execute(simulated, swept.Count > 0);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        // The cards are crushed well before their dust settles: the god comes over the settling dust.
        var deaths = new List<AnimationAction>();
        foreach (Follower follower in followers)
            deaths.Add(new FollowerDeathAnimation(this, follower));
        return new List<AnimationAction> { new TogetherAnimation(this, deaths, SweepHandOverSeconds) };
    }

    public override void LogAction() => Debug.LogWarning("GodSweepAction: " + followers.Count + " followers swept away");
}

/// <summary>
/// The god takes the enemy's place: the enemy player is re-dressed as the god (HubrisGods.Dress: health, deck,
/// rituals; the old hand and lasting effects go), the god's followers enter, it draws its hand, and the human's turn
/// finally ends (a fresh EndTurnAction, queued last), so the god's turn comes next.
/// </summary>
public class GodArrivesAction : GameAction
{
    Player enemy;
    Player human;
    readonly string god;
    readonly int crossingsBefore;
    List<Card> removedHand = new List<Card>();

    public GodArrivesAction(Player enemy, Player human, string god, int crossingsBefore)
    {
        this.enemy = enemy;
        this.human = human;
        this.god = god;
        this.crossingsBefore = crossingsBefore;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        GodArrivesAction copy = (GodArrivesAction)MemberwiseClone();
        copy.enemy = newOwner.GameState.GetTargetByID<Player>(enemy.GetID());
        copy.human = newOwner.GameState.GetTargetByID<Player>(human.GetID());
        copy.removedHand = new List<Card>();
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        HubrisGods.Dress(enemy, god, crossingsBefore, out List<Follower> entering, out removedHand);
        HubrisRules.OnArrivalDone(god);

        // This action's animation (the new face, altars and health) goes in the queue before what follows.
        base.Execute(simulated);

        GameState state = enemy.GameState;
        for (int i = 0; i < entering.Count; i++)
        {
            Follower follower = entering[i];
            follower.Init(enemy);
            state.ActionHandler.AddAction(new SummonFollowerAction(follower, i, false));
            follower.PlayedThisTurn = false;
        }

        // A god with an opening hand (Zeus: one Lightning) comes down holding it instead of drawing.
        List<Card> openingHand = HubrisGods.OpeningHand(god, crossingsBefore);
        if (openingHand.Count == 0)
            enemy.DrawHand();
        foreach (Card card in openingHand)
        {
            card.Init(enemy);
            state.ActionHandler.AddAction(new AddCardCopyToHandAction(card));
        }
        state.ActionHandler.AddAction(new EndTurnAction(human));
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        var animations = new List<AnimationAction>();
        if (removedHand.Count > 0)
        {
            // The old enemy's hand goes all at once, as the god's name comes in.
            var discards = new List<AnimationAction>();
            foreach (Card card in removedHand)
                discards.Add(new RemoveCardAnimation(this, card));
            animations.Add(new TogetherAnimation(this, discards, 0.1f));
        }
        animations.Add(new GodArrivalAnimation(this, enemy, god));
        return animations;
    }

    public override void LogAction() => Debug.LogWarning("GodArrivesAction: " + god + " takes the enemy's place");
}
