using System.Collections.Generic;

// Zeus's god-fight deck (Hubris prototype; design in Docs/Design/HubrisContent.md, Z0-Z2). These cards only ever
// belong to the god: HubrisGods builds his deck from them by class name, so they stay in the global namespace.
// Until they have paintings of their own, each borrows an existing card's (IPlaceholderArt).

/// <summary>Zeus's targeting, shared by the Tallest Tree, Thunderbolt, Steropes and the storm marker.</summary>
public static class ZeusTargeting
{
    /// <summary>
    /// The player's follower with the most attack; ties go to the rightmost. Null when the row is empty. Pure model
    /// code (safe in AI simulation).
    /// </summary>
    public static Follower Tallest(Player player)
    {
        if (player?.BattleRow == null) return null;

        Follower tallest = null;
        int best = int.MinValue;
        List<Follower> row = player.BattleRow.Followers;
        for (int i = 0; i < row.Count; i++)
        {
            int attack = row[i].GetCurrentAttack();
            if (attack >= best)
            {
                best = attack;
                tallest = row[i];
            }
        }
        return tallest;
    }

    /// <summary>
    /// The followers the Tallest Tree's bolts strike: one bolt each, most attack first (ties: the rightmost first), at
    /// most <paramref name="bolts"/>. Returns how many bolts are left over with no follower to strike (they strike the
    /// player). Pure model code.
    /// </summary>
    public static int Struck(Player player, int bolts, List<Follower> into)
    {
        into.Clear();
        if (player?.BattleRow != null)
        {
            List<Follower> row = player.BattleRow.Followers;
            var order = new List<int>(row.Count);
            for (int i = 0; i < row.Count; i++) order.Add(i);
            order.Sort((a, b) =>
            {
                int attack = row[b].GetCurrentAttack().CompareTo(row[a].GetCurrentAttack());
                return attack != 0 ? attack : b.CompareTo(a);
            });
            for (int i = 0; i < order.Count && into.Count < bolts; i++)
                into.Add(row[order[i]]);
        }
        return bolts - into.Count;
    }
}

// Zeus's Twist of Fate (every second turn of his; AIPlayer makes it through HubrisGods.MakeTwistCard): it grants his
// one Twist of Fate buff, the Gathering Storm, so the Tallest Tree strikes one more follower.
public class TheStormGathers : TwistOfFate, IPlaceholderArt
{
    public string PlaceholderArt => "TwistOfFate";

    public TheStormGathers() : base()
    {
        OverrideName = "The Storm Gathers";
        Text = "Zeus's storm grows: the Tallest Tree strikes one more Follower";
    }
}

// Archer, Sprint
public class EagleOfZeus : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "StymphalianBird";

    public EagleOfZeus() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 2},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        OverrideName = "Eagle of Zeus";
        Type = FollowerType.Beast;
        SetBaseStats(2, 2);
        Text = "Archer\nSprint";
        Icon = IconType.Bow;
        inherentValue = 3;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.RangedAttacker));
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.Sprint));
    }
}

// Taunt
public class Kouretes : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Thureophoros";

    public Kouretes() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 1},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Mortal;
        SetBaseStats(1, 3);
        Text = "Taunt";
        Icon = IconType.Target;
        inherentValue = 1;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.Taunt));
    }
}

// Start of your turn: restore 3 life
public class Ganymede : Follower, IPlaceholderArt
{
    const int lifeRestored = 3;
    public string PlaceholderArt => "Endymion";

    public Ganymede() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 1},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Mortal;
        SetBaseStats(1, 2);
        Text = "Start of your turn: Restore 3 Life";
        Icon = IconType.Sundial;
        inherentValue = 3;

        SetupInnateEffects();
    }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        Owner.GameState.ActionHandler.AddAction(new ChangePlayerHealthAction(Owner, this, lifeRestored));
    }
}

// Start of your turn: your other Followers gain +1 Attack
public class Nike : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Atalanta";

    public Nike() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 2},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Divine;
        SetBaseStats(2, 3);
        Text = "Start of your turn: your other Followers gain +1 Attack";
        Icon = IconType.Sundial;
        inherentValue = 5;

        SetupInnateEffects();
    }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        foreach (Follower ally in new List<Follower>(Owner.BattleRow.Followers))
        {
            if (ally == this) continue;
            Owner.GameState.ActionHandler.AddAction(new ChangeStatsAction(ally, 1, 0));
        }
    }
}

// Low Vision. End of your turn: add a Thunderbolt to your hand
public class Brontes : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Cyclops";

    public Brontes() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 3},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Monster;
        SetBaseStats(3, 5);
        Text = "Low Vision\nEnd of your turn: add a Thunderbolt to your hand";
        Icon = IconType.Sundial;
        inherentValue = 6;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.LowVision));
    }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        Thunderbolt bolt = new Thunderbolt();
        bolt.Init(Owner);
        Owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(bolt));
    }
}

// Low Vision. When you cast a spell: deal 1 damage to the enemy Follower with the most Attack
public class Steropes : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Cyclops";

    public Steropes() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 3},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Monster;
        SetBaseStats(3, 5);
        Text = "Low Vision\nWhen you cast a spell: deal 1 damage to the enemy Follower with the most Attack";
        Icon = IconType.Scroll;
        inherentValue = 5;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.LowVision));

        CustomEffectDef customEffectDef = new CustomEffectDef(EffectTarget.Self);
        customEffectDef.ApplyInstanceAction = CustomEffectAction;
        InnateEffects.Add(customEffectDef);
    }

    private void CustomEffectAction(FollowerEffect effectDef, Follower instanceTarget, int offset)
    {
        StrikeTallestInstance newEffectInstance = new StrikeTallestInstance(effectDef, instanceTarget, offset, 0, EffectTrigger.OnAnySpellCast);
        newEffectInstance.Init(1);
        effectDef.EffectInstances.Add(newEffectInstance);
    }
}

