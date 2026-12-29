using System;
using System.Collections.Generic;
using System.Linq;

// The Hecatomb gods' fights (Docs/Design/GodFights.md): who comes, their decks, rules, Twists and cards.
// In the bench the AI side (b.A) is the god.
public static partial class HubrisContentTests
{
    static void GiveRule(Bench b, string god, int crossingsBefore = 0) => b.A.AddPlayerEffect(HubrisGods.GodRule(b.A, god, crossingsBefore));
    static void GiveTwist<T>(Bench b) where T : Trinket, new() => new T().ApplyEffect(b.A, false);

    static void TheNeglectedGodComes(Bench b)
    {
        string Who(string beaten, params OfferingType[] fed) => HubrisRules.ComingFor(fed, beaten == "" ? new string[0] : beaten.Split(' '), new string[0]);
        b.Eq(Who("", OfferingType.Blood), "Apollo", "Blood");
        b.Eq(Who("", OfferingType.Blood, OfferingType.Bone), "Apollo", "Blood and Bone");
        b.Eq(Who("", OfferingType.Scroll), "Ares", "Scroll");
        b.Eq(Who("", OfferingType.Crop, OfferingType.Scroll), "Ares", "Crop and Scroll");
        b.Eq(Who("", OfferingType.Crop, OfferingType.Bone), "Zeus", "a mix");
        b.Eq(Who("", OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll), "Zeus", "all four");
        b.Eq(Who("", OfferingType.Crop), "Poseidon", "Crop");
        b.Eq(Who("", OfferingType.Blood, OfferingType.Crop), "Poseidon", "Blood and Crop");
        b.Eq(Who("", OfferingType.Bone), "Aphrodite", "Bone");
        b.Eq(Who("", OfferingType.Bone, OfferingType.Scroll), "Aphrodite", "Bone and Scroll");
        b.Eq(Who("", OfferingType.Blood, OfferingType.Scroll), "Zeus", "Blood and Scroll");
        b.Eq(Who("Apollo", OfferingType.Blood), "Poseidon", "Apollo beaten");
        b.Eq(Who("Apollo Poseidon Aphrodite", OfferingType.Blood), "Zeus", "the last three beaten");
        b.Eq(Who("Zeus Ares Apollo Poseidon Aphrodite", OfferingType.Blood), "Apollo", "all beaten");
    }

    static void TheGodYouFeedNeverComes(Bench b)
    {
        OfferingType[] all = { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll };
        string Who(string beaten, string used, params OfferingType[] fed) =>
            HubrisRules.ComingFor(fed, beaten == "" ? new string[0] : beaten.Split(' '), used.Split(' '));
        b.Eq(Who("", "Zeus", all), "Ares", "Zeus's ritual");
        b.Eq(Who("", "Zeus Ares", all), "Apollo", "Zeus's and Ares's rituals");
        b.Eq(Who("", "Ares Hermes", OfferingType.Scroll), "Apollo", "Ares's ritual, then Hermes's");
        b.Eq(Who("", "Hera", all), "Zeus", "a ritual of a god who never comes");
        b.Eq(Who("Ares Apollo Poseidon Aphrodite", "Zeus", all), "Ares", "only Zeus unbeaten, but fed: a beaten god again");
    }

    static void EveryGodIsComplete(Bench b)
    {
        int[] deckSizes = { 16, 17, 18 }, rows = { 5, 6, 7 };
        foreach (string god in HubrisGods.Order)
            for (int tier = 0; tier < 3; tier++)
            {
                string who = god + " " + (tier + 1);
                List<Card> deck = HubrisGods.DeckCards(god, tier);
                b.Check(!deck.Contains(null), who + " deck has a missing card");
                if (god != "Zeus")
                    b.Eq(deck.Count, deckSizes[tier], who + " deck");
                b.Eq(HubrisGods.EnteringFollowers(god, tier).Count, rows[tier], who + " row");
                b.Check(!HubrisGods.OpeningHand(god, tier).Contains(null), who + " hand");
                b.Check(HubrisGods.MinorRitual(god, tier) != null, who + " Minor");
                b.Eq(HubrisGods.MajorRitual(god, tier) != null, (god != "Ares" && god != "Poseidon") || tier > 0, who + " has its Major");
                b.Check(HubrisGods.GodRule(b.A, god, tier) != null, who + " rule");
                b.Check(HubrisGods.TwistBuffs(god, tier).Count > 0, who + " Twist");
                b.Eq(HubrisGods.GoldPerTurn(god, tier), 5 + tier, who + " Gold");
            }
        foreach (string god in HubrisGods.Order)
            foreach (string name in GodRewards.CardPool(god))
                b.Check(typeof(Card).IsAssignableFrom(typeof(Card).Assembly.GetType(name)), god + "'s shop card " + name);
    }

    // ------------------------------------------------------------------------------------------------ Ares ---

    static void BloodlustOnlyForHisOwn(Bench b)
    {
        GiveRule(b, "Ares");
        Follower mine = b.Put<Peltast>(b.H);
        for (int i = 0; i < 3; i++) b.Put<Peltast>(b.A);
        b.Kill(b.Put<Peltast>(b.H));
        b.Eq(Theirs(b, 0).CurrentAttack, 1, "my death gives nothing");
        b.Kill(Theirs(b, 0));
        b.Eq(Theirs(b, 0).CurrentAttack + "/" + Theirs(b, 1).CurrentAttack, "2/2", "his others");
        b.Eq(Mine(b, 0).CurrentAttack, 1, "not mine");
        b.Copy();
        b.Kill(Theirs(b, 0));
        b.Eq(Theirs(b, 0).CurrentAttack, 3, "in a copy, once");
    }

