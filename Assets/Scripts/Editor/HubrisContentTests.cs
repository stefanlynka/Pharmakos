using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// Rule checks for the Hubris content, run in play mode with any fight up (Controller.StartTestChamber()), from MCP
/// execute_code: HubrisContentTests.Run() for everything, Run("Hygieia") for the tests with that in their name.
/// Each test gets its own simulated copy of the fight, stripped to two empty rows, so it also exercises the deep copies
/// the AI plans on, touches nothing on screen and takes milliseconds. Add a "static void Name(Bench b)" to a *Tests
/// partial below; a failed Check or an exception fails it. What the player sees still has to be looked at in a fight.
/// </summary>
public static partial class HubrisContentTests
{
    public static string Run(string filter = null)
    {
        if (Controller.Instance == null || Controller.Instance.CanonGameState == null)
            return "Start a fight first (Controller.Instance.StartTestChamber())";

        StringBuilder report = new StringBuilder();
        int passed = 0, failed = 0;
        foreach (MethodInfo test in typeof(HubrisContentTests).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
            .Where(m => !m.IsGenericMethod && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Bench)))
        {
            if (!string.IsNullOrEmpty(filter) && test.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Bench bench = new Bench();
            try { test.Invoke(null, new object[] { bench }); }
            catch (TargetInvocationException e) { bench.Failures.Add(e.InnerException.ToString()); }
            if (bench.Failures.Count == 0) { passed++; continue; }
            failed++;
            report.AppendLine("FAIL " + test.Name + ": " + string.Join("; ", bench.Failures));
        }
        return passed + " passed, " + failed + " failed\n" + report;
    }

    /// <summary>One test's fight: the human's turn, empty rows, hands and piles, 60 life, no offerings.</summary>
    public class Bench
    {
        public GameState S;
        public readonly List<string> Failures = new List<string>();
        public Player H => S.Human;
        public Player A => S.AI;

        public Bench()
        {
            S = new GameState(Controller.Instance.CanonGameState, true) { CurrentTeamID = Controller.Instance.CanonGameState.Human.PlayerID };
            foreach (Player p in new[] { H, A })
            {
                foreach (PlayerEffect effect in p.PlayerEffects) effect.Unapply();
                p.PlayerEffects.Clear();
                foreach (Follower f in p.BattleRow.Followers) f.RemoveEffects();
                p.BattleRow.Followers.Clear();
                p.Hand.Clear();
                p.Deck.Clear();
                p.Graveyard.Clear();
                p.DeckBlueprint = new List<Card>();
                p.StartOfTurnActions.Clear();
                p.EndOfTurnActions.Clear();
                p.StartOfEveryTurnActions.Clear();
                p.EndOfEveryTurnActions.Clear();
                p.Health = 50;
                p.StartingHealth = 60;
                p.FreeRituals = false;
                p.AttackCap = 0;
                foreach (OfferingType type in p.OfferingBonus.Keys.ToList()) p.OfferingBonus[type] = 0;
                foreach (OfferingType type in p.Offerings.Keys.ToList()) p.Offerings[type] = 0;
                for (int i = 0; i < 20; i++) p.Deck.Add(Make<Myrmidon>(p));
            }
            S.LastFollowerThatDied = null;
            S.FollowerDeathsThisTurn = 0;
        }

        public void Check(bool ok, string what) { if (!ok) Failures.Add(what); }
        public void Eq(object got, object want, string what) { if (!Equals(got, want)) Failures.Add(what + ": got " + got + ", want " + want); }

        public T Make<T>(Player p) where T : Card, new() => (T)Make(typeof(T), p);
        public Card Make(Type type, Player p) { Card card = (Card)Activator.CreateInstance(type); card.Init(p); return card; }

        /// <summary>Puts a follower in a row with its enter effects, making no Crop, ready to attack.</summary>
        public T Put<T>(Player p) where T : Follower, new()
        {
            T follower = Make<T>(p);
            S.ActionHandler.AddAction(new SummonFollowerAction(follower, -1, false));
            follower.PlayedThisTurn = false;
            return follower;
        }

