using System.Collections.Generic;

// The bosses of the launch content push (Docs/Design/StoryAndActs.md, section 3). Their rules are in BossRules.cs, the
// Throne's second fight in BossPhases.cs. Always defined, so a saved map can hold them in any build; ActSettings decides
// whether a new map does (OverworldMapController).
public partial class ProgressionHandler
{
    PlayerDetails AddBoss(DeckName name, int act, string title, DeckName music, Trinket rule, Ritual ritual, int twistInterval, Trinket twist,
        List<Follower> row, List<Card> deck, params Card[] rewards)
    {
        PlayerDetails details = new PlayerDetails
        {
            IsFightableEnemy = false,
            IsBoss = true,
            Act = act,
            BaseHealth = 10,
            Pool = BossPoolNumber,
            PortraitName = name.ToString(),
            FightDisplayName = title,
            PresentationDeck = music,
            Rewards = new List<Card>(rewards),
        };
        SetPool(details, BossPoolNumber, twist, null, rule, row, deck);
        details.TwistOfFateIntervals[BossPoolNumber] = twistInterval;
        details.MajorRituals[BossPoolNumber] = ritual;
        DetailsByDeckName[name] = details;
        return details;
    }

    void AddActBosses()
    {
        AddBoss(DeckName.Serpent, 1, "The Serpent", DeckName.Caves, new TheBiteTrinket(), new HadesMinor(), 3, new RodOfAsclepiusTrinket(),
            Row(new Adder(), new Pytho(), new Adder()),
            MakeDeck(C<Adder>(4), C<Pytho>(3), C<Lamia>(3), C<Hydra>(2), C<Empusa>(2), C<SleeplessDragon>(2), C<Chimera>(1), C<Gnaw>(2)),
            new Adder(), new Pytho(), new Hydra(), new SleeplessDragon());

        AddBoss(DeckName.Argus, 1, "Argus Panoptes", DeckName.Hunt, new HundredEyesTrinket(), new HeraMajor(), 2, new CyclopsEyeTrinket(),
            Row(new EyeOfArgus(), new Thureophoros(), new EyeOfArgus()),
            MakeDeck(C<EyeOfArgus>(3), C<Cyclops>(3), C<Toxotes>(3), C<Atalanta>(2), C<Calchas>(2), C<Sphinx>(2), C<Thureophoros>(2), C<Smite>(2), C<Lightning>(1)),
            new EyeOfArgus(), new Atalanta(), new Calchas(), new Sphinx());

        AddBoss(DeckName.Judges, 2, "The Judges", DeckName.Delphi, new TheScalesTrinket(), new ZeusMajor(), 2, new TheVerdictTrinket(),
            Row(new Minos(), new Aeacus(), new Rhadamanthus()),
            MakeDeck(C<Minos>(3), C<Rhadamanthus>(3), C<Aeacus>(3), C<Erinyes>(2), C<Keres>(2), C<Shade>(2), C<Vengeance>(2), C<Smite>(3)),
            new Minos(), new Rhadamanthus(), new Aeacus());

        AddBoss(DeckName.Thanatos, 2, "Thanatos", DeckName.Throne, new NoSwayTrinket(), new HadesMinor(), 2, new TheCountlessDeadTrinket(),
            Row(new Keres(), new Erinyes(), new Keres()),
            MakeDeck(C<Keres>(4), C<Erinyes>(3), C<Phantasma>(3), C<Patroclus>(2), C<Charon>(2), C<Sarpedon>(1), C<Alecto>(2), C<Vengeance>(2)),
            new Charon(), new Patroclus(), new Sarpedon());

        AddBoss(DeckName.Eidolon, 2, "The Eidolon", DeckName.SeasideCliffs, new WhatYouLoveTrinket(), new AphroditeMajor(), 2, new PansFluteTrinket(),
            Row(new Siren(), new Phantasma(), new Siren()),
            MakeDeck(C<Phantasma>(4), C<Siren>(3), C<Shade>(3), C<Morpheus>(2), C<Hypnos>(2), C<Phobetor>(2), C<Reflection>(2), C<Haunt>(2)),
            new Morpheus(), new Hypnos(), new Phobetor(), new Reflection());

        // Never fought on its own: BossPhases puts it in the Throne's place and fills its row from the run's tributes.
        AddBoss(DeckName.Unseen, 2, "The Unseen", DeckName.Throne, null, new HadesMajor(), 3, new HadesMajorTrinket(),
            Row(new NamelessDead(), new NamelessDead(), new NamelessDead()),
            MakeDeck(C<Erinyes>(4), C<Keres>(3), C<Phantasma>(3), C<NamelessDead>(3), C<Cerberus>(1), C<Vengeance>(2), C<Haunt>(2), C<PriceOfProfit>(2)));
    }

