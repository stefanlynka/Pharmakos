using System;
using System.Collections.Generic;
using UnityEngine;

// Built Hubris trinkets: the favours, blessings and anathemas a god fight gives (Docs/Design/HubrisContent.md §3-§6).
// Each keeps its draft's class name (saves store trinkets by class name) and pairs with an effect deriving from
// HubrisRewardEffect. The god fight's reward flow is GodRewards.

/// <summary>
/// A built favour, blessing or anathema: the draft's name, text, source and borrowed icon (the Library groups it like
/// the drafts), with a real effect. Hubris content, so the Library lists it only where Hubris can be on.
/// </summary>
public abstract class HubrisTrinket<T> : Trinket<T>, IHubrisTrinket where T : HubrisRewardEffect
{
    public DraftTrinketKind Kind { get; }
    public string SortKey { get; }
    /// <summary>The god (favours, blessings) or sinner (anathemas) it comes from.</summary>
    public string Source { get; }
    /// <summary>The rule alone, without the name (the reward screen's summary and the buff popup show the full description).</summary>
    public string Text { get; }
    readonly string iconPath;

    protected HubrisTrinket(DraftTrinketKind kind, string sortKey, string source, string name, string text, string iconPath)
    {
        Kind = kind;
        SortKey = sortKey;
        Source = source;
        Text = text;
        this.iconPath = iconPath;
        Name = name;
        // Favours stack with themselves; a blessing or anathema is had once.
        RepeatTrinket = kind == DraftTrinketKind.Favour;
        AvailableAsStartingTrinket = false;
        Description = "<b>" + name + "</b>" + (source != null ? " <i>(" + source + ")</i>" : "") + "\n" + text;
    }

    public override void ApplyEffect(Player owner, bool revealWithAnimation)
    {
        // Trinket<T>.ApplyEffect, with the effect's name and icon set before the apply action runs: the board's buff
        // icon is read when that action executes, so setting them afterwards left the last trinket applied blank.
        Owner = owner;
        T effect = (T)Activator.CreateInstance(typeof(T), owner);
        effect.SetInfo(Description, IconPath);
        MyEffect = effect;
        Owner.GameState.ActionHandler.AddAction(new ApplyTrinketAction(this, owner, revealWithAnimation));

        // Called once per fight on the live state (Player.ApplyTrinketBuffs): the fight-start parts happen here, not in
        // Apply, which deep copies call again.
        effect.OnFightStart();
        effect.AddFirstTurnHook();
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        data.Icon = Resources.Load<Sprite>(IconPath);
        return data;
    }

    /// <summary>Its own icon if it has one, else the borrowed one.</summary>
    string IconPath
    {
        get
        {
            string own = DraftIcons.OwnTrinket + GetType().Name;
            return Resources.Load<Sprite>(own) != null ? own : iconPath;
        }
    }
}

/// <summary>
/// The effect behind a built Hubris trinket. Override <see cref="Subscribe"/> / <see cref="Unsubscribe"/> for game
/// events, <see cref="StartOfTurn"/> (set <see cref="HasStartOfTurn"/>) for the start of the owner's turn,
/// <see cref="OnFightStart"/> / <see cref="OnFirstTurn"/> for once a fight. State that must survive into the AI's copies
/// goes in plain fields (MemberwiseClone copies them); followers are kept by ID.
/// </summary>
public abstract class HubrisRewardEffect : TrinketPlayerEffect
{
    string description;
    string iconPath;
    DelayedGameAction startHook;

    protected HubrisRewardEffect(Player owner)
    {
        Owner = owner;
        TargetPlayer = owner;
    }

    public void SetInfo(string description, string iconPath)
    {
        this.description = description;
        this.iconPath = iconPath;
    }

    protected GameState State => Owner.GameState;
    protected virtual bool HasStartOfTurn => false;

    public sealed override void Apply()
    {
        if (HasStartOfTurn)
        {
            startHook = new DelayedGameAction(new HubrisTurnHookAction(this, HubrisTurnHookAction.Hook.StartOfTurn), false);
            Owner.StartOfTurnActions.Add(startHook);
        }
        OnApply();
        Subscribe();
    }

    public sealed override void Unapply()
    {
        if (startHook != null)
            Owner.StartOfTurnActions.Remove(startHook);
        startHook = null;
        Unsubscribe();
        OnUnapply();
    }

    /// <summary>Lasting changes to the owner (counters such as Player.OfferingBonus), undone in <see cref="OnUnapply"/>.</summary>
    protected virtual void OnApply() { }
    protected virtual void OnUnapply() { }
    protected virtual void Subscribe() { }
    protected virtual void Unsubscribe() { }