        public T Hand<T>(Player p) where T : Card, new() { T card = Make<T>(p); p.Hand.Add(card); return card; }
        public void Play(Follower f) { f.Costs = HubrisContent.GoldCost(0); if (!f.Owner.Hand.Contains(f)) f.Owner.Hand.Add(f); f.Owner.TryPlayFollower(f, f.Owner.BattleRow.Followers.Count); }
        public void Cast<T>(ITarget target = null) where T : Spell, new() => Cast(Make<T>(H), target);
        public void Cast(Spell s, ITarget target = null) { s.Costs = HubrisContent.GoldCost(0); if (!s.Owner.Hand.Contains(s)) s.Owner.Hand.Add(s); s.Owner.TryPlaySpell(s, target); }
        public void Kill(Follower f) => S.ActionHandler.AddAction(new KillFollowerAction(H, f));
        public void Sacrifice(Follower f) => S.ActionHandler.AddAction(new KillFollowerAction(H, f, true));
        public void Hurt(ITarget t, int n, ITarget from = null) => S.ActionHandler.AddAction(new DealDamageAction(from ?? A, t, n));
        public void Life(Player p, int n) => S.ActionHandler.AddAction(new ChangePlayerHealthAction(p, p, n));
        public void Attack(Follower f, ITarget t) => S.ActionHandler.AddAction(new PreAttackWithFollowerAction(f, t));
        public void Discard(Card c) => c.Owner.TryDiscardCard(c);

        /// <summary>Uses a ritual, free, through the same action as a click; it takes an altar if it has none.</summary>
        public T Use<T>(ITarget target = null, Player p = null) where T : Ritual, new()
        {
            T ritual = Altar<T>(p);
            S.ActionHandler.AddAction(new PlayRitualAction(ritual, target ?? ritual.Owner));
            return ritual;
        }

        public T Altar<T>(Player p = null) where T : Ritual, new()
        {
            p = p ?? H;
            if (p.MinorRitual is T minor) return minor;
            if (p.MajorRitual is T major) return major;
            T ritual = new T();
            p.LoadRitual(ritual, typeof(T).Name.EndsWith("Major") ? 1 : 0);
            return ritual;
        }

        /// <summary>Gives a trinket, blessing or anathema. The first-turn part (companions, standing rites) runs only when asked.</summary>
        public PlayerEffect Give<T>(bool firstTurn = false) where T : Trinket, new()
        {
            new T().ApplyEffect(H, false);
            PlayerEffect effect = H.PlayerEffects[H.PlayerEffects.Count - 1];
            if (firstTurn) ((HubrisRewardEffect)effect).OnFirstTurn();
            return effect;
        }

        /// <summary>End-of-turn effects, then the other side's start of turn: the two halves the game runs either side of its animations.</summary>
        public void EndTurn() { S.DoEndOfTurnActions(); S.EndTurn(); }
        /// <summary>The whole enemy turn passes (it does nothing) and the human's next turn starts.</summary>
        public void NextTurn() { EndTurn(); EndTurn(); }
        /// <summary>Carries on in a deep copy, as the AI does: everything after this tests what was copied.</summary>
        public void Copy() => S = new GameState(S, true);

        public int Off(OfferingType type) => H.Offerings[type];
        public int Blood => Off(OfferingType.Blood);
        public int Bone => Off(OfferingType.Bone);
        public int Crop => Off(OfferingType.Crop);
        public int Scroll => Off(OfferingType.Scroll);
        public int Gold => Off(OfferingType.Gold);
        public int Row(Player p) => p.BattleRow.Followers.Count;
        public int Count<T>(Player p) => p.BattleRow.Followers.Count(f => f is T);
        public int InHand<T>() => H.Hand.Count(c => c is T);
    }

    // ------------------------------------------------------------------ existing cards the 24 Dec changes touch ---

    static void RitualTrinketsStopAtFive(Bench b)
    {
        b.Give<GoldenFleeceTuftTrinket>();
        b.Give<VialOfAmbrosiaTrinket>();
        b.H.Health = 10;
        for (int i = 0; i < 4; i++) b.Use<PanMinor>();
        b.Copy();
        for (int i = 0; i < 4; i++) b.Use<PanMinor>();
        b.Eq(b.Gold, 5, "Fleece gold");
        b.Eq(b.H.Health, 25, "Ambrosia life");
        b.NextTurn();
        b.H.Offerings[OfferingType.Gold] = 0;
        b.Use<PanMinor>();
        b.Eq(b.Gold, 1, "Fleece starts over next turn");
    }

    static void PeltastTrumpetAndLyre(Bench b)
    {
        b.Give<PeltastTrumpetTrinket>();
        for (int i = 0; i < 7; i++) b.Use<PanMinor>();
        b.Eq(b.Count<Peltast>(b.H), 5, "Peltasts");
        b.Give<LyreOfApolloTrinket>();
        b.H.Hand.Clear();
        b.Use<PanMinor>();
        b.Eq(b.InHand<Myrmidon>(), 2, "Lyre draws");
    }

