using System.Collections.Generic;

// The Acolytes (Docs/Design/HubrisContent.md §8, A1-A18): one per god, Mortal, 1 Gold, 1/1, and an effect that fires
// both when it enters and when it dies. All rare (IRareCard), all built.

/// <summary>
/// A built Acolyte: 1 Gold, 1/1 Mortal; <see cref="MakeTrigger"/> builds its effect once for On Enter and once for On
/// Death.
/// </summary>
public abstract class BuiltAcolyte : BuiltFollower, IRareCard
{
    protected BuiltAcolyte(string name, string effect, string art, params System.Func<Card>[] references)
        : base(name, 1, FollowerType.Mortal, 1, 1, "On Enter and On Death: " + effect, art, IconType.Horn, null, references) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        foreach (EffectTrigger trigger in new[] { EffectTrigger.OnEnter, EffectTrigger.OnDeath })
        {
            CustomEffectDef def = new CustomEffectDef(EffectTarget.Self);
            EffectTrigger when = trigger;
            def.ApplyInstanceAction = (effect, follower, offset) => effect.EffectInstances.Add(MakeTrigger(effect, follower, offset, when));
            InnateEffects.Add(def);
        }
    }

    /// <summary>A trigger that adds this card to the hand for 0 Gold.</summary>
    protected static TriggeredFollowerEffectInstance FreeCard(Card card, FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        AddCardCopyToHandInstance add = new AddCardCopyToHandInstance(def, follower, offset, 0, trigger);
        card.Costs[OfferingType.Gold] = 0;
        add.Init(card);
        return add;
    }

    protected abstract TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger);
}

public class AcolyteOfZeus : BuiltAcolyte
{
    public AcolyteOfZeus() : base("Acolyte of Zeus", "Add a free Smite to your hand", "Calchas", () => new Smite()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        AddCardCopyToHandInstance add = new AddCardCopyToHandInstance(def, follower, offset, 0, trigger);
        Smite smite = new Smite();
        smite.Costs[OfferingType.Gold] = 0;
        add.Init(smite);
        return add;
    }
}

public class AcolyteOfHera : BuiltAcolyte
{
    public AcolyteOfHera() : base("Acolyte of Hera", "Lose 2 life, then gain 2 life", "Medea") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => new LoseThenGainLifeInstance(def, follower, offset, 0, trigger);
}

/// <summary>Acolyte of Hera: two separate life changes, so two lots of Blood and two triggers for anything that watches life.</summary>
public class LoseThenGainLifeInstance : TriggeredFollowerEffectInstance
{
    const int life = 2;

    public LoseThenGainLifeInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        LifeCost.Pay(AffectedFollower.Owner, life);
        LifeCost.Heal(AffectedFollower.Owner, life);
    }
}

public class AcolyteOfAphrodite : BuiltAcolyte
{
    public AcolyteOfAphrodite() : base("Acolyte of Aphrodite", "Your opponent loses 2 life", "Paris") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        ChangePlayerHealthInstance loss = new ChangePlayerHealthInstance(def, follower, offset, 0, trigger);
        loss.Init(-2, targetOwner: false);
        return loss;
    }
}

public class AcolyteOfAres : BuiltAcolyte
{
    public AcolyteOfAres() : base("Acolyte of Ares", "Add a free Harpe of Perseus to your hand", "Ekdromos", () => new HarpeOfPerseus()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new HarpeOfPerseus(), def, follower, offset, trigger);
}

public class AcolyteOfApollo : BuiltAcolyte
{
    public AcolyteOfApollo() : base("Acolyte of Apollo", "Next turn, draw a card and gain 1 Gold", "Cassandra") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => new NextTurnCardAndGoldInstance(def, follower, offset, 0, trigger);
}

/// <summary>Acolyte of Apollo: two "next turn" effects, a card and a Gold (Laurel of Delphi and Eosphorus repeat both).</summary>
public class NextTurnCardAndGoldInstance : TriggeredFollowerEffectInstance
{
    public NextTurnCardAndGoldInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        Player owner = AffectedFollower.Owner;
        owner.StartOfTurnActions.Add(new DelayedGameAction(new DrawCardAction(owner, owner, 1)));
        owner.StartOfTurnActions.Add(new DelayedGameAction(new CreateOfferingAction(owner, OfferingType.Gold, 1, owner.ITargetID, owner.ITargetID)));
        owner.GameState.ActionHandler.MarkTriggerActed();
    }
}

public class AcolyteOfAthena : BuiltAcolyte
{
    public AcolyteOfAthena() : base("Acolyte of Athena", "Add a free Shield of Ajax to your hand", "Diomedes", () => new ShieldOfAjax()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new ShieldOfAjax(), def, follower, offset, trigger);
}

public class AcolyteOfDemeter : BuiltAcolyte
{
    public AcolyteOfDemeter() : base("Acolyte of Demeter", "Summon a Sheep", "Podalirius", () => new Sheep()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        SummonFollowerInstance summon = new SummonFollowerInstance(def, follower, offset, 0, trigger);
        summon.Init(typeof(Sheep), 1);
        return summon;
    }
}

