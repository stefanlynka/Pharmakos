using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The gods who come down after a Hecatomb: Zeus (Docs/Design/HubrisContent.md Z2), Ares, Apollo, Poseidon and Aphrodite
/// (Docs/Design/GodFights.md), each with three strengths, by Hecatomb. The rituals below are data only since 27 Dec 2026:
/// no enemy gets any (Player.LoadDetails), gods included. <see cref="Dress"/> turns the enemy
/// player into the god in place, so the fight, the player's board and every ID the view holds stay as they are.
/// </summary>
public static class HubrisGods
{
    /// <summary>A god's health: HubrisSettings.GodHealth, plus GodHealthStep for every god already come down this run.</summary>
    public static int Health(int crossingsBefore) => crossingsBefore == TutorialTier ? HubrisRules.TutorialGodHealth
        : HubrisRules.GodHealth + HubrisRules.GodHealthStep * crossingsBefore;

    /// <summary>Passed as crossingsBefore: the gentle Ares of the tutorial's first Hecatomb (TutorialHecatomb).</summary>
    public const int TutorialTier = -1;

    /// <summary>A god plays no Twist of Fate on the turn it arrives.</summary>
    public const int TwistFirstTurn = 2;

    class GodDef
    {
        public string[] Deck;
        public string[] Entering;
        /// <summary>The hand the god comes down with instead of a draw (card class names; null = draw as usual).</summary>
        public string[] OpeningHand;
        /// <summary>Its Twist of Fate buffs and how often (in its own turns) the card comes; none by default.</summary>
        public Func<Trinket>[] TwistBuffs;
        public int TwistInterval = 99;
        public int GoldPerTurn = 5;
        /// <summary>Comes down without its Major ritual (that altar is empty).</summary>
        public bool NoMajor;
        /// <summary>And without its Minor.</summary>
        public bool NoMinor;
    }

    /// <summary>
    /// The tutorial's Ares: a small row, little Gold, no rituals and no Twist of Fate, but his own rule, so the first god
    /// a player meets already fights unlike anyone else. One killer and one weak body: Bloodlust makes the order you
    /// kill them in matter. Meant to fall in two or three turns.
    /// </summary>
    static readonly GodDef aresTutorial = new GodDef
    {
        Deck = new[] { "Peltast*4", "Hoplite*3", "Ekdromos*2", "Amazon" },
        Entering = new[] { "Peltast", "Amazon" },
        OpeningHand = new[] { "Hoplite" },
        GoldPerTurn = 1,
        NoMajor = true,
        NoMinor = true,
    };

    /// <summary>
    /// Zeus by Hecatomb: his first, second, and third (and later) coming this run. Each brings a wider row, a deck with
    /// fewer shields and more monsters, and more Gold to play it with. His storm gathers every
    /// other turn the first time, every turn after that, and never on the turn he arrives.
    /// The tiers are declared before <see cref="gods"/>, which reads them as it initialises.
    /// </summary>
    static readonly GodDef[] zeusTiers =
    {
        new GodDef
        {
            Deck = new[] { "EagleOfZeus*4", "Thureophoros*2", "Ganymede", "Nike", "Brontes", "Steropes", "WhiteBull", "Thunderclap*2", "ShieldOfAjax", "Smite", "Lightning" },
            Entering = new[] { "Thureophoros", "EagleOfZeus", "Nike", "EagleOfZeus", "Thureophoros" },
            OpeningHand = new[] { "Lightning" },
            TwistBuffs = new Func<Trinket>[] { () => new GatheringStormTrinket() },
            TwistInterval = 2,
        },
        new GodDef
        {
            Deck = new[] { "EagleOfZeus*4", "Thureophoros", "Nike", "Brontes*2", "Steropes*2", "WhiteBull*2", "AcolyteOfZeus", "Thunderclap*2", "Lightning*2" },
            Entering = new[] { "Thureophoros", "EagleOfZeus", "Brontes", "Nike", "EagleOfZeus", "Thureophoros" },
            OpeningHand = new[] { "Lightning", "Thunderclap" },
            TwistBuffs = new Func<Trinket>[] { () => new GatheringStormTrinket() },
            TwistInterval = 1,
            GoldPerTurn = 6,
        },
        new GodDef
        {
            Deck = new[] { "EagleOfZeus*3", "Nike*2", "Brontes*2", "Steropes*2", "WhiteBull*3", "AcolyteOfZeus*2", "Thunderclap*2", "Lightning*2" },
            Entering = new[] { "Thureophoros", "WhiteBull", "Brontes", "Nike", "Steropes", "EagleOfZeus", "Thureophoros" },
            OpeningHand = new[] { "Lightning", "Lightning", "Thunderclap" },
            TwistBuffs = new Func<Trinket>[] { () => new GatheringStormTrinket() },
            TwistInterval = 1,
            GoldPerTurn = 7,
        },
    };

