using System.Collections.Generic;
using UnityEngine;

// Apollo's god fight (Hubris prototype; design in Docs/Design/GodFights.md, AP0-AP3): the Sick keyword, his rule, his
// Twist of Fate buff and his two new cards. His decks are in HubrisGods. Card class names are stored in saves: keep them.

// ================================================================================================== Sick ===

/// <summary>
/// Sick (StaticEffect.Sick): at the start of the enemy's turn, this takes 1 Damage and its neighbours fall Sick. A
/// follower that has just fallen sick takes nothing until the enemy's next turn. Works for either side. Pure model code.
/// </summary>
public static class Sickness
{
    public static bool IsSick(Follower follower) => follower.HasStaticEffect(StaticEffect.Sick);

    /// <summary>What Sick deals to the other side's followers at the start of this player's turn: 1, +1 per Nine Days.</summary>
    public static int Damage(Player actor) => 1 + GodEffect.CountOn<NineDaysTrinketEffectDef>(actor);

    public static bool Any(Player player) => player.BattleRow.Followers.Exists(IsSick);

    /// <summary>The middle of a row (the left of the two when it's even, like the Hanging Rock), or null.</summary>
    public static Follower Middle(Player player)
    {
        List<Follower> row = player.BattleRow.Followers;
        return row.Count > 0 ? row[(row.Count - 1) / 2] : null;
    }

    /// <summary>The follower with the most Health (ties: the rightmost), or null.</summary>
    public static Follower Healthiest(Player player)
    {
        Follower best = null;
        foreach (Follower follower in player.BattleRow.Followers)
            if (best == null || follower.CurrentHealth >= best.CurrentHealth)
                best = follower;
        return best;
    }

    /// <summary>Player.StartTurn: the sickness in the other row burns and spreads, before this player's own start-of-turn effects.</summary>
    public static void OnTurnStart(Player actor)
    {
        if (Any(actor.GetOtherPlayer()))
            actor.GameState.ActionHandler.AddAction(new SicknessBurnsAction(actor));
    }
}

/// <summary>Every sick follower facing the actor takes the damage, then their neighbours fall sick.</summary>
public class SicknessBurnsAction : GameAction
{
    Player actor;
    List<Follower> burned; // for the animation of this run only; never copied

    public SicknessBurnsAction(Player actor)
    {
        this.actor = actor;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        SicknessBurnsAction copy = (SicknessBurnsAction)MemberwiseClone();
        copy.actor = newOwner.GameState.GetTargetByID<Player>(actor.GetID());
        copy.burned = null;
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        // Both lists are read before anything resolves, so one turn's spread is one step whatever dies.
        List<Follower> row = actor.GetOtherPlayer().BattleRow.Followers;
        var sick = new List<Follower>();
        var falling = new List<Follower>();
        for (int i = 0; i < row.Count; i++)
        {
            if (Sickness.IsSick(row[i]))
                sick.Add(row[i]);
            else if ((i > 0 && Sickness.IsSick(row[i - 1])) || (i < row.Count - 1 && Sickness.IsSick(row[i + 1])))
                falling.Add(row[i]);
        }

        ActionHandler handler = actor.GameState.ActionHandler;
        int damage = Sickness.Damage(actor);
        foreach (Follower follower in sick)
            handler.AddAction(new DealDamageAction(actor, follower, damage));
        foreach (Follower follower in falling)
            handler.AddAction(new FallSickAction(follower));
        burned = sick;
        base.Execute(simulated, sick.Count > 0);
    }

    public override List<AnimationAction> GetAnimationActions() =>
        new List<AnimationAction> { new SicknessBurnsAnimation(this, burned ?? new List<Follower>()) };
}

/// <summary>A follower falls Sick (nothing happens if it already is, or has died).</summary>
public class FallSickAction : GameAction
{
    Follower follower;
    bool fell;

