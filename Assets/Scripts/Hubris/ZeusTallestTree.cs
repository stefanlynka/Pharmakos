using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zeus's god rule, the Tallest Tree (Docs/Design/HubrisContent.md, Z0): at the start of his turn his bolt strikes the
/// opposing follower with the most attack (ties: the rightmost), or the opposing player if their row is empty.
/// HubrisGods.Dress puts it on the god. The storm cloud that marks the target is view-only (ZeusStormMarker).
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
        // Placeholder icon until the rule has its own: the Sprint bolt.
        data.Icon = Resources.Load<Sprite>("Images/Icons/SummaryMono/bolt");
        return data;
    }

    protected override string GetDescription()
    {
        return "The Tallest Tree: at the start of Zeus's turn, lightning strikes your Follower with the most Attack for "
            + Damage + " (you, if you have none)";
    }
}

/// <summary>The Tallest Tree's strike: picks the target when it runs, so the player's last move decides it.</summary>
public class TallestTreeStrikeAction : GameAction
{
    Player owner;
    readonly int damage;
    int struckID = -1;

    public TallestTreeStrikeAction(Player owner, int damage)
    {
        this.owner = owner;
        this.damage = damage;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        TallestTreeStrikeAction copy = (TallestTreeStrikeAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());
        copy.SourceEffect = null;
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        Player enemy = owner.GetOtherPlayer();
        Follower tallest = ZeusTargeting.Tallest(enemy);
        ITarget struck = tallest != null ? tallest : (ITarget)enemy;
        struckID = struck.GetID();

        DealDamageAction damageAction = new DealDamageAction(owner, struck, damage);
        damageAction.SourceEffect = SourceEffect;
        owner.GameState.ActionHandler.AddAction(damageAction);

        base.Execute(simulated, successful);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        TallestTreeStrikeVfx vfx = new TallestTreeStrikeVfx();
        if (struckID >= 0)
            vfx.TargetIDs.Add(struckID);
        return new List<AnimationAction> { new PlayVfxAnimation(this, vfx, owner, null) };
    }

    public override void LogAction() => Debug.Log("TallestTreeStrikeAction: Zeus strikes " + struckID + " for " + damage);
}
