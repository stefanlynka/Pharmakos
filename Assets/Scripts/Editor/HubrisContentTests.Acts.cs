using System.Collections.Generic;
using System.Linq;

// The launch content push's rules (Docs/Design/StoryAndActs.md): Poseidon's and Aphrodite's, and the new bosses'.
// In the bench the AI side (b.A) is the god or the boss.
public static partial class HubrisContentTests
{
    static string Row(Player p) => string.Join(" ", p.BattleRow.Followers.Select(f => f.GetType().Name + f.GetCurrentAttack() + "/" + f.CurrentHealth));

    static void GiveBossRule<T>(Bench b, int bossTurn) where T : Trinket, new()
    {
        b.A.TurnNumber = bossTurn;
        new T().ApplyEffect(b.A, false);
    }

    // -------------------------------------------------------------------------------------------- Poseidon ---

    static void TheTideTakesTheShortest(Bench b)
    {
        GiveRule(b, "Poseidon");
        b.Put<Peltast>(b.H).ChangeStats(-1, 0);   // 0 Attack
        b.Put<Peltast>(b.H);                      // 1
        b.Put<Peltast>(b.H).ChangeStats(3, 0);    // 4
        b.Put<Peltast>(b.A).ChangeStats(-1, 0);
        b.EndTurn();
        b.Eq(b.H.BattleRow.Followers.Count, 3, "nothing at first");
        b.EndTurn();
        b.Copy();
        b.EndTurn();
        b.Eq(Row(b.H), "Peltast1/1 Peltast4/1", "the Tide at 1 takes 0 Attack");
        b.NextTurn();
        b.Eq(Row(b.H), "Peltast4/1", "at 2 takes 1");
        b.NextTurn();
        b.NextTurn();
        b.Eq(Row(b.H), "Peltast4/1", "4 Attack stands at 4");
        b.Put<Peltast>(b.H);
        b.NextTurn();
        b.Eq(Row(b.H), "Peltast4/1 Peltast1/1", "out again");
        b.Eq(b.A.BattleRow.Followers.Count, 1, "never his own");
    }

    static void SpringTideRisesFaster(Bench b)
    {
        GiveRule(b, "Poseidon");
        GiveTwist<SpringTideTrinket>(b);
        b.Put<Peltast>(b.H);
        b.EndTurn();
        b.EndTurn();
        b.Copy();
        b.EndTurn();
        b.Eq(b.H.BattleRow.Followers.Count, 0, "2 after one turn");
    }

    // ------------------------------------------------------------------------------------------- Aphrodite ---

    static void TheLastToAttackGoesOver(Bench b)
    {
        GiveRule(b, "Aphrodite");
        GiveTwist<TheGirdleTrinket>(b);
        for (int i = 0; i < 3; i++) b.Put<Hoplite>(b.H);
        b.Attack(Mine(b, 2), b.A);
        b.Attack(Mine(b, 1), b.A);
        Mine(b, 1).ChangeStats(4, 0);
        b.Copy();
        b.EndTurn();
        b.Eq(b.H.BattleRow.Followers.Count, 2, "one left");
        b.Eq(Row(b.A), "Hoplite7/3", "the last, +2 Attack");
        b.Check(!Theirs(b, 0).CanAttack(), "it can't attack that turn");
        b.EndTurn();
        b.EndTurn();
        b.Eq(b.H.BattleRow.Followers.Count, 2, "nobody attacked, nobody goes");
    }

    static void HerOwnAttacksDontCount(Bench b)
    {
        GiveRule(b, "Aphrodite");
        b.Put<Hoplite>(b.H);
        b.Put<Hoplite>(b.A);
        b.Attack(Mine(b, 0), b.A);
        b.Kill(Mine(b, 0));
        b.EndTurn();
        b.Eq(b.A.BattleRow.Followers.Count, 1, "the dead don't go over");
        b.Attack(Theirs(b, 0), b.H);
        b.NextTurn();
        b.Eq(b.A.BattleRow.Followers.Count, 1, "hers stay hers");
    }

    static void HelenAndAnteros(Bench b)
    {
        b.Put<Peltast>(b.H);
        b.Put<Peltast>(b.H).ChangeStats(5, 0);
        b.Put<Anteros>(b.A);
        b.Eq(Row(b.H), "Peltast6/1", "Anteros takes the least");
        b.Kill(b.Put<Helen>(b.A));
        b.Eq(b.H.BattleRow.Followers.Count, 0, "Helen's death takes the most");
        b.Eq(b.A.BattleRow.Followers.Count, 3, "both on her side");
    }

