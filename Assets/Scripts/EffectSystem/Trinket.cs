using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Trinket
{
    /// <summary>Picked as a boss's reward, so the Styx leaves it with the player (BossBoons.CrossesStyx). Saved; a copy starts without it.</summary>
    public bool GivenByBoss;

    public string Name;
    public string Description;
    public Player Owner;
    public StaticPlayerEffect MyEffect;

    public bool RepeatTrinket = true;
    public bool AvailableAsStartingTrinket = true;
    public OfferingType RelevantOffering = OfferingType.None;

    /// <summary>Does nothing for someone who has no rituals (enemies).</summary>
    public virtual bool NeedsRituals => RelevantOffering != OfferingType.None;

    public abstract void ApplyEffect(Player owner);

    // revealWithAnimation keeps the icon hidden until the granting play's animation shows it.
    public virtual void ApplyEffect(Player owner, bool revealWithAnimation)
    {
        ApplyEffect(owner);
    }

    public virtual PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData descriptionData = new PlayerEffectDescriptionData();
        string iconName = GetType().Name.TrimEnd("Trinket");
        descriptionData.Icon = Resources.Load<Sprite>($"Images/Icons/Trinkets/{iconName}");
        if (descriptionData.Icon == null) // a ritual's effect as a trinket (AresMajorTrinket)
            descriptionData.Icon = Resources.Load<Sprite>($"Images/Icons/Rituals/{iconName}");
        descriptionData.BuffIconHolder = Owner;
        descriptionData.Title = Name;
        descriptionData.Description = Description;
        return descriptionData;
    }

    /// <summary>The display name of the trinket an effect belongs to, or null if it isn't a trinket's.
    /// Trinket effects are named &lt;X&gt;TrinketEffectDef after their &lt;X&gt;Trinket, which holds the name.</summary>
    public static string NameOf(StaticPlayerEffect effect)
    {
        string typeName = effect.GetType().Name;
        const string suffix = "EffectDef";
        if (!(effect is TrinketPlayerEffect) || !typeName.EndsWith(suffix))
            return null;

        Type trinketType = effect.GetType().Assembly.GetType(typeName.Substring(0, typeName.Length - suffix.Length));
        if (trinketType == null || !typeof(Trinket).IsAssignableFrom(trinketType) || trinketType.IsAbstract)
            return null;

        try
        {
            return (Activator.CreateInstance(trinketType) as Trinket)?.Name;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public Trinket MakeBaseCopy()
    {
        // Get the type of the calling class
        Type callingType = this.GetType();

        // Create a new instance of the calling class
        return (Trinket)Activator.CreateInstance(callingType);
    }
}

public abstract class Trinket<T> : Trinket where T : StaticPlayerEffect
{
    public override void ApplyEffect(Player owner)
    {
        ApplyEffect(owner, false);
    }

    public override void ApplyEffect(Player owner, bool revealWithAnimation)
    {
        Owner = owner;

        // Create an instance of the StaticPlayerEffect using reflection
        MyEffect = (T)Activator.CreateInstance(typeof(T), owner);

        GameAction action = new ApplyTrinketAction(this, owner, revealWithAnimation);
        Owner.GameState.ActionHandler.AddAction(action);
    }
}
// ApplyTrinketAction