using System;
using UnityEngine;

/// <summary>
/// The base of a god's rule and of the lasting effect its Twist of Fate grants (Docs/Design/GodFights.md): model code
/// from <see cref="HubrisRewardEffect"/> (events, start-of-turn hook, safe deep copies), with its own icon
/// (Images/Icons/Trinkets/{Name}) once it has one and a borrowed one until then. The rule goes on the god in
/// HubrisGods.Dress. Zeus's (ZeusTallestTree.cs) is older and stands alone.
/// </summary>
public abstract class GodEffect : HubrisRewardEffect
{
    protected GodEffect(Player owner) : base(owner) { }

    /// <summary>Its own icon's file name in Images/Icons/Trinkets.</summary>
    protected abstract string IconName { get; }
    /// <summary>The icon it borrows until then (Resources path).</summary>
    protected abstract string BorrowedIcon { get; }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        data.Icon = Icon(IconName, BorrowedIcon);
        return data;
    }

    public static Sprite Icon(string own, string borrowed)
    {
        Sprite sprite = Resources.Load<Sprite>("Images/Icons/Trinkets/" + own);
        return sprite != null ? sprite : Resources.Load<Sprite>(borrowed);
    }

    /// <summary>How many effects of this type a player has: a Twist of Fate buff holds no state, its rule counts it. Pure model code.</summary>
    public static int CountOn<T>(Player player) where T : PlayerEffect
    {
        int count = 0;
        if (player?.PlayerEffects != null)
            foreach (PlayerEffect effect in player.PlayerEffects)
                if (effect is T)
                    count++;
        return count;
    }
}

/// <summary>A god's Twist of Fate buff as the trinket the card grants. God-only: excluded from the Library (LibrarySettings).</summary>
public abstract class GodTwistTrinket<T> : Trinket<T>, IHubrisContent where T : GodEffect
{
    readonly string iconName, borrowedIcon;

    protected GodTwistTrinket(string name, string description, string iconName, string borrowedIcon)
    {
        Name = name;
        Description = description;
        this.iconName = iconName;
        this.borrowedIcon = borrowedIcon;
        RepeatTrinket = true;
        AvailableAsStartingTrinket = false;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        data.Icon = GodEffect.Icon(iconName, borrowedIcon);
        return data;
    }
}
