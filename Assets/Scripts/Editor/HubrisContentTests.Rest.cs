using System;
using System.Collections.Generic;
using System.Linq;

// The second half of the Hubris content (24 Dec 2026): rituals, multipliers, ripening cards, blessings, anathemas.
public static partial class HubrisContentTests
{
    static Follower Mine(Bench b, int i) => b.H.BattleRow.Followers[i];
    static Follower Theirs(Bench b, int i) => b.A.BattleRow.Followers[i];

    // --------------------------------------------------------------------------------------------- rituals ---

    static void HestiaMajorCountsTheRow(Bench b)
    {
        Follower f = b.Put<Peltast>(b.H);
        b.Put<Peltast>(b.H);
        b.Put<Peltast>(b.H);
        b.Use<HestiaMajor>(f);
        b.Eq(f.CurrentAttack + "/" + f.CurrentHealth, "4/4", "+3/+3");
    }

    static void HeraMinorKeepsFive(Bench b)
    {
        b.H.Offerings[OfferingType.Blood] = 8;
        b.H.Offerings[OfferingType.Scroll] = 2;
        b.Use<HeraMinor>();
        b.Use<HeraMinor>();
        b.Copy();
        b.NextTurn();
        b.Eq(b.Blood + "/" + b.Scroll, "5/2", "kept");
        b.NextTurn();
        b.Eq(b.Blood + "/" + b.Scroll, "0/0", "only the one turn");
    }

    static void AthenaMinorProtects(Bench b)
    {
        Follower f = b.Put<Peltast>(b.H);
        b.Use<AthenaMinor>(f);
        b.Hurt(f, 5);
        b.Kill(f);
        b.Eq(b.Row(b.H), 1, "survives damage and destruction");
        b.Copy();
        f = Mine(b, 0);
        b.EndTurn();
        b.Hurt(f, 5);
        b.Eq(f.CurrentHealth, 1, "still protected on their turn");
        b.EndTurn();
        b.Hurt(f, 5);
        b.Eq(b.Row(b.H), 0, "worn off on my turn");
        f = b.Put<Peltast>(b.H);
        b.Use<AthenaMinor>(f);
        b.Sacrifice(f);
        b.Eq(b.Row(b.H), 0, "a sacrifice still kills it");
    }

    static void HephaestusMinorGivesAFreeTool(Bench b)
    {
        b.Use<HephaestusMinor>();
        b.Eq(b.H.Hand.Count, 1, "a card");
        b.Check(b.H.Hand[0] is Spell && b.H.Hand[0].Costs[OfferingType.Gold] == 0, "free spell");
    }

    static void DionysusMajorDoubles(Bench b)
    {
        b.Use<DionysusMajor>();
        b.Use<DionysusMajor>();
        b.Copy();
        b.S.ActionHandler.AddAction(new SummonFollowerAction(b.Make<Peltast>(b.H)));
        b.Eq(b.Crop, 2, "Crop doubled once");
        b.Life(b.H, -2);
        b.Eq(b.Blood, 4, "Blood doubled");
        b.S.ActionHandler.AddAction(new ChangeResourceAction(b.H, OfferingType.Gold, 1));
        b.Eq(b.Gold, 1, "Gold isn't");
        b.NextTurn();
        b.Life(b.H, -2);
        b.Eq(b.Blood, 2, "over next turn");
    }

    static void MuseMajorCountsSpells(Bench b)
    {
        b.Cast<BloodOath>();
        b.Cast<BloodOath>();
        b.Copy();
        b.Cast<AgedWine>();
        b.Use<MuseMajor>();
        b.Eq(b.A.Health, 47, "3 damage");
        b.NextTurn();
        b.Use<MuseMajor>();
        b.Eq(b.A.Health, 47, "count starts over");
    }

    static void PrometheusMinorAndFirstFlame(Bench b)
    {
        b.Put<Peltast>(b.H);
        Follower hoplite = b.Put<Hoplite>(b.H);
        Follower foe = b.Put<Hoplite>(b.A);
        int health = hoplite.CurrentHealth, foeHealth = foe.CurrentHealth, life = b.H.Health;
        b.Use<PrometheusMinor>();
        b.Eq(b.InHand<FirstFlame>(), 1, "card");
        b.Eq(b.H.Health, life, "costs no life");
        b.Eq(b.Row(b.H) + "/" + hoplite.CurrentHealth, "1/" + (health - 1), "1 damage to each of mine");
        b.Eq(foe.CurrentHealth, foeHealth, "none to theirs");
        FirstFlame flame = b.H.Hand.OfType<FirstFlame>().First();
        b.Eq(flame.GetTargets().Count + "/" + flame.GetTargets().Count(t => t is Follower), "2/2", "the card's targets: Followers only");
        b.Kill(hoplite);
        b.Kill(foe);
        b.Check(!flame.CanPlay(), "no Followers, no First Flame");
    }