    public FallSickAction(Follower follower)
    {
        this.follower = follower;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        FallSickAction copy = (FallSickAction)MemberwiseClone();
        copy.follower = newOwner.GameState.GetTargetByID<Follower>(follower.GetID());
        copy.SourceEffect = null;
        return copy;
    }

    public override void AddPlayHistoryResults(TriggeredEffectPlayHistory record) => record.AddResult(follower);

    public override void Execute(bool simulated = false, bool successful = true)
    {
        fell = follower != null && follower.Alive && follower.CurrentHealth > 0 && !Sickness.IsSick(follower);
        if (fell)
        {
            StaticEffectDef sick = new StaticEffectDef(EffectTarget.Self, StaticEffect.Sick);
            follower.InnateEffects.Add(sick);
            sick.Apply(follower);
        }
        base.Execute(simulated, successful && fell);
    }

    public override List<AnimationAction> GetAnimationActions() =>
        fell ? new List<AnimationAction> { new FallSickAnimation(this, follower) } : new List<AnimationAction>();

    public override void LogAction() => Debug.LogWarning("FallSickAction: " + follower?.GetName() + (fell ? " falls sick" : ": nothing"));
}

// ============================================================================================== the rule ===

/// <summary>AP0 The Far-Shooter: at the start of Apollo's turn, if none of the other side's followers are Sick, their middle one falls Sick.</summary>
public class FarShooterEffectDef : GodEffect
{
    public FarShooterEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "FarShooter";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/NiobeAnathema";
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        Player enemy = Owner.GetOtherPlayer();
        Follower middle = Sickness.Middle(enemy);
        if (middle != null && !Sickness.Any(enemy))
            Queue(new FallSickAction(middle));
    }

    protected override string GetDescription() =>
        "The Far-Shooter: at the start of Apollo's turn, if none of your Followers are Sick, your middle Follower falls Sick";
}

/// <summary>Nine Days: Apollo's only Twist of Fate buff (the plague burned nine days through the Greek camp).</summary>
public class NineDaysTrinket : GodTwistTrinket<NineDaysTrinketEffectDef>
{
    public NineDaysTrinket() : base("Nine Days", "Sick deals one more Damage to your opponent's Followers",
        "NineDays", "Images/Icons/Trinkets/NiobeAnathema") { }
}

public class NineDaysTrinketEffectDef : GodEffect
{
    public NineDaysTrinketEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "NineDays";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/NiobeAnathema";
    protected override string GetDescription() => "Nine Days: Sick deals one more Damage to your Followers";
}

// ============================================================================================= the cards ===

// The priest whose prayer brought the plague (AP1a).
public class Chryses : BuiltFollower
{
    public Chryses() : base("Chryses", 2, FollowerType.Mortal, 2, 3,
        "On Enter: The enemy Follower with the most Health falls Sick", "Calchas", IconType.None)
    {
        inherentValue = 2;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef prayer = new CustomEffectDef(EffectTarget.Self);
        prayer.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new PlaguePrayerInstance(def, follower, offset, 0, EffectTrigger.OnEnter));
        InnateEffects.Add(prayer);
    }
}

public class PlaguePrayerInstance : TriggeredFollowerEffectInstance
{
    public PlaguePrayerInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        Follower healthiest = Sickness.Healthiest(AffectedFollower.Owner.GetOtherPlayer());
        if (healthiest != null)
            AffectedFollower.Owner.GameState.ActionHandler.AddAction(new FallSickAction(healthiest));
    }
}

// Apollo Smintheus, lord of mice and plague (AP1b).
public class ArrowsOfSmintheus : BuiltSpell
{
    const int damage = 2;

    public ArrowsOfSmintheus() : base("Arrows of Smintheus", 1, "Deal 2 Damage to each Sick enemy Follower", "Lightning") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        foreach (Follower follower in Owner.GetOtherPlayer().BattleRow.Followers.FindAll(Sickness.IsSick))
            Owner.GameState.ActionHandler.AddAction(new DealDamageAction(Owner, follower, damage));
    }
}