    /// <summary>
    /// Ares (Docs/Design/GodFights.md, AR3): fast and fragile. No Major at his first coming: the AI recasts a lasting
    /// ritual whenever it can pay and the copies stack, so with Bloodlust it could clear a row in one turn.
    /// </summary>
    static readonly GodDef[] aresTiers =
    {
        new GodDef
        {
            Deck = new[] { "Amazon*3", "Ekdromos*3", "Hoplite*2", "MareOfDiomedes", "Hippolyta", "Eris", "DragonOfAres", "DragonTeeth*2", "HarpeOfPerseus", "Roar" },
            Entering = new[] { "Phobos", "Hoplite", "Amazon", "Hoplite", "Deimos" },
            OpeningHand = new[] { "DragonTeeth" },
            TwistBuffs = new Func<Trinket>[] { () => new DrumsOfWarTrinket() },
            TwistInterval = 3,
            NoMajor = true,
        },
        new GodDef
        {
            Deck = new[] { "Amazon*3", "Ekdromos*2", "MareOfDiomedes*2", "Phobos", "Deimos", "Hippolyta", "Eris", "DragonOfAres*2", "AcolyteOfAres", "DragonTeeth*2", "Roar" },
            Entering = new[] { "Phobos", "Hoplite", "Amazon", "DragonOfAres", "Amazon", "Deimos" },
            OpeningHand = new[] { "Roar", "HarpeOfPerseus" },
            TwistBuffs = new Func<Trinket>[] { () => new DrumsOfWarTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 6,
        },
        new GodDef
        {
            Deck = new[] { "Amazon*3", "MareOfDiomedes*2", "Phobos", "Deimos", "Hippolyta*2", "Eris", "DragonOfAres*3", "AcolyteOfAres*2", "DragonTeeth*2", "Roar" },
            Entering = new[] { "Phobos", "Amazon", "DragonOfAres", "Amazon", "DragonOfAres", "Hoplite", "Deimos" },
            OpeningHand = new[] { "Roar", "Hippolyta", "HarpeOfPerseus" },
            TwistBuffs = new Func<Trinket>[] { () => new DrumsOfWarTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 7,
        },
    };

    /// <summary>Apollo (Docs/Design/GodFights.md, AP3): slow and tightening; the sickness is the clock.</summary>
    static readonly GodDef[] apolloTiers =
    {
        new GodDef
        {
            Deck = new[] { "Toxotes*4", "Paris", "Rat*3", "Cassandra", "OracleOfDelphi", "Chryses", "Blessing*2", "SibyllineLeaves", "Scry", "ArrowsOfSmintheus" },
            Entering = new[] { "Paris", "Rat", "Cassandra", "Toxotes", "OracleOfDelphi" },
            OpeningHand = new[] { "Blessing" }, // Paean
            TwistBuffs = new Func<Trinket>[] { () => new NineDaysTrinket() },
            TwistInterval = 3,
        },
        new GodDef
        {
            Deck = new[] { "Toxotes*3", "Paris*2", "Rat*2", "Cassandra", "OracleOfDelphi", "Chryses", "AcolyteOfApollo", "Helios", "Blessing*2", "SibyllineLeaves*2", "ArrowsOfSmintheus" },
            Entering = new[] { "Paris", "Toxotes", "Asclepius", "Melpomene", "Cassandra", "OracleOfDelphi" },
            OpeningHand = new[] { "Chryses" },
            TwistBuffs = new Func<Trinket>[] { () => new NineDaysTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 6,
        },
        new GodDef
        {
            Deck = new[] { "Toxotes*2", "Paris*3", "Rat", "Cassandra", "Chryses*2", "AcolyteOfApollo*2", "Helios", "Blessing*2", "SibyllineLeaves*2", "ArrowsOfSmintheus*2" },
            Entering = new[] { "Paris", "Toxotes", "Melpomene", "Asclepius", "Cassandra", "Paris", "OracleOfDelphi" },
            OpeningHand = new[] { "Chryses", "Blessing", "SibyllineLeaves" },
            TwistBuffs = new Func<Trinket>[] { () => new NineDaysTrinket() },
            TwistInterval = 1,
            GoldPerTurn = 7,
        },
    };

    /// <summary>
    /// Poseidon: big bodies that stand above his own Tide. No Major at his first coming, as Ares; from the second his deck
    /// has the sacrifices it needs.
    /// </summary>
    static readonly GodDef[] poseidonTiers =
    {
        new GodDef
        {
            Deck = new[] { "Hippocamp*3", "Nereid*3", "Siren*2", "Cyclops*2", "Charybdis*2", "Triton", "Drown*3" },
            Entering = new[] { "Siren", "Hippocamp", "Cetus", "Hippocamp", "Siren" },
            OpeningHand = new[] { "Drown" },
            TwistBuffs = new Func<Trinket>[] { () => new SpringTideTrinket() },
            TwistInterval = 3,
            NoMajor = true,
        },
        new GodDef
        {
            Deck = new[] { "Hippocamp*3", "Nereid*3", "Siren", "Cyclops*2", "Charybdis*2", "Triton*2", "AcolyteOfPoseidon", "PriceOfReprisal*2", "Drown" },
            Entering = new[] { "Siren", "Hippocamp", "Cetus", "Triton", "Hippocamp", "Siren" },
            OpeningHand = new[] { "Drown", "Nereid" },
            TwistBuffs = new Func<Trinket>[] { () => new SpringTideTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 6,
        },
        new GodDef
        {
            Deck = new[] { "Hippocamp*4", "Nereid", "Cyclops*2", "Charybdis*2", "Triton*2", "Scylla", "AcolyteOfPoseidon*2", "PriceOfReprisal*2", "Drown*2" },
            Entering = new[] { "Siren", "Hippocamp", "Cetus", "Triton", "Cetus", "Hippocamp", "Siren" },
            OpeningHand = new[] { "Drown", "Drown", "Nereid" },
            TwistBuffs = new Func<Trinket>[] { () => new SpringTideTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 7,
        },
    };

    /// <summary>Aphrodite: small and patient; the army she fights with is mostly yours.</summary>
    static readonly GodDef[] aphroditeTiers =
    {
        new GodDef
        {
            Deck = new[] { "Eros*3", "Lamia*3", "Paris*2", "Adonis*2", "Siren*2", "Helen", "Anteros", "Endymion", "Smite" },
            Entering = new[] { "Lamia", "Eros", "Helen", "Eros", "Paris" },
            OpeningHand = new[] { "Adonis" },
            TwistBuffs = new Func<Trinket>[] { () => new TheGirdleTrinket() },
            TwistInterval = 3,
        },
        new GodDef
        {
            Deck = new[] { "Eros*2", "Lamia*3", "Paris*2", "Adonis*2", "Siren*2", "Helen*2", "Anteros*2", "AcolyteOfAphrodite", "Smite" },
            Entering = new[] { "Lamia", "Eros", "Helen", "Paris", "Eros", "Adonis" },
            OpeningHand = new[] { "Adonis", "Paris" },
            TwistBuffs = new Func<Trinket>[] { () => new TheGirdleTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 6,
        },
        new GodDef
        {
            Deck = new[] { "Eros*2", "Lamia*2", "Paris*3", "Adonis*2", "Helen*3", "Anteros*3", "AcolyteOfAphrodite*2", "Smite" },
            Entering = new[] { "Lamia", "Eros", "Helen", "Paris", "Helen", "Eros", "Adonis" },
            OpeningHand = new[] { "Adonis", "Paris", "Helen" },
            TwistBuffs = new Func<Trinket>[] { () => new TheGirdleTrinket() },
            TwistInterval = 2,
            GoldPerTurn = 7,
        },
    };

    // Card class names; "Name*3" is three copies.
    static readonly Dictionary<string, GodDef[]> gods = new Dictionary<string, GodDef[]>
    {
        ["Zeus"] = zeusTiers,
        ["Ares"] = aresTiers,
        ["Apollo"] = apolloTiers,
        ["Poseidon"] = poseidonTiers,
        ["Aphrodite"] = aphroditeTiers,
    };

    /// <summary>The gods who can come down, in the order one stands in for another (HubrisRules.ComingFor).</summary>
    public static readonly string[] Order = { "Zeus", "Ares", "Apollo", "Poseidon", "Aphrodite" };

    /// <summary>The two gods of the launch content push, which the demo leaves out (ActSettings.NewGodsOn).</summary>
    public static bool IsNew(string god) => god == "Poseidon" || god == "Aphrodite";

    /// <summary>
    /// Turns the live enemy player into the god, in place (its ID and view stay): its lasting effects, delayed actions,
    /// hand, deck and discard go; the god's health, rituals and deck come in. Returns the god's entering followers
    /// (not yet initialised or summoned) and the old hand (for the view to remove).
    /// </summary>
    public static void Dress(Player enemy, string god, int crossingsBefore, out List<Follower> entering, out List<Card> removedHand) =>
        DressAs(enemy, Build(god, crossingsBefore), 1, GodRule(enemy, god, crossingsBefore), out entering, out removedHand);

    /// <summary>The same for whoever these details describe (the Unseen: BossPhases). The rule may be null.</summary>
    public static void DressAs(Player enemy, PlayerDetails details, int pool, StaticPlayerEffect rule, out List<Follower> entering, out List<Card> removedHand)
    {
        GameState state = enemy.GameState;

        // The old enemy's lasting effects (its rituals' buffs, its trinkets) go with it. Unapply isn't relied on
        // elsewhere in the game, so a failure here is logged, not fatal.
        foreach (PlayerEffect effect in new List<PlayerEffect>(enemy.PlayerEffects))
        {
            try { effect.Unapply(); }
            catch (Exception e) { Debug.LogWarning("Hubris: couldn't unapply " + effect.GetType().Name + ": " + e.Message); }
        }
        enemy.PlayerEffects.Clear();
        enemy.StartOfTurnActions.Clear();
        enemy.EndOfTurnActions.Clear();
        enemy.StartOfEveryTurnActions.Clear();
        enemy.EndOfEveryTurnActions.Clear();

        removedHand = new List<Card>(enemy.Hand);
        foreach (Card card in enemy.Hand) state.TargetsByID.Remove(card.ID);
        foreach (Card card in enemy.Deck) state.TargetsByID.Remove(card.ID);
        foreach (Card card in enemy.Graveyard) state.TargetsByID.Remove(card.ID);
        enemy.Hand.Clear();
        enemy.Deck.Clear();
        enemy.Graveyard.Clear();
        if (enemy.MinorRitual != null) state.TargetsByID.Remove(enemy.MinorRitual.ID);
        if (enemy.MajorRitual != null) state.TargetsByID.Remove(enemy.MajorRitual.ID);

        enemy.LoadDetails(details, pool);
        enemy.MinorRitual?.Init(enemy);
        enemy.MajorRitual?.Init(enemy);
        enemy.LoadDeck(enemy.DeckBlueprint);

        foreach (OfferingType type in new List<OfferingType>(enemy.Offerings.Keys))
            enemy.Offerings[type] = 0;
        enemy.Offerings[OfferingType.Gold] = Mathf.Min(enemy.GoldPerTurn, Player.MaxGold);
        foreach (OfferingType type in new List<OfferingType>(enemy.FollowerCostReductions.Keys))
            enemy.FollowerCostReductions[type] = 0;
        foreach (OfferingType type in new List<OfferingType>(enemy.RitualCostReductions.Keys))
            enemy.RitualCostReductions[type] = 0;
        enemy.TurnNumber = 0;
        enemy.TwistOfFateFirstTurn = Mathf.Max(TwistFirstTurn, enemy.TwistOfFateInterval); // every 3 turns: 3, 6, 9
        enemy.CurrentHeartStrings = 0;
        enemy.ApplyTrinketBuffs();

        // The god's own rule. Added without View.UpdatePlayerBuffs: the model runs ahead of the arrival, and the
        // arrival animation refreshes the buff icons once the god is on screen.
        if (rule != null)
        {
            enemy.PlayerEffects.Add(rule);
            rule.Apply();
        }

        entering = new List<Follower>(enemy.StartingBattleRow);
    }

    /// <summary>The rule a god fights with, or null. Zeus: the Tallest Tree, +1 damage per earlier Hecatomb. Ares: Bloodlust. Apollo: the Far-Shooter. Poseidon: the Tide. Aphrodite: Eyes Only for Her.</summary>
    public static StaticPlayerEffect GodRule(Player god, string name, int crossingsBefore)
    {
        switch (name)
        {
            case "Zeus": return new TallestTreeEffectDef(god, TallestTreeDamage(crossingsBefore));
            case "Ares": return new BloodlustEffectDef(god);
            case "Apollo": return new FarShooterEffectDef(god);
            case "Poseidon": return new TheTideEffectDef(god);
            case "Aphrodite": return new EyesOnlyForHerEffectDef(god);
            default: return null;
        }
    }

    /// <summary>The Tallest Tree's damage: 5, +1 for every god already come down this run.</summary>
    public static int TallestTreeDamage(int crossingsBefore) => 5 + crossingsBefore;

    static PlayerDetails Build(string god, int crossingsBefore)
    {
        if (!gods.ContainsKey(god))
            Debug.LogWarning("Hubris: no deck for " + god + "; using Zeus's.");
        GodDef def = Def(god, crossingsBefore);

        var details = new PlayerDetails
        {
            IsEnemy = true,
            IsFightableEnemy = false,
            IsBoss = true,
            BaseHealth = Health(crossingsBefore),
            CardsPerTurn = 5,
            GoldPerTurn = def.GoldPerTurn,
            PortraitName = "",
            FightDisplayName = HubrisRules.DisplayName(god),
            Pool = 1,
        };
        details.DeckBlueprint[1] = MakeCards(def.Deck);
        details.MinorRituals[1] = MinorRitual(god, crossingsBefore);
        details.MajorRituals[1] = MajorRitual(god, crossingsBefore);
        details.Trinkets[1] = new List<Trinket>();
        details.TwistOfFateBuffs[1] = TwistBuffs(def);
        details.TwistOfFateIntervals[1] = def.TwistInterval;

        var row = new List<Follower>();
        foreach (Card card in MakeCards(def.Entering))
            if (card is Follower follower)
                row.Add(follower);
        details.StartingBattleRow[1] = row;
        return details;
    }

    /// <summary>A fresh copy of the god's deck (DuelSim builds god fights from it).</summary>
    public static List<Card> DeckCards(string god, int crossingsBefore = 0) => MakeCards(Def(god, crossingsBefore).Deck);

    /// <summary>Fresh copies of the followers the god comes down with.</summary>
    public static List<Follower> EnteringFollowers(string god, int crossingsBefore = 0)
    {
        var row = new List<Follower>();
        foreach (Card card in MakeCards(Def(god, crossingsBefore).Entering))
            if (card is Follower follower)
                row.Add(follower);
        return row;
    }

    /// <summary>Fresh copies of the hand the god comes down with, or an empty list if it draws as usual.</summary>
    public static List<Card> OpeningHand(string god, int crossingsBefore = 0) =>
        Def(god, crossingsBefore).OpeningHand != null ? MakeCards(Def(god, crossingsBefore).OpeningHand) : new List<Card>();

    /// <summary>The god's Twist of Fate buffs (fresh) and how often its Twist of Fate comes.</summary>
    public static List<Trinket> TwistBuffs(string god, int crossingsBefore = 0) => TwistBuffs(Def(god, crossingsBefore));
    public static int TwistInterval(string god, int crossingsBefore = 0) => Def(god, crossingsBefore).TwistInterval;
    public static int GoldPerTurn(string god, int crossingsBefore = 0) => Def(god, crossingsBefore).GoldPerTurn;

    static List<Trinket> TwistBuffs(GodDef def)
    {
        var buffs = new List<Trinket>();
        if (def.TwistBuffs != null)
            foreach (Func<Trinket> make in def.TwistBuffs)
                buffs.Add(make());
        return buffs;
    }

    /// <summary>Fresh copies of the rituals a god fights with, or null for an empty altar.</summary>
    public static Ritual MinorRitual(string god, int crossingsBefore = 0) =>
        Def(god, crossingsBefore).NoMinor ? null : MakeRitual(god + "Minor");
    public static Ritual MajorRitual(string god, int crossingsBefore = 0) =>
        Def(god, crossingsBefore).NoMajor ? null : MakeRitual(god + "Major");

    static GodDef Def(string god, int crossingsBefore)
    {
        if (crossingsBefore == TutorialTier)
            return aresTutorial;
        if (!gods.TryGetValue(god, out GodDef[] tiers))
            tiers = zeusTiers;
        return tiers[Mathf.Clamp(crossingsBefore, 0, tiers.Length - 1)];
    }

    static List<Card> MakeCards(string[] entries)
    {
        var cards = new List<Card>();
        foreach (string entry in entries)
        {
            string name = entry;
            int copies = 1;
            int star = entry.IndexOf('*');
            if (star > 0)
            {
                name = entry.Substring(0, star);
                int.TryParse(entry.Substring(star + 1), out copies);
            }

            Type type = typeof(Card).Assembly.GetType(name);
            if (type == null || !typeof(Card).IsAssignableFrom(type))
            {
                Debug.LogWarning("Hubris: no card class " + name);
                continue;
            }
            for (int i = 0; i < copies; i++)
                cards.Add((Card)Activator.CreateInstance(type));
        }
        return cards;
    }

    static Ritual MakeRitual(string className)
    {
        Type type = typeof(Ritual).Assembly.GetType(className);
        if (type == null || !typeof(Ritual).IsAssignableFrom(type))
            return null;
        return (Ritual)Activator.CreateInstance(type);
    }

    /// <summary>
    /// The god's face for the enemy portrait, sized to worldSize units across (the old portrait's size): its own
    /// close-up (Images/Portraits/{God}), else its ritual's painting (Images/Rituals/{God}Major, else Minor), else its sigil.
    /// </summary>
    public static Sprite Portrait(string god, float worldSize)
    {
        Sprite art = Resources.Load<Sprite>("Images/Portraits/" + god);
        if (art == null)
            art = Resources.Load<Sprite>("Images/Rituals/" + god + "Major");
        if (art == null)
            art = Resources.Load<Sprite>("Images/Rituals/" + god + "Minor");
        Texture2D texture = art != null ? art.texture : null;
        if (texture == null)
        {
            RitualTheme theme = Resources.Load<RitualTheme>("Content/RitualThemes/" + god);
            texture = theme != null ? theme.Sigil : null;
        }
        if (texture == null)
            return null;
        float pixelsPerUnit = texture.width / Mathf.Max(0.01f, worldSize);
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }
}