    static void PrometheusMinorPaysOutMoreThanItGetsBack(Bench b)
    {
        // The best case for a loop: hurt, so the heal makes 3 Blood, and a Follower to kill each time.
        b.H.Health = 20;
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Scroll }) b.H.Offerings[type] = 4;
        PrometheusMinor ritual = b.Altar<PrometheusMinor>();
        int uses = 0;
        while (uses < 20 && ritual.CanPlay())
        {
            b.H.PayRitualCosts(ritual);
            b.Use<PrometheusMinor>();
            b.Cast(b.H.Hand.OfType<FirstFlame>().First(), b.Put<Hoplite>(b.A));
            uses++;
        }
        b.Eq(uses, 3, "uses from 4 of each");
    }

    static void ArtemisPair(Bench b)
    {
        b.Put<Peltast>(b.H);
        Follower middle = b.Put<Hoplite>(b.H);
        b.Put<Peltast>(b.H);
        b.Use<ArtemisMinor>(middle);
        b.Eq(string.Join(",", b.H.BattleRow.Followers.Select(f => f.GetType().Name)), "Peltast,Hound,Peltast", "in its place");
        b.Check(Mine(b, 1).HasSprint, "Hound sprints");
        b.Use<ArtemisMajor>();
        b.Copy();
        Follower foe = b.Put<Peltast>(b.A);
        b.Hurt(foe, foe.CurrentHealth + 1, Mine(b, 0));
        b.Eq(b.Row(b.A) + "/" + b.Count<Hound>(b.H), "0/1", "too much damage");
        foe = b.Put<Peltast>(b.A);
        b.Hurt(foe, foe.CurrentHealth, Mine(b, 0));
        b.Eq(string.Join(",", b.H.BattleRow.Followers.Select(f => f.GetType().Name)), "Peltast,Hound,Hound,Peltast", "exact, beside the killer");
        foe = b.Put<Hoplite>(b.A);
        b.Hurt(foe, 1, b.H);
        b.Eq(b.Count<Hound>(b.H), 2, "not a kill yet");
        b.Hurt(foe, foe.CurrentHealth, b.H);
        b.Eq(b.Count<Hound>(b.H), 3, "a spell's or ritual's damage counts");
        foe = b.Put<Peltast>(b.A);
        b.Hurt(foe, foe.CurrentHealth, b.A);
        b.Eq(b.Count<Hound>(b.H), 3, "their own damage doesn't");
        b.Hurt(Mine(b, 0), Mine(b, 0).CurrentHealth, b.A);
        b.Eq(b.Count<Hound>(b.H), 3, "nor does losing mine");
        foe = b.Put<Peltast>(b.A);
        b.Kill(foe);
        b.Eq(b.Count<Hound>(b.H), 3, "nor destroying one");
    }

    static void ArtemisMajorInCombat(Bench b)
    {
        b.Use<ArtemisMajor>();
        b.Copy();
        Follower mine = b.Put<Hoplite>(b.H), foe = b.Put<Hoplite>(b.A);
        mine.SetStats(2, 5);
        foe.SetStats(2, 2);
        b.Attack(mine, foe);
        b.Eq(b.Row(b.A) + "/" + b.Count<Hound>(b.H), "0/1", "my attack");
        foe = b.Put<Hoplite>(b.A);
        foe.SetStats(2, 2);
        b.Attack(foe, mine);
        b.Eq(b.Row(b.A) + "/" + b.Count<Hound>(b.H), "0/2", "striking back");
        foe = b.Put<Hoplite>(b.A);
        foe.SetStats(5, 2);
        b.Attack(mine, foe);
        b.Eq(b.Row(b.A) + "/" + b.Row(b.H) + "/" + b.Count<Hound>(b.H), "0/3/3", "a trade");
    }

    static void ArtemisMinorInAFullRow(Bench b)
    {
        for (int i = 0; i < Player.MaxFollowerCount; i++) b.Put<Peltast>(b.H);
        b.Use<ArtemisMinor>(Mine(b, 0));
        b.Eq(b.Count<Hound>(b.H) + "/" + b.Row(b.H), "1/" + Player.MaxFollowerCount, "Hound fits");
    }

    static void PanMajorPanics(Bench b)
    {
        b.Use<PanMajor>();
        b.Copy();
        b.H.Hand.Clear();
        Follower mine = b.Put<Hoplite>(b.H), foe = b.Put<Hoplite>(b.A);
        mine.SetStats(1, 9);
        foe.SetStats(1, 9);
        b.Attack(mine, foe);
        b.Eq(b.InHand<Panic>(), 0, "nobody died");
        b.Sacrifice(mine);
        b.Eq(b.InHand<Panic>(), 0, "a death after its attack");
        mine = b.Put<Hoplite>(b.H);
        mine.SetStats(9, 1);
        b.Attack(mine, foe);
        b.Eq(b.Row(b.H) + "/" + b.Row(b.A) + "/" + b.InHand<Panic>(), "0/0/1", "only the attacker's death, not the defender's");
        mine = b.Put<Hoplite>(b.H);
        mine.SetStats(9, 9);
        foe = b.Put<Hoplite>(b.A);
        foe.SetStats(1, 1);
        b.Attack(foe, mine);
        b.Eq(b.Row(b.A) + "/" + b.InHand<Panic>(), "0/2", "an enemy dying in its attack");
        b.H.Hand.Clear();
        b.NextTurn();
        b.Eq(b.InHand<Panic>(), 0, "no Panics at start of turn");
    }

    static void PanMajorWithOnAttackEffects(Bench b)
    {
        b.Use<PanMajor>();
        b.H.Hand.Clear();
        Follower agamemnon = b.Put<Agamemnon>(b.H);
        b.Put<Peltast>(b.H);
        Follower foe = b.Put<Hoplite>(b.A);
        agamemnon.SetStats(1, 1);
        foe.SetStats(1, 20);
        b.Attack(agamemnon, foe);
        b.Check(!agamemnon.Alive, "Agamemnon died");
        b.Eq(b.InHand<Panic>(), 1, "with an On Attack effect in the way");
    }

    static void MuseMinorDrawsTwo(Bench b)
    {
        b.Use<MuseMinor>();
        b.Eq(b.H.Hand.Count, 2, "2 cards");
    }

    static void GoldComesAsTheTurnStarts(Bench b)
    {
        b.H.GoldPerTurn = 4;
        b.A.GoldPerTurn = 3;
        b.H.Offerings[OfferingType.Gold] = 1;
        b.EndTurn();
        b.Eq(b.Gold + "/" + b.A.Offerings[OfferingType.Gold], "1/3", "enemy's turn: only theirs came");
        b.Copy();
        b.EndTurn();
        b.Eq(b.Gold + "/" + b.A.Offerings[OfferingType.Gold], "5/3", "our turn: saved 1, gained 4");
        b.H.Init(0);
        b.Eq(b.Gold, 0, "a fight starts at 0");
    }

    static void GoldStopsAtTen(Bench b)
    {
        foreach (Player player in new[] { b.H, b.A })
        {
            player.GoldPerTurn = 4;
            player.Offerings[OfferingType.Gold] = 8;
        }
        b.NextTurn();
        b.Eq(b.Gold + "/" + b.A.Offerings[OfferingType.Gold], "10/10", "a turn's Gold, both sides");
        b.H.Offerings[OfferingType.Gold] = 9;
        b.S.ActionHandler.AddAction(new CreateOfferingAction(b.H, OfferingType.Gold, 3, b.H.ITargetID, b.H.ITargetID));
        b.Eq(b.Gold, 10, "a card's Gold");
        b.S.ActionHandler.AddAction(new ChangeResourceAction(b.H, OfferingType.Gold, 1));
        b.Eq(b.Gold, 10, "at the limit");
        b.S.ActionHandler.AddAction(new ChangeResourceAction(b.H, OfferingType.Crop, 14));
        b.Eq(b.Crop, 14, "offerings have no limit");
        b.H.GoldPerTurn = 13;
        b.NextTurn();
        b.Eq(b.Gold, 10, "more than 10 a turn");
    }

    // ------------------------------------------------------------------------------------- one more time ---

    static void EosphorusStartOfTurn(Bench b)
    {
        b.Give<CastalianSpringTrinket>();
        b.Give<AmaltheasHornTrinket>();
        b.Put<Eosphorus>(b.H);
        b.Put<Strix>(b.H);
        b.Cast<BloodDebt>(); // -3, then +6 twice
        b.Copy();
        b.NextTurn();
        b.Eq(b.Count<Strix>(b.H) > 0 ? Mine(b, 1).CurrentAttack : -1, 4, "Strix twice");
        b.Eq(b.Count<Peltast>(b.H), 2, "Horn twice");
        b.Eq(b.H.Health, 60, "47 - 2 + 6 + 12, capped at 60");
        b.Eq(b.S.CurrentPlayer == b.H, true, "my turn");
    }

    static void HesperusEndOfTurn(Bench b)
    {
        b.Put<Hesperus>(b.H);
        b.Put<Prometheus>(b.H);
        b.H.Health = 20;
        b.Copy();
        b.EndTurn();
        b.Eq(b.H.Health, 26, "Prometheus heals twice");
        b.EndTurn();
        b.Eq(b.H.Health, 23, "and hurts once");
    }

    static void EileithyiaAndPersephone(Bench b)
    {
        b.Put<Eileithyia>(b.H);
        b.Put<Eileithyia>(b.H);
        b.Put<AcolyteOfDemeter>(b.H);
        b.Eq(b.Count<Sheep>(b.H), 3, "enter thrice with two");
        b.Put<Persephone>(b.H);
        b.Copy();
        foreach (Follower sheep in b.H.BattleRow.Followers.Where(f => f is Sheep).ToList()) b.Kill(sheep);
        b.Kill(b.H.BattleRow.Followers.First(f => f is AcolyteOfDemeter));
        b.Eq(b.Count<Sheep>(b.H), 2, "death twice");
    }

    static void LaurelRepeatsNextTurn(Bench b)
    {
        b.Give<LaurelOfDelphiBlessing>();
        b.Give<CastalianSpringTrinket>();
        b.Put<AcolyteOfApollo>(b.H);
        b.H.Health = 10;
        b.Copy();
        b.EndTurn();
        int gold = b.Gold;
        b.EndTurn();
        b.Eq(b.Gold - gold, b.H.GoldPerTurn + 2, "Gold twice, on top of the turn's");
        b.Eq(b.H.Hand.Count, 8, "6 and 2 drawn");
        b.Eq(b.H.Health, 13, "every-turn effects once");
        b.NextTurn();
        b.Eq(b.H.Hand.Count, 8, "one shot only");
    }

    static void EchoOfThePipesOnAttack(Bench b)
    {
        b.Give<EchoOfThePipesBlessing>();
        Follower f = b.Put<Eosphorus>(b.H);
        b.Eq(OneMoreTime.OnAttack(b.H), 1, "counted");
        b.Attack(f, b.A);
        b.Eq(b.A.Health, 49, "the attack itself lands once");
    }

    // ----------------------------------------------------------------------------------------------- cards ---

    static void SpellsThatAddCards(Bench b)
    {
        b.Cast<SibyllineLeaves>();
        b.Eq(b.InHand<Herald>(), 3, "Heralds");
        b.Cast<Echo>();
        b.Eq(b.InHand<SibyllineLeaves>(), 1, "Echo copies");
        b.Cast<Echo>();
        b.Eq(b.InHand<SibyllineLeaves>(), 2, "an Echo skips Echoes");
        b.Check(b.H.Hand.Where(c => c is SibyllineLeaves).All(c => c.Costs[OfferingType.Gold] == 0), "free");
        b.NextTurn();
        b.H.Hand.Clear();
        b.Cast<Echo>();
        b.Eq(b.H.Hand.Count, 0, "nothing cast yet");
    }

    static void PlagueRepeats(Bench b)
    {
        b.Put<Peltast>(b.H);
        Follower two = b.Put<Peltast>(b.A);
        two.ChangeStats(0, 1);
        Follower big = b.Put<Hoplite>(b.A);
        big.ChangeStats(0, 5);
        int health = big.CurrentHealth;
        b.Cast<ApollosPlague>();
        b.Eq(health - big.CurrentHealth, 3, "three waves: two killed, the third didn't");
        b.Eq(b.Row(b.H) + "/" + b.Row(b.A), "0/1", "rows");
    }

    static void PyreBurnsTheWeak(Bench b)
    {
        b.Put<Peltast>(b.H);
        b.Put<Peltast>(b.H);
        b.Put<Cetus>(b.H);
        b.Cast<PyreOfPatroclus>();
        b.Eq(b.Row(b.H) + "/" + b.H.Hand.Count, "1/2", "left / drawn");
    }

    static void Ripening(Bench b)
    {
        b.Hand<AgedWine>(b.H);
        b.Hand<Pomegranate>(b.H);
        b.Hand<SealedProphecy>(b.H);
        b.NextTurn();
        b.Copy();
        b.NextTurn();
        AgedWine wine = b.H.Hand.OfType<AgedWine>().First();
        b.Check(wine.GetText().StartsWith("Gain 3"), "text: " + wine.GetText());
        b.H.Offerings[OfferingType.Gold] = 0;
        int gold = b.Gold;
        b.Cast(wine);
        b.Eq(b.Gold - gold, 3, "Gold");
        b.Cast(b.H.Hand.OfType<Pomegranate>().First());
        b.Eq(b.S.FollowerDeathsThisTurn, 3, "Doomed");
        int hand = b.H.Hand.Count;
        b.Cast(b.H.Hand.OfType<SealedProphecy>().First());
        b.Eq(b.H.Hand.Count - hand, 2, "3 drawn, 1 cast");
    }

    static void PithosStores(Bench b)
    {
        b.Put<Pithos>(b.H);
        b.H.Offerings[OfferingType.Blood] = 10;
        b.H.Offerings[OfferingType.Crop] = 2;
        b.EndTurn();
        b.Copy();
        Pithos jar = (Pithos)Mine(b, 0);
        b.Eq(jar.Holds(OfferingType.Blood) + "/" + jar.Holds(OfferingType.Crop), "6/2", "evenly, up to 8");
        b.EndTurn();
        b.Kill(jar);
        b.Eq(b.Blood + "/" + b.Crop + "/" + b.Bone, "6/2/1", "mine on my turn");
    }

    static void PithosBreaksOnTheEnemysTurn(Bench b)
    {
        Pithos jar = b.Put<Pithos>(b.H);
        b.H.Offerings[OfferingType.Scroll] = 4;
        b.EndTurn();
        b.Kill(jar);
        b.Eq(b.A.Offerings[OfferingType.Scroll] + "/" + b.Scroll, "0/4", "mine on its turn too");
        b.EndTurn();
        b.Eq(b.Scroll, 4, "still mine when my turn starts");
    }

    static void DeathTriggers(Bench b)
    {
        Follower fear = b.Put<Phobos>(b.H);
        b.Kill(fear);
        b.Eq(b.A.Health, 48, "Phobos");
        b.Kill(b.Put<ActaeonsStag>(b.H));
        b.Eq(b.Count<Hound>(b.H), 3, "Hounds");
    }

    static void TalosGrows(Bench b)
    {
        Follower talos = b.Put<Talos>(b.H);
        b.Cast<Talaria>(talos);
        b.Eq(talos.CurrentAttack, 4, "2, and +2");
    }

    static void AdonisAndMoros(Bench b)
    {
        b.Put<Adonis>(b.H);
        b.Put<Moros>(b.H);
        for (int i = 0; i < 3; i++) b.Life(b.A, -1);
        b.Copy();
        for (int i = 0; i < 4; i++) b.Life(b.A, -1);
        // 5 Doomed die on my turn, and each death is one of Adonis's five
        b.Eq(b.S.FollowerDeathsThisTurn, 5, "Doomed, capped");
        b.Eq(b.Count<Peltast>(b.H), 5, "Peltasts, capped");
        b.EndTurn();
        b.Life(b.A, -1);
        b.Eq(b.S.FollowerDeathsThisTurn, 0, "not on their turn");
    }

    /// <summary>Five deaths a turn, on either side's turn, and the text counts them down.</summary>
    static void ErinyesHasALimit(Bench b)
    {
        Erinyes erinyes = b.Put<Erinyes>(b.H);
        b.Eq(new Erinyes().GetText().EndsWith("(5x per turn)"), true, "text off the board");
        for (int i = 0; i < 2; i++) b.Kill(b.Put<Peltast>(b.A));
        b.Eq(b.A.Health, 46, "two deaths");
        b.Check(erinyes.GetText().Contains("(5x per turn. 3 left)"), "text after two: " + erinyes.GetText());
        for (int i = 0; i < 6; i++) b.Kill(b.Put<Peltast>(b.H));
        b.Eq(b.A.Health, 40, "capped at five");
        b.Check(erinyes.GetText().Contains("(5x per turn. 0 left)"), "text when spent: " + erinyes.GetText());
        b.EndTurn();
        b.Kill(b.Put<Peltast>(b.H));
        b.Eq(b.A.Health, 38, "starts over on the next turn");
    }

    static void AcolytesEnterAndDie(Bench b)
    {
        AcolyteGives<AcolyteOfAres, HarpeOfPerseus>(b);
        AcolyteGives<AcolyteOfAthena, ShieldOfAjax>(b);
        AcolyteGives<AcolyteOfHephaestus, Contraption>(b);
        AcolyteGives<AcolyteOfTheMuse, Blessing>(b);
        AcolyteGives<AcolyteOfPoseidon, Drown>(b);
        AcolyteGives<AcolyteOfPan, Panic>(b);
        AcolyteSummons<AcolyteOfDionysus, Satyr>(b);
        AcolyteSummons<AcolyteOfArtemis, Hound>(b);
        b.H.BattleRow.Followers.Clear();
        b.Put<AcolyteOfTheOldOnes>(b.H);
        b.Eq(b.Row(b.H), 2, "a Monster came");
        b.Check(b.H.BattleRow.Followers.Any(f => f.Type == Follower.FollowerType.Monster), "it is a Monster");
    }

    static void AcolyteGives<TAcolyte, TCard>(Bench b) where TAcolyte : Follower, new() where TCard : Card
    {
        b.H.Hand.Clear();
        b.H.BattleRow.Followers.Clear();
        b.Kill(b.Put<TAcolyte>(b.H));
        b.Eq(b.InHand<TCard>(), 2, typeof(TAcolyte).Name);
        b.Check(b.H.Hand.All(c => c.Costs[OfferingType.Gold] == 0), typeof(TAcolyte).Name + " free");
    }

    static void AcolyteSummons<TAcolyte, TFollower>(Bench b) where TAcolyte : Follower, new()
    {
        b.H.BattleRow.Followers.Clear();
        b.Kill(b.Put<TAcolyte>(b.H));
        b.Eq(b.Count<TFollower>(b.H), 2, typeof(TAcolyte).Name);
    }

    // ------------------------------------------------------------------------------------------- blessings ---

    static void MilkyWayAndFriends(Bench b)
    {
        b.Give<TheMilkyWayBlessing>();
        b.Give<ArgussEyesBlessing>();
        b.Give<FennelStalkBlessing>();
        b.H.Health = 30;
        b.Life(b.H, 3);
        b.Eq(b.H.Health, 36, "gained twice");
        b.Eq(b.Scroll, 2, "Argus twice");
        b.Eq(b.A.Health, 48, "Fennel twice");
        b.H.Health = 59;
        b.Life(b.H, 5);
        b.H.Health = 30;
        b.Copy();
        b.Life(b.H, 3);
        b.Eq(b.H.Health, 36, "still twice after a capped heal");
    }

    static void AthenaBlessings(Bench b)
    {
        b.Give<TheOwlsEyesBlessing>();
        b.Give<TheAnvilBlessing>();
        b.Give<TheOliveBranchBlessing>();
        Follower f = b.Put<Peltast>(b.H);
        b.Cast<Talaria>(f);
        b.Eq(b.Scroll, 3, "1, Owl, Anvil");
        b.Eq(b.InHand<Talaria>(), 1, "Olive Branch copy");
        b.Cast<Talaria>(f);
        b.Eq(b.InHand<Talaria>(), 1, "first spell only");
    }

    static void WarAndSea(Bench b)
    {
        b.Give<SpoilsOfWarBlessing>();
        b.Give<TheTridentBlessing>();
        b.Give<EleusinianMysteriesBlessing>();
        Follower f = b.Put<Cetus>(b.H);
        b.Hurt(b.Put<Peltast>(b.A), 3, f);
        b.Hurt(b.Put<Peltast>(b.A), 3, f);
        b.Eq(b.Gold, 1, "Spoils once a turn");
        b.Eq(b.A.Health, 48, "Trident");
        b.Kill(f);
        b.Eq(b.Crop, 1, "Mysteries");
    }

    static void SacrificeBlessings(Bench b)
    {
        b.Give<TheEndlessKraterBlessing>();
        b.Give<ThyrsusBlessing>();
        b.Sacrifice(b.Put<Peltast>(b.H));
        b.Eq(b.Count<Satyr>(b.H), 1, "Satyr");
        b.Eq(b.Crop, 3, "2, and 1 for the Satyr");
    }

    static void StartOfTurnBlessings(Bench b)
    {
        b.Give<ThePythiasTripodBlessing>();
        b.Give<MnemosyneBlessing>();
        for (int i = 0; i < 6; i++) b.Hand<Hoplite>(b.H);
        b.Copy();
        b.NextTurn();
        b.Eq(b.Scroll, 5, "Tripod, up to 5");
        b.Eq(b.H.Hand.Count, 7, "Mnemosyne");
    }

    static void LowTideDrowns(Bench b)
    {
        b.Give<LowTideBlessing>();
        b.Put<Peltast>(b.H);
        b.Put<Cetus>(b.H);
        b.Put<Cetus>(b.A);
        b.Put<Peltast>(b.A);
        b.NextTurn();
        b.Eq(b.Count<Peltast>(b.H) + b.Count<Peltast>(b.A) + "/" + b.Row(b.H) + "/" + b.Row(b.A), "0/1/1", "the weakest go");
    }

    static void PlayedFollowerBlessings(Bench b)
    {
        b.Give<TriptolemussChariotBlessing>();
        b.Give<TitanBloodBlessing>();
        b.Play(b.Make<Cetus>(b.H));
        b.Eq(b.Row(b.H), 2, "twice");
        b.Eq(Mine(b, 0).CurrentAttack + "/" + Mine(b, 0).CurrentHealth, "4/6", "Titan Blood");
        b.Check(Mine(b, 0).HasSprint, "Sprint");
        b.Eq(Mine(b, 1).CurrentAttack + "/" + Mine(b, 1).CurrentHealth, "1/1", "the copy");
        b.Play(b.Make<Peltast>(b.H));
        b.Eq(b.Row(b.H), 3, "first only");
    }

    static void SilverBowAndGaia(Bench b)
    {
        b.Give<TheSilverBowBlessing>();
        b.Give<GaiasBroodBlessing>();
        Follower archer = b.Put<Toxotes>(b.H);
        b.Eq(archer.CurrentAttack - archer.BaseAttack, 1, "Archer +1");
        Follower dear = b.Make<Cetus>(b.H);
        dear.Costs = HubrisContent.GoldCost(5);
        b.Eq(dear.GetCosts()[OfferingType.Gold], 3, "5 costs 3");
        dear.Costs = HubrisContent.GoldCost(4);
        b.Eq(dear.GetCosts()[OfferingType.Gold], 4, "4 costs 4");
    }

    static void StylusDrawsOnTheThird(Bench b)
    {
        b.Give<CalliopesStylusBlessing>();
        b.Cast<AgedWine>();
        b.Cast<AgedWine>();
        b.Copy();
        b.Cast<AgedWine>();
        b.Eq(b.H.Hand.Count, 3, "3 cards");
        b.Cast<AgedWine>();
        b.Eq(b.H.Hand.Count, 3, "once");
    }

    static void StandingRites(Bench b)
    {
        b.Altar<PanMajor>();
        b.Altar<AthenaMinor>();
        b.Put<Peltast>(b.A);
        b.Give<PanicInTheRanksBlessing>(firstTurn: true);
        b.Give<PallassCounselBlessing>(firstTurn: true);
        b.Check(b.H.PlayerEffects.Exists(e => e is PanMajorEffectDef), "Pan Major is up");
        b.Check(!Theirs(b, 0).HasStaticEffect(StaticEffect.Protected), "never shields an enemy");
    }

    static void Companions(Bench b)
    {
        b.Give<PhobosAndDeimosBlessing>(true);
        b.Give<TalosBlessing>(true);
        b.Give<ActaeonsStagBlessing>(true);
        b.Give<CassiopeiaAnathema>(true);
        b.Eq(b.Row(b.H) + "/" + b.Count<Cetus>(b.A) + "/" + b.Crop, "4/1/0", "rows, no Crop");
    }

    // -------------------------------------------------------------------------------------------- trinkets ---

    static void KernosAndKnisa(Bench b)
    {
        b.Give<KernosTrinket>();
        b.Give<KnisaTrinket>();
        b.Use<PanMinor>();
        b.Use<PanMinor>();
        b.Eq(b.Gold, 0, "one altar");
        b.Copy();
        b.Use<PanMajor>();
        b.Use<PanMajor>();
        b.Eq(b.Gold, 2, "both, once");
        b.Eq(b.A.Health, 46, "Knisa");
    }

    // ------------------------------------------------------------------------------------------- anathemas ---

    static void OutOfReach(Bench b)
    {
        b.Give<TantalusAnathema>();
        b.NextTurn();
        b.Copy();
        Card held = b.H.Hand.FirstOrDefault(b.H.IsOutOfReach);
        b.Check(held != null, "one card is held");
        if (held == null) return;
        held.Costs = HubrisContent.GoldCost(0);
        b.Check(!held.CanPlay(), "can't be played");
        b.Discard(held);
        b.Check(b.H.Hand.Contains(held), "can't be discarded");
        b.EndTurn();
        b.Check(!b.H.IsOutOfReach(held), "free again");
    }

    static void LastWord(Bench b)
    {
        b.Give<EchoAnathema>();
        b.Cast<AgedWine>();
        Card again = b.Hand<AgedWine>(b.H);
        b.Check(!again.CanPlay(), "not twice");
        b.NextTurn();
        b.Check(again.CanPlay(), "next turn");
    }

    static void FalseThunder(Bench b)
    {
        b.Give<SalmoneusAnathema>();
        b.Cast<FirstFlame>(b.Put<Hoplite>(b.A));
        b.Eq(b.H.Health, 52, "+3, -1");
        b.Copy();
        b.Cast<Contraption>(b.Put<Peltast>(b.H));
        b.Eq(b.H.Health, 52, "no damage, no thunder");
        b.Put<Hoplite>(b.A);
        b.Put<Hoplite>(b.A);
        b.Cast<ApollosPlague>();
        b.Eq(b.H.Health, 51, "once a spell");
    }

    static void StartOfTurnAnathemas(Bench b)
    {
        b.Give<PhlegyasAnathema>();
        for (int i = 0; i < 3; i++) b.Put<Cetus>(b.H);
        b.NextTurn();
        b.Eq(string.Join(",", b.H.BattleRow.Followers.Select(f => f.CurrentHealth)), "5,3,5", "the middle one");
    }

    static void WebAndHunt(Bench b)
    {
        b.Give<ArachneAnathema>();
        b.Put<Cetus>(b.H);
        b.Put<Cetus>(b.H);
        b.NextTurn();
        b.Eq(b.H.BattleRow.Followers.Count(f => f.CanAttack()), 1, "one webbed");
        b.Copy();
        b.Give<ActaeonAnathema>();
        b.NextTurn();
        b.Eq(b.H.BattleRow.Followers.Count(f => f.CanAttack()), 1, "the hunter can still attack");
        b.Check(b.H.BattleRow.Followers.Any(f => f.CurrentHealth < 5), "the stag was hurt");
    }

    static void EndOfTurnAnathemas(Bench b)
    {
        b.Give<NiobeAnathema>();
        b.Give<ErysichthonAnathema>();
        for (int i = 0; i < 4; i++) b.Put<Peltast>(b.H);
        b.Put<Cetus>(b.H);
        b.EndTurn();
        b.Eq(b.Count<Cetus>(b.H) + "/" + b.Row(b.H), "0/4", "the strongest is shot");
        b.Eq(b.H.Health, 50, "fed this turn");
        b.EndTurn();
        b.NextTurn();
        b.Eq(b.H.Health, 46, "hungry");
    }

    static void GoldenTouch(Bench b)
    {
        b.Give<MidasAnathema>();
        b.NextTurn();
        b.Eq(b.InHand<TouchedGold>() + "/" + b.H.Hand.Count, "1/6", "one card turned");
        int gold = b.Gold;
        b.Cast(b.H.Hand.OfType<TouchedGold>().First());
        b.Eq(b.Gold, gold + 1, "1 Gold");
    }

    // ----------------------------------------------------------------------------------------- everything ---

    /// <summary>Every trinket survives a fight start, a copy and two turns without throwing, and nothing is left a draft.</summary>
    static void EveryRewardRuns(Bench b)
    {
        foreach (Type type in typeof(Card).Assembly.GetTypes().Where(t => !t.IsAbstract))
        {
            if (typeof(IDraftContent).IsAssignableFrom(type)) b.Failures.Add(type.Name + " is still a draft");
            if (!typeof(Trinket).IsAssignableFrom(type) || !typeof(IHubrisContent).IsAssignableFrom(type)) continue;
            try
            {
                Bench fresh = new Bench();
                ((Trinket)Activator.CreateInstance(type)).ApplyEffect(fresh.H, false);
                fresh.Put<Hoplite>(fresh.H);
                fresh.Put<Hoplite>(fresh.A);
                fresh.Copy();
                fresh.Cast<Smite>(fresh.A);
                fresh.NextTurn();
                fresh.NextTurn();
            }
            catch (Exception e) { b.Failures.Add(type.Name + ": " + e.Message + e.StackTrace.Split('\n')[0]); }
        }
    }
}
