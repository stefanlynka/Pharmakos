using UnityEngine;

// The four strengths of an enemy ("pools"), by where on the map it's met: the first and second halves of act 1, then of
// act 2. A later pool means more Gold, a faster Twist of Fate, and a better deck and starting row.
public partial class ProgressionHandler
{
    public const int EnemyPoolCount = 4;
    /// <summary>An underworld enemy's first pool. It has no earlier ones; met sooner (the map without an act two), it still brings this deck.</summary>
    public const int FirstActTwoPool = 3;
    public const int LateActTwoPool = 4;

    // An enemy's Twists of Fate by pool, in its own turns: the first one, then how often. 3 6 9, 2 4 6, 1 3 5, every turn.
    static readonly (int first, int every)[] TwistPace = { (3, 3), (2, 2), (1, 2), (1, 1) };

    /// <summary>The pool a regular enemy fights with on a floor, 1 to <see cref="EnemyPoolCount"/>.</summary>
    public static int GetFightPool(int floor) =>
        floor >= Acts.LateActTwoFloor ? 4
        : floor >= Acts.FirstActTwoFloor ? 3
        : floor >= Acts.LateActOneFloor ? 2
        : 1;

    /// <summary>The pool of these details to fight with on a floor: the floor's, or the nearest one they have.</summary>
    public static int GetDetailsPool(PlayerDetails details, int floor) =>
        details.IsBoss ? BossPoolNumber : NearestPool(details, GetFightPool(floor));

    /// <summary>The nearest pool these details have a deck for (the easier of two as near).</summary>
    public static int NearestPool(PlayerDetails details, int pool)
    {
        int nearest = pool, distance = int.MaxValue;
        foreach (int has in details.DeckBlueprint.Keys)
        {
            int away = Mathf.Abs(has - pool);
            if (away > distance || (away == distance && has > nearest)) continue;
            nearest = has;
            distance = away;
        }
        return nearest;
    }

    /// <summary>An enemy's Gold a turn on a floor: 3 in the first pool, 1 more in each after it. Act 1's bosses have 5, the later ones 6.</summary>
    public static int EnemyGoldForFloor(PlayerDetails details, int floor) =>
        details.IsBoss ? (floor >= Acts.LateActTwoFloor ? 6 : 5) : 2 + GetFightPool(floor);

    /// <summary>When an enemy's Twists of Fate come, in its own turns: at its own pace if its details name one (bosses: every so many turns), else at the pool's.</summary>
    public static (int first, int every) TwistTurns(PlayerDetails details, int pool) =>
        details.TwistOfFateIntervals.TryGetValue(pool, out int interval)
            ? (interval, interval)
            : TwistPace[Mathf.Clamp(pool, 1, EnemyPoolCount) - 1];

