using System.Collections.Generic;
using System.Linq;

// The card rewards after a fight (CardRewardOffers).
public static partial class HubrisContentTests
{
    static void OneCardRewardInThreeHoldsAnAcolyte(Bench b)
    {
        const int offers = 3000;
        var rng = new CustomRandom(4242);
        var progression = new ProgressionHandler();
        foreach (ProgressionHandler.DeckName enemy in new[] { ProgressionHandler.DeckName.Cyclops, ProgressionHandler.DeckName.Troy })
        {
            progression.CurrentEnemy = enemy;
            List<Card> pool = progression.GetPossibleCardRewards();
            int holding = 0;
            for (int i = 0; i < offers; i++)
            {
                List<Card> offer = CardRewardOffers.Fight(pool, 6, 2, rng);
                b.Check(offer.Count == 6 && offer.GroupBy(card => card.GetType()).All(same => same.Count() <= 2), enemy + ": a bad offer");
                if (offer.Exists(card => card is BuiltAcolyte)) holding++;
            }
            float share = holding / (float)offers;
            float want = HubrisPools.Active ? HubrisSettings.Get().AcolyteRewardChance : 0f;
            b.Check(System.Math.Abs(share - want) < 0.04f, enemy + ": Acolytes in " + share + " of rewards, want " + want);
        }
    }

    /// <summary>Erinyes is rare (IRareCard): about a third as often as a common card, in a fight's reward and the Archiereus's.</summary>
    static void ErinyesIsRare(Bench b)
    {
        const int draws = 6000;
        var rng = new CustomRandom(909);
        var progression = new ProgressionHandler { CurrentEnemy = ProgressionHandler.DeckName.Furies };
        List<Card> furies = progression.GetPossibleCardRewards();
        List<Card> shop = progression.GetShopCardPool();
        var sources = new Dictionary<string, (System.Func<List<Card>> draw, System.Type common)>
        {
            ["The Furies"] = (() => CardRewardOffers.Fight(furies, 1, 1, rng), typeof(Megaera)),
            ["Archiereus"] = (() => CardRewardOffers.Archiereus(new List<Card>(shop), 6, rng), typeof(Sphinx)),
        };
        float want = HubrisPools.Active ? HubrisSettings.Get().RareCardWeight : 1f;
        foreach (var source in sources)
        {
            int rare = 0, common = 0;
            for (int i = 0; i < draws; i++)
                foreach (Card card in source.Value.draw())
                {
                    if (card is Erinyes) rare++;
                    else if (card.GetType() == source.Value.common) common++;
                }
            float ratio = rare / (float)System.Math.Max(1, common);
            b.Check(rare > 0 && System.Math.Abs(ratio - want) < 0.12f, source.Key + ": Erinyes " + ratio + " times as often as a common card, want " + want);
        }
    }

    /// <summary>Not in a devotion, nor in act 1's card rewards, shops or Archiereus.</summary>
    static void ErinyesWaitsForActTwo(Bench b)
    {
        b.Check(!StartingDevotions.AllCards().Exists(card => card is Erinyes), "a devotion holds Erinyes");
        var progression = new ProgressionHandler();
        foreach (int floor in new[] { 1, Acts.ActOneBossFloor, Acts.FirstActTwoFloor })
        {
            bool actTwo = floor >= Acts.FirstActTwoFloor;
            progression.CurrentLevel = progression.CurrentFightNumber = floor;
            b.Eq(progression.GetShopCardPoolHere().Exists(card => card is Erinyes), actTwo, "in the shop on floor " + floor);
            bool offered = false;
            foreach (ProgressionHandler.DeckName enemy in new List<ProgressionHandler.DeckName>(progression.DetailsByDeckName.Keys))
            {
                if (!progression.DetailsByDeckName[enemy].IsFightableEnemy) continue;
                progression.CurrentEnemy = enemy;
                offered |= progression.GetPossibleCardRewards().Exists(card => card is Erinyes);
            }
            b.Eq(offered, actTwo && ActSettings.Get().EncountersOn, "in a fight's rewards on floor " + floor);
        }
    }

    /// <summary>Every fight's rewards hold a Price Of card (Stefan, 29 Dec 2026).</summary>
    static void EveryFightCanOfferAPriceOfCard(Bench b)
    {
        var progression = new ProgressionHandler();
        foreach (ProgressionHandler.DeckName enemy in new List<ProgressionHandler.DeckName>(progression.DetailsByDeckName.Keys))
        {
            if (!progression.DetailsByDeckName[enemy].IsFightableEnemy) continue;
            progression.CurrentEnemy = enemy;
            b.Check(progression.GetPossibleCardRewards().Exists(CardRewardOffers.IsPriceOf), enemy + " offers no Price Of card");
        }
    }

