using System;
using System.Collections.Generic;

/// <summary>
/// One god's starting devotion: the ritual, a line saying how it plays, and the cards it can come with. Every pool has the
/// same shape, so any two devotions are a fair choice, and a run draws one card from each of the three groups:
/// - Synergy: three cards that work with this ritual, and the god's Acolyte (rare).
/// - Cheap: a Price Of card, a Follower and a spell, each 0 or 1 Gold.
/// - Big: three cards of 2 Gold or more, to build towards.
/// </summary>
public sealed class StartingDevotion
{
    public Func<Ritual> Ritual;
    public string Line;
    public Func<Card>[] Synergy;
    public Func<Card>[] Cheap;
    public Func<Card>[] Big;

    /// <summary>Written, but not offered: the ritual isn't safe to hold from the first fight. The entry says why.</summary>
    public bool HeldBack;

    public Func<Card>[][] Groups => new[] { Synergy, Cheap, Big };
}

/// <summary>
/// The starting devotions (Docs/Design/StartingDevotions.md): one for every god's Minor ritual that is cheap enough to use
/// from the first fight (not the Old Ones', not Demeter's). A run is offered three, each with three cards from its pool and
/// a trinket. Hubris rituals and cards are only offered in runs with Hubris on; every other god has at least two cards of
/// the base game in each group, so it stays whole without them. Artemis and Prometheus are written but held back
/// (<see cref="StartingDevotion.HeldBack"/>) until their rituals stop paying for themselves.
/// </summary>
public static class StartingDevotions
{
    public const int Offered = 3;

