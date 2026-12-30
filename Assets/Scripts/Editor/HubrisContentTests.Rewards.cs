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
