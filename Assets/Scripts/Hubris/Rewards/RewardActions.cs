using System;
using System.Collections.Generic;
using UnityEngine;

// Actions and the two cards the god-fight rewards need (Docs/Design/HubrisContent.md §5, §6).

/// <summary>
/// The Boulder (Sisyphus's anathema, T1): never in a deck blueprint; the anathema shuffles it into the deck each fight.
/// Casting it puts it back on top of the deck, and so does discarding it (the anathema watches discards).
/// </summary>
public class TheBoulder : Spell, IPlaceholderArt, IHubrisContent
{
    public string PlaceholderArt => "ThrowStone";

    public TheBoulder()
    {
        Costs = HubrisContent.GoldCost(2);
        OverrideName = "The Boulder";
        Text = "Put this on top of your deck\nWhen you discard it, it goes on top of your deck too";
        HasTargets = true;
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new PutCardOnDeckAction(this, PutCardOnDeckAction.Top));
    }
}

/// <summary>
/// Puts a card into its owner's deck: on top (<see cref="Top"/>, the next card drawn) or at a random place
/// (<see cref="Anywhere"/>, picked when it runs). Takes it out of the hand or the discard pile first if it's there.
/// </summary>
public class PutCardOnDeckAction : GameAction
{
    public const int Top = 0;
    public const int Anywhere = -1;

    Card card;
    readonly int place;

    public PutCardOnDeckAction(Card card, int place)
    {
        this.card = card;
        this.place = place;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        PutCardOnDeckAction copy = (PutCardOnDeckAction)MemberwiseClone();
        copy.card = newOwner.GameState.GetTargetByID<Card>(card.GetID()) ?? card.DeepCopy(newOwner);
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        Player owner = card.Owner;
        owner.Hand.Remove(card);
        owner.Graveyard.Remove(card);
        owner.Deck.Remove(card);

        int index = place == Anywhere ? owner.GameState.RNG.Next(0, owner.Deck.Count + 1) : Mathf.Clamp(place, 0, owner.Deck.Count);
        owner.Deck.Insert(index, card);
        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction>();

    public override void LogAction() => Debug.LogWarning("PutCardOnDeckAction: " + card.GetName() + (place == Top ? " on top" : " somewhere"));
}

/// <summary>Ixion's Wheel (T3): a follower moves to the right end of its row.</summary>
public class WheelTurnAction : GameAction
{
    Follower follower;

    public WheelTurnAction(Follower follower)
    {
        this.follower = follower;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        WheelTurnAction copy = (WheelTurnAction)MemberwiseClone();
        copy.follower = newOwner.GameState.GetTargetByID<Follower>(follower.GetID());
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        BattleRow row = follower?.Owner?.BattleRow;
        bool moved = row != null && row.Followers.Contains(follower) && row.Followers.Count > 1;
        if (moved)
        {
            row.RemoveFollower(follower);
            row.AddFollower(follower);
        }
        base.Execute(simulated, moved);
    }

    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction> { new WheelTurnAnimation(this, follower) };

    public override void LogAction() => Debug.LogWarning("WheelTurnAction: " + follower.GetName() + " to the right end");
}

/// <summary>The view follows: the follower's card slides to the right end of its row (the row lays itself out).</summary>
public class WheelTurnAnimation : AnimationAction
{
    readonly Follower follower;
    const float Duration = 0.45f;

    public WheelTurnAnimation(GameAction gameAction, Follower follower) : base(gameAction)
    {
        this.follower = follower;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        if (View.Instance.TryGetViewCard(follower, out ViewCard viewCard) && viewCard is ViewFollower viewFollower)
        {
            ViewBattleRow row = follower.Owner.IsHuman ? View.Instance.Player1.BattleRow : View.Instance.Player2.BattleRow;
            row.TryRemoveFollower(viewFollower);
            row.AddFollower(viewFollower, row.Followers.Count);
        }
        Sequence wait = new Sequence();
        wait.Add(new Tween(_ => { }, 0, 1, Duration));
        wait.Add(new SequenceAction(CallCallback));
        wait.Start();
    }

    protected override void Log() => Debug.LogWarning("WheelTurnAnimation: " + follower.GetName());
}

/// <summary>What Midas's anathema (T16) leaves in your hand. Never in a deck blueprint: the fight's deck forgets it.</summary>
public class TouchedGold : BuiltSpell
{
    public TouchedGold() : base("Touched by Midas", 0, "Gain 1 Gold", "PriceOfWealth") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new CreateOfferingAction(Owner, OfferingType.Gold, 1, Owner.ITargetID, Owner.ITargetID));
    }
}

/// <summary>The Golden Touch: a card in hand is replaced, in its place, by a <see cref="TouchedGold"/>. The card is gone for this fight.</summary>
public class TurnToGoldAction : GameAction
{
    Card card;
    TouchedGold gold;

    public TurnToGoldAction(Card card)
    {
        this.card = card;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        TurnToGoldAction copy = (TurnToGoldAction)MemberwiseClone();
        copy.card = newOwner.GameState.GetTargetByID<Card>(card.GetID());
        copy.gold = null;
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        Player owner = card?.Owner;
        int index = owner != null ? owner.Hand.IndexOf(card) : -1;
        if (index >= 0)
        {
            gold = new TouchedGold();
            gold.Init(owner);
            owner.Hand[index] = gold;
        }
        base.Execute(simulated, index >= 0);
    }

    // The card leaves as a discard does and the gold one arrives as an added card does.
    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction>
    {
        new MoveCardAnimation(this, card, card.Owner, GameZone.Hand, card.Owner, GameZone.Discard, 0.25f),
        new MoveCardAnimation(this, gold, gold.Owner, GameZone.BattleRow, gold.Owner, GameZone.Hand, 0.25f),
    };

    public override void LogAction() => Debug.LogWarning("TurnToGoldAction: " + card.GetName());
}
