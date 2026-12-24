using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zeus's god rule, the Tallest Tree (Docs/Design/HubrisContent.md, Z0): at the start of his turn his bolts strike the
/// opposing followers with the most attack (ties: the rightmost), one bolt each; a bolt with no follower left strikes
/// nothing. Not on his first turn, so the player always sees a strike coming. He starts with one bolt and his storm
/// gathers (his Twist of Fate grants a <see cref="GatheringStormTrinket"/>: one more bolt each).
/// HubrisGods.Dress puts it on the god. The storm clouds that mark the targets are view-only (ZeusStormMarker).
/// </summary>
public class TallestTreeEffectDef : StaticPlayerEffect
{
    public int Damage;
    DelayedGameAction delayedStrike;

    public TallestTreeEffectDef(Player owner, int damage)
    {
        Owner = owner;
        TargetPlayer = owner;
        Damage = damage;
    }

    /// <summary>How many bolts the Tallest Tree throws for this god: one, plus one per Gathering Storm. Pure model code.</summary>
    public static int Bolts(Player god)
    {
        int bolts = 1;
        if (god?.PlayerEffects == null)
            return bolts;
        foreach (PlayerEffect effect in god.PlayerEffects)
            if (effect is GatheringStormTrinketEffectDef)
                bolts++;
        return bolts;
    }

    /// <summary>The Tallest Tree on this player, or null.</summary>
    public static TallestTreeEffectDef On(Player god)
    {
        if (god?.PlayerEffects == null)
            return null;
        foreach (PlayerEffect effect in god.PlayerEffects)
            if (effect is TallestTreeEffectDef tree)
                return tree;
        return null;
    }

    public override void Apply()
    {
        TallestTreeStrikeAction strike = new TallestTreeStrikeAction(Owner, Damage);
        strike.SourceEffect = this;
        delayedStrike = new DelayedGameAction(strike, false);
        Owner.StartOfTurnActions.Add(delayedStrike);
    }

    public override void Unapply()
    {
        Owner.StartOfTurnActions.Remove(delayedStrike);
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        TallestTreeEffectDef copy = (TallestTreeEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        // Borrowed until the rule has its own: the Keraunos Blessing's thunderbolt.
        data.Icon = Resources.Load<Sprite>("Images/Icons/Trinkets/KeraunosBlessing");
        return data;
    }

    protected override string GetDescription()
    {
        int bolts = Bolts(Owner);
        string followers = bolts == 1 ? "your Follower" : "your " + bolts + " Followers";
        return "The Tallest Tree: at the start of Zeus's turn, deal " + Damage + " damage to " + followers + " with the most Attack";
    }
}

/// <summary>
/// The Tallest Tree's strike: picks its targets when it runs, so the player's last move decides them. Does nothing on
/// the god's first turn.
/// </summary>
public class TallestTreeStrikeAction : GameAction
{
    Player owner;
    readonly int damage;
    List<int> struckIDs = new List<int>();

    public TallestTreeStrikeAction(Player owner, int damage)
    {
        this.owner = owner;
        this.damage = damage;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        TallestTreeStrikeAction copy = (TallestTreeStrikeAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());
        copy.struckIDs = new List<int>(struckIDs);
        copy.SourceEffect = null;
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        struckIDs.Clear();
        var followers = new List<Follower>();
        if (owner.TurnNumber > 1)
            ZeusTargeting.Struck(owner.GetOtherPlayer(), TallestTreeEffectDef.Bolts(owner), followers);

        foreach (Follower follower in followers)
        {
            struckIDs.Add(follower.GetID());
            Strike(follower, damage);
        }

        base.Execute(simulated, successful && followers.Count > 0);
    }

    void Strike(ITarget target, int amount)
    {
        DealDamageAction damageAction = new DealDamageAction(owner, target, amount);
        damageAction.SourceEffect = SourceEffect;
        owner.GameState.ActionHandler.AddAction(damageAction);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        if (struckIDs.Count == 0)
            return new List<AnimationAction>();
        TallestTreeStrikeVfx vfx = new TallestTreeStrikeVfx();
        vfx.TargetIDs.AddRange(struckIDs);
        return new List<AnimationAction> { new PlayVfxAnimation(this, vfx, owner, null) };
    }

    public override void LogAction() =>
        Debug.Log("TallestTreeStrikeAction: Zeus strikes " + string.Join(", ", struckIDs) + " for " + damage);
}

/// <summary>
/// Gathering Storm: Zeus's only Twist of Fate buff (HubrisGods), granted by his Twist of Fate.
/// Each one adds a bolt to the Tallest Tree (TallestTreeEffectDef.Bolts counts them), so it holds no state of its own.
/// God-only: excluded from the Library (LibrarySettings).
/// </summary>
public class GatheringStormTrinket : Trinket<GatheringStormTrinketEffectDef>, IHubrisContent
{
    public GatheringStormTrinket()
    {
        Name = "Gathering Storm";
        Description = "The Tallest Tree strikes one more Follower";
        RepeatTrinket = true;
        AvailableAsStartingTrinket = false;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        // Its own icon (Images/Icons/Trinkets/GatheringStorm, found by the base) once it has one; until then, the Sprint bolt.
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = Resources.Load<Sprite>("Images/Icons/SummaryMono/bolt");
        return data;
    }
}

public class GatheringStormTrinketEffectDef : TrinketPlayerEffect
{
    public GatheringStormTrinketEffectDef(Player owner)
    {
        Owner = owner;
        TargetPlayer = owner;
    }

    public override void Apply() { }

    public override void Unapply() { }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        GatheringStormTrinketEffectDef copy = (GatheringStormTrinketEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        // Its own icon (Images/Icons/Trinkets/GatheringStorm, found by the base) once it has one; until then, the Sprint bolt.
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = Resources.Load<Sprite>("Images/Icons/SummaryMono/bolt");
        return data;
    }

    protected override string GetDescription() => "Gathering Storm: the Tallest Tree strikes one more Follower";
}