    static void HephaestusMajorReturnsEverySpell(Bench b)
    {
        Follower f = b.Put<Myrmidon>(b.H);
        b.Cast<Contraption>(f);
        b.Use<HephaestusMajor>();
        b.Cast<Blessing>(f);
        b.Copy();
        f = b.H.BattleRow.Followers[0];
        Spell enemy = b.Make<Talaria>(b.A);
        b.Cast(enemy, f);
        b.H.Hand.Clear();
        b.Kill(f);
        b.Eq(b.InHand<Contraption>() + "/" + b.InHand<Blessing>() + "/" + b.InHand<Talaria>(), "1/1/1", "spells back");
        b.Check(b.H.Hand.All(c => c.Costs[OfferingType.Gold] == 0), "cost 1 less");
    }

    static void SpellsTriedInACopyStayThere(Bench b)
    {
        Follower f = b.Put<Myrmidon>(b.H);
        GameState real = b.S;
        b.Copy();
        b.Cast<Contraption>(b.H.BattleRow.Followers[0]);
        b.Eq(real.Human.BattleRow.Followers[0].SpellsCastOnThis.Count, 0, "spells on the original");
    }

    // ------------------------------------------------------------------------------------------ life as a cost ---

    static void LifeSpells(Bench b)
    {
        Follower foe = b.Put<Hoplite>(b.A);
        int foeHealth = foe.CurrentHealth;
        b.Cast<BloodOath>();
        b.Eq(b.H.Health, 48, "Blood Oath life");
        b.Eq(b.H.Hand.Count, 1, "Blood Oath draw");
        b.Cast<Machaira>(foe);
        b.Eq(foe.CurrentHealth, foeHealth - 3, "Machaira damage");
        b.Cast<Nekyia>();
        b.Eq(b.Count<Shade>(b.H), 2, "Shades");
        Follower shade = b.H.BattleRow.Followers[0];
        b.Cast<Ichor>(shade);
        b.Eq(shade.CurrentAttack + "/" + shade.CurrentHealth, "4/4", "Ichor");
        b.Eq(b.H.Health, 39, "life paid");
        b.Cast<BloodDebt>();
        b.Copy();
        b.NextTurn();
        b.Eq(b.H.Health, 42, "Blood Debt repays");
        b.Eq(b.Blood, 6, "Blood from the repayment");
    }

    static void StrixKorybantCadmus(Bench b)
    {
        Strix strix = b.Put<Strix>(b.H);
        Korybant korybant = b.Put<Korybant>(b.H);
        b.Put<Cadmus>(b.H);
        for (int i = 0; i < 4; i++) b.Life(b.H, -1);
        b.Copy();
        for (int i = 0; i < 4; i++) b.Life(b.H, -1);
        b.Eq(b.Count<Ekdromos>(b.H), 5, "Ekdromoi (capped at 5, and the row)");
        b.Check(b.H.BattleRow.Followers.First(f => f is Ekdromos).HasSprint, "Ekdromos sprints");
        b.Eq(b.H.BattleRow.Followers[1].CurrentAttack, 10, "Korybant attack");
        b.NextTurn();
        b.Eq(b.H.BattleRow.Followers[0].CurrentAttack, 3, "Strix grows");
    }

    static void HygieiaHealsNeighboursOnly(Bench b)
    {
        Follower left = b.Put<Hoplite>(b.H), far;
        b.Put<Hygieia>(b.H);
        Follower right = b.Put<Hoplite>(b.H);
        far = b.Put<Hoplite>(b.H);
        foreach (Follower f in new[] { left, right, far }) b.Hurt(f, 2);
        b.Copy();
        b.EndTurn();
        List<Follower> row = b.H.BattleRow.Followers;
        b.Eq(row[0].CurrentHealth, row[0].MaxHealth, "left");
        b.Eq(row[2].CurrentHealth, row[2].MaxHealth, "right");
        b.Eq(row[3].CurrentHealth, row[3].MaxHealth - 2, "far one untouched");
        b.Eq(b.H.Health, 50, "no life for you");
    }

    static void AcolyteOfHeraTrades(Bench b)
    {
        b.Kill(b.Put<AcolyteOfHera>(b.H));
        b.Eq(b.H.Health, 50, "life back");
        b.Eq(b.Blood, 8, "Blood from four changes of 2");
    }

    // --------------------------------------------------------------------------------------------- discarding ---

