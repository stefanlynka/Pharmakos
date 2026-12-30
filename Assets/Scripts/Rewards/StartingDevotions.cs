using System;
using System.Collections.Generic;

/// <summary>
/// One god's starting devotion: the ritual, a line saying how it plays, and the cards it can come with. Every pool has the
/// same shape, so any two devotions are a fair choice, and a run draws one card from each of the three groups:
/// - Synergy: three cards that work with this ritual, and the god's Acolyte (rare).
/// - Cheap: a Price Of card, a Follower and a spell, each 0 or 1 Gold.
/// - Scaling: three cards whose trigger can go off several times a turn and leads to offerings (CardRewardOffers.IsScaling),
///   chosen to fit what the ritual costs or does. So every devotion starts the run with a combo to build on.
/// Nothing costs more than 4 Gold.
/// </summary>
public sealed class StartingDevotion
{
    public Func<Ritual> Ritual;
    public string Line;
    public Func<Card>[] Synergy;
    public Func<Card>[] Cheap;
    public Func<Card>[] Scaling;

    /// <summary>Written, but not offered: the ritual isn't safe to hold from the first fight. The entry says why.</summary>
    public bool HeldBack;

    public Func<Card>[][] Groups => new[] { Synergy, Cheap, Scaling };
}

/// <summary>
/// The starting devotions (Docs/Design/StartingDevotions.md): one for every god's Minor ritual that is cheap enough to use
/// from the first fight (not the Old Ones', not Demeter's) and does something on its own (not Hera's). A run is offered
/// three, each with three cards from its pool and a trinket. Hubris rituals and cards are only offered in runs with Hubris
/// on; every other god has at least two cards of the base game in each group, so it stays whole without them. Prometheus is
/// written but held back (<see cref="StartingDevotion.HeldBack"/>) until Stefan says it's safe to start with.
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
            Scaling = new Func<Card>[] { () => new Sphinx(), () => new Erinyes(), () => new Moros() },
        },
        new StartingDevotion
        {
            Ritual = () => new HadesMinor(), Line = "Bring back your dead",
            Synergy = new Func<Card>[] { () => new Corridor(), () => new RiverStyx(), () => new Vengeance(), () => new AcolyteOfHades() },
            Cheap = new Func<Card>[] { () => new PriceOfWealth(), () => new TrojanHorse(), () => new Polyandrion() },
            Scaling = new Func<Card>[] { () => new Erinyes(), () => new Charon(), () => new Thanatos() },
        },
        new StartingDevotion
        {
            Ritual = () => new AphroditeMinor(), Line = "Lure your enemies away",
            Synergy = new Func<Card>[] { () => new Lamia(), () => new Endymion(), () => new Paris(), () => new AcolyteOfAphrodite() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Satyr(), () => new Restoration() },
            Scaling = new Func<Card>[] { () => new Asclepius(), () => new Empusa(), () => new Cadmus() },
        },
        new StartingDevotion
        {
            Ritual = () => new HermesMinor(), Line = "Steal your opponent's cards",
            Synergy = new Func<Card>[] { () => new Reflection(), () => new PropheticDraught(), () => new Pyrrhus(), () => new AcolyteOfHermes() },
            Cheap = new Func<Card>[] { () => new PriceOfKnowledge(), () => new MareOfDiomedes(), () => new Talaria() },
            Scaling = new Func<Card>[] { () => new Melpomene(), () => new Sphinx(), () => new Thamyris() },
        },
        new StartingDevotion
        {
            Ritual = () => new HestiaMinor(), Line = "Make many small Followers strong",
            Synergy = new Func<Card>[] { () => new DragonTeeth(), () => new OracleOfDelphi(), () => new Agamemnon(), () => new AcolyteOfHestia() },
            Cheap = new Func<Card>[] { () => new PriceOfLegacy(), () => new TrojanHorse(), () => new LastingGift() },
            Scaling = new Func<Card>[] { () => new Sphinx(), () => new Melpomene(), () => new Triptolemus() },
        },
        new StartingDevotion
        {
            Ritual = () => new ApolloMinor(), Line = "Save up for one great turn",
            Synergy = new Func<Card>[] { () => new Cassandra(), () => new OracleOfDelphi(), () => new Paris(), () => new AcolyteOfApollo() },
            Cheap = new Func<Card>[] { () => new PriceOfProfit(), () => new Toxotes(), () => new Scry() },
            Scaling = new Func<Card>[] { () => new Calchas(), () => new Asclepius(), () => new Thamyris() },
        },
        new StartingDevotion
        {
            Ritual = () => new AresMinor(), Line = "Attack the moment you arrive",
            Synergy = new Func<Card>[] { () => new DragonTeeth(), () => new Patroclus(), () => new Agamemnon(), () => new AcolyteOfAres() },
            Cheap = new Func<Card>[] { () => new PriceOfReprisal(), () => new TrojanHorse(), () => new HarpeOfPerseus() },
            Scaling = new Func<Card>[] { () => new Calchas(), () => new Erinyes(), () => new Cadmus() },
        },
        new StartingDevotion
        {
            Ritual = () => new MuseMinor(), Line = "Cast spells, draw more",
            Synergy = new Func<Card>[] { () => new Cassandra(), () => new Reflection(), () => new Atalanta(), () => new AcolyteOfTheMuse() },
            Cheap = new Func<Card>[] { () => new PriceOfInspiration(), () => new Siren(), () => new Scry() },
            Scaling = new Func<Card>[] { () => new Melpomene(), () => new Calchas(), () => new Thamyris() },
        },
        new StartingDevotion
        {
            Ritual = () => new PoseidonMinor(), Line = "Drown the weak",
            Synergy = new Func<Card>[] { () => new Drown(), () => new Corridor(), () => new TrojanHorse(), () => new AcolyteOfPoseidon() },
            Cheap = new Func<Card>[] { () => new PriceOfReprisal(), () => new MareOfDiomedes(), () => new ThrowStone() },
            Scaling = new Func<Card>[] { () => new Erinyes(), () => new Melpomene(), () => new Adonis() },
        },
        new StartingDevotion
        {
            Ritual = () => new DionysusMinor(), Line = "Give up one Follower for a feast",
            Synergy = new Func<Card>[] { () => new Maenad(), () => new Endymion(), () => new Korybant(), () => new AcolyteOfDionysus() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Satyr(), () => new AgedWine() },
            Scaling = new Func<Card>[] { () => new Melpomene(), () => new Empusa(), () => new Adonis() },
        },

        // The rituals below come with Hubris.
        new StartingDevotion
        {
            Ritual = () => new ArtemisMinor(), Line = "Trade Followers for Hounds",
            Synergy = new Func<Card>[] { () => new Atalanta(), () => new Endymion(), () => new GoldenHind(), () => new AcolyteOfArtemis() },
            Cheap = new Func<Card>[] { () => new PriceOfWealth(), () => new Boar(), () => new ReleasePrey() },
            Scaling = new Func<Card>[] { () => new Erinyes(), () => new Adonis(), () => new Triptolemus() },
        },
        new StartingDevotion
        {
            Ritual = () => new AthenaMinor(), Line = "Send in one hero nobody can hurt",
            Synergy = new Func<Card>[] { () => new HarpeOfPerseus(), () => new Pyrrhus(), () => new Diomedes(), () => new AcolyteOfAthena() },
            Cheap = new Func<Card>[] { () => new PriceOfKnowledge(), () => new Chariot(), () => new ShieldOfAjax() },
            Scaling = new Func<Card>[] { () => new Calchas(), () => new Asclepius(), () => new Empusa() },
        },
        new StartingDevotion
        {
            Ritual = () => new HecateMinor(), Line = "Throw your hand away for a new one",
            Synergy = new Func<Card>[] { () => new SibyllineLeaves(), () => new PropheticDraught(), () => new Medea(), () => new AcolyteOfHecate() },
            Cheap = new Func<Card>[] { () => new PriceOfInspiration(), () => new Strix(), () => new BloodOath() },
            Scaling = new Func<Card>[] { () => new Penelope(), () => new SibylOfCumae(), () => new Empusa() },
        },
        new StartingDevotion
        {
            Ritual = () => new HephaestusMinor(), Line = "Arm your Followers for free",
            Synergy = new Func<Card>[] { () => new Patroclus(), () => new Achilles(), () => new Icarus(), () => new AcolyteOfHephaestus() },
            Cheap = new Func<Card>[] { () => new PriceOfProfit(), () => new Corridor(), () => new HarpeOfPerseus() },
            Scaling = new Func<Card>[] { () => new Asclepius(), () => new Atropos(), () => new Thamyris() },
        },
        new StartingDevotion
        {
            // Not Moros: each Panic's hit would summon a Doomed, and that pays for the next Panic (up to 5 a turn).
            Ritual = () => new PanMinor(), Line = "Attack more than once",
            Synergy = new Func<Card>[] { () => new Echo(), () => new Maenad(), () => new Pyrrhus(), () => new AcolyteOfPan() },
            Cheap = new Func<Card>[] { () => new PriceOfLegacy(), () => new Satyr(), () => new Panic() },
            Scaling = new Func<Card>[] { () => new Calchas(), () => new Empusa(), () => new Triptolemus() },
        },
        new StartingDevotion
        {
            // Prometheus is a Titan and has no Acolyte: he stole the fire from Hephaestus' forge.
            // Held back while it paid for itself without end. At 2 Blood, 2 Bone and 2 Scroll, with a First Flame that only
            // hits Followers (29 Dec 2026), it no longer does, so it may be ready: Stefan's call.
            HeldBack = true,
            Ritual = () => new PrometheusMinor(), Line = "Pay with your life for fire",
            Synergy = new Func<Card>[] { () => new Korybant(), () => new Icarus(), () => new Lightning(), () => new AcolyteOfHephaestus() },
            Cheap = new Func<Card>[] { () => new PriceOfRenewal(), () => new Strix(), () => new Machaira() },
            Scaling = new Func<Card>[] { () => new Erinyes(), () => new Cadmus(), () => new Atropos() },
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

    /// <summary>One card from each group, rare ones (Acolytes, Erinyes) less often (HubrisSettings.RareCardWeight). Never the same card twice.</summary>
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
