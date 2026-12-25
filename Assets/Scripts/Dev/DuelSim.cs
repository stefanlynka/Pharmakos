#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Headless fights for design work: two sides play whole combats through the model only (a simulated GameState, no
/// view, no animations, no live-game state touched), many at once on worker threads.
///
/// The enemy side plays with <see cref="Policy.Ai"/>, a copy of the shipping AI's search (AIPlayer: cards, then
/// rituals, then attacks; followers placed at the right end; one plan of up to 12 decisions a turn). The player side
/// can use the same, or <see cref="Policy.Combo"/>: rituals may be used at any point (so Blood and Bone from attacks
/// can pay for them), followers may go at either end, and the turn is re-planned until nothing is left. Each plan
/// stops looking deeper after <see cref="CopyCap"/> state copies.
/// Neither policy discards, so neither plays like a strong human; treat win rates as relative, not absolute.
///
/// Start a batch from MCP execute_code in play mode (setup reads ProgressionHandler, so a run or the test chamber
/// must be loaded): <c>DuelSim.Start("name", matchups)</c>, then poll <c>DuelSim.Status</c>. Results go to
/// Claude/Design/Sim/&lt;name&gt;_fights.csv, _turns.csv and _summary.md. See Assets/Scripts/Dev/CLAUDE.md.
/// </summary>
public static class DuelSim
{
    public enum Policy { Ai, Combo }

    /// <summary>One side of a fight. Card, ritual and trinket instances here are templates: each fight copies them.</summary>
    public sealed class Side
    {
        public string Label = "";
        public List<Card> Deck = new List<Card>();
        public Ritual Minor, Major;
        public List<Trinket> Trinkets = new List<Trinket>();
        public List<Follower> StartingRow = new List<Follower>();
        public List<Trinket> TwistBuffs = new List<Trinket>();
        public int TwistInterval = 99;
        public int TwistFirstTurn = 1;
        /// <summary>Cards the side starts with instead of its first draw (a god's opening hand).</summary>
        public List<Card> OpeningHand = new List<Card>();
        public int Health = 20;
        public int GoldPerTurn = 3;
        public int CardsPerTurn = 5;
        public Policy Policy = Policy.Ai;
        /// <summary>A lasting rule put on this side's player when the fight is built (a god's rule, e.g. Zeus's Tallest Tree).</summary>
        public Func<Player, StaticPlayerEffect> Rule;

        public Side Clone(string label = null)
        {
            Side copy = (Side)MemberwiseClone();
            copy.Label = label ?? Label;
            copy.Deck = new List<Card>(Deck);
            copy.Trinkets = new List<Trinket>(Trinkets);
            copy.StartingRow = new List<Follower>(StartingRow);
            copy.TwistBuffs = new List<Trinket>(TwistBuffs);
            copy.OpeningHand = new List<Card>(OpeningHand);
            return copy;
        }

        public Side With(params string[] cardClassNames)
        {
            foreach (string name in cardClassNames) Deck.Add(MakeCard(name));
            return this;
        }