    /// <summary>The start of the owner's turn (their first turn of the fight included).</summary>
    public virtual void StartOfTurn(bool simulated) { }

    /// <summary>Live state only, as the trinket is applied at fight start (before the hands are drawn).</summary>
    public virtual void OnFightStart() { }

    /// <summary>Live state only, at the start of the owner's first turn (after the hands and starting rows).</summary>
    public virtual void OnFirstTurn() { }

    public void AddFirstTurnHook()
    {
        Owner.StartOfTurnActions.Add(new DelayedGameAction(new HubrisTurnHookAction(this, HubrisTurnHookAction.Hook.FirstTurn), true, 1));
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        HubrisRewardEffect copy = (HubrisRewardEffect)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        copy.startHook = null; // the copy's Apply adds its own
        return copy;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (!string.IsNullOrEmpty(iconPath))
            data.Icon = Resources.Load<Sprite>(iconPath);
        return data;
    }

    protected override string GetDescription() => description ?? GetType().Name;

    // ------------------------------------------------------------------------------------------ helpers ---

    /// <summary>Queues an action as this effect's (its icon flares when it animates).</summary>
    protected void Queue(GameAction action, bool frontOfQueue = false)
    {
        action.SourceEffect = this;
        State.ActionHandler.AddAction(action, true, frontOfQueue);
    }

    /// <summary>Makes an offering for the owner, flying from their portrait (Crop, Bone, Blood, Scroll), or adds Gold.</summary>
    protected void Gain(OfferingType type, int amount)
    {
        if (amount <= 0)
            return;
        if (type == OfferingType.Gold)
            Queue(new ChangeResourceAction(Owner, OfferingType.Gold, amount));
        else
            Queue(new CreateOfferingAction(Owner, type, amount, Owner.ITargetID, Owner.ITargetID));
    }

    /// <summary>Adds a new card to the owner's hand.</summary>
    protected void AddToHand(Card card)
    {
        card.Init(Owner);
        Queue(new AddCardCopyToHandAction(card));
    }

    /// <summary>Summons a new follower at the right end of the owner's row (nothing happens if it's full).</summary>
    protected void Summon(Follower follower, bool createCrops = true)
    {
        follower.Init(Owner);
        Queue(new SummonFollowerAction(follower, -1, createCrops));
    }

    /// <summary>The opponent or one of their followers, at random (the game's "random enemy").</summary>
    protected ITarget RandomEnemy()
    {
        Player enemy = Owner.GetOtherPlayer();
        List<ITarget> targets = new List<ITarget> { enemy };
        foreach (Follower follower in enemy.BattleRow.Followers)
            if (follower.CurrentHealth > 0)
                targets.Add(follower);
        return targets[State.RNG.Next(0, targets.Count)];
    }

    /// <summary>The player behind a source of damage or healing (a follower's, a card's or a ritual's owner, or the player).</summary>
    protected static Player OwnerOf(ITarget source)
    {
        switch (source)
        {
            case Player player: return player;
            case Card card: return card.Owner;
            case Ritual ritual: return ritual.Owner;
            default: return null;
        }
    }

    /// <summary>A follower of the owner's still in the row, by ID, or null.</summary>
    protected Follower OwnFollower(int id)
    {
        if (id < 0)
            return null;
        foreach (Follower follower in Owner.BattleRow.Followers)
            if (follower.GetID() == id)
                return follower;
        return null;
    }
}

/// <summary>
/// Calls a Hubris reward effect at the start of its owner's turn (or once, at their first). Kept in the owner's
/// StartOfTurnActions; it is not deep copied (returns null), because a copied effect's Apply adds its own.
/// </summary>
public class HubrisTurnHookAction : GameAction
{
    public enum Hook { StartOfTurn, FirstTurn }

    readonly HubrisRewardEffect effect;
    readonly Hook hook;

    public HubrisTurnHookAction(HubrisRewardEffect effect, Hook hook)
    {
        this.effect = effect;
        this.hook = hook;
    }

    public override GameAction DeepCopy(Player newOwner) => null;

    /// <summary>"One more time" repeats a start-of-turn effect, not the start of the fight.</summary>
    public override bool CanRepeat => hook == Hook.StartOfTurn;

    public override void Execute(bool simulated = false, bool successful = true)
    {
        if (hook == Hook.StartOfTurn)
            effect.StartOfTurn(simulated);
        else if (!simulated)
            effect.OnFirstTurn();
        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction>();
}
