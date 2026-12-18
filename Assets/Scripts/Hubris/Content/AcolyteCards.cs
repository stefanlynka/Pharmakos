// The Acolytes (Docs/Design/HubrisContent.md §8, A1-A17): one per god, Mortal, 1 Gold, 1/1, and an effect that fires
// both when it enters and when it dies. Drafts: text and borrowed paintings only, no effect yet (see DraftContent.cs).

public class AcolyteOfZeus : DraftFollower
{
    public AcolyteOfZeus() : base("Acolyte of Zeus", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Smite to your hand", "Calchas", IconType.Horn, null, () => new Smite()) { }
}

public class AcolyteOfHera : DraftFollower
{
    public AcolyteOfHera() : base("Acolyte of Hera", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Lose 2 life, then gain 2 life", "Medea", IconType.Horn) { }
}

public class AcolyteOfAphrodite : DraftFollower
{
    public AcolyteOfAphrodite() : base("Acolyte of Aphrodite", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Your opponent loses 2 life", "Paris", IconType.Horn) { }
}

public class AcolyteOfAres : DraftFollower
{
    public AcolyteOfAres() : base("Acolyte of Ares", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Harpe of Perseus to your hand", "Ekdromos", IconType.Horn, null,
        () => new HarpeOfPerseus()) { }
}

public class AcolyteOfApollo : DraftFollower
{
    public AcolyteOfApollo() : base("Acolyte of Apollo", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Next turn, draw a card and gain 1 Gold", "Cassandra", IconType.Horn) { }
}

public class AcolyteOfAthena : DraftFollower
{
    public AcolyteOfAthena() : base("Acolyte of Athena", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Shield of Ajax to your hand", "Diomedes", IconType.Horn, null,
        () => new ShieldOfAjax()) { }
}

public class AcolyteOfDemeter : DraftFollower
{
    public AcolyteOfDemeter() : base("Acolyte of Demeter", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a Sheep", "Podalirius", IconType.Horn, null, () => new Sheep()) { }
}

public class AcolyteOfDionysus : DraftFollower
{
    public AcolyteOfDionysus() : base("Acolyte of Dionysus", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a Satyr", "Maenad", IconType.Horn, null, () => new Satyr()) { }
}

// The cascade: every 1-health follower on both sides dies at once, and each dying Acolyte fires its own On Death.
public class AcolyteOfHades : DraftFollower
{
    public AcolyteOfHades() : base("Acolyte of Hades", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Deal 1 damage to each other Follower with 1 health", "Charon", IconType.Horn) { }
}

public class AcolyteOfHephaestus : DraftFollower
{
    public AcolyteOfHephaestus() : base("Acolyte of Hephaestus", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Contraption to your hand", "Menelaus", IconType.Horn, null,
        () => new Contraption()) { }
}

public class AcolyteOfHermes : DraftFollower
{
    public AcolyteOfHermes() : base("Acolyte of Hermes", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a Herald to your hand", "Odysseus", IconType.Horn, null, () => new Herald()) { }
}

public class AcolyteOfHestia : DraftFollower
{
    public AcolyteOfHestia() : base("Acolyte of Hestia", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a 1/1 Peltast", "Hector", IconType.Horn, null, () => new Peltast()) { }
}

// Paean is the Blessing spell's new name (approved, not yet applied): the class stays Blessing.
public class AcolyteOfTheMuse : DraftFollower
{
    public AcolyteOfTheMuse() : base("Acolyte of the Muse", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Paean to your hand", "Melpomene", IconType.Horn, null, () => new Blessing()) { }
}

public class AcolyteOfPoseidon : DraftFollower
{
    public AcolyteOfPoseidon() : base("Acolyte of Poseidon", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a free Drown to your hand", "Nereid", IconType.Horn, null, () => new Drown()) { }
}

public class AcolyteOfTheOldOnes : DraftFollower
{
    public AcolyteOfTheOldOnes() : base("Acolyte of the Old Ones", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a random 1 Gold Monster", "Empusa", IconType.Horn) { }
}

public class AcolyteOfArtemis : DraftFollower
{
    public AcolyteOfArtemis() : base("Acolyte of Artemis", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Summon a 1/1 Hound with Sprint", "Toxotes", IconType.Horn, null, () => new Hound()) { }
}

public class AcolyteOfHecate : DraftFollower
{
    public AcolyteOfHecate() : base("Acolyte of Hecate", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Draw a card, then discard a card", "Circe", IconType.Horn) { }
}

// Third pass (§17, A18): Pan becomes a ritual god.
public class AcolyteOfPan : DraftFollower
{
    public AcolyteOfPan() : base("Acolyte of Pan", 1, FollowerType.Mortal, 1, 1,
        "On Enter and On Death: Add a Panic to your hand", "Maenad", IconType.Horn, null, () => new Panic()) { }
}