    public static readonly StartingDevotion[] All =
    {
        new StartingDevotion
        {
            Ritual = () => new ZeusMinor(), Line = "Copy your best Followers",
            Synergy = new Func<Card>[] { () => new Atalanta(), () => new Patroclus(), () => new Endymion(), () => new AcolyteOfZeus() },
            Cheap = new Func<Card>[] { () => new PriceOfReprisal(), () => new Toxotes(), () => new Smite() },
            Big = new Func<Card>[] { () => new Sarpedon(), () => new GoldenHind(), () => new Lightning() },
        },
        new StartingDevotion
        {
            Ritual = () => new HadesMinor(), Line = "Bring back your dead",
            Synergy = new Func<Card>[] { () => new Charon(), () => new Corridor(), () => new Erinyes(), () => new AcolyteOfHades() },
            Cheap = new Func<Card>[] { () => new PriceOfWealth(), () => new TrojanHorse(), () => new Polyandrion() },
            Big = new Func<Card>[] { () => new Vengeance(), () => new Charybdis(), () => new RiverStyx() },
        },
        new StartingDevotion
        {
            Ritual = () => new AphroditeMinor(), Line = "Lure your enemies away",
            Synergy = new Func<Card>[] { () => new Asclepius(), () => new Lamia(), () => new Endymion(), () => new AcolyteOfAphrodite() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Satyr(), () => new Restoration() },
            Big = new Func<Card>[] { () => new Menelaus(), () => new Paris(), () => new Empusa() },
        },
        new StartingDevotion
        {
            Ritual = () => new HermesMinor(), Line = "Steal your opponent's cards",
            Synergy = new Func<Card>[] { () => new Melpomene(), () => new Sphinx(), () => new Thamyris(), () => new AcolyteOfHermes() },
            Cheap = new Func<Card>[] { () => new PriceOfKnowledge(), () => new MareOfDiomedes(), () => new Talaria() },
            Big = new Func<Card>[] { () => new Achilles(), () => new Pyrrhus(), () => new Reflection() },
        },
        new StartingDevotion
        {
            Ritual = () => new HestiaMinor(), Line = "Make a crowd of small Followers strong",
            Synergy = new Func<Card>[] { () => new DragonTeeth(), () => new OracleOfDelphi(), () => new Triptolemus(), () => new AcolyteOfHestia() },
            Cheap = new Func<Card>[] { () => new PriceOfLegacy(), () => new TrojanHorse(), () => new LastingGift() },
            Big = new Func<Card>[] { () => new Agamemnon(), () => new Menelaus(), () => new Hippolyta() },
        },
        new StartingDevotion
        {
            Ritual = () => new ApolloMinor(), Line = "Save up for one great turn",
            Synergy = new Func<Card>[] { () => new Cassandra(), () => new OracleOfDelphi(), () => new Calchas(), () => new AcolyteOfApollo() },
            Cheap = new Func<Card>[] { () => new PriceOfProfit(), () => new Toxotes(), () => new Scry() },
            Big = new Func<Card>[] { () => new Helios(), () => new Sarpedon(), () => new Paris() },
        },
        new StartingDevotion
        {
            Ritual = () => new AresMinor(), Line = "Attack the moment you arrive",
            Synergy = new Func<Card>[] { () => new DragonTeeth(), () => new Patroclus(), () => new Cadmus(), () => new AcolyteOfAres() },
            Cheap = new Func<Card>[] { () => new PriceOfReprisal(), () => new TrojanHorse(), () => new HarpeOfPerseus() },
            Big = new Func<Card>[] { () => new Diomedes(), () => new Agamemnon(), () => new Pyrrhus() },
        },
        new StartingDevotion
        {
            Ritual = () => new MuseMinor(), Line = "Cast spells, draw more",
            Synergy = new Func<Card>[] { () => new Melpomene(), () => new Calchas(), () => new Thamyris(), () => new AcolyteOfTheMuse() },
            Cheap = new Func<Card>[] { () => new PriceOfInspiration(), () => new Siren(), () => new Scry() },
            Big = new Func<Card>[] { () => new Achilles(), () => new Cassandra(), () => new Reflection() },
        },
        new StartingDevotion
        {
            Ritual = () => new PoseidonMinor(), Line = "Drown the weak",
            Synergy = new Func<Card>[] { () => new Drown(), () => new Corridor(), () => new TrojanHorse(), () => new AcolyteOfPoseidon() },
            Cheap = new Func<Card>[] { () => new PriceOfReprisal(), () => new MareOfDiomedes(), () => new ThrowStone() },
            Big = new Func<Card>[] { () => new Charybdis(), () => new Gorgon(), () => new Vengeance() },
        },
        new StartingDevotion
        {
            Ritual = () => new DionysusMinor(), Line = "Give up one Follower for a feast",
            Synergy = new Func<Card>[] { () => new Maenad(), () => new Endymion(), () => new Korybant(), () => new AcolyteOfDionysus() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Satyr(), () => new AgedWine() },
            Big = new Func<Card>[] { () => new Pan(), () => new Medea(), () => new Empusa() },
        },

        // The rituals below come with Hubris.
        new StartingDevotion
        {
            // Held back: it pays for itself without end. The sacrifice gives the Bone back, the Hound's arrival the Crop and
            // its attack the Blood, so one Follower and three offerings win any fight on the first turn.
            HeldBack = true,
            Ritual = () => new ArtemisMinor(), Line = "Trade Followers for Hounds",
            Synergy = new Func<Card>[] { () => new Atalanta(), () => new Endymion(), () => new Adonis(), () => new AcolyteOfArtemis() },
            Cheap = new Func<Card>[] { () => new PriceOfWealth(), () => new Boar(), () => new ReleasePrey() },
            Big = new Func<Card>[] { () => new GoldenHind(), () => new Agamemnon(), () => new Hippolyta() },
        },
        new StartingDevotion
        {
            Ritual = () => new AthenaMinor(), Line = "Send in one hero nobody can hurt",
            Synergy = new Func<Card>[] { () => new HarpeOfPerseus(), () => new Pyrrhus(), () => new Calchas(), () => new AcolyteOfAthena() },
            Cheap = new Func<Card>[] { () => new PriceOfKnowledge(), () => new Chariot(), () => new ShieldOfAjax() },
            Big = new Func<Card>[] { () => new Diomedes(), () => new Achilles(), () => new Gorgon() },
        },
        new StartingDevotion
        {
            Ritual = () => new HecateMinor(), Line = "Throw your hand away for a new one",
            Synergy = new Func<Card>[] { () => new Penelope(), () => new SibylOfCumae(), () => new SibyllineLeaves(), () => new AcolyteOfHecate() },
            Cheap = new Func<Card>[] { () => new PriceOfInspiration(), () => new Strix(), () => new BloodOath() },
            Big = new Func<Card>[] { () => new Medea(), () => new Empusa(), () => new Scylla() },
        },
        new StartingDevotion
        {
            Ritual = () => new HephaestusMinor(), Line = "Arm your Followers for free",
            Synergy = new Func<Card>[] { () => new Asclepius(), () => new Atropos(), () => new Patroclus(), () => new AcolyteOfHephaestus() },
            Cheap = new Func<Card>[] { () => new PriceOfProfit(), () => new Corridor(), () => new HarpeOfPerseus() },
            Big = new Func<Card>[] { () => new Achilles(), () => new Icarus(), () => new Lightning() },
        },
        new StartingDevotion
        {
            Ritual = () => new HeraMinor(), Line = "Keep your offerings for next turn",
            Synergy = new Func<Card>[] { () => new Pithos(), () => new Triptolemus(), () => new Thamyris(), () => new AcolyteOfHera() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Lamia(), () => new LastingGift() },
            Big = new Func<Card>[] { () => new Menelaus(), () => new Hippolyta(), () => new Vengeance() },
        },
        new StartingDevotion
        {
            Ritual = () => new PanMinor(), Line = "Attack more than once",
            Synergy = new Func<Card>[] { () => new Echo(), () => new Maenad(), () => new Pyrrhus(), () => new AcolyteOfPan() },
            Cheap = new Func<Card>[] { () => new PriceOfLegacy(), () => new Satyr(), () => new Panic() },
            Big = new Func<Card>[] { () => new Pan(), () => new GoldenHind(), () => new Sarpedon() },
        },
        new StartingDevotion
        {
            // Prometheus is a Titan and has no Acolyte: he stole the fire from Hephaestus' forge.
            // Held back: it pays for itself without end. The 2 life and the First Flame's 3 damage give back 5 Blood, and
            // casting it gives back the Scroll, so one Blood and one Scroll win any fight on the first turn.
            HeldBack = true,
            Ritual = () => new PrometheusMinor(), Line = "Pay with your life for fire",
            Synergy = new Func<Card>[] { () => new Cadmus(), () => new Korybant(), () => new Atropos(), () => new AcolyteOfHephaestus() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Strix(), () => new Machaira() },
            Big = new Func<Card>[] { () => new Icarus(), () => new Medea(), () => new Lightning() },
        },
    };

