using System.Collections.Generic;

// The Acolytes (Docs/Design/HubrisContent.md §8, A1-A18): one per god, Mortal, 1 Gold, 1/1, and an effect that fires
// both when it enters and when it dies. All rare (IRareCard). Built: Zeus, Aphrodite, Hades, Hermes, Hestia (the starter
// gods, first Hubris slice) Hera (with the life-cost cards) and Hecate (with the discard set). The rest are drafts: text and borrowed paintings only, no effect yet (see DraftContent.cs).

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

public class AcolyteOfAres : DraftFollower, IRareCard
{
    public AcolyteOfAres() : base("Acolyte of Ares", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Harpe of Perseus to your hand", "Ekdromos", IconType.Horn, null,
        () => new HarpeOfPerseus()) { }
}

public class AcolyteOfApollo : DraftFollower, IRareCard
{
    public AcolyteOfApollo() : base("Acolyte of Apollo", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Next turn, draw a card and gain 1 Gold", "Cassandra", IconType.Horn) { }
}

public class AcolyteOfAthena : DraftFollower, IRareCard
{
    public AcolyteOfAthena() : base("Acolyte of Athena", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Shield of Ajax to your hand", "Diomedes", IconType.Horn, null,
        () => new ShieldOfAjax()) { }
}

public class AcolyteOfDemeter : DraftFollower, IRareCard
{
    public AcolyteOfDemeter() : base("Acolyte of Demeter", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a Sheep", "Podalirius", IconType.Horn, null, () => new Sheep()) { }
}

public class AcolyteOfDionysus : DraftFollower, IRareCard
{
    public AcolyteOfDionysus() : base("Acolyte of Dionysus", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a Satyr", "Maenad", IconType.Horn, null, () => new Satyr()) { }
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

public class AcolyteOfHephaestus : DraftFollower, IRareCard
{
    public AcolyteOfHephaestus() : base("Acolyte of Hephaestus", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Contraption to your hand", "Menelaus", IconType.Horn, null,
        () => new Contraption()) { }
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

// Paean is the Blessing spell's new name (approved, not yet applied): the class stays Blessing.
public class AcolyteOfTheMuse : DraftFollower, IRareCard
{
    public AcolyteOfTheMuse() : base("Acolyte of the Muse", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Paean to your hand", "Melpomene", IconType.Horn, null, () => new Blessing()) { }
}

public class AcolyteOfPoseidon : DraftFollower, IRareCard
{
    public AcolyteOfPoseidon() : base("Acolyte of Poseidon", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Drown to your hand", "Nereid", IconType.Horn, null, () => new Drown()) { }
}

public class AcolyteOfTheOldOnes : DraftFollower, IRareCard
{
    public AcolyteOfTheOldOnes() : base("Acolyte of the Old Ones", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a random 1 Gold Monster", "Empusa", IconType.Horn) { }
}

public class AcolyteOfArtemis : DraftFollower, IRareCard
{
    public AcolyteOfArtemis() : base("Acolyte of Artemis", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a 1/1 Hound with Sprint", "Toxotes", IconType.Horn, null, () => new Hound()) { }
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
public class AcolyteOfPan : DraftFollower, IRareCard
{
    public AcolyteOfPan() : base("Acolyte of Pan", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a Panic to your hand", "Maenad", IconType.Horn, null, () => new Panic()) { }
}
