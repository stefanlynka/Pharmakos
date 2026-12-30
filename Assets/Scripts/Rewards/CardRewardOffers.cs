using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Which cards a card reward holds. A fight's come from its enemy's pool; the Archiereus has a mix of its own: 1 or 2
/// Acolytes, 1 or 2 Price Of cards, 1 or 2 scaling cards and exactly one card that costs 4 or more Gold.
/// </summary>
public static class CardRewardOffers
{
    const int MostFromOneGroup = 2;
    const int BigCardGold = 4;

    static readonly Func<Card>[] PriceOfCards =
    {
        () => new PriceOfProfit(), () => new PriceOfKnowledge(), () => new PriceOfInspiration(), () => new PriceOfWealth(),
        () => new PriceOfReprisal(), () => new PriceOfRenewal(), () => new PriceOfLegacy(),
    };

    /// <summary>
    /// The scaling cards (Stefan, 29 Dec 2026): a trigger that other cards can set off several times in one turn, and that
    /// leads to offerings (makes them, or a Follower, a free spell, a life change, Gold or a card that does). They're how a
    /// deck gets to a Hecatomb, so every starting devotion holds one and every fight's rewards can offer one. Not cards that
    /// only grow, nor those that trigger once a turn or once per attack of their own (Golden Hind, Agamemnon).
    /// </summary>
    public static readonly HashSet<Type> ScalingCards = new HashSet<Type>
    {
        typeof(Erinyes), typeof(Melpomene), typeof(Charon), typeof(Sphinx), typeof(Asclepius), typeof(Calchas), typeof(Empusa),
        typeof(Adonis), typeof(Thanatos), typeof(Triptolemus), typeof(Atropos), typeof(Thamyris),
        typeof(Cadmus), typeof(Moros), typeof(Penelope), typeof(SibylOfCumae),
        typeof(Tisiphone),
    };

    public static bool IsPriceOf(Card card) => Array.Exists(PriceOfCards, make => make().GetType() == card.GetType());
    public static bool IsScaling(Card card) => ScalingCards.Contains(card.GetType());
    public static bool IsBig(Card card) => card.Costs.TryGetValue(OfferingType.Gold, out int gold) && gold >= BigCardGold;

    /// <summary>A fight's offer: cards from its pool, none more than maxCopies times. Each is a fresh base copy.</summary>
    public static List<Card> Fight(List<Card> pool, int count, int maxCopies, CustomRandom rng)
    {
        float acolyteChance = HubrisPools.AcolyteChancePerCard(count);
        List<Card> offer = new List<Card>();
        Dictionary<Type, int> copies = new Dictionary<Type, int>();
        while (offer.Count < count)
        {
            List<Card> open = pool.FindAll(card => !copies.TryGetValue(card.GetType(), out int n) || n < maxCopies);
            if (open.Count == 0)
                break;
            Card picked = open[HubrisPools.PickIndex(open, rng, acolyteChance)];
            copies[picked.GetType()] = copies.TryGetValue(picked.GetType(), out int had) ? had + 1 : 1;
            offer.Add(picked.MakeBaseCopy());
        }
        return offer;
    }

    /// <summary>
    /// The Archiereus's offer, all different cards. With six cards, two of the three groups give 2 and one gives 1. A run
    /// without Acolytes (Hubris off) fills their place from the shop's pool.
    /// </summary>
    public static List<Card> Archiereus(List<Card> shopPool, int count, CustomRandom rng)
    {
        List<Card> small = shopPool.FindAll(card => !IsBig(card));
        List<Card>[] groups =
        {
            small.FindAll(card => card is BuiltAcolyte),
            PriceOfCards.Select(make => make()).ToList(),
            small.FindAll(IsScaling),
        };

        List<Card> offer = new List<Card>();
        Take(shopPool.FindAll(IsBig), offer, rng);
        int[] taken = new int[groups.Length];
        for (int i = 0; i < groups.Length; i++)
            if (Take(groups[i], offer, rng)) taken[i]++;

        while (offer.Count < count)
        {
            List<int> open = new List<int>();
            for (int i = 0; i < groups.Length; i++)
                if (taken[i] < MostFromOneGroup && groups[i].Count > 0) open.Add(i);
            if (open.Count == 0) break;
            int group = open[rng.Next(0, open.Count)];
            Take(groups[group], offer, rng);
            taken[group]++;
        }

        List<Card> rest = small.FindAll(card => !(card is BuiltAcolyte) && !IsPriceOf(card) && !IsScaling(card));
        while (offer.Count < count && Take(rest, offer, rng)) { }

        // Mixed up, so the altar doesn't lay the groups out in order.
        for (int i = offer.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            (offer[i], offer[j]) = (offer[j], offer[i]);
        }
        return offer;
    }

    static bool Take(List<Card> from, List<Card> offer, CustomRandom rng)
    {
        if (from.Count == 0) return false;
        int index = HubrisPools.PickIndex(from, rng); // rare cards less often here too
        offer.Add(from[index].MakeBaseCopy());
        from.RemoveAt(index);
        return true;
    }
}
