using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The gods who come down after a Hecatomb (prototype placeholders: decks, health and entering followers are a first
/// guess for playtesting, not designed content; see Docs/Hubris.md). A god fights with its own rituals, from
/// RitualList by name ("HeraMajor"; a god without one leaves that altar empty). <see cref="Dress"/> turns the enemy
/// player into the god in place, so the fight, the player's board and every ID the view holds stay as they are.
/// </summary>
public static class HubrisGods
{
    /// <summary>A god's health: HubrisSettings.GodHealth, plus GodHealthStep for every god already come down this run.</summary>
    public static int Health(int crossingsBefore) => HubrisRules.GodHealth + HubrisRules.GodHealthStep * crossingsBefore;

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
    }

    /// <summary>
    /// Zeus by Hecatomb: his first, second, and third (and later) coming this run. Each brings a wider row, a deck with
    /// fewer shields and more monsters, and more Gold to play it with. His storm gathers every
    /// other turn the first time, every turn after that, and never on the turn he arrives.
    /// Declared before <see cref="gods"/>, which reads it as it initialises.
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

    // Card class names (CardList, ZeusCards). "Name*3" is three copies. Zeus's decks
    // are in zeusTiers (Docs/Design/HubrisContent.md Z2); the others are still placeholders.
    static readonly Dictionary<string, GodDef> gods = new Dictionary<string, GodDef>
    {
        ["Zeus"] = zeusTiers[0],
        ["Hera"] = new GodDef
        {
            Deck = new[] { "Hydra", "NemeanLion", "Lamia*2", "Peltast*3", "Hoplite*3", "Smite*2", "Blessing*3", "Confusion*2", "Vengeance" },
            Entering = new[] { "NemeanLion", "Lamia" },
        },
        ["Athena"] = new GodDef
        {
            Deck = new[] { "Hoplite*3", "Phalangite*3", "ShieldOfAjax*2", "Odysseus", "Diomedes", "Gorgon", "Thureophoros*2", "Scry*2", "Blessing*2", "Smite" },
            Entering = new[] { "Gorgon", "Hoplite" },
        },
        ["Poseidon"] = new GodDef
        {
            Deck = new[] { "Nereid*3", "Scylla", "Charybdis", "Drown*2", "Cyclops*2", "Pegasus", "Peltast*3", "Scry*2", "Smite*2" },
            Entering = new[] { "Scylla", "Nereid" },
        },
        ["Hades"] = new GodDef
        {
            Deck = new[] { "Shade*3", "Charon", "Cerberus", "Keres*2", "Erinyes*2", "Haunt*3", "StygianPact*2", "Ataphoi*2", "Phantasma*2" },
            Entering = new[] { "Cerberus", "Shade" },
        },
        ["Demeter"] = new GodDef
        {
            Deck = new[] { "Satyr*3", "Boar*3", "Pan", "Maenad*2", "Restoration*3", "Blessing*2", "Sheep*2", "Endymion" },
            Entering = new[] { "Boar", "Pan" },
        },
        ["Hermes"] = new GodDef
        {
            Deck = new[] { "Ekdromos*3", "Hippeis*3", "Talaria*3", "Herald*3", "Pegasus*2", "Peltast*3", "Confusion*2" },
            Entering = new[] { "Hippeis", "Ekdromos" },
        },
        ["Apollo"] = new GodDef
        {
            Deck = new[] { "Toxotes*3", "OracleOfDelphi", "Pytho", "Asclepius", "Cassandra", "Calchas", "Melpomene", "Podalirius", "Scry*3", "Blessing*2", "Smite*2", "PropheticDraught*2" },
            Entering = new[] { "Pytho", "Toxotes" },
        },
        ["Ares"] = new GodDef
        {
            Deck = new[] { "Myrmidon*3", "Hippeis*2", "Phalangite*3", "Amazon*2", "Hippolyta", "DragonTeeth*2", "Roar*2", "Smite*2", "Achilles" },
            Entering = new[] { "Achilles", "Myrmidon" },
        },
    };

    /// <summary>
    /// Turns the live enemy player into the god, in place (its ID and view stay): its lasting effects, delayed actions,
    /// hand, deck and discard go; the god's health, rituals and deck come in. Returns the god's entering followers
    /// (not yet initialised or summoned) and the old hand (for the view to remove).
    /// </summary>
    public static void Dress(Player enemy, string god, int crossingsBefore, out List<Follower> entering, out List<Card> removedHand)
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

        enemy.LoadDetails(Build(god, crossingsBefore), 1);
        enemy.MinorRitual?.Init(enemy);
        enemy.MajorRitual?.Init(enemy);
        enemy.LoadDeck(enemy.DeckBlueprint);

        foreach (OfferingType type in new List<OfferingType>(enemy.Offerings.Keys))
            enemy.Offerings[type] = 0;
        enemy.Offerings[OfferingType.Gold] = enemy.GoldPerTurn;
        foreach (OfferingType type in new List<OfferingType>(enemy.FollowerCostReductions.Keys))
            enemy.FollowerCostReductions[type] = 0;
        foreach (OfferingType type in new List<OfferingType>(enemy.RitualCostReductions.Keys))
            enemy.RitualCostReductions[type] = 0;
        enemy.TurnNumber = 0;
        enemy.TwistOfFateFirstTurn = TwistFirstTurn;
        enemy.CurrentHeartStrings = 0;
        enemy.ApplyTrinketBuffs();

        // The god's own rule. Added without View.UpdatePlayerBuffs: the model runs ahead of the arrival, and the
        // arrival animation refreshes the buff icons once the god is on screen.
        StaticPlayerEffect rule = GodRule(enemy, god, crossingsBefore);
        if (rule != null)
        {
            enemy.PlayerEffects.Add(rule);
            rule.Apply();
        }

        entering = new List<Follower>(enemy.StartingBattleRow);
    }

    /// <summary>The rule a god fights with (Z0, Z3), or null. Zeus: the Tallest Tree, +1 damage per earlier Hecatomb.</summary>
    public static StaticPlayerEffect GodRule(Player god, string name, int crossingsBefore)
    {
        switch (name)
        {
            case "Zeus": return new TallestTreeEffectDef(god, TallestTreeDamage(crossingsBefore));
            default: return null;
        }
    }

    /// <summary>The Tallest Tree's damage: 5, +1 for every god already come down this run.</summary>
    public static int TallestTreeDamage(int crossingsBefore) => 5 + crossingsBefore;

    static PlayerDetails Build(string god, int crossingsBefore)
    {
        if (!gods.ContainsKey(god))
            Debug.LogWarning("Hubris: no placeholder deck for " + god + "; using Zeus's.");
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
        details.MinorRituals[1] = MakeRitual(god + "Minor");
        details.MajorRituals[1] = MakeRitual(god + "Major");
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

    /// <summary>A god's ritual by class name ("ZeusMajor"), or null if it has none.</summary>
    public static Ritual GodRitual(string className) => MakeRitual(className);

    static GodDef Def(string god, int crossingsBefore)
    {
        if (god != "Zeus" && gods.TryGetValue(god, out GodDef def))
            return def;
        return zeusTiers[Mathf.Clamp(crossingsBefore, 0, zeusTiers.Length - 1)];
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
    /// The god's face for the enemy portrait, sized to worldSize units across (the old portrait's size): its ritual's
    /// painting (Images/Rituals/{God}Major, else Minor), else its sigil. A placeholder until gods have portraits.
    /// </summary>
    public static Sprite Portrait(string god, float worldSize)
    {
        Sprite art = Resources.Load<Sprite>("Images/Rituals/" + god + "Major");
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