    static void DrumsOfWarRaiseBloodlust(Bench b)
    {
        GiveRule(b, "Ares");
        GiveTwist<DrumsOfWarTrinket>(b);
        GiveTwist<DrumsOfWarTrinket>(b);
        b.Put<Peltast>(b.A);
        b.Kill(b.Put<Peltast>(b.A));
        b.Eq(Theirs(b, 0).CurrentAttack, 4, "+3");
        b.Copy();
        b.Kill(b.Put<Peltast>(b.A));
        b.Eq(Theirs(b, 0).CurrentAttack, 7, "+3 in a copy");
    }

    static void DragonSowsItsTeeth(Bench b)
    {
        GiveRule(b, "Ares");
        b.Kill(b.Put<DragonOfAres>(b.A));
        b.Eq(b.Count<Peltast>(b.A), 3, "Peltasts");
    }

    static void ErisSetsNeighboursFighting(Bench b)
    {
        b.Put<Eris>(b.A);
        Follower big = b.Put<Peltast>(b.H);
        big.ChangeStats(3, 9);
        Follower small = b.Put<Peltast>(b.H);
        small.ChangeStats(0, 9);
        b.EndTurn();
        b.Eq(small.CurrentHealth, 6, "the neighbour takes 4");
        b.Eq(big.CurrentHealth, 9, "and hits back");
        b.EndTurn();
        b.Eq(small.CurrentHealth, 6, "not on my turn");
        b.Kill(small);
        b.EndTurn();
        b.Eq(big.CurrentHealth, 9, "alone, nothing");
    }

    // ---------------------------------------------------------------------------------------------- Apollo ---

    static void Sicken(Bench b, Follower f) => b.S.ActionHandler.AddAction(new FallSickAction(f));

    static void SickBurnsAndSpreads(Bench b)
    {
        for (int i = 0; i < 5; i++) b.Put<Peltast>(b.H).ChangeStats(0, 9);
        Sicken(b, Mine(b, 2));
        b.Eq(string.Concat(b.H.BattleRow.Followers.Select(f => Sickness.IsSick(f) ? "S" : "-")), "--S--", "marked");
        b.Copy();
        b.EndTurn();
        b.Eq(string.Join(" ", b.H.BattleRow.Followers.Select(f => f.CurrentHealth)), "10 10 9 10 10", "only the first burns");
        b.Eq(string.Concat(b.H.BattleRow.Followers.Select(f => Sickness.IsSick(f) ? "S" : "-")), "-SSS-", "neighbours");
        b.EndTurn();
        b.Eq(Mine(b, 2).CurrentHealth, 9, "nothing on my own turn");
        b.EndTurn();
        b.Eq(string.Join(" ", b.H.BattleRow.Followers.Select(f => f.CurrentHealth)), "10 9 8 9 10", "second turn");
        b.Eq(b.H.BattleRow.Followers.Count(Sickness.IsSick), 5, "all sick");
    }

    static void SickWorksOnEnemiesToo(Bench b)
    {
        b.Put<Peltast>(b.A).ChangeStats(0, 4);
        Sicken(b, Theirs(b, 0));
        b.EndTurn();
        b.Eq(Theirs(b, 0).CurrentHealth, 5, "nothing on its own side's turn");
        b.EndTurn();
        b.Eq(Theirs(b, 0).CurrentHealth, 4, "burns on mine");
    }

    static void NineDaysOnlyHurtsHisEnemies(Bench b)
    {
        GiveTwist<NineDaysTrinket>(b);
        GiveTwist<NineDaysTrinket>(b);
        b.Put<Peltast>(b.H).ChangeStats(0, 9);
        b.Put<Peltast>(b.A).ChangeStats(0, 9);
        Sicken(b, Mine(b, 0));
        Sicken(b, Theirs(b, 0));
        b.Copy();
        b.NextTurn();
        b.Eq(Mine(b, 0).CurrentHealth, 7, "3 to mine");
        b.Eq(Theirs(b, 0).CurrentHealth, 9, "1 to his");
    }

    static void FarShooterMarksTheMiddle(Bench b)
    {
        GiveRule(b, "Apollo");
        for (int i = 0; i < 4; i++) b.Put<Peltast>(b.H).ChangeStats(0, 9);
        b.EndTurn();
        b.Eq(string.Concat(b.H.BattleRow.Followers.Select(f => Sickness.IsSick(f) ? "S" : "-")), "-S--", "left of the two middle");
        b.Eq(Mine(b, 1).CurrentHealth, 10, "no damage yet");
        b.EndTurn();
        b.Copy();
        b.EndTurn();
        b.Eq(string.Concat(b.H.BattleRow.Followers.Select(f => Sickness.IsSick(f) ? "S" : "-")), "SSS-", "spreads, no second mark");
    }

    static void ChrysesPicksTheHealthiest(Bench b)
    {
        b.Put<Peltast>(b.H);
        Follower big = b.Put<Hoplite>(b.H);
        big.ChangeStats(0, 5);
        b.Put<Peltast>(b.H);
        b.Put<Chryses>(b.A);
        b.Eq(string.Concat(b.H.BattleRow.Followers.Select(f => Sickness.IsSick(f) ? "S" : "-")), "-S-", "the healthiest");
    }

    static void ArrowsStrikeOnlyTheSick(Bench b)
    {
        for (int i = 0; i < 3; i++) b.Put<Peltast>(b.A).ChangeStats(0, 9);
        Sicken(b, Theirs(b, 0));
        Sicken(b, Theirs(b, 2));
        b.Cast<ArrowsOfSmintheus>();
        b.Eq(string.Join(" ", b.A.BattleRow.Followers.Select(f => f.CurrentHealth)), "8 10 8", "2 to each sick one");
    }
}