    static void DiscardPayoffs(Bench b)
    {
        b.Put<SibylOfCumae>(b.H);
        b.Put<Penelope>(b.H);
        b.Give<WatersOfLetheTrinket>();
        b.Give<HecatesTorchTrinket>();
        b.Give<CrossroadsOfferingTrinket>();
        b.Copy();
        for (int i = 0; i < 7; i++) b.Discard(b.Hand<Sheep>(b.H));
        b.Eq(b.InHand<Myrmidon>(), 5, "Sibyl draws");
        b.Eq(b.Count<Peltast>(b.H), 5, "Penelope's Peltasts");
        b.Eq(b.Scroll, 5, "Lethe Scroll");
        b.Eq(b.A.Health, 45, "Torch damage");
        int perTurn = b.H.GoldPerTurn;
        b.NextTurn();
        b.Eq(b.Gold, perTurn + 5, "Crossroads Gold next turn");
    }

    static void HecateRituals(Bench b)
    {
        b.Use<HecateMajor>();
        for (int i = 0; i < 6; i++) b.Hand<Sheep>(b.H);
        b.Copy();
        b.Use<HecateMinor>();
        b.Eq(b.InHand<Myrmidon>(), 4, "draws 4");
        b.Eq(b.InHand<Sheep>(), 0, "old hand gone");
        b.Eq(b.Bone + "/" + b.Crop, "5/5", "five Doomed: Bone/Crop");
        b.Eq(b.Row(b.H), 0, "Doomed leave no body");
        b.H.Hand.Clear();
        b.Use<HecateMinor>();
        b.Eq(b.H.Hand.Count, 4, "draws with an empty hand");
    }

    static void HecateBlessings(Bench b)
    {
        b.Give<TorchbearerBlessing>();
        b.Give<KeysOfHadesBlessing>();
        b.Discard(b.Hand<Hoplite>(b.H));
        b.Discard(b.Hand<Hoplite>(b.H));
        b.Eq(b.Count<Hoplite>(b.H), 1, "Keys: only the first");
        b.Eq(b.H.Graveyard.Count, 1, "the second is discarded");
        b.Eq(b.InHand<Myrmidon>(), 2, "Torchbearer draws");
        b.Kill(b.Put<AcolyteOfHecate>(b.H));
        b.Eq(b.InHand<Myrmidon>(), 6, "Acolyte draws 2 and 2");
    }

    // --------------------------------------------------------------------------- blessings changed on 24 Dec ---

    static void CaduceusGivesHeralds(Bench b)
    {
        b.Give<CaduceusBlessing>();
        for (int i = 0; i < 6; i++) b.Discard(b.Hand<Sheep>(b.H));
        b.Eq(b.InHand<Herald>(), 5, "Heralds");
    }

    static void AsphodelAnswersEnemyDeaths(Bench b)
    {
        b.Give<AsphodelBlessing>();
        b.Kill(b.Put<Sheep>(b.H));
        b.Eq(b.Crop, 0, "own deaths don't count");
        int bone = b.Bone;
        b.Copy();
        for (int i = 0; i < 6; i++) b.Kill(b.Put<Hoplite>(b.A));
        b.Eq(b.Crop, 5, "Crop from five Doomed");
        b.Eq(b.Bone - bone, 11, "Bone from six deaths and five Doomed");
    }

    static void SharedMeal(Bench b)
    {
        b.Give<FirstPortionBlessing>();
        b.Play(b.Make<Myrmidon>(b.H));
        b.Eq(b.Count<Ekdromos>(b.H), 1, "one Ekdromos per follower played");
        b.Put<Sheep>(b.H);
        b.Eq(b.Count<Ekdromos>(b.H), 1, "summons don't count");
    }

    static void AetosDiosAndHearthWarmthCap(Bench b)
    {
        b.Give<AetosDiosBlessing>(firstTurn: true);
        Follower eagle = b.H.BattleRow.Followers[0];
        int attack = eagle.CurrentAttack;
        for (int i = 0; i < 7; i++) b.Use<PanMinor>();
        b.Eq(eagle.CurrentAttack, attack + 5, "eagle");
        b.Give<HearthWarmthBlessing>();
        Follower f = b.Put<Hoplite>(b.H);
        b.H.MinorRitual = null;
        int health = eagle.CurrentHealth;
        for (int i = 0; i < 7; i++) b.Use<HestiaMinor>(f);
        b.Eq(eagle.CurrentHealth, health + 5, "Hearth-Warmth on the neighbour");
    }
}