public class AcolyteOfDionysus : BuiltAcolyte
{
    public AcolyteOfDionysus() : base("Acolyte of Dionysus", "Summon a Satyr", "Maenad", () => new Satyr()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        SummonFollowerInstance summon = new SummonFollowerInstance(def, follower, offset, 0, trigger);
        summon.Init(typeof(Satyr), 1);
        return summon;
    }
}

// The cascade: every 1-health follower on both sides dies at once, and each dying Acolyte fires its own On Death.
public class AcolyteOfHades : BuiltAcolyte
{
    public AcolyteOfHades() : base("Acolyte of Hades", "Deal 1 damage to each other Follower with 1 health", "Charon") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => new CullTheWeakInstance(def, follower, offset, 0, trigger);
}

/// <summary>Acolyte of Hades: 1 damage to every other follower (both rows) that has 1 health when it fires.</summary>
public class CullTheWeakInstance : TriggeredFollowerEffectInstance
{
    public CullTheWeakInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        Player owner = AffectedFollower.Owner;
        List<Follower> weak = new List<Follower>();
        foreach (Player player in new[] { owner, owner.GetOtherPlayer() })
        {
            if (player == null) continue;
            foreach (Follower follower in player.BattleRow.Followers)
                if (follower != AffectedFollower && follower.Alive && follower.CurrentHealth == 1) weak.Add(follower);
        }
        foreach (Follower follower in weak)
            owner.GameState.ActionHandler.AddAction(new DealDamageAction(AffectedFollower, follower, 1));
    }
}

public class AcolyteOfHephaestus : BuiltAcolyte
{
    public AcolyteOfHephaestus() : base("Acolyte of Hephaestus", "Add a free Contraption to your hand", "Menelaus", () => new Contraption()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new Contraption(), def, follower, offset, trigger);
}

public class AcolyteOfHermes : BuiltAcolyte
{
    public AcolyteOfHermes() : base("Acolyte of Hermes", "Add a Herald to your hand", "Odysseus", () => new Herald()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        AddCardCopyToHandInstance add = new AddCardCopyToHandInstance(def, follower, offset, 0, trigger);
        add.Init(new Herald());
        return add;
    }
}

public class AcolyteOfHestia : BuiltAcolyte
{
    public AcolyteOfHestia() : base("Acolyte of Hestia", "Summon a 1/1 Peltast", "Hector", () => new Peltast()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        SummonPeltastInstance summon = new SummonPeltastInstance(def, follower, offset, 0, trigger);
        summon.SummonPositionOffset = 1;
        return summon;
    }
}

// Paean is the Blessing spell's new name; the class stays Blessing.
public class AcolyteOfTheMuse : BuiltAcolyte
{
    public AcolyteOfTheMuse() : base("Acolyte of the Muse", "Add a free Paean to your hand", "Melpomene", () => new Blessing()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new Blessing(), def, follower, offset, trigger);
}

public class AcolyteOfPoseidon : BuiltAcolyte
{
    public AcolyteOfPoseidon() : base("Acolyte of Poseidon", "Add a free Drown to your hand", "Nereid", () => new Drown()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new Drown(), def, follower, offset, trigger);
}

public class AcolyteOfTheOldOnes : BuiltAcolyte
{
    public AcolyteOfTheOldOnes() : base("Acolyte of the Old Ones", "Summon a random 1 Gold Monster", "Empusa") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        SummonRandomMonsterInstance summon = new SummonRandomMonsterInstance(def, follower, offset, 0, trigger);
        summon.Init(1);
        return summon;
    }
}

public class AcolyteOfArtemis : BuiltAcolyte
{
    public AcolyteOfArtemis() : base("Acolyte of Artemis", "Summon a 1/1 Hound with Sprint", "Toxotes", () => new Hound()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        SummonFollowerInstance summon = new SummonFollowerInstance(def, follower, offset, 0, trigger);
        summon.Init(typeof(Hound), 1);
        return summon;
    }
}

public class AcolyteOfHecate : BuiltAcolyte
{
    public AcolyteOfHecate() : base("Acolyte of Hecate", "Draw 2 cards", "Circe") { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
    {
        DrawCardsInstance draw = new DrawCardsInstance(def, follower, offset, 0, trigger);
        draw.Init(2);
        return draw;
    }
}

// Third pass (§17, A18): Pan becomes a ritual god.
public class AcolyteOfPan : BuiltAcolyte
{
    public AcolyteOfPan() : base("Acolyte of Pan", "Add a Panic to your hand", "Maenad", () => new Panic()) { }

    protected override TriggeredFollowerEffectInstance MakeTrigger(FollowerEffect def, Follower follower, int offset, EffectTrigger trigger)
        => FreeCard(new Panic(), def, follower, offset, trigger);
}