        public Side Without(string cardClassName, int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                int index = Deck.FindIndex(c => c.GetType().Name == cardClassName);
                if (index >= 0) Deck.RemoveAt(index);
            }
            return this;
        }
    }

    public sealed class Matchup
    {
        public string Name;
        public Side Player;
        public Side Enemy;
        public int Fights = 50;
    }

    /// <summary>
    /// With paired seeds, fight i against an enemy gets the same seed in every matchup against that enemy (same shuffles
    /// and draws for the enemy, same RNG stream), so two player variants are compared fight for fight.
    /// </summary>
    public static bool PairedSeeds = true;

    static int PairedSeed(int batchSeed, string enemyLabel, int index)
    {
        uint hash = 2166136261u;
        foreach (char c in enemyLabel) hash = (hash ^ c) * 16777619u;
        hash ^= (uint)batchSeed * 2654435761u;
        hash ^= (uint)(index + 1) * 40503u;
        hash *= 16777619u;
        return (int)(hash & 0x7fffffff) | 1;
    }

    // ---------------------------------------------------------------- building sides from the game's own data

    public static Card MakeCard(string className) => (Card)Activator.CreateInstance(FindType(className, typeof(Card)));
    public static Ritual MakeRitual(string className) => string.IsNullOrEmpty(className) ? null : (Ritual)Activator.CreateInstance(FindType(className, typeof(Ritual)));
    public static Trinket MakeTrinket(string className) => (Trinket)Activator.CreateInstance(FindType(className, typeof(Trinket)));

    static Type FindType(string name, Type baseType)
    {
        Type type = typeof(Card).Assembly.GetType(name);
        if (type == null || !baseType.IsAssignableFrom(type))
            throw new ArgumentException("DuelSim: no " + baseType.Name + " class called " + name);
        return type;
    }

    /// <summary>The run's starting deck (PlayerStarterDeck) with the player's usual health and gold for that fight.</summary>
    public static Side Starter(int fightIndex = 1, Policy policy = Policy.Combo)
    {
        PlayerDetails details = Controller.Instance.ProgressionHandler.DetailsByDeckName[ProgressionHandler.DeckName.PlayerStarterDeck];
        Side side = new Side
        {
            Label = "Starter",
            Policy = policy,
            Health = PlayerHealthForFight(fightIndex),
            GoldPerTurn = details.GoldPerTurn,
            CardsPerTurn = details.CardsPerTurn,
        };
        foreach (Card card in details.DeckBlueprint[0]) side.Deck.Add(card.MakeBaseCopy());
        return side;
    }

    /// <summary>Player health as ProgressionHandler.GetPlayerHealth gives it, where fightIndex is the run's combat count.</summary>
    public static int PlayerHealthForFight(int fightIndex) => fightIndex >= 12 ? 40 : 15 + fightIndex / 3 * 5;

    /// <summary>An enemy as it is met on a floor: its pool's deck, rituals, trinkets, row and Twist of Fate, and the floor's health and gold.</summary>
    public static Side Enemy(ProgressionHandler.DeckName deckName, int floor)
    {
        PlayerDetails details = Controller.Instance.ProgressionHandler.DetailsByDeckName[deckName];
        int pool = ProgressionHandler.GetDetailsPool(details, floor);
        if (!details.DeckBlueprint.ContainsKey(pool))
            pool = details.DeckBlueprint.Keys.Max();

        Side side = new Side
        {
            Label = deckName + " (floor " + floor + ")",
            Policy = Policy.Ai,
            Health = ProgressionHandler.TryGetFixedBossHealth(deckName, out int bossHealth)
                ? bossHealth
                : ProgressionHandler.GetEnemyHealthForFloor(floor),
            GoldPerTurn = floor >= 10 ? 5 : 2 + Mathf.Min(pool, 2),
            CardsPerTurn = details.CardsPerTurn,
        };
        foreach (Card card in details.DeckBlueprint[pool]) side.Deck.Add(card.MakeBaseCopy());
        if (details.MinorRituals.TryGetValue(pool, out Ritual minor) && minor != null) side.Minor = minor.MakeBaseCopy();
        if (details.MajorRituals.TryGetValue(pool, out Ritual major) && major != null) side.Major = major.MakeBaseCopy();
        if (details.Trinkets.TryGetValue(pool, out List<Trinket> trinkets))
            foreach (Trinket trinket in trinkets) side.Trinkets.Add(trinket.MakeBaseCopy());
        if (details.TwistOfFateBuffs.TryGetValue(pool, out List<Trinket> twists))
            foreach (Trinket trinket in twists) side.TwistBuffs.Add(trinket.MakeBaseCopy());
        if (details.TwistOfFateIntervals.TryGetValue(pool, out int interval)) side.TwistInterval = interval;
        if (details.StartingBattleRow.TryGetValue(pool, out List<Follower> row))
            foreach (Follower follower in row) side.StartingRow.Add((Follower)follower.MakeBaseCopy());
        return side;
    }

    /// <summary>
    /// A Hubris god as it comes down (HubrisGods): its deck, entering row, rituals, rule, health and gold.
    /// crossingsBefore is how many gods came down earlier this run. withRule false leaves the rule off (to weigh it).
    /// </summary>
    public static Side God(string god, int crossingsBefore = 0, bool withRule = true)
    {
        Side side = new Side
        {
            Label = god + (withRule ? "" : " (no rule)") + (crossingsBefore > 0 ? " +" + crossingsBefore : ""),
            Policy = Policy.Ai,
            Health = HubrisGods.Health(crossingsBefore),
            GoldPerTurn = HubrisGods.GoldPerTurn(god, crossingsBefore),
            CardsPerTurn = 5,
            TwistInterval = HubrisGods.TwistInterval(god, crossingsBefore),
            TwistFirstTurn = HubrisGods.TwistFirstTurn,
        };
        side.TwistBuffs.AddRange(HubrisGods.TwistBuffs(god, crossingsBefore));
        side.OpeningHand.AddRange(HubrisGods.OpeningHand(god, crossingsBefore));
        side.Deck.AddRange(HubrisGods.DeckCards(god, crossingsBefore));
        side.StartingRow.AddRange(HubrisGods.EnteringFollowers(god, crossingsBefore));
        side.Minor = HubrisGods.MinorRitual(god, crossingsBefore);
        side.Major = HubrisGods.MajorRitual(god, crossingsBefore);
        if (withRule)
            side.Rule = player => HubrisGods.GodRule(player, god, crossingsBefore);
        return side;
    }

    // ---------------------------------------------------------------- results

    public sealed class TurnRecord
    {
        public int Turn;
        public int Blood, Bone, Crop, Scroll;      // generated this turn
        public int RitualSpend;                    // offerings the side's rituals took (after reductions)
        public List<string> Rituals = new List<string>();
        public int CardsPlayed, Attacks;
        public int OwnHealth, EnemyHealth;         // after the turn
        public int Generated => Blood + Bone + Crop + Scroll;
    }

    public sealed class FightRecord
    {
        public string Matchup;
        public int Index, Seed;
        public string Winner = "none";             // player, enemy, none (turn cap)
        public int PlayerTurns, EnemyTurns;
        public int PlayerHealth, EnemyHealth;
        public string Error = "";
        public List<TurnRecord> PlayerTurnRecords = new List<TurnRecord>();
        public List<TurnRecord> EnemyTurnRecords = new List<TurnRecord>();
        public Dictionary<string, int> PlayerCardsPlayed = new Dictionary<string, int>();
    }

    public static string Status { get; private set; } = "idle";
    public static bool Busy => running != null && !running.IsCompleted;
    static Task running;
    static CancellationTokenSource cancel;
    public const int MaxTurnsPerSide = 30;

    public static string OutputFolder =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Claude", "Design", "Sim"));

    static volatile bool stopping;

    /// <summary>Stops the batch: fights in progress end at their next decision and are written as unfinished.</summary>
    public static void Stop()
    {
        stopping = true;
        cancel?.Cancel();
    }

    /// <summary>Runs every matchup's fights on worker threads. Call on the main thread (copies templates first).</summary>
    public static bool Start(string batchName, List<Matchup> matchups, int seed = 1, int threads = 0)
    {
        if (Busy)
        {
            Debug.LogWarning("DuelSim: a batch is already running (" + Status + ").");
            return false;
        }

        // Templates are only read by the workers (MakeBaseCopy per fight), so nothing live is shared.
        var jobs = new List<(Matchup matchup, int index, int fightSeed)>();
        var rng = new System.Random(seed);
        foreach (Matchup matchup in matchups)
            for (int i = 0; i < matchup.Fights; i++)
                jobs.Add((matchup, i, PairedSeeds ? PairedSeed(seed, matchup.Enemy.Label, i) : rng.Next(1, int.MaxValue)));

        string folder = OutputFolder;
        Directory.CreateDirectory(folder);
        cancel = new CancellationTokenSource();
        stopping = false;
        CancellationToken token = cancel.Token;
        // The search allocates a GameState per option, and Unity's garbage collector stops every thread, so threads
        // barely help: 4 run about 1.3x as fast as 1, and 14 run slower than 1. About 2 fights a second either way.
        int workers = threads > 0 ? threads : 4;
        var results = new ConcurrentBag<FightRecord>();
        int done = 0;
        var started = System.Diagnostics.Stopwatch.StartNew();
        Status = batchName + ": 0/" + jobs.Count;

        running = Task.Run(() =>
        {
            try
            {
                Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = token }, job =>
                {
                    FightRecord record = RunFight(job.matchup, job.index, job.fightSeed);
                    results.Add(record);
                    int n = Interlocked.Increment(ref done);
                    Status = batchName + ": " + n + "/" + jobs.Count + " fights, " + started.Elapsed.TotalSeconds.ToString("0") + " s";
                });
            }
            catch (OperationCanceledException) { }

            List<FightRecord> ordered = results.OrderBy(r => matchups.FindIndex(m => m.Name == r.Matchup)).ThenBy(r => r.Index).ToList();
            WriteResults(folder, batchName, matchups, ordered);
            stopping = false;
            Status = batchName + ": done, " + ordered.Count + " fights in " + started.Elapsed.TotalSeconds.ToString("0") + " s. "
                + Path.Combine(folder, batchName + "_summary.md");
        });
        return true;
    }

    // ---------------------------------------------------------------- one fight

    public static FightRecord RunFight(Matchup matchup, int index, int seed)
    {
        FightRecord record = new FightRecord { Matchup = matchup.Name, Index = index, Seed = seed };
        try
        {
            GameState gs = Build(matchup.Player, matchup.Enemy, seed);
            Player human = gs.Human;
            Player enemy = gs.AI;

            for (int turn = 0; turn < MaxTurnsPerSide * 2; turn++)
            {
                if (stopping) { record.Error = "stopped"; break; }
                if (Decided(gs, record)) break;

                Player actor = gs.CurrentPlayer;
                Side side = actor == human ? matchup.Player : matchup.Enemy;
                TurnRecord turnRecord = PlayTurn(gs, actor, side.Policy, actor == human ? record.PlayerCardsPlayed : null);
                if (actor == human) record.PlayerTurnRecords.Add(turnRecord);
                else record.EnemyTurnRecords.Add(turnRecord);
                if (Decided(gs, record)) break;

                gs.DoEndOfTurnActions();
                if (Decided(gs, record)) break;
                gs.EndTurn();
            }

            record.PlayerTurns = record.PlayerTurnRecords.Count;
            record.EnemyTurns = record.EnemyTurnRecords.Count;
            record.PlayerHealth = human.Health;
            record.EnemyHealth = enemy.Health;
        }
        catch (Exception e)
        {
            record.Error = e.GetType().Name + ": " + e.Message + " @ " + FirstFrame(e);
        }
        return record;
    }

    static string FirstFrame(Exception e)
    {
        string trace = e.StackTrace ?? "";
        int newline = trace.IndexOf('\n');
        return (newline > 0 ? trace.Substring(0, newline) : trace).Trim();
    }

    static bool Decided(GameState gs, FightRecord record)
    {
        if (gs.AI.Health <= 0) { record.Winner = "player"; return true; }
        if (gs.Human.Health <= 0) { record.Winner = "enemy"; return true; }
        return false;
    }

    /// <summary>A fresh simulated GameState for the two sides, set up the way Controller.LoadLevel sets up a fight.</summary>
    static GameState Build(Side playerSide, Side enemySide, int seed)
    {
        GameState gs = new GameState
        {
            ActionHandler = new ActionHandler(true),
            IsSimulated = true,
            RNG = new CustomRandom(seed),
            CurrentTeamID = 0,
        };
        HumanPlayer human = new HumanPlayer();
        AIPlayer ai = new AIPlayer();
        gs.Human = human;
        gs.AI = ai;
        human.AttachToGameState(gs);
        ai.AttachToGameState(gs);

        Load(human, playerSide);
        Load(ai, enemySide);
        human.Init(0);
        ai.Init(1);
        human.CurrentHeartStrings = 0; // a lost fight is a loss here, not a heartstring
        ai.CurrentHeartStrings = 0;

        human.ApplyTrinketBuffs();
        ai.ApplyTrinketBuffs();
        ApplyRule(human, playerSide);
        ApplyRule(ai, enemySide);

        foreach (Player player in new Player[] { human, ai })
        {
            foreach (Follower follower in player.StartingBattleRow)
            {
                follower.Init(player);
                gs.ActionHandler.AddAction(new SummonFollowerAction(follower, player.BattleRow.Followers.Count, false));
                follower.PlayedThisTurn = false;
            }
        }

        Deal(human, playerSide);
        Deal(ai, enemySide);
        gs.CurrentPlayer.StartTurn();
        return gs;
    }

    /// <summary>The first hand: the side's opening hand if it has one (a god's), else the usual draw.</summary>
    static void Deal(Player player, Side side)
    {
        if (side.OpeningHand.Count == 0)
        {
            player.DrawHand();
            return;
        }
        foreach (Card card in side.OpeningHand)
        {
            Card copy = card.MakeBaseCopy();
            copy.Init(player);
            player.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(copy));
        }
    }

    static void ApplyRule(Player player, Side side)
    {
        StaticPlayerEffect rule = side.Rule?.Invoke(player);
        if (rule == null) return;
        player.PlayerEffects.Add(rule);
        rule.Apply();
    }

    static void Load(Player player, Side side)
    {
        player.StartingHealth = side.Health;
        player.Health = side.Health;
        player.CardsPerTurn = side.CardsPerTurn;
        player.GoldPerTurn = side.GoldPerTurn;
        player.MinorRitual = side.Minor?.MakeBaseCopy();
        player.MajorRitual = side.Major?.MakeBaseCopy();
        player.Trinkets.Clear();
        foreach (Trinket trinket in side.Trinkets) player.Trinkets.Add(trinket.MakeBaseCopy());
        player.TwistOfFateBuffs.Clear();
        foreach (Trinket trinket in side.TwistBuffs) player.TwistOfFateBuffs.Add(trinket.MakeBaseCopy());
        player.TwistOfFateInterval = Mathf.Max(1, side.TwistInterval);
        player.TwistOfFateFirstTurn = side.TwistFirstTurn;
        player.DeckBlueprint.Clear();
        foreach (Card card in side.Deck) player.DeckBlueprint.Add(card.MakeBaseCopy());
        player.StartingBattleRow.Clear();
        foreach (Follower follower in side.StartingRow) player.StartingBattleRow.Add((Follower)follower.MakeBaseCopy());
    }

    static readonly OfferingType[] Kinds = { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll };

    static TurnRecord PlayTurn(GameState gs, Player actor, Policy policy, Dictionary<string, int> cardsPlayed)
    {
        TurnRecord record = new TurnRecord { Turn = actor.TurnNumber };
        Player other = gs.GetOtherPlayer(actor.PlayerID);
        int replans = policy == Policy.Combo ? 3 : 1;

        for (int pass = 0; pass < replans; pass++)
        {
            List<PlayerDecision> plan = Plan(gs, actor.PlayerID, policy);
            if (plan.Count == 0) break;

            foreach (PlayerDecision decision in plan)
            {
                int[] before = Snapshot(actor);
                int ritualCost = 0;
                string ritualName = null;
                if (decision is UseRitualDecision useRitual && gs.TargetsByID.TryGetValue(useRitual.RitualID, out ITarget ritualTarget) && ritualTarget is Ritual ritual)
                {
                    ritualCost = HubrisRules.OfferingCost(ritual, actor);
                    ritualName = ritual.GetType().Name;
                }
                string cardName = null;
                if (decision is PlayFollowerDecision pf && gs.TargetsByID.TryGetValue(pf.CardID, out ITarget pfCard)) cardName = pfCard.GetType().Name;
                if (decision is PlaySpellDecision ps && gs.TargetsByID.TryGetValue(ps.CardID, out ITarget psCard)) cardName = psCard.GetType().Name;

                if (!actor.DoDecision(decision)) continue;

                int[] after = Snapshot(actor);
                for (int k = 0; k < Kinds.Length; k++)
                {
                    int paid = ritualName != null ? RitualCostOf(gs, decision, actor, Kinds[k]) : 0;
                    int gained = after[k] - (before[k] - paid);
                    if (gained > 0) Add(record, k, gained);
                }
                if (ritualName != null)
                {
                    record.RitualSpend += ritualCost;
                    record.Rituals.Add(ritualName);
                }
                if (cardName != null && cardName != nameof(TwistOfFate))
                {
                    record.CardsPlayed++;
                    if (cardsPlayed != null)
                        cardsPlayed[cardName] = cardsPlayed.TryGetValue(cardName, out int n) ? n + 1 : 1;
                }
                if (decision is AttackWithFollowerDecision) record.Attacks++;

                if (actor.Health <= 0 || other.Health <= 0) break;
            }
            if (actor.Health <= 0 || other.Health <= 0) break;
        }

        record.OwnHealth = actor.Health;
        record.EnemyHealth = other.Health;
        return record;
    }

    static int RitualCostOf(GameState gs, PlayerDecision decision, Player actor, OfferingType kind)
    {
        // Only called after the ritual was paid; read its cost the way PayRitualCosts takes it.
        UseRitualDecision use = (UseRitualDecision)decision;
        if (!gs.TargetsByID.TryGetValue(use.RitualID, out ITarget target) || target is not Ritual ritual) return 0;
        if (actor.FreeRituals) return 0;
        return ritual.GetCost(kind, actor);
    }

    static void Add(TurnRecord record, int kind, int amount)
    {
        switch (kind)
        {
            case 0: record.Blood += amount; break;
            case 1: record.Bone += amount; break;
            case 2: record.Crop += amount; break;
            default: record.Scroll += amount; break;
        }
    }

    static int[] Snapshot(Player player)
    {
        int[] values = new int[Kinds.Length];
        for (int k = 0; k < Kinds.Length; k++)
            values[k] = player.Offerings.TryGetValue(Kinds[k], out int v) ? v : 0;
        return values;
    }

    // ---------------------------------------------------------------- the search (a copy of AIPlayer's, for either side)

    const int MaxDepth = 12;
    const int BranchSize = 4;
    /// <summary>States copied per plan before the search stops looking deeper (the shipping AI has a 5 s timeout instead).</summary>
    public static int CopyCap = 2000;

    struct Line
    {
        public PlayerDecision[] Decisions;
        public float Utility;
        public Line(PlayerDecision[] decisions, float utility) { Decisions = decisions; Utility = utility; }
    }

    sealed class Search
    {
        public int ActorId;
        public Policy Policy;
        public GameStatePool Pool = new GameStatePool();
        public Dictionary<(ulong, int), Line> Cache = new Dictionary<(ulong, int), Line>();
        public int Nodes, Copies;
    }

    static List<PlayerDecision> Plan(GameState gs, int actorId, Policy policy)
    {
        Search search = new Search { ActorId = actorId, Policy = policy };
        Line best = Best(gs, search, 0, null);
        return best.Decisions != null ? new List<PlayerDecision>(best.Decisions) : new List<PlayerDecision>();
    }

    static Line Best(GameState gs, Search s, int depth, ulong? knownSignature)
    {
        depth++;
        if (depth > MaxDepth || s.Copies > CopyCap || stopping)
            return new Line(Array.Empty<PlayerDecision>(), Utility(gs, s.ActorId));
        s.Nodes++;

        ulong signature = knownSignature ?? StateSignature.Compute(gs);
        if (s.Cache.TryGetValue((signature, depth), out Line cached))
            return cached;

        List<PlayerDecision> moves = LegalMoves(gs, s, out bool pickingAttacks, out bool ritualsOffered);
        if (moves.Count == 0)
            return new Line(Array.Empty<PlayerDecision>(), Utility(gs, s.ActorId));

        var options = new List<(GameState state, PlayerDecision decision, float utility, int index, ulong signature)>();
        var siblings = new HashSet<ulong>();
        for (int i = 0; i < moves.Count; i++)
        {
            GameState copy = s.Pool.Get(gs, true);
            s.Copies++;
            Player actor = copy.GetPlayer(s.ActorId);
            if (!actor.DoDecision(moves[i]))
            {
                s.Pool.Return(copy);
                continue;
            }
            ulong sig = StateSignature.Compute(copy);
            if (!siblings.Add(sig))
            {
                s.Pool.Return(copy);
                continue;
            }
            options.Add((copy, moves[i], Utility(copy, s.ActorId), i, sig));
        }
        options.Sort((a, b) =>
        {
            int byUtility = b.utility.CompareTo(a.utility);
            return byUtility != 0 ? byUtility : a.index.CompareTo(b.index);
        });

        int branch = pickingAttacks ? (ritualsOffered ? 2 : 1) : BranchSize;
        int top = Mathf.Min(branch, options.Count);
        Line best = new Line(Array.Empty<PlayerDecision>(), -99999f);
        for (int i = 0; i < top; i++)
        {
            Line sub = Best(options[i].state, s, depth, options[i].signature);
            if (sub.Utility > best.Utility)
            {
                PlayerDecision[] line = new PlayerDecision[sub.Decisions.Length + 1];
                line[0] = options[i].decision;
                Array.Copy(sub.Decisions, 0, line, 1, sub.Decisions.Length);
                best = new Line(line, sub.Utility);
            }
            if (float.IsPositiveInfinity(best.Utility)) break;
        }

        foreach (var option in options) s.Pool.Return(option.state);
        s.Cache[(signature, depth)] = best;
        return best;
    }

    static List<PlayerDecision> LegalMoves(GameState gs, Search s, out bool pickingAttacks, out bool ritualsOffered)
    {
        var options = new List<PlayerDecision>();
        pickingAttacks = false;
        ritualsOffered = false;
        Player me = gs.GetPlayer(s.ActorId);
        bool combo = s.Policy == Policy.Combo;

        List<Card> playable = me.GetPlayableCards();
        foreach (Card card in playable)
        {
            if (card is not TwistOfFate twist) continue;
            List<ITarget> twistTargets = twist.GetTargets();
            if (twistTargets.Count == 0) break;
            ITarget twistTarget = twistTargets.Contains(me) ? me : twistTargets[0];
            options.Add(new PlaySpellDecision(twist.ID, twistTarget.GetID()));
            return options;
        }

        var followers = new Dictionary<string, Follower>();
        var spells = new Dictionary<string, Spell>();
        var freeFollowers = new Dictionary<string, Follower>();
        var freeSpells = new Dictionary<string, Spell>();
        foreach (Card card in playable)
        {
            if (card is Follower follower)
            {
                if (follower.Costs[OfferingType.Gold] == 0) freeFollowers[follower.GetCardType()] = follower;
                else followers[follower.GetCardType()] = follower;
            }
            else if (card is Spell spell)
            {
                if (spell.Costs[OfferingType.Gold] == 0) freeSpells[spell.GetCardType()] = spell;
                else spells[spell.GetCardType()] = spell;
            }
        }

        if (playable.Count > 0)
        {
            bool paid = followers.Count > 0 || spells.Count > 0;
            foreach (Follower follower in (paid ? followers : freeFollowers).Values)
                AddPlacements(options, me, follower, combo);
            foreach (Spell spell in (paid ? spells : freeSpells).Values)
                foreach (ITarget target in spell.GetTargets())
                    options.Add(new PlaySpellDecision(spell.ID, target.GetID()));
            if (combo) AddRituals(options, me);
            return options;
        }

        if (!combo)
        {
            if (me.MajorRitual != null && me.MajorRitual.CanPlay())
            {
                foreach (ITarget target in me.MajorRitual.GetTargets())
                    options.Add(new UseRitualDecision(me.MajorRitual.ID, target.GetID()));
                return options;
            }
            if (me.MinorRitual != null && me.MinorRitual.CanPlay())
            {
                foreach (ITarget target in me.MinorRitual.GetTargets())
                    options.Add(new UseRitualDecision(me.MinorRitual.ID, target.GetID()));
                return options;
            }
        }
        else
        {
            AddRituals(options, me);
            ritualsOffered = options.Count > 0;
        }

        pickingAttacks = true;
        Follower attacker = me.BattleRow.GetFirstFollowerThatCanAttack();
        if (attacker != null)
        {
            foreach (ITarget target in attacker.GetAttackTargets())
                options.Add(new AttackWithFollowerDecision(attacker.ID, target.GetID()));
            options.Add(new SkipFollowerAttackDecision(attacker.ID));
        }
        return options;
    }

    static void AddPlacements(List<PlayerDecision> options, Player me, Follower follower, bool combo)
    {
        int count = me.BattleRow.Followers.Count;
        options.Add(new PlayFollowerDecision(follower.ID, count));
        if (!combo || count == 0) return;
        options.Add(new PlayFollowerDecision(follower.ID, 0));
    }

    static void AddRituals(List<PlayerDecision> options, Player me)
    {
        foreach (Ritual ritual in new[] { me.MajorRitual, me.MinorRitual })
        {
            if (ritual == null || !ritual.CanPlay()) continue;
            foreach (ITarget target in ritual.GetTargets())
                options.Add(new UseRitualDecision(ritual.ID, target.GetID()));
        }
    }

    /// <summary>AIPlayer.GetUtility for the given side, plus a floor for a side that has killed itself.</summary>
    static float Utility(GameState gs, int actorId)
    {
        Player me = gs.GetPlayer(actorId);
        Player them = gs.GetOtherPlayer(actorId);
        if (them.Health <= 0) return float.PositiveInfinity;
        if (me.Health <= 0) return -10000f;

        float utility = 0;
        foreach (Follower follower in me.BattleRow.Followers) utility += follower.GetUtility();
        utility += me.Health;
        utility += me.PlayerEffects.Count * 15;
        foreach (Follower follower in them.BattleRow.Followers) utility -= follower.GetUtility();
        utility -= them.Health;
        return utility;
    }

    // ---------------------------------------------------------------- output

    static string F(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    static float Percentile(List<int> values, float q)
    {
        if (values.Count == 0) return 0;
        List<int> sorted = values.OrderBy(v => v).ToList();
        float k = (sorted.Count - 1) * q;
        int lo = (int)k, hi = Mathf.Min(lo + 1, sorted.Count - 1);
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (k - lo);
    }

    static void WriteResults(string folder, string batch, List<Matchup> matchups, List<FightRecord> fights)
    {
        var fightCsv = new StringBuilder("matchup,index,seed,winner,player_turns,enemy_turns,player_health,enemy_health,player_ritual_uses,player_best_ritual_turn,error\n");
        var turnCsv = new StringBuilder("matchup,index,side,turn,blood,bone,crop,scroll,generated,ritual_spend,rituals,cards,attacks,own_health,enemy_health\n");
        foreach (FightRecord f in fights)
        {
            int uses = f.PlayerTurnRecords.Sum(t => t.Rituals.Count);
            int best = f.PlayerTurnRecords.Count > 0 ? f.PlayerTurnRecords.Max(t => t.RitualSpend) : 0;
            fightCsv.AppendLine(string.Join(",", Csv(f.Matchup), f.Index, f.Seed, f.Winner, f.PlayerTurns, f.EnemyTurns, f.PlayerHealth, f.EnemyHealth, uses, best, Csv(f.Error)));
            foreach (var (side, list) in new[] { ("player", f.PlayerTurnRecords), ("enemy", f.EnemyTurnRecords) })
                foreach (TurnRecord t in list)
                    turnCsv.AppendLine(string.Join(",", Csv(f.Matchup), f.Index, side, t.Turn, t.Blood, t.Bone, t.Crop, t.Scroll, t.Generated, t.RitualSpend, Csv(string.Join("+", t.Rituals)), t.CardsPlayed, t.Attacks, t.OwnHealth, t.EnemyHealth));
        }
        File.WriteAllText(Path.Combine(folder, batch + "_fights.csv"), fightCsv.ToString());
        File.WriteAllText(Path.Combine(folder, batch + "_turns.csv"), turnCsv.ToString());

        var md = new StringBuilder();
        md.AppendLine("# DuelSim: " + batch);
        md.AppendLine();
        md.AppendLine("Written " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC. Turn cap " + MaxTurnsPerSide + " a side. "
            + "Generated = offerings made in a turn; ritual spend = what the side's rituals took that turn.");
        md.AppendLine();
        md.AppendLine("| Matchup | Fights | Player wins | Avg player turns | Avg HP left (win) | Ritual uses / fight | Median best ritual turn | 90th pct | Median offerings made / turn | Errors |");
        md.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (Matchup m in matchups)
        {
            List<FightRecord> list = fights.Where(f => f.Matchup == m.Name).ToList();
            if (list.Count == 0) continue;
            List<FightRecord> clean = list.Where(f => f.Error == "").ToList();
            int wins = clean.Count(f => f.Winner == "player");
            List<int> bests = clean.Select(f => f.PlayerTurnRecords.Count > 0 ? f.PlayerTurnRecords.Max(t => t.RitualSpend) : 0).ToList();
            List<int> generated = clean.SelectMany(f => f.PlayerTurnRecords).Select(t => t.Generated).ToList();
            float hpLeft = wins > 0 ? (float)clean.Where(f => f.Winner == "player").Average(f => f.PlayerHealth) : 0f;
            md.AppendLine("| " + m.Name + " | " + list.Count
                + " | " + (clean.Count > 0 ? (100f * wins / clean.Count).ToString("0") + "%" : "-")
                + " | " + (clean.Count > 0 ? F((float)clean.Average(f => f.PlayerTurns)) : "-")
                + " | " + F(hpLeft)
                + " | " + (clean.Count > 0 ? F((float)clean.Average(f => f.PlayerTurnRecords.Sum(t => t.Rituals.Count))) : "-")
                + " | " + F(Percentile(bests, 0.5f)) + " | " + F(Percentile(bests, 0.9f))
                + " | " + F(Percentile(generated, 0.5f))
                + " | " + (list.Count - clean.Count) + " |");
        }

        var errors = fights.Where(f => f.Error != "").GroupBy(f => f.Error).OrderByDescending(g => g.Count()).ToList();
        if (errors.Count > 0)
        {
            md.AppendLine();
            md.AppendLine("## Errors");
            foreach (var group in errors)
                md.AppendLine("- " + group.Count() + "x " + group.Key + " (first: " + group.First().Matchup + " #" + group.First().Index + ", seed " + group.First().Seed + ")");
        }

        md.AppendLine();
        md.AppendLine("## Player cards played (per fight, all matchups)");
        var totals = new Dictionary<string, int>();
        foreach (FightRecord f in fights)
            foreach (var kv in f.PlayerCardsPlayed)
                totals[kv.Key] = (totals.TryGetValue(kv.Key, out int n) ? n : 0) + kv.Value;
        foreach (var kv in totals.OrderByDescending(kv => kv.Value))
            md.Append(kv.Key + " " + F((float)kv.Value / Mathf.Max(1, fights.Count)) + ", ");
        md.AppendLine();
        File.WriteAllText(Path.Combine(folder, batch + "_summary.md"), md.ToString());
    }

    static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + value.Replace("\"", "\"\"").Replace("\n", " ") + "\"" : value;
    }
}
#endif
