using System.Collections.Generic;

// New rituals from the Hubris design pass (Docs/Design/HubrisContent.md §7, R1-R13). Each god keeps its offerings:
// Hestia Crop; Hera Blood, Crop, Scroll; Athena Blood, Scroll; Hephaestus Bone, Scroll; Dionysus Blood, Crop; the Muse
// Scroll; and the new gods Prometheus (Blood, Scroll), Hecate (Bone, Scroll) and Artemis (Blood, Bone, Crop).
// Drafts: text and cost only, no effect, and they can't be used (see DraftContent.cs). New gods have no altar style yet,
// so their altars use the Default one.

// R1, The Common Hearth: the big Crop payoff.
public class HestiaMajor : DraftRitual
{
    public HestiaMajor() : base("Hestia\nMajor", "Give a Follower +1/+1 for each Follower you have", crop: 6) { }
}

// R2, Hera's Vow: bank a Hecatomb.
public class HeraMinor : DraftRitual
{
    public HeraMinor() : base("Hera\nMinor", "Up to 5 of each offering don't disappear at the end of this turn",
        blood: 1, crop: 1, scroll: 1) { }
}

// R3, Pallas's Shield.
public class AthenaMinor : DraftRitual
{
    public AthenaMinor() : base("Athena\nMinor", "A Follower can't be damaged or destroyed until your next turn",
        blood: 1, scroll: 2) { }
}

// R4, Forge a Tool: Harpe of Perseus, Shield of Ajax, Talaria or Contraption.
public class HephaestusMinor : DraftRitual
{
    public HephaestusMinor() : base("Hephaestus\nMinor", "Add a random free tool spell to your hand",
        bone: 2, scroll: 1) { }
}

// R5, The Bacchanal: the go button. Gold isn't an offering; it doesn't stack with itself.
public class DionysusMajor : DraftRitual
{
    public DionysusMajor() : base("Dionysus\nMajor", "For the rest of this turn, every offering you make is doubled",
        blood: 5, crop: 5) { }
}

// R6, Calliope's Epic.
public class MuseMajor : DraftRitual
{
    public MuseMajor() : base("Muse\nMajor", "Deal damage to your opponent equal to the number of spells you've cast this turn",
        scroll: 4) { }
}

// R9, Stolen Fire. First Flame: 0 Gold, deal 3 damage, restore 3 life.
public class PrometheusMinor : DraftRitual
{
    public PrometheusMinor() : base("Prometheus\nMinor", "Lose 2 life. Add a First Flame to your hand", blood: 1, scroll: 1) { }
}

// R10, Hecate's Supper: food left at the crossroads, an offering thrown away.
// Built.
public class HecateMinor : Ritual, IHubrisContent
{
    public HecateMinor()
    {
        Name = "Hecate\nMinor";
        Description = "Discard your hand, then draw that many cards";
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 0 },
            { OfferingType.Bone, 1 },
            { OfferingType.Crop, 0 },
            { OfferingType.Scroll, 1 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        // The hand as it is now: cards drawn by discard triggers on the way (Sibyl of Cumae) stay.
        int count = Owner.Hand.Count;
        if (count == 0) return;
        Owner.DiscardHand();
        Owner.GameState.ActionHandler.AddAction(new DrawCardAction(Owner, Owner, count));
    }
}

// R11, Dark of the Moon. Built (24 Dec 2026: a Doomed, where the draft gave 1 Bone).
public class HecateMajor : Ritual, IHubrisContent
{
    public const string Text = "When you discard a card, summon a Doomed (5 times a turn)";

    public HecateMajor()
    {
        Name = "Hecate\nMajor";
        Description = Text;
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 0 },
            { OfferingType.Bone, 3 },
            { OfferingType.Crop, 0 },
            { OfferingType.Scroll, 3 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        if (target is not Player player) return;
        Owner.AddPlayerEffect(new HecateMajorEffectDef(Owner, player));
    }
}

public class HecateMajorEffectDef : StaticPlayerEffect
{
    PerTurnCap cap;

    public HecateMajorEffectDef(Player owner, Player target)
    {
        Owner = owner;
        TargetPlayer = target;
    }

    public override void Apply() => TargetPlayer.GameState.CardDiscarded += OnDiscard;

    public override void Unapply() => TargetPlayer.GameState.CardDiscarded -= OnDiscard;

    void OnDiscard(Player player, Card card)
    {
        if (player != TargetPlayer || !cap.TryUse(TargetPlayer.GameState)) return;
        Doomed.Summon(TargetPlayer, this);
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        HecateMajorEffectDef copy = (HecateMajorEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => HecateMajor.Text;
}

// R12, Loose the Hounds.
public class ArtemisMinor : DraftRitual
{
    public ArtemisMinor() : base("Artemis\nMinor", "Sacrifice a Follower, then summon a 1/1 Hound with Sprint in its place",
        blood: 1, bone: 1, crop: 1) { }
}

// R13, Mistress of Beasts (Potnia Theron): a chain inside one turn, each Hound's kill making the next.
public class ArtemisMajor : DraftRitual
{
    public ArtemisMajor() : base("Artemis\nMajor", "When one of your Beasts kills an enemy, summon a 1/1 Hound with Sprint",
        blood: 2, bone: 2, crop: 3) { }
}

// Third pass (§17, R14-R15): Pan, sharing Dionysus's offerings (Blood, Crop). Rival: Apollo (the music contest).
// Built (first Hubris slice). Not in the temples' pool yet: HubrisPools has no ritual list, so it's reached in the test
// chamber's Rituals row.
public class PanMinor : Ritual, IHubrisContent
{
    public PanMinor()
    {
        Name = "Pan\nMinor";
        Description = "Add a Panic to your hand";
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 1 },
            { OfferingType.Bone, 0 },
            { OfferingType.Crop, 1 },
            { OfferingType.Scroll, 0 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        Panic panic = new Panic();
        panic.Init(Owner);
        Owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(panic), true);
    }
}

// Panic Fear (panikon deima): the attack deck's engine.
public class PanMajor : DraftRitual
{
    public PanMajor() : base("Pan\nMajor", "At the start of your turn, add two Panics to your hand", blood: 3, crop: 3) { }
}