/// <summary>Deals damage to the opposing follower with the most attack (nothing if the row is empty).</summary>
public class StrikeTallestInstance : TriggeredFollowerEffectInstance
{
    int damage = 1;

    public StrikeTallestInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0, EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public void Init(int damage)
    {
        this.damage = damage;
    }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        Follower tallest = ZeusTargeting.Tallest(AffectedFollower.Owner.GetOtherPlayer());
        if (tallest == null) return;

        DealDamageAction damageAction = new DealDamageAction(AffectedFollower, tallest, damage, true);
        AffectedFollower.Owner.GameState.ActionHandler.AddAction(damageAction);
    }
}

// Low Vision. Adjacent Followers have +1 Shield
public class Arges : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Cyclops";

    public Arges() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 3},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Type = FollowerType.Monster;
        SetBaseStats(2, 6);
        Text = "Low Vision\nAdjacent Followers have +1 Shield";
        Icon = IconType.Shield;
        AffectsAdjacent = true;
        inherentValue = 4;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.LowVision));
        InnateEffects.Add(new StaticEffectDef(EffectTarget.AdjacentAllies, StaticEffect.Shield));
    }
}

// Sprint. On Death: summon an Eagle of Zeus
public class WhiteBull : Follower, IPlaceholderArt
{
    public string PlaceholderArt => "Minotaur";

    public WhiteBull() : base()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 3},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        OverrideName = "The White Bull";
        Type = FollowerType.Beast;
        SetBaseStats(4, 4);
        Text = "Sprint\nOn Death: Summon an Eagle of Zeus";
        Icon = IconType.Skull;
        inherentValue = 6;

        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, StaticEffect.Sprint));

        CustomEffectDef customEffectDef = new CustomEffectDef(EffectTarget.Self);
        customEffectDef.ApplyInstanceAction = CustomEffectAction;
        InnateEffects.Add(customEffectDef);
    }

    private void CustomEffectAction(FollowerEffect effectDef, Follower instanceTarget, int offset)
    {
        SummonFollowerInstance newEffectInstance = new SummonFollowerInstance(effectDef, instanceTarget, offset, 0, EffectTrigger.OnDeath);
        newEffectInstance.Init(typeof(EagleOfZeus));
        effectDef.EffectInstances.Add(newEffectInstance);
    }
}

// Deal 2 damage to each enemy Follower with 3 or more Attack
public class Thunderclap : Spell, IPlaceholderArt
{
    const int damage = 2;
    const int minAttack = 3;
    public string PlaceholderArt => "Lightning";

    public Thunderclap()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 1},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Text = "Deal 2 Damage to each enemy Follower with 3+ Attack";
        HasTargets = true;
    }

    List<Follower> Struck()
    {
        List<Follower> struck = new List<Follower>();
        foreach (Follower follower in Owner.GetOtherPlayer().BattleRow.Followers)
            if (follower.GetCurrentAttack() >= minAttack)
                struck.Add(follower);
        return struck;
    }

    public override VfxEffect GetPlayVfx(ITarget target)
    {
        LightningStrikeVfx vfx = new LightningStrikeVfx();
        foreach (Follower follower in Struck())
            vfx.TargetIDs.Add(follower.GetID());
        return vfx.TargetIDs.Count > 0 ? vfx : null;
    }

    public override List<ITarget> GetTargets()
    {
        return new List<ITarget> { Owner.GetOtherPlayer() };
    }

    public override void Play(ITarget target)
    {
        base.Play(target);
        foreach (Follower follower in Struck())
            Owner.GameState.ActionHandler.AddAction(new DealDamageAction(Owner, follower, damage));
    }
}

// Give one of your Followers +2 Shield
public class AmaltheasAegis : Spell, IPlaceholderArt
{
    const int shields = 2;
    public string PlaceholderArt => "ShieldOfAjax";

    public AmaltheasAegis()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 1},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        OverrideName = "Amalthea's Aegis";
        Text = "Give one of your Followers +2 Shield";
        HasTargets = true;
    }

    public override List<ITarget> GetTargets()
    {
        return new List<ITarget>(Owner.BattleRow.Followers);
    }

    public override void Play(ITarget target)
    {
        base.Play(target);
        if (target is Follower)
        {
            for (int i = 0; i < shields; i++)
                Owner.GameState.ActionHandler.AddAction(new GiveFollowerStaticEffectAction(target, StaticEffect.Shield));
        }
    }
}

// Token (Brontes): deal 4 damage to the enemy Follower with the most Attack, or to the enemy if they have none.
// Never in a deck blueprint, so it's gone once cast.
public class Thunderbolt : Spell, IPlaceholderArt
{
    const int damage = 4;
    public string PlaceholderArt => "Smite";

    public Thunderbolt()
    {
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        Text = "Deal 4 Damage to the enemy Follower with the most Attack (the enemy, if they have none)";
        HasTargets = true;
    }

    ITarget Struck()
    {
        Player enemy = Owner.GetOtherPlayer();
        Follower tallest = ZeusTargeting.Tallest(enemy);
        return tallest != null ? tallest : (ITarget)enemy;
    }

    public override VfxEffect GetPlayVfx(ITarget target)
    {
        LightningStrikeVfx vfx = new LightningStrikeVfx();
        vfx.TargetIDs.Add(Struck().GetID());
        return vfx;
    }

    public override List<ITarget> GetTargets()
    {
        return new List<ITarget> { Owner.GetOtherPlayer() };
    }

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new DealDamageAction(Owner, Struck(), damage));
    }
}