    /// <summary>
    /// The living world's first nine enemies in act 2, where they turn up once the run has met the underworld's own. Their
    /// act 1 pools are with the rest of their details; the later encounters' pools are in ActEncounters.
    /// </summary>
    void AddActTwoPools()
    {
        PlayerDetails cyclops = DetailsByDeckName[DeckName.Cyclops];
        SetPool(cyclops, 3, new CyclopsEyeTrinket(), new ZeusMajor(), new CyclopsEyeTrinket(), Row(new Sheep(), new Cyclops(), new Cyclops(), new Sheep()),
            MakeDeck(C<Sheep>(3), C<Endymion>(2), C<Cyclops>(13), C<PriceOfReprisal>(2), C<ThrowStone>(2)));
        SetPool(cyclops, 4, new CyclopsEyeTrinket(), new ZeusMajor(), new CyclopsEyeTrinket(), Row(new Cyclops(), new Cyclops(), new Cyclops()),
            MakeDeck(C<Sheep>(2), C<Endymion>(2), C<Cyclops>(9), C<Brontes>(2), C<Steropes>(2), C<PriceOfReprisal>(2), C<ThrowStone>(3)));

        PlayerDetails bacchanalia = DetailsByDeckName[DeckName.Bacchanalia];
        SetPool(bacchanalia, 3, new PansFluteTrinket(), new DionysusMinor(), new AresMinorTrinket(), Row(new Pan()),
            MakeDeck(C<Boar>(1), C<Satyr>(5), C<Maenad>(5), C<Pan>(2), C<Panic>(3), C<Reverie>(1), C<Restoration>(3)));
        SetPool(bacchanalia, 4, new PansFluteTrinket(), new DionysusMinor(), new AresMinorTrinket(), Row(new Maenad(), new Pan(), new Maenad()),
            MakeDeck(C<Boar>(1), C<Satyr>(5), C<Maenad>(6), C<Pan>(3), C<Panic>(3), C<Reverie>(1), C<Restoration>(2)));

        PlayerDetails labyrinth = DetailsByDeckName[DeckName.Labyrinth];
        SetPool(labyrinth, 3, new EverDeeperTrinket(), new HephaestusMajor(), new TwistingCorridorsTrinket(), Row(new Corridor(), new Minotaur(), new Corridor()),
            MakeDeck(C<Minotaur>(4), C<Corridor>(6), C<Rat>(4), C<Icarus>(2), C<Contraption>(4)));
        SetPool(labyrinth, 4, new EverDeeperTrinket(), new HephaestusMajor(), new TwistingCorridorsTrinket(), Row(new Corridor(), new Minotaur(), new Minotaur(), new Corridor()),
            MakeDeck(C<Minotaur>(5), C<Corridor>(6), C<Chimera>(2), C<Icarus>(2), C<Contraption>(3), C<HarpeOfPerseus>(2)));

        PlayerDetails troy = DetailsByDeckName[DeckName.Troy];
        SetPool(troy, 3, new AresMajorTrinket(), new AresMajor(), new TheEndlessWallTrinket(), Row(new WallOfTroy(), new Achilles(), new WallOfTroy()),
            MakeDeck(C<WallOfTroy>(4), C<Toxotes>(5), C<Hoplite>(2), C<Ekdromos>(2), C<Hippeis>(1), C<Chariot>(1), C<Hector>(1), C<Paris>(1), C<Sarpedon>(1), C<Cassandra>(1), C<Patroclus>(1)));
        SetPool(troy, 4, new AresMajorTrinket(), new AresMajor(), new TheEndlessWallTrinket(), Row(new WallOfTroy(), new Achilles(), new Hector(), new WallOfTroy()),
            MakeDeck(C<WallOfTroy>(3), C<Toxotes>(4), C<Ekdromos>(2), C<Chariot>(1), C<Hector>(2), C<Paris>(2), C<Sarpedon>(2), C<Achilles>(2), C<Cassandra>(1), C<Patroclus>(1)));

        PlayerDetails hunt = DetailsByDeckName[DeckName.Hunt];
        SetPool(hunt, 3, new GrowingBountiesTrinket(), new AthenaMajor(), new TheGreatHuntTrinket(), Row(new Prey1(), new GoldenHind(), new Prey2()),
            MakeDeck(C<Boar>(3), C<Chariot>(2), C<Atalanta>(4), C<Endymion>(1), C<Hippolyta>(1), C<Melpomene>(1), C<Lightning>(2), C<ReleasePrey>(3), C<PriceOfWealth>(2)));
        SetPool(hunt, 4, new GrowingBountiesTrinket(), new AthenaMajor(), new TheGreatHuntTrinket(), Row(new Prey1(), new GoldenHind(), new Atalanta(), new Prey2()),
            MakeDeck(C<Boar>(2), C<CalydonianBoar>(2), C<Chariot>(1), C<Atalanta>(4), C<GoldenHind>(2), C<Hippolyta>(2), C<Lightning>(2), C<ReleasePrey>(3), C<PriceOfWealth>(1)));

        PlayerDetails seaside = DetailsByDeckName[DeckName.SeasideCliffs];
        SetPool(seaside, 3, new CallOfTheSeaTrinket(), new PoseidonMinor(), new CallOfTheSeaTrinket(), Row(new Siren(), new Hydra()),
            MakeDeck(C<Siren>(5), C<Nereid>(6), C<Scylla>(1), C<Charybdis>(2), C<Hydra>(2), C<Panic>(2), C<PriceOfKnowledge>(1), C<Drown>(1)));
        SetPool(seaside, 4, new CallOfTheSeaTrinket(), new PoseidonMinor(), new CallOfTheSeaTrinket(), Row(new Siren(), new Hydra(), new Siren()),
            MakeDeck(C<Siren>(5), C<Nereid>(4), C<Scylla>(2), C<Charybdis>(2), C<Hydra>(2), C<Triton>(2), C<Panic>(1), C<Drown>(2)));

        PlayerDetails caves = DetailsByDeckName[DeckName.Caves];
        SetPool(caves, 3, new EchidnasBroodTrinket(), new OldOnesMinor(), null, Row(new Lamia(), new Gorgon(), new Lamia()),
            MakeDeck(C<Rat>(1), C<Pytho>(2), C<Lamia>(2), C<Chimera>(3), C<Sphinx>(2), C<Empusa>(2), C<Gorgon>(3), C<Lightning>(2), C<Panic>(2), C<PriceOfRenewal>(1)));
        SetPool(caves, 4, new EchidnasBroodTrinket(), new OldOnesMinor(), null, Row(new Lamia(), new Gorgon(), new Empusa(), new Chimera()),
            MakeDeck(C<Pytho>(2), C<Lamia>(2), C<Chimera>(3), C<Sphinx>(1), C<Empusa>(2), C<Gorgon>(4), C<Echidna>(2), C<Typhon>(1), C<Lightning>(2), C<Panic>(1)));

        PlayerDetails trials = DetailsByDeckName[DeckName.Trials];
        SetPool(trials, 3, new PandorasBoxTrinket(), new HeraMajor(), new PandorasBoxTrinket(), Row(new Amazon(), new Hippolyta(), new Amazon()),
            MakeDeck(C<NemeanLion>(2), C<Hydra>(1), C<GoldenHind>(1), C<CreateFilth>(2), C<StymphalianBird>(3), C<MareOfDiomedes>(3), C<Hippolyta>(1), C<Amazon>(2)));
        SetPool(trials, 4, new PandorasBoxTrinket(), new HeraMajor(), new PandorasBoxTrinket(), Row(new Amazon(), new NemeanLion(), new Hippolyta()),
            MakeDeck(C<NemeanLion>(3), C<Hydra>(2), C<GoldenHind>(2), C<CreateFilth>(1), C<StymphalianBird>(3), C<MareOfDiomedes>(3), C<Hippolyta>(2), C<Cerberus>(1)));

        PlayerDetails delphi = DetailsByDeckName[DeckName.Delphi];
        SetPool(delphi, 3, new ApolloMajorTrinket(), new ApolloMajor(), new WingsOfIcarusTrinket(), Row(new Sheep(), new Sheep(), new OracleOfDelphi(), new Sheep(), new Sheep()),
            MakeDeck(C<Helios>(3), C<OracleOfDelphi>(3), C<Ekdromos>(2), C<Sheep>(4), C<Endymion>(2), C<PriceOfProfit>(2), C<Talaria>(1), C<Smite>(2), C<Reflection>(2)));
        SetPool(delphi, 4, new ApolloMajorTrinket(), new ApolloMajor(), new WingsOfIcarusTrinket(), Row(new Sheep(), new Cassandra(), new OracleOfDelphi(), new Sheep()),
            MakeDeck(C<Helios>(4), C<OracleOfDelphi>(3), C<Cassandra>(2), C<Sheep>(3), C<Endymion>(2), C<PriceOfProfit>(1), C<Talaria>(2), C<Smite>(3), C<Reflection>(2)));
    }
}