    /// <summary>The boss a map node of this type leads to, for the bosses of the content push.</summary>
    static bool TryGetActBoss(EncounterType type, out DeckName deck)
    {
        switch (type)
        {
            case EncounterType.BossSerpent: deck = DeckName.Serpent; return true;
            case EncounterType.BossArgus: deck = DeckName.Argus; return true;
            case EncounterType.BossJudges: deck = DeckName.Judges; return true;
            case EncounterType.BossThanatos: deck = DeckName.Thanatos; return true;
            case EncounterType.BossEidolon: deck = DeckName.Eidolon; return true;
            default: deck = DeckName.None; return false;
        }
    }
}

/// <summary>Which bosses wait at the end of each act of a new run's map.</summary>
public static class ActBosses
{
    static readonly EncounterType[] ActOne = { EncounterType.BossFate, EncounterType.BossGate, EncounterType.BossSerpent, EncounterType.BossArgus };
    static readonly EncounterType[] ActTwo = { EncounterType.BossJudges, EncounterType.BossThanatos, EncounterType.BossEidolon };

    /// <summary>The act this boss closes; 0 for anyone else, the Throne included.</summary>
    public static int ActOf(ProgressionHandler.DeckName boss)
    {
        if (System.Array.Exists(ActOne, node => ProgressionHandler.TryGetBossDeckName(node, out ProgressionHandler.DeckName deck) && deck == boss)) return 1;
        return System.Array.Exists(ActTwo, node => ProgressionHandler.TryGetBossDeckName(node, out ProgressionHandler.DeckName deck) && deck == boss) ? 2 : 0;
    }

    /// <summary>
    /// Two different act 1 bosses. While any of them still holds a boon the player hasn't unlocked, one of the two is
    /// always offered, so an unlock is never out of reach. Bosses whose boons the run starts with aren't on the map.
    /// </summary>
    public static List<EncounterType> DrawActOne(CustomRandom rng) => Draw(2, ActOne, rng);

    /// <summary>The one boss that closes act 2, by the same rules: every road leads to it.</summary>
    public static List<EncounterType> DrawActTwo(CustomRandom rng) => Draw(1, ActTwo, rng);

    static List<EncounterType> Draw(int count, EncounterType[] act, CustomRandom rng)
    {
        HashSet<EncounterType> leftOut = BossBoons.BossesLeftOut();
        List<EncounterType> stillLocked = BossBoons.BossesStillLocked();
        var pool = new List<EncounterType>();
        foreach (EncounterType boss in act)
            if (!leftOut.Contains(boss)) pool.Add(boss);
        return Draw(count, pool, pool.FindAll(stillLocked.Contains), rng);
    }

    static List<EncounterType> Draw(int count, List<EncounterType> pool, List<EncounterType> oneOfFirst, CustomRandom rng)
    {
        var drawn = new List<EncounterType>();
        while (drawn.Count < count && pool.Count > 0)
        {
            List<EncounterType> choices = drawn.Count == 0 && oneOfFirst.Count > 0 ? oneOfFirst : pool;
            EncounterType pick = choices[rng.Next(0, choices.Count)];
            pool.Remove(pick);
            drawn.Insert(rng.Next(0, drawn.Count + 1), pick);
        }
        return drawn;
    }
}
