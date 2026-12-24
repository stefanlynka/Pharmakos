using System.Collections.Generic;

// Ares's god fight (Hubris prototype; design in Docs/Design/GodFights.md, AR0-AR3): his rule, his Twist of Fate buff and
// his two new cards. His decks are in HubrisGods. Card class names are stored in saves: keep them.

// ============================================================================================== the rule ===

/// <summary>AR0 Bloodlust: when one of Ares's followers dies, his others gain +1 Attack (+1 more per Drums of War).</summary>
public class BloodlustEffectDef : GodEffect
{
    public BloodlustEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "Bloodlust";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/SpoilsOfWarBlessing";

    protected override void Subscribe() => State.FollowerDies += OnFollowerDies;
    protected override void Unsubscribe() => State.FollowerDies -= OnFollowerDies;

    /// <summary>The Attack each death gives this player's other followers.</summary>
    public static int Gain(Player god) => 1 + CountOn<DrumsOfWarTrinketEffectDef>(god);

    void OnFollowerDies(Follower dead)
    {
        if (dead.Owner != Owner)
            return;
        int gain = Gain(Owner);
        foreach (Follower follower in new List<Follower>(Owner.BattleRow.Followers))
            if (follower != dead && follower.Alive && follower.CurrentHealth > 0)
                Queue(new ChangeStatsAction(follower, gain, 0));
    }

    protected override string GetDescription() =>
        "Bloodlust: when one of Ares's Followers dies, his other Followers gain +" + Gain(Owner) + " Attack";
}

/// <summary>Drums of War: Ares's only Twist of Fate buff.</summary>
public class DrumsOfWarTrinket : GodTwistTrinket<DrumsOfWarTrinketEffectDef>
{
    public DrumsOfWarTrinket() : base("Drums of War", "Bloodlust gives one more Attack",
        "DrumsOfWar", "Images/Icons/Trinkets/TheWarCryBlessing") { }
}

public class DrumsOfWarTrinketEffectDef : GodEffect
{
    public DrumsOfWarTrinketEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "DrumsOfWar";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TheWarCryBlessing";
    protected override string GetDescription() => "Drums of War: Bloodlust gives one more Attack";
}

// ============================================================================================= the cards ===

/// <summary>
/// The Golden Apple's quarrel, shared by the blessing (B15) and Eris: a player's follower with the most Attack (ties: the
/// rightmost) attacks its neighbour (one at random if it has two). Pure model code.
/// </summary>
public static class Discord
{
    /// <summary>Who would quarrel in this row, or null if no one can (fewer than two followers, or no Attack).</summary>
    public static Follower Provoked(Player player)
    {
        if (player?.BattleRow == null || player.BattleRow.Followers.Count < 2)
            return null;
        Follower tallest = ZeusTargeting.Tallest(player);
        return tallest != null && tallest.GetCurrentAttack() > 0 ? tallest : null;
    }

    /// <summary>The attack to queue, or null. Uses the game's RNG when there are two neighbours.</summary>
    public static GameAction Quarrel(Player player)
    {
        Follower provoked = Provoked(player);
        if (provoked == null)
            return null;
        List<Follower> row = player.BattleRow.Followers;
        int index = row.IndexOf(provoked);
        var neighbours = new List<Follower>();
        if (index > 0) neighbours.Add(row[index - 1]);
        if (index < row.Count - 1) neighbours.Add(row[index + 1]);
        return new AttackWithFollowerAction(provoked, neighbours[player.GameState.RNG.Next(0, neighbours.Count)]);
    }
}

// Strife, Ares's sister, who threw the golden apple (AR1a). The apple over the follower she'll provoke is ErisApple.
public class Eris : BuiltFollower
{
    public Eris() : base("Eris", 3, FollowerType.Divine, 2, 4,
        "Start of your turn: The enemy Follower with the most Attack attacks its neighbour", "Erinyes", IconType.Sundial)
    {
        inherentValue = 5;
    }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        GameAction quarrel = Discord.Quarrel(Owner.GetOtherPlayer());
        if (quarrel != null)
            Owner.GameState.ActionHandler.AddAction(quarrel);
    }
}

// Cadmus killed it, and its sown teeth grew into soldiers (AR1b). Its painting (Images/Cards/Dragon) was finished and unused.
public class DragonOfAres : BuiltFollower
{
    public DragonOfAres() : base("Dragon of Ares", 3, FollowerType.Monster, 4, 4,
        "On Death: Summon three 1/1 Peltasts", "Dragon", IconType.Skull, null, () => new Peltast())
    {
        inherentValue = 4;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef teeth = new CustomEffectDef(EffectTarget.Self);
        teeth.ApplyInstanceAction = (def, follower, offset) =>
        {
            for (int i = 0; i < 3; i++)
                def.EffectInstances.Add(new SummonPeltastInstance(def, follower, offset, i, EffectTrigger.OnDeath));
        };
        InnateEffects.Add(teeth);
    }
}