    // ----------------------------------------------------------------------------------------- the bosses ---

    static void SomeoneStepsInTheWayOfTheBite(Bench b)
    {
        GiveBossRule<TheBiteTrinket>(b, 0);
        b.Put<Peltast>(b.H).ChangeStats(0, 9);
        b.Put<Hoplite>(b.H);
        b.EndTurn();
        b.Eq(Mine(b, 0).CurrentHealth, 10, "no bite on its first turn");
        b.EndTurn();
        b.Copy();
        b.EndTurn();
        b.Eq(Mine(b, 0).CurrentHealth, 8, "2 to the healthiest");
        b.Eq(b.H.Health, 50, "not me");
        b.H.BattleRow.Followers.ToList().ForEach(b.Kill);
        b.NextTurn();
        b.Eq(b.H.Health, 47, "3 to me when I'm alone");
    }

    static void ArgusSeesEveryThirdCard(Bench b)
    {
        GiveBossRule<HundredEyesTrinket>(b, 1);
        b.Play(b.Make<Peltast>(b.H));
        b.Cast<Scry>();
        b.Eq(b.A.BattleRow.Followers.Count, 0, "two");
        b.Copy();
        b.Play(b.Make<Peltast>(b.H));
        b.Eq(Row(b.A), "EyeOfArgus1/2", "three");
        b.Play(b.Make<Peltast>(b.H));
        b.Eq(b.A.BattleRow.Followers.Count, 1, "counting again");
    }

    static void TheScalesWeighTheRows(Bench b)
    {
        GiveBossRule<TheScalesTrinket>(b, 1);
        b.Put<Hoplite>(b.A);
        b.Put<Peltast>(b.H);
        b.Copy();
        b.EndTurn();
        b.Eq(b.H.BattleRow.Followers.Count, 1, "level: nobody");
        b.EndTurn();
        b.Put<Hoplite>(b.H);
        b.EndTurn();
        b.Eq(Row(b.H), "Peltast1/1", "heavier: the rightmost");
    }

    static void HisDeadWakeOnce(Bench b)
    {
        GiveBossRule<NoSwayTrinket>(b, 1);
        b.Put<Hoplite>(b.A);
        b.Kill(Theirs(b, 0));
        b.Kill(b.Put<Peltast>(b.H));
        b.Copy();
        b.EndTurn();
        b.Eq(Row(b.A), "Hoplite1/1", "wakes with 1 Health");
        b.Eq(b.H.BattleRow.Followers.Count, 0, "mine don't");
        b.Kill(Theirs(b, 0));
        b.NextTurn();
        b.Eq(b.A.BattleRow.Followers.Count, 0, "only once");
    }

    static void TheEidolonWearsYourBest(Bench b)
    {
        GiveBossRule<WhatYouLoveTrinket>(b, 1);
        b.Put<Peltast>(b.H);
        b.Put<Myrmidon>(b.H);
        b.Copy();
        b.EndTurn();
        b.Eq(b.A.BattleRow.Followers.Count, 1, "one copy");
        b.Check(Theirs(b, 0) is Myrmidon && Theirs(b, 0).CurrentHealth == 1, "of the strongest, with 1 Health");
        b.Eq(b.H.BattleRow.Followers.Count, 2, "mine stay");
    }

    static void TheUnseenRaisesYourDead(Bench b)
    {
        b.A.AddPlayerEffect(new TheDeadAreMineEffectDef(b.A, new List<System.Type> { typeof(Hoplite), typeof(Peltast) }));
        b.Kill(b.Put<Myrmidon>(b.H));
        b.Copy();
        b.EndTurn();
        b.Check(Theirs(b, 0) is Myrmidon, "the last to die");
        b.NextTurn();
        b.Check(Theirs(b, 1) is Hoplite, "then a tribute");
        b.NextTurn();
        b.NextTurn();
        b.Eq(b.A.BattleRow.Followers.Count, 3, "until there are none left");
    }

    // ----------------------------------------------------------------------------- act 2's second five ---