    static void PandorasHopeIsNeverSold(Bench b)
    {
        var progression = new ProgressionHandler();
        progression.Reset();
        List<Trinket> stock = progression.GetRandomShopTrinkets(1000);
        b.Check(stock.Count > 10 && !stock.Exists(trinket => trinket is PandorasHopeTrinket), "the shop's trinkets");
    }

    /// <summary>Every fight of this build can offer a common (not rare) scaling card, and every scaling card is offered by a fight. Half of them come with Hubris.</summary>
    static void EveryFightCanOfferAScalingCard(Bench b)
    {
        if (!HubrisPools.Active) return;
        var progression = new ProgressionHandler();
        var offered = new HashSet<System.Type>();
        int fights = 0;
        foreach (ProgressionHandler.DeckName enemy in new List<ProgressionHandler.DeckName>(progression.DetailsByDeckName.Keys))
        {
            if (!progression.DetailsByDeckName[enemy].IsFightableEnemy) continue;
            fights++;
            progression.CurrentEnemy = enemy;
            List<Card> scaling = progression.GetPossibleCardRewards().FindAll(CardRewardOffers.IsScaling);
            b.Check(scaling.Exists(card => !(card is IRareCard)), enemy + " offers no common scaling card");
            foreach (Card card in scaling) offered.Add(card.GetType());
        }
        b.Check(fights >= 9, "only " + fights + " fights");
        foreach (System.Type type in CardRewardOffers.ScalingCards)
        {
            if (typeof(IActContent).IsAssignableFrom(type) && !ActSettings.Get().EncountersOn) continue;
            b.Check(offered.Contains(type), "no fight offers " + type.Name);
        }
    }

    static void ActBossesGiveWhatTheirDescentSays(Bench b)
    {
        Descent before = Descents.ThisRun;
        try
        {
            foreach (Descent descent in new[] { Descent.None, Descent.First, Descent.Second, Descent.Third })
            {
                Descents.Resume(descent);
                bool actOne = descent == Descent.Second || descent == Descent.Third, actTwo = descent == Descent.Third;
                b.Eq(BossBoons.GivenBy(ProgressionHandler.DeckName.Serpent) != null, BossBoons.On && actOne, descent + ": the Serpent's boon");
                b.Eq(BossBoons.GivenBy(ProgressionHandler.DeckName.Judges) != null, BossBoons.On && actTwo, descent + ": the Judges' boon");
                b.Eq(BossBoons.GivenBy(ProgressionHandler.DeckName.Thanatos) != null, BossBoons.On && actTwo, descent + ": Thanatos's boon");
                b.Eq(BossBoons.GivenBy(ProgressionHandler.DeckName.Throne) != null, false, descent + ": the Throne's boon");
                b.Eq(BossBoons.GivesTrinketPick(ProgressionHandler.DeckName.Serpent), false, descent + ": the Serpent's trinkets");
                b.Eq(BossBoons.GivesTrinketPick(ProgressionHandler.DeckName.Judges), actTwo, descent + ": the Judges' trinkets");
            }
        }
        finally { Descents.Resume(before); }
    }

    static void TheArchiereusRewardHoldsItsMix(Bench b)
    {
        var rng = new CustomRandom(777);
        List<Card> pool = new ProgressionHandler().GetShopCardPool();
        for (int i = 0; i < 2000; i++)
        {
            List<Card> offer = CardRewardOffers.Archiereus(new List<Card>(pool), 6, rng);
            string cards = string.Join(", ", offer.Select(card => card.GetType().Name));
            int acolytes = offer.Count(card => card is BuiltAcolyte), scaling = offer.Count(card => CardRewardOffers.IsScaling(card));
            int prices = offer.Count(CardRewardOffers.IsPriceOf), big = offer.Count(CardRewardOffers.IsBig);
            bool ok = offer.Count == 6 && offer.Select(card => card.GetType()).Distinct().Count() == 6
                && (HubrisPools.Active ? acolytes == 1 || acolytes == 2 : acolytes == 0)
                && (prices == 1 || prices == 2) && (scaling == 1 || scaling == 2) && big == 1;
            b.Check(ok, cards);
            if (!ok) return;
        }
    }
}