    /// <summary>The devotions this run can be offered.</summary>
    public static List<StartingDevotion> Available()
    {
        var available = new List<StartingDevotion>();
        foreach (StartingDevotion devotion in All)
            if (!devotion.HeldBack && (HubrisPools.Active || !(devotion.Ritual() is IHubrisContent))) available.Add(devotion);
        return available;
    }

    /// <summary>One group's cards that this run can be offered.</summary>
    public static List<Card> Pool(Func<Card>[] group)
    {
        var pool = new List<Card>();
        foreach (Func<Card> make in group)
        {
            Card card = make();
            if (HubrisPools.Active || !(card is IHubrisContent)) pool.Add(card);
        }
        return pool;
    }

    /// <summary>One card from each group, Acolytes rarely (HubrisSettings.RareCardWeight). Never the same card twice.</summary>
    public static List<Card> DrawCards(StartingDevotion devotion, CustomRandom rng)
    {
        var cards = new List<Card>();
        foreach (Func<Card>[] group in devotion.Groups)
        {
            List<Card> pool = Pool(group);
            pool.RemoveAll(card => cards.Exists(drawn => drawn.GetType() == card.GetType()));
            cards.Add(pool[HubrisPools.PickIndex(pool, rng)]);
        }
        return cards;
    }

    /// <summary>Every card a devotion can come with, whatever this build or run has switched on.</summary>
    public static List<Card> AllCards()
    {
        var cards = new List<Card>();
        foreach (StartingDevotion devotion in All)
            foreach (Func<Card>[] group in devotion.Groups)
                foreach (Func<Card> make in group) cards.Add(make());
        return cards;
    }
}