    static void LetheTakesACardAndStrength(Bench b)
    {
        b.Hand<Peltast>(b.H);
        b.Hand<Hoplite>(b.H);
        b.Put<NaiadOfLethe>(b.A);
        b.Eq(b.H.Hand.Count, 1, "one card gone");
        b.Put<NaiadOfLethe>(b.A);
        b.Put<NaiadOfLethe>(b.A);
        b.Eq(b.H.Hand.Count, 0, "an empty hand is fine");
        b.Put<Peltast>(b.H).ChangeStats(4, 9);
        b.Copy();
        b.Attack(b.Put<TheForgetful>(b.A), Mine(b, 0));
        b.Eq(Row(b.H), "Peltast3/8", "2 less Attack");
    }

    static void TheRiverBurnsEveryone(Bench b)
    {
        b.Put<Hoplite>(b.H);
        b.Put<Peltast>(b.H);
        b.Put<CinderShade>(b.A);
        b.Put<RiverOfFire>(b.A);
        int hoplite = Mine(b, 0).CurrentHealth;
        b.Copy();
        b.Kill(Theirs(b, 0));
        b.Eq(b.H.BattleRow.Followers.Count, 1, "the shade's death takes the Peltast");
        b.Eq(b.H.Health, 49, "and 1 from me");
        b.EndTurn();
        b.Eq(b.H.Health, 49, "not at the end of my turn");
        b.EndTurn();
        b.Eq(b.H.Health, 48, "the river at the end of its own");
        b.Eq(Mine(b, 0).CurrentHealth, hoplite - 2, "and the row again");
        b.Eq(b.A.Health, 50, "never its own side");
    }

    static void TheCrossroadsListensForItsOwnSpells(Bench b)
    {
        b.Put<Lampad>(b.H);
        b.Put<Lampad>(b.A);
        b.Cast<Scry>();
        b.Copy();
        b.Cast<Scry>();
        b.Eq(Row(b.H), "Lampad4/3", "two spells");
        b.Eq(Row(b.A), "Lampad2/3", "not the other side's");
        b.Put<HoundOfHecate>(b.A);
        b.Eq(Row(b.A), "Lampad2/3 HoundOfHecate2/3 Hound1/1", "brings a hound");
    }

    static void TheGardenGrows(Bench b)
    {
        b.Put<Hoplite>(b.A);
        b.Put<PomegranateTree>(b.A);
        b.Put<Ascalaphus>(b.A);
        b.Put<Hoplite>(b.A);
        int hoplite = Theirs(b, 0).CurrentHealth;
        b.Copy();
        b.Put<Peltast>(b.H);
        b.Eq(b.A.Health, 52, "2 life for mine");
        b.Put<Peltast>(b.A);
        b.Eq(b.A.Health, 52, "none for its own");
        b.EndTurn();
        b.EndTurn();
        b.Eq(Theirs(b, 0).CurrentHealth, hoplite + 1, "the left neighbour");
        b.Eq(Theirs(b, 1).CurrentHealth, 5, "not itself");
        b.Eq(Theirs(b, 2).CurrentHealth, 6, "the right neighbour");
        b.Eq(Theirs(b, 3).CurrentHealth, hoplite, "nobody further");
    }

    static void BriareusSweepsTheRow(Bench b)
    {
        for (int i = 0; i < 4; i++) b.Put<Peltast>(b.H).ChangeStats(0, 9);
        b.Attack(b.Put<Briareus>(b.A), Mine(b, 1));
        b.Eq(string.Join(" ", b.H.BattleRow.Followers.Select(f => f.CurrentHealth)), "6 6 6 10", "the target and both neighbours");
        b.Check(b.Put<Cottus>(b.A).HasStaticEffect(StaticEffect.Frenzy), "Cottus has Frenzy");
    }

    /// <summary>Every enemy has a deck for each pool the map can ask for, and all its cards can be made.</summary>
    static void EveryEnemyHasItsDecks(Bench b)
    {
        foreach (var entry in Controller.Instance.ProgressionHandler.DetailsByDeckName)
        {
            PlayerDetails details = entry.Value;
            if (details == null || details.Act != 2 || details.IsBoss) continue;
            foreach (int pool in new[] { ProgressionHandler.HighestEnemyPoolNumber, ProgressionHandler.LateActTwoPoolNumber })
            {
                b.Check(details.DeckBlueprint.ContainsKey(pool) && details.DeckBlueprint[pool].Count >= 15, entry.Key + " pool " + pool);
                b.Check(details.DeckBlueprint[pool].TrueForAll(card => card != null), entry.Key + " cards " + pool);
                b.Check(details.TwistOfFateBuffs.ContainsKey(pool), entry.Key + " twist " + pool);
            }
        }
    }
}
