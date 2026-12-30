using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class PlayerEffect
{
    public abstract PlayerEffect DeepCopy(Player newOwner);

    public abstract void Apply();
    public abstract void Unapply(); // Currently not used. PlayerEffects are remade when deep copied so no need for now.

    public abstract PlayerEffectDescriptionData GetDescriptionData();

    /// <summary>Anything in this effect that changes what it will do next (uses left this turn), for the AI's StateSignature.</summary>
    public virtual int StateKey => 0;
}

public abstract class StaticPlayerEffect : PlayerEffect
{
    public static event Action<StaticPlayerEffect> Triggered;
    /// <summary>
    /// MarkTriggered (no action of its own): the view queues the flare in the animation queue so it plays in turn
    /// with everything else (on the AI's turn every action resolves before its animations). Falls back to Triggered.
    /// </summary>
    public static event Action<StaticPlayerEffect> TriggeredWithoutAction;

    public Player Owner;
    public Player TargetPlayer;

    /// <summary>
    /// Call when the effect acts without an action of its own (e.g. changes an offering directly): flares its icon
    /// and adds it to the play history. Effects that act through actions set the action's SourceEffect instead.
    /// </summary>
    public void MarkTriggered()
    {
        if (Owner?.GameState == null || Owner.GameState.IsSimulated)
            return;

        PlayHistoryHandler history = PlayHistoryHandler.For(Owner.GameState);
        history?.AddTriggeredRecord(history.GetEffectRecord(this));

        if (TriggeredWithoutAction != null)
            TriggeredWithoutAction.Invoke(this);
        else
            Triggered?.Invoke(this);
    }

    /// <summary>Flares the icon only: an action with this SourceEffect is animating (its history is already recorded).</summary>
    public void FlareTriggered()
    {
        if (Owner?.GameState == null || Owner.GameState.IsSimulated)
            return;

        Triggered?.Invoke(this);
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData descriptionData = new PlayerEffectDescriptionData();
        string iconName = GetType().Name.TrimEnd("EffectDef");
        descriptionData.Icon = Resources.Load<Sprite>($"Images/Icons/Rituals/{iconName}");
        descriptionData.BuffIconHolder = TargetPlayer;
        descriptionData.Description = GetDescription();

        return descriptionData;
    }
    protected virtual string GetDescription()
    {
        return "No Desc Found";
    }

    /// <summary>The effect's "5x per turn" counter, if it has one.</summary>
    protected virtual PerTurnCap? TurnCap => null;

    /// <summary>The given description with the uses left this turn, for an icon shown in a fight.</summary>
    public string WithUsesLeft(string description) =>
        TurnCap.HasValue && TargetPlayer?.GameState != null && !string.IsNullOrEmpty(description)
            ? TurnCap.Value.CountedIn(description, TargetPlayer.GameState)
            : description;

    public StaticPlayerEffect MakeBaseCopy()
    {
        // Get the type of the calling class
        Type callingType = this.GetType();

        // Create a new instance of the calling class
        return (StaticPlayerEffect)Activator.CreateInstance(callingType);
    }
}
public abstract class TrinketPlayerEffect : StaticPlayerEffect
{
    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData descriptionData = new PlayerEffectDescriptionData();
        string iconName = GetType().Name.TrimEnd("TrinketEffectDef");
        descriptionData.Icon = Resources.Load<Sprite>($"Images/Icons/Trinkets/{iconName}");
        descriptionData.BuffIconHolder = TargetPlayer;
        descriptionData.Description = GetDescription();

        return descriptionData;
    }
}

public class PlayerEffectDescriptionData
{
    public Player BuffIconHolder; // Who has the buff icon appear next to them
    public string Title; // A trinket's name; null when there is none to show (the view then looks it up from the effect)
    public string Description;
    public Sprite Icon;
    public Card HoverCard;
}