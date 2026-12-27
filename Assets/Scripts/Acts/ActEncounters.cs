using System;
using System.Collections.Generic;

// The ten encounters of the launch content push (Docs/Design/StoryAndActs.md, section 4): five in act 1, five in the
// underworld. Always defined, so a run saved in any build can load them; ActSettings.Encounters decides whether they're
// drawn and whether their cards reach rewards and the shop.
public partial class ProgressionHandler
{
    static (int, Func<Card>) C<T>(int count) where T : Card, new() => (count, () => new T());

    static List<Card> MakeDeck(params (int count, Func<Card> make)[] cards)
    {
        var deck = new List<Card>();
        foreach ((int count, Func<Card> make) in cards)
            for (int i = 0; i < count; i++) deck.Add(make());
        return deck;
    }

    static List<Follower> Row(params Follower[] followers) => new List<Follower>(followers);

    /// <summary>The parts every new encounter shares. The caller fills the three (or one) pools with <see cref="SetPool"/>.</summary>
    PlayerDetails AddEncounter(DeckName name, int act, string title, DeckName music, params Card[] rewards)
    {
        PlayerDetails details = new PlayerDetails
        {
            IsFightableEnemy = ActSettings.Get().EncountersOn,
            Act = act,
            BaseHealth = 10,
            PortraitName = name.ToString(),
            FightDisplayName = title,
            PresentationDeck = music,
            Rewards = new List<Card>(rewards),
        };
        DetailsByDeckName[name] = details;
        return details;
    }

    static void SetPool(PlayerDetails details, int pool, int twistInterval, Trinket twist, Ritual ritual, Trinket trinket,
        List<Follower> row, List<Card> deck)
    {
        details.MinorRituals[pool] = ritual;
        details.MajorRituals[pool] = null;
        details.Trinkets[pool] = trinket != null ? new List<Trinket> { trinket } : new List<Trinket>();
        details.TwistOfFateIntervals[pool] = twistInterval;
        details.TwistOfFateBuffs[pool] = new List<Trinket> { twist };
        details.StartingBattleRow[pool] = row;
        details.DeckBlueprint[pool] = deck;
    }

    void AddActEncounters()
    {
        // ---------------------------------------------------------------------------------- act 1: the living world

        // A race: fast bodies, three quarters of the usual health.
        PlayerDetails argonauts = AddEncounter(DeckName.Argonauts, 1, "The Argonauts", DeckName.SeasideCliffs,
            new Harpy(), new Boreads(), new Atalanta(), new Medea(), new Asclepius(), new Pegasus(), new Talaria());
        argonauts.HealthScale = 0.75f;
        SetPool(argonauts, 1, 10, new WingsOfIcarusTrinket(), null, null, Row(new Harpy(), new Hoplite()),
            MakeDeck(C<Harpy>(4), C<Ekdromos>(4), C<Hoplite>(3), C<Toxotes>(2), C<Boreads>(2)));
        SetPool(argonauts, 2, 3, new WingsOfIcarusTrinket(), new AresMinor(), null, Row(new Harpy(), new Boreads()),
            MakeDeck(C<Harpy>(5), C<Boreads>(4), C<Ekdromos>(3), C<Toxotes>(2), C<MareOfDiomedes>(2), C<Atalanta>(2)));
        SetPool(argonauts, 3, 2, new WingsOfIcarusTrinket(), new AresMinor(), null, Row(new Harpy(), new Boreads(), new Atalanta()),
            MakeDeck(C<Harpy>(5), C<Boreads>(5), C<Atalanta>(3), C<MareOfDiomedes>(2), C<Ekdromos>(2), C<Achilles>(1), C<Pegasus>(1)));

        // A sweeper: one boar hits three of your Followers at a time.
        PlayerDetails calydon = AddEncounter(DeckName.Calydon, 1, "Calydon", DeckName.Hunt,
            new CalydonianBoar(), new Meleager(), new Boar(), new Atalanta(), new Hippolyta(), new GoldenHind(), new Chariot(), new Lightning());
        SetPool(calydon, 1, 10, new AresMajorTrinket(), null, null, Row(new Boar(), new Boar()),
            MakeDeck(C<Boar>(5), C<Meleager>(3), C<Hoplite>(3), C<Amazon>(2), C<Chariot>(1)));
        SetPool(calydon, 2, 3, new AresMajorTrinket(), new HestiaMinor(), null, Row(new Boar(), new Meleager()),
            MakeDeck(C<CalydonianBoar>(3), C<Boar>(4), C<Meleager>(3), C<Atalanta>(2), C<Amazon>(2), C<Hippeis>(2), C<ThrowStone>(2)));
        SetPool(calydon, 3, 2, new AresMajorTrinket(), new HestiaMinor(), null, Row(new Boar(), new CalydonianBoar()),
            MakeDeck(C<CalydonianBoar>(4), C<Boar>(3), C<Meleager>(3), C<Atalanta>(3), C<GoldenHind>(2), C<Hippolyta>(1), C<Hippeis>(1), C<Lightning>(2)));

        // Builds to one big ritual turn: sown teeth fill the row, then Hestia makes the bull enormous.
        PlayerDetails colchis = AddEncounter(DeckName.Colchis, 1, "Colchis", DeckName.Trials,
            new BronzeBull(), new SleeplessDragon(), new DragonTeeth(), new Medea(), new Endymion(), new Agamemnon(), new Restoration());
        SetPool(colchis, 1, 10, new PeltastTrumpetTrinket(), null, null, Row(new Peltast(), new Hoplite()),
            MakeDeck(C<DragonTeeth>(4), C<BronzeBull>(3), C<Hoplite>(4), C<Endymion>(2), C<Contraption>(2)));
        SetPool(colchis, 2, 3, new PeltastTrumpetTrinket(), new HestiaMinor(), null, Row(new BronzeBull(), new Peltast()),
            MakeDeck(C<DragonTeeth>(3), C<BronzeBull>(3), C<SleeplessDragon>(1), C<Hoplite>(5), C<Medea>(2), C<Endymion>(1), C<ThrowStone>(3)));
        SetPool(colchis, 3, 2, new PeltastTrumpetTrinket(), new HestiaMajor(), null, Row(new BronzeBull(), new Hoplite()),
            MakeDeck(C<DragonTeeth>(2), C<BronzeBull>(4), C<SleeplessDragon>(2), C<Agamemnon>(2), C<Medea>(3), C<Endymion>(1), C<Hoplite>(4), C<ThrowStone>(1)));

        // Stone: your best attacker is looked at first. Poseidon then washes the statues away.
        PlayerDetails gorgons = AddEncounter(DeckName.Gorgons, 1, "The Gorgons", DeckName.Caves,
            new Stheno(), new Euryale(), new Gorgon(), new Lamia(), new Rat(), new Empusa(), new HarpeOfPerseus(), new ShieldOfAjax());
        SetPool(gorgons, 1, 10, new VialOfAmbrosiaTrinket(), null, null, Row(new Lamia(), new Rat()),
            MakeDeck(C<Rat>(4), C<Lamia>(4), C<Euryale>(2), C<Stheno>(1), C<Phantasma>(2), C<ThrowStone>(1)));
        SetPool(gorgons, 2, 3, new VialOfAmbrosiaTrinket(), new PoseidonMinor(), null, Row(new Lamia(), new Stheno()),
            MakeDeck(C<Stheno>(3), C<Euryale>(3), C<Gorgon>(3), C<Lamia>(3), C<Rat>(3), C<Empusa>(1), C<Smite>(2)));
        SetPool(gorgons, 3, 2, new VialOfAmbrosiaTrinket(), new PoseidonMinor(), null, Row(new Stheno(), new Gorgon()),
            MakeDeck(C<Stheno>(4), C<Euryale>(4), C<Gorgon>(4), C<Empusa>(2), C<Lamia>(2), C<Rat>(1), C<Smite>(2)));

        // Circe turns your strongest into a pig. What's your second strongest?
        PlayerDetails aeaea = AddEncounter(DeckName.Aeaea, 1, "Aeaea", DeckName.Bacchanalia,
            new Circe(), new Boar(), new Satyr(), new Medea(), new NemeanLion(), new Panic(), new Reverie(), new PropheticDraught());
        SetPool(aeaea, 1, 10, new VialOfAmbrosiaTrinket(), null, null, Row(new Swine(), new Swine()),
            MakeDeck(C<Circe>(2), C<Swine>(3), C<Boar>(3), C<Satyr>(3), C<Lamia>(2), C<CreateFilth>(1)));
        SetPool(aeaea, 2, 3, new VialOfAmbrosiaTrinket(), new AphroditeMinor(), null, Row(new Swine(), new Boar(), new Swine()),
            MakeDeck(C<Circe>(3), C<Swine>(3), C<Boar>(3), C<Satyr>(3), C<Medea>(2), C<Panic>(2), C<NemeanLion>(1), C<Reverie>(1)));
        SetPool(aeaea, 3, 2, new VialOfAmbrosiaTrinket(), new AphroditeMinor(), null, Row(new Swine(), new NemeanLion(), new Swine()),
            MakeDeck(C<Circe>(4), C<Swine>(3), C<Boar>(3), C<NemeanLion>(2), C<Medea>(2), C<Satyr>(2), C<GoldenHind>(1), C<Panic>(2)));

        // ------------------------------------------------------------------- act 2: the underworld (pool 3 only)

        // A crowd that keeps coming.
        PlayerDetails asphodel = AddEncounter(DeckName.Asphodel, 2, "The Asphodel Fields", DeckName.Throne,
            new PaleMeadow(), new Charon(), new Phantasma(), new MacabreFestivities(), new FinalRites(), new Vengeance());
        SetPool(asphodel, 3, 2, new PeltastTrumpetTrinket(), new HadesMinor(), null, Row(new PaleMeadow(), new Keres()),
            MakeDeck(C<PaleMeadow>(4), C<Shade>(3), C<Phantasma>(3), C<Keres>(3), C<Ataphoi>(2), C<Charon>(2), C<MacabreFestivities>(2)));

        // Slow engines that get worse every turn.
        PlayerDetails tartarus = AddEncounter(DeckName.Tartarus, 2, "Tartarus", DeckName.Cyclops,
            new Sisyphus(), new Tantalus(), new Ixion(), new Icarus(), new ThrowStone(), new CreateFilth(), new PriceOfReprisal());
        SetPool(tartarus, 3, 2, new RodOfAsclepiusTrinket(), new ZeusMajor(), new WingsOfIcarusTrinket(), Row(new Tantalus(), new Sisyphus()),
            MakeDeck(C<Sisyphus>(4), C<Tantalus>(4), C<Ixion>(3), C<Icarus>(1), C<Cerberus>(1), C<CreateFilth>(2), C<ThrowStone>(4)));

        // Everything you play and every death costs you.
        PlayerDetails furies = AddEncounter(DeckName.Furies, 2, "The Furies", DeckName.Throne,
            new Alecto(), new Megaera(), new Tisiphone(), new Vengeance(), new PriceOfReprisal(), new RiverStyx());
        SetPool(furies, 3, 2, new AresMajorTrinket(), new AresMinor(), null, Row(new Megaera(), new Erinyes()),
            MakeDeck(C<Alecto>(3), C<Megaera>(3), C<Tisiphone>(3), C<Erinyes>(4), C<Keres>(2), C<Siren>(2), C<Vengeance>(2)));

        // Your best Follower sleeps, and theirs is a copy of it.
        PlayerDetails sleep = AddEncounter(DeckName.HouseOfSleep, 2, "The House of Sleep", DeckName.Delphi,
            new Hypnos(), new Morpheus(), new Phobetor(), new Endymion(), new Reflection(), new Reverie(), new Scry(), new PropheticDraught());
        SetPool(sleep, 3, 2, new PansFluteTrinket(), new ZeusMinor(), null, Row(new Hypnos(), new Phantasma()),
            MakeDeck(C<Hypnos>(3), C<Morpheus>(3), C<Phobetor>(3), C<Phantasma>(3), C<Endymion>(2), C<Shade>(2), C<Haunt>(2), C<Reflection>(1)));

        // The heroes of Troy, at rest and at full strength.
        PlayerDetails elysium = AddEncounter(DeckName.Elysium, 2, "Elysium", DeckName.Troy,
            new Achilles(), new Patroclus(), new Hector(), new Sarpedon(), new Diomedes(), new Menelaus(), new Agamemnon(), new Pyrrhus(), new ShieldOfAjax(), new HarpeOfPerseus());
        SetPool(elysium, 3, 2, new AresMajorTrinket(), new AthenaMajor(), null, Row(new Patroclus(), new Achilles()),
            MakeDeck(C<Achilles>(2), C<Patroclus>(2), C<Hector>(2), C<Sarpedon>(2), C<Diomedes>(2), C<Menelaus>(2), C<Agamemnon>(1), C<Pyrrhus>(2), C<Hippolyta>(1), C<ShieldOfAjax>(2), C<HarpeOfPerseus>(1)));
    }

    /// <summary>
    /// The enemies in the pool that belong on this floor. With act two, the living world's in act 1 and the underworld's
    /// in act 2; without, the underworld's join from ActSettings.UnderworldFromFloor. When act 2 runs out of its own,
    /// the living world's that this run hasn't met yet turn up there. When none are left at all the ones that belong here
    /// come back.
    /// </summary>
    List<DeckName> EnemiesForFloor(int floor)
    {
        List<DeckName> fitting = EnemyPool.FindAll(name => BelongsOnFloor(name, floor));
        if (fitting.Count == 0 && Acts.ActTwoThisRun && floor >= Acts.FirstActTwoFloor)
            fitting = EnemyPool.FindAll(name => BelongsOnFloor(name, 1));
        if (fitting.Count > 0) return fitting;

        foreach (KeyValuePair<DeckName, PlayerDetails> kvp in DetailsByDeckName)
            if (kvp.Value != null && kvp.Value.IsFightableEnemy && !EnemyPool.Contains(kvp.Key) && BelongsOnFloor(kvp.Key, floor))
                EnemyPool.Add(kvp.Key);
        return EnemyPool.FindAll(name => BelongsOnFloor(name, floor));
    }

    bool BelongsOnFloor(DeckName name, int floor)
    {
        // A save from a build with the new encounters on may name ones this build has off.
        if (!DetailsByDeckName.TryGetValue(name, out PlayerDetails details) || !details.IsFightableEnemy) return false;
        if (Acts.ActTwoThisRun || !Descents.HasActTwo) return details.Act == (floor >= Acts.FirstActTwoFloor ? 2 : 1);
        return details.Act == 1 || floor >= ActSettings.Get().UnderworldFromFloor;
    }
}

/// <summary>What the rest of the game asks about acts.</summary>
public static class Acts
{
    /// <summary>The first floor after act 1's bosses. Act 2's floors follow act 1's rules, counted from here.</summary>
    public const int FirstActTwoFloor = 12;

    /// <summary>After act 2's boss and the two Styx nodes: one shop, one temple and one event, in any order. The floor after it, before the Throne, has a shop and an event.</summary>
    public const int LastStopsFloor = 24;

    /// <summary>The bosses that close each act.</summary>
    public const int ActOneBossFloor = FirstActTwoFloor - 1;
    public const int ActTwoBossFloor = LastStopsFloor - 2;

    /// <summary>The Throne, on the map with an act two.</summary>
    public const int ThroneFloor = LastStopsFloor + 2;

    /// <summary>The last floor of the map without an act two (its Throne).</summary>
    public const int ShortMapLastFloor = 14;

    /// <summary>The floor of the last boss before the Styx in this run: act 2's, or act 1's on the map without an act two. Out of reach in a Descent with no Styx.</summary>
    public static int LastBossBeforeStyxFloor =>
        !Descents.HasStyx ? int.MaxValue : ActTwoThisRun ? ActTwoBossFloor : ActOneBossFloor;

    /// <summary>Where this run's map ends.</summary>
    public static int LastFloor =>
        Descents.ThisRun == Descent.First ? ActOneBossFloor
        : Descents.ThisRun == Descent.Second ? ActTwoBossFloor
        : ActTwoThisRun ? ThroneFloor : ShortMapLastFloor;

    /// <summary>Whether this run's map has an act two. Set by OverworldMapController from the map itself (a new run asks ActSettings, a saved one has the nodes or hasn't).</summary>
    public static bool ActTwoThisRun;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => ActTwoThisRun = false;
}
