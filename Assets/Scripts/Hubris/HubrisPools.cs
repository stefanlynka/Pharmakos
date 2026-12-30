using System;
using System.Collections.Generic;

/// <summary>A card that turns up less often in card rewards and the shop (HubrisSettings.RareCardWeight).</summary>
public interface IRareCard { }

/// <summary>
/// How the Hubris prototype changes what a run can offer (Docs/Design/HubrisContent.md §17.8, §17.9). Only while
/// <see cref="HubrisRules.Enabled"/>: release builds (Hubris off) keep today's pools and draws exactly, RNG calls included.
/// - Cuts: cards that make nothing extra and trigger nothing leave the player's rewards and the shop (enemies keep them).
/// - Homes: built Hubris cards join a fight's rewards or two (and so the shop). Bosses give no cards, so none lives there.
/// - General: built Acolytes join every fight's rewards and the shop.
/// - Rituals: built Hubris rituals join the temples' offers.
/// - Rarity: IRareCard cards weigh HubrisSettings.RareCardWeight against 1 for the rest. All the Acolytes together are
///   HubrisSettings.AcolyteChance of the shop's draws, and in HubrisSettings.AcolyteRewardChance of the card rewards.
/// Add a card here once it's built (a draft has no effect and must never reach a run).
/// </summary>
public static class HubrisPools
{
    static readonly HashSet<Type> Cut = new HashSet<Type>
    {
        typeof(Cyclops), typeof(Hector), typeof(NemeanLion), typeof(Minotaur),
        typeof(Hydra), typeof(Rat), typeof(Nereid), typeof(Podalirius),
    };

    static readonly Dictionary<ProgressionHandler.DeckName, Func<Card>[]> Homes =
        new Dictionary<ProgressionHandler.DeckName, Func<Card>[]>
    {
        [ProgressionHandler.DeckName.Delphi] = new Func<Card>[] { () => new Atropos(), () => new Thamyris(), () => new SibylOfCumae(), () => new SibyllineLeaves() },
        [ProgressionHandler.DeckName.Cyclops] = new Func<Card>[] { () => new Machaira(), () => new AgedWine() },
        [ProgressionHandler.DeckName.Labyrinth] = new Func<Card>[] { () => new Cadmus(), () => new BloodDebt(), () => new Pithos() },
        [ProgressionHandler.DeckName.Hunt] = new Func<Card>[] { () => new Hygieia(), () => new Echo(), () => new Persephone() },
        [ProgressionHandler.DeckName.SeasideCliffs] = new Func<Card>[] { () => new Nekyia(), () => new Penelope(), () => new Hesperus() },
        [ProgressionHandler.DeckName.Caves] = new Func<Card>[] { () => new Strix(), () => new Eileithyia(), () => new Pomegranate() },
        [ProgressionHandler.DeckName.Trials] = new Func<Card>[] { () => new Ichor(), () => new BloodOath(), () => new Eosphorus(), () => new SealedProphecy(), () => new Thanatos() },
        [ProgressionHandler.DeckName.Troy] = new Func<Card>[] { () => new Polyandrion(), () => new Moros(), () => new PyreOfPatroclus() },
        [ProgressionHandler.DeckName.Bacchanalia] = new Func<Card>[] { () => new Triptolemus(), () => new Korybant(), () => new Adonis() },
        // The fights of the content push: a scaling card for each that has none of the base game's (CardRewardOffers.ScalingCards).
        [ProgressionHandler.DeckName.Calydon] = new Func<Card>[] { () => new Adonis() },
        [ProgressionHandler.DeckName.Colchis] = new Func<Card>[] { () => new Cadmus() },
        [ProgressionHandler.DeckName.Aeaea] = new Func<Card>[] { () => new Penelope() },
        [ProgressionHandler.DeckName.Tartarus] = new Func<Card>[] { () => new Thanatos() },
        [ProgressionHandler.DeckName.HouseOfSleep] = new Func<Card>[] { () => new Moros() },
        [ProgressionHandler.DeckName.HundredHanders] = new Func<Card>[] { () => new Atropos() },
    };

    static readonly Func<Card>[] General =
    {
        () => new AcolyteOfZeus(), () => new AcolyteOfAphrodite(), () => new AcolyteOfHades(),
        () => new AcolyteOfHermes(), () => new AcolyteOfHestia(), () => new AcolyteOfHera(),
        () => new AcolyteOfHecate(), () => new AcolyteOfAthena(), () => new AcolyteOfAres(), () => new AcolyteOfApollo(),
        () => new AcolyteOfDemeter(), () => new AcolyteOfHephaestus(), () => new AcolyteOfPoseidon(),
        () => new AcolyteOfDionysus(), () => new AcolyteOfTheMuse(), () => new AcolyteOfTheOldOnes(),
        () => new AcolyteOfArtemis(), () => new AcolyteOfPan(),
    };

