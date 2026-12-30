using System;
using System.Collections.Generic;
using System.Linq;

// The starting devotions' pools (StartingDevotions, Docs/Design/StartingDevotions.md): every god's has the same shape.
public static partial class HubrisContentTests
{
    static void EveryDevotionHasTheSameShape(Bench b)
    {
        foreach (StartingDevotion devotion in StartingDevotions.All)
        {
            Ritual ritual = devotion.Ritual();
            string god = ritual.GetType().Name;
            List<Card> synergy = Cards(devotion.Synergy), cheap = Cards(devotion.Cheap), scaling = Cards(devotion.Scaling);
            b.Check(!string.IsNullOrEmpty(devotion.Line), god + " has no line");
            b.Check(ritual.Costs.Values.Sum() <= 7, god + " costs too much to start with");
            b.Check(synergy.Count == 4 && cheap.Count == 3 && scaling.Count == 3, god + " counts");
            b.Eq(synergy.Count(card => card is IRareCard), 1, god + " Acolytes");
            b.Eq(cheap.Count(card => card.GetType().Name.StartsWith("PriceOf")), 1, god + " Price Of cards");
            b.Eq(cheap.Count(card => card is Follower), 1, god + " cheap Followers");
            b.Check(cheap.All(card => card.Costs[OfferingType.Gold] <= 1), god + " cheap costs");
            b.Check(scaling.All(CardRewardOffers.IsScaling), god + " has a scaling card that isn't one");

            List<Card> all = synergy.Concat(cheap).Concat(scaling).ToList();
            b.Check(all.All(card => card.Costs[OfferingType.Gold] <= 4), god + " has a card over 4 Gold");
            b.Eq(all.Select(card => card.GetType()).Distinct().Count(), all.Count, god + " repeats a card");
            foreach (Card card in all)
            {
                b.Check(!(card is IDraftContent) && !(card is IActContent), god + ": " + card.GetType().Name + " can't be in a pool");
                if (card is IHubrisContent) b.Check(HubrisPools.CanOffer(card.GetType()), god + ": no run offers " + card.GetType().Name);
            }
            if (ritual is IHubrisContent) continue;
            foreach (List<Card> group in new[] { synergy, cheap, scaling })
                b.Check(group.Count(card => !(card is IHubrisContent)) >= 2, god + " needs two base cards in each group");
        }
    }

    static void DevotionsDrawOneOfEach(Bench b)
    {
        var rng = new CustomRandom(12345);
        foreach (StartingDevotion devotion in StartingDevotions.Available())
        {
            var seen = new HashSet<Type>();
            for (int i = 0; i < 200; i++)
            {
                List<Card> cards = StartingDevotions.DrawCards(devotion, rng);
                b.Check(cards.Count == 3 && cards.Select(card => card.GetType()).Distinct().Count() == 3, devotion.Line + ": three different cards");
                b.Check(cards.Exists(CardRewardOffers.IsScaling), devotion.Line + ": no scaling card");
                foreach (Card card in cards) seen.Add(card.GetType());
            }
            b.Eq(seen.Count, devotion.Groups.Sum(group => StartingDevotions.Pool(group).Count), devotion.Line + ": cards seen in 200 draws");
        }
    }

    static List<Card> Cards(Func<Card>[] group) => group.Select(make => make()).ToList();
}