    static readonly Func<Trinket>[] Trinkets =
    {
        () => new LekythosTrinket(), () => new WatersOfLetheTrinket(), () => new HecatesTorchTrinket(),
        () => new CrossroadsOfferingTrinket(), () => new KernosTrinket(), () => new CastalianSpringTrinket(),
        () => new AmaltheasHornTrinket(), () => new KnisaTrinket(),
    };

    static readonly Func<Ritual>[] Rituals = 
    {
        () => new HecateMinor(), () => new HecateMajor(), () => new PanMinor(), () => new PanMajor(),
        () => new ArtemisMinor(), () => new ArtemisMajor(), () => new AthenaMinor(), () => new DionysusMajor(),
        () => new HephaestusMinor(), () => new HeraMinor(), () => new HestiaMajor(), () => new MuseMajor(),
        () => new PrometheusMinor(),
    };

    public static bool Active => HubrisRules.Enabled;

    /// <summary>Whether a Hubris run can offer this card (in a fight's rewards or the shop), whatever Hubris is now.</summary>
    public static bool CanOffer(Type cardType)
    {
        foreach (Func<Card>[] home in Homes.Values)
            foreach (Func<Card> make in home)
                if (make().GetType() == cardType) return true;
        foreach (Func<Card> make in General)
            if (make().GetType() == cardType) return true;
        return GodRewards.CanOffer(cardType);
    }

    /// <summary>One fight's card rewards.</summary>
    public static void AdjustRewards(List<Card> pool, ProgressionHandler.DeckName deck)
    {
        if (!Active) return;
        pool.RemoveAll(card => card == null || Cut.Contains(card.GetType()));
        if (Homes.TryGetValue(deck, out Func<Card>[] home)) AddMissing(pool, home);
        AddMissing(pool, General);
    }

    /// <summary>The shop's card pool (every fight's rewards).</summary>
    public static void AdjustShop(List<Card> pool)
    {
        if (!Active) return;
        pool.RemoveAll(card => card == null || Cut.Contains(card.GetType()));
        foreach (Func<Card>[] home in Homes.Values) AddMissing(pool, home);
        AddMissing(pool, General);
        GodRewards.AddBeatenGodCards(pool);
    }

    /// <summary>The run's trinket pool, at run start.</summary>
    public static void AdjustTrinkets(List<Trinket> pool)
    {
        if (!Active) return;
        foreach (Func<Trinket> make in Trinkets)
        {
            Trinket trinket = make();
            if (!pool.Exists(t => t != null && t.GetType() == trinket.GetType())) pool.Add(trinket);
        }
    }

    /// <summary>The rituals a temple can offer.</summary>
    public static void AdjustRituals(List<Ritual> pool)
    {
        if (!Active) return;
        foreach (Func<Ritual> make in Rituals) pool.Add(make());
    }

    /// <summary>
    /// An index into the pool for the next card offered. With Hubris off it's the old uniform draw (one rng.Next);
    /// with it on, rare cards are weighted down. No acolyteChance given: the shop's.
    /// </summary>
    public static int PickIndex(List<Card> pool, CustomRandom rng, float? acolyteChance = null)
    {
        if (!Active) return rng.Next(0, pool.Count);

        // Whole-number weights drawn with rng.Next: CustomRandom.NextDouble only reaches ~1e-9.
        HubrisSettings settings = HubrisSettings.Get();
        int rareWeight = Math.Max(1, (int)Math.Round(settings.RareCardWeight * CommonWeight));
        int acolytes = 0, others = 0;
        foreach (Card card in pool)
        {
            if (card is BuiltAcolyte) acolytes++;
            else others += Weight(card, rareWeight, 0);
        }
        int acolyteWeight = rareWeight;
        if (acolytes > 0 && others > 0)
        {
            float chance = acolyteChance ?? settings.AcolyteChance;
            float share = chance / (1f - chance);
            acolyteWeight = Math.Min(rareWeight, (int)Math.Round(others * share / acolytes));
        }

        int total = others + acolytes * acolyteWeight;
        int roll = rng.Next(0, total);
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= Weight(pool[i], rareWeight, acolyteWeight);
            if (roll < 0) return i;
        }
        return pool.Count - 1;
    }

    /// <summary>
    /// How often each card of a reward must be an Acolyte, for HubrisSettings.AcolyteRewardChance of the rewards to hold
    /// at least one.
    /// </summary>
    public static float AcolyteChancePerCard(int cardsOffered) => !Active || cardsOffered <= 0
        ? 0f
        : 1f - (float)Math.Pow(1f - HubrisSettings.Get().AcolyteRewardChance, 1.0 / cardsOffered);

    const int CommonWeight = 30000;

    static int Weight(Card card, int rareWeight, int acolyteWeight) =>
        card is BuiltAcolyte ? acolyteWeight : card is IRareCard ? rareWeight : CommonWeight;

    static void AddMissing(List<Card> pool, Func<Card>[] makers)
    {
        foreach (Func<Card> make in makers)
        {
            Card card = make();
            if (!pool.Exists(c => c != null && c.GetType() == card.GetType())) pool.Add(card);
        }
    }
}
