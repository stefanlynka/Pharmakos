#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Dev-only soak tester. Plays whole runs unattended: the human side picks seeded random legal moves through
/// Player.DoDecision (the AI's own execution path), and every out-of-combat screen is driven through the same
/// methods its buttons call. Logs exceptions, stalls (no progress for StallSeconds), fight results per enemy and
/// AI think times, and writes Claude/Soak/soak_report.md. Start from MCP (SoakBot.Begin(...)) or
/// Tools > Soak Bot in play mode. Not compiled into release builds.
/// </summary>
public class SoakBot : MonoBehaviour
{
    public static SoakBot Instance { get; private set; }

    const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const float ActionDelay = 0.2f;     // real seconds between bot actions
    const float StallSeconds = 45f;     // real seconds without progress before a stall is logged
    const float ReportInterval = 30f;

    const int MaxTurnsPerFight = 20;    // the bot's own turns before it ends a fight with a Dev Kill
    const int ImmortalFloor = 200;      // human health restored to this at the start of their turn once below half, when immortal

    int targetRuns;
    float timeScale;
    int seed;
    bool immortal;
    int healthTopUps;
    System.Random rng;

    // Stats
    int runsStarted, runsWon, runsLost, stalls, fightsWon, fightsLost, decisions, decisionFailures;
    readonly Dictionary<string, int[]> enemyRecord = new Dictionary<string, int[]>(); // win, loss, turns
    readonly Dictionary<string, int> screenVisits = new Dictionary<string, int>();
    readonly Dictionary<string, ErrorEntry> errors = new Dictionary<string, ErrorEntry>();
    readonly List<string> stallLog = new List<string>();
    readonly List<string> forcedLog = new List<string>();
    readonly Queue<string> recentLogs = new Queue<string>();      // last console lines, dumped with a stall
    readonly Queue<string> recentActions = new Queue<string>();   // last bot actions, dumped with a stall
    readonly List<float> aiTimes = new List<float>();
    int aiTimeouts, aiGreedyFallbacks;
    readonly object logLock = new object();
    DateTime startedAt;

    // State
    string screenKey = "";
    float lastProgress, nextAction, nextReport, screenEnteredAt;
    bool inFight;
    string fightEnemy = "";
    int discardsThisTurn;
    int botTurnsThisFight, nextForceTurn, fightsForced;
    bool devKillQueued;
    int lastTurnSeen = -1;
    bool finished;

    class ErrorEntry
    {
        public string Message, Stack, FirstScreen, FirstEnemy;
        public int Count;
    }

    static readonly Regex AiTime = new Regex(@"\[AI\] PlanActions \((?:async|sync)\) took ([0-9.]+) seconds", RegexOptions.Compiled);

    /// <param name="immortal">Top the human up to ImmortalFloor health each turn so runs reach later floors (coverage over realism).</param>
    public static SoakBot Begin(int runs = 5, int seed = 1, float timeScale = 4f, bool immortal = true)
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("SoakBot: enter play mode first.");
            return null;
        }

        if (Instance != null)
            Destroy(Instance.gameObject);

        GameObject go = new GameObject("SoakBot");
        DontDestroyOnLoad(go);
        SoakBot bot = go.AddComponent<SoakBot>();
        bot.targetRuns = Mathf.Max(1, runs);
        bot.seed = seed;
        bot.timeScale = Mathf.Max(0.1f, timeScale);
        bot.immortal = immortal;
        bot.rng = new System.Random(seed);
        Instance = bot;
        return bot;
    }

    public static void End()
    {
        if (Instance != null)
            Instance.Finish("stopped");
    }

    public static string Summary() => Instance != null ? Instance.BuildReport() : "SoakBot is not running.";

    void OnEnable()
    {
        Application.logMessageReceivedThreaded += OnLog;
        startedAt = DateTime.Now;
        lastProgress = Time.realtimeSinceStartup;
    }

    void OnDisable()
    {
        Application.logMessageReceivedThreaded -= OnLog;
        if (Instance == this)
        {
            Time.timeScale = 1f;
            WriteReport();
            Instance = null;
        }
    }

    void Finish(string why)
    {
        if (finished) return;
        finished = true;
        Debug.Log($"SoakBot finished ({why}). Report: {ReportPath()}");
        Time.timeScale = 1f;
        WriteReport();
        Destroy(gameObject);
    }

    void OnLog(string message, string stack, LogType type)
    {
        lock (logLock)
        {
            recentLogs.Enqueue($"[{type}] {Trim(message, 220).Replace("\n", " ")}");
            while (recentLogs.Count > 20) recentLogs.Dequeue();

            Match m = AiTime.Match(message);
            if (m.Success && float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float seconds))
            {
                aiTimes.Add(seconds);
                return;
            }

            if (message.StartsWith("[AI] Planning timed out", StringComparison.Ordinal)) aiTimeouts++;
            if (message.Contains("one-ply greedy")) aiGreedyFallbacks++;

            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.StartsWith("SoakBot", StringComparison.Ordinal)) return;

            string firstLine = FirstStackLine(stack);
            string key = message.Length > 200 ? message.Substring(0, 200) : message;
            key += "|" + firstLine;
            if (!errors.TryGetValue(key, out ErrorEntry entry))
            {
                entry = new ErrorEntry { Message = message, Stack = Trim(stack, 1200), FirstScreen = screenKey, FirstEnemy = fightEnemy };
                errors[key] = entry;
            }
            entry.Count++;
        }
    }

    static string FirstStackLine(string stack)
    {
        if (string.IsNullOrEmpty(stack)) return "";
        foreach (string line in stack.Split('\n'))
        {
            string t = line.Trim();
            if (t.Length == 0 || t.StartsWith("UnityEngine.Debug", StringComparison.Ordinal)) continue;
            return t;
        }
        return "";
    }

    static string Trim(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s : s.Substring(0, max) + "...";

    void Update()
    {
        if (finished) return;
        Time.timeScale = timeScale;

        float now = Time.realtimeSinceStartup;
        if (now >= nextReport)
        {
            nextReport = now + ReportInterval;
            WriteReport();
        }

        Controller controller = Controller.Instance;
        if (controller == null) { Progress(); return; } // scene reloading

        string key = ReadScreenKey(controller);
        if (key != screenKey)
        {
            OnScreenChanged(screenKey, key, controller);
            screenKey = key;
            screenEnteredAt = now;
            Progress();
        }

        if (now - lastProgress > StallSeconds)
        {
            RecordStall(controller);
            return;
        }

        if (now < nextAction) return;
        if (InputGuard.IsBlocked) return;

        bool acted;
        try
        {
            acted = Act(controller, key, now - screenEnteredAt);
        }
        catch (Exception e)
        {
            Debug.LogError("SoakBot action threw on " + key + ": " + e);
            acted = true;
        }

        if (acted)
        {
            nextAction = now + ActionDelay;
            Progress();
        }
    }

    void Progress() => lastProgress = Time.realtimeSinceStartup;

    string ReadScreenKey(Controller controller)
    {
        object current = typeof(Controller).GetField("CurrentScreen", AnyInstance)?.GetValue(controller);
        string key = current != null ? current.ToString() : "?";
        if (IsScreenActive(ScreenName.SelectableDeckViewerScreen)) key += "+DeckPicker";
        return key;
    }

    static bool IsScreenActive(ScreenName name) =>
        ScreenHandler.Instance != null && ScreenHandler.Instance.TryGetScreen(name, out Screen s) && s != null && s.IsActive;

    void OnScreenChanged(string from, string to, Controller controller)
    {
        screenVisits.TryGetValue(to, out int n);
        screenVisits[to] = n + 1;

        if (from == "Game" && inFight)
        {
            inFight = false;
            // Defeat resets health for display before the screen changes, so the destination decides.
            bool lost = to == "GameOver" || (controller.Player1 != null && controller.Player1.Health <= 0);
            int turns = controller.Player2 != null ? controller.Player2.TurnNumber : 0;
            if (!enemyRecord.TryGetValue(fightEnemy, out int[] rec)) enemyRecord[fightEnemy] = rec = new int[3];
            if (lost) { rec[1]++; fightsLost++; } else { rec[0]++; fightsWon++; }
            rec[2] += turns;
        }

        if (to == "Game")
        {
            fightEnemy = controller.ProgressionHandler != null ? controller.ProgressionHandler.CurrentEnemy.ToString() : "?";
            // StartGame marks the screen Game for a moment on its way to the map; that isn't a fight.
            inFight = fightEnemy != "None";
            lastTurnSeen = -1;
            botTurnsThisFight = 0;
            nextForceTurn = 0;
            devKillQueued = false;
        }

        if (to == "GameOver") runsLost++;
        if (to == "Success") runsWon++;
    }

    void RecordStall(Controller controller)
    {
        stalls++;
        string detail = $"{DateTime.Now:HH:mm:ss} stalled on '{screenKey}' (enemy {fightEnemy})";
        if (screenKey == "Game" && controller.Player1 != null && controller.Player1.GameState != null)
        {
            View view = View.Instance;
            detail += $", current player {(controller.Player1.GameState.CurrentPlayer == controller.Player1 ? "human" : "AI")}" +
                      $", interactible {view?.IsInteractible}, animations done {view?.AnimationHandler?.AnimationsComplete()}" +
                      $", queue {view?.AnimationHandler?.AnimationActionQueue.Count}, actions {controller.Player1.GameState.ActionHandler.ActionStack.Count}";
            if (controller.Player2 is AIPlayer ai) detail += $", AI phase {ai.TurnPhase}";
            detail += $", view flags: humansTurn {view?.IsHumansTurn}, turnIsEnding {view?.TurnIsEnding}, doingEndOfTurn {view?.DoingEndOfTurnActions}, waitingForBanner {view?.WaitingForTurnBanner}" +
                      $", human health {controller.Player1.Health} hand {controller.Player1.Hand.Count} row {controller.Player1.BattleRow.Followers.Count}" +
                      $", enemy health {controller.Player2?.Health} row {controller.Player2?.BattleRow.Followers.Count}";
        }

        string shot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Claude", "Soak", $"stall_{stalls}_{DateTime.Now:HHmmss}.png"));
        ScreenCapture.CaptureScreenshot(shot);
        detail += $"\n  - screenshot: `{Path.GetFileName(shot)}`";
        detail += "\n  - last bot actions: " + string.Join(" → ", recentActions);
        lock (logLock) detail += "\n  - last console lines:\n" + string.Join("\n", Array.ConvertAll(recentLogs.ToArray(), l => "    - " + l));
        stallLog.Add(detail);
        Debug.LogWarning("SoakBot: " + detail + ". Restarting the game.");
        Progress();
        inFight = false;
        StartCoroutine(RestartAfterCapture(controller));
    }

    // Lets the stall screenshot land before the scene reloads.
    System.Collections.IEnumerator RestartAfterCapture(Controller controller)
    {
        yield return null;
        yield return null;
        if (controller != null) controller.RestartGame();
    }

    // ---------------------------------------------------------------- per-screen actions

    bool Act(Controller c, string key, float timeOnScreen)
    {
        if (key.EndsWith("+DeckPicker")) return PickFromDeck(c);

        switch (key)
        {
            case "Start":
            case "Blank":
                return StartScreen(c, timeOnScreen);
            case "StarterBundle":
                return WhenIdle(timeOnScreen, 1f) && StarterBundle(c);
            case "StyxTrinketSelect":
                return WhenIdle(timeOnScreen, 1f) && Call(FindObjectOfType<StyxTrinketSelectHandler>(), "Continue");
            case "Overworld":
                return WhenIdle(timeOnScreen, 0.5f) && Overworld(c);
            case "Game":
                return Combat(c);
            case "CardGainRewards":
                return WhenIdle(timeOnScreen, 1f) && CardRewards(c);
            case "RitualRewards":
                return WhenIdle(timeOnScreen, 1f) && Call(c.RitualRewardHandler, "SetRitualsAndContinue");
            case "TrinketRewardScreen":
                return WhenIdle(timeOnScreen, 1f) && TrinketReward(c);
            case "TrinketUnlock":
                return WhenIdle(timeOnScreen, 1.5f) && Call(FindObjectOfType<TrinketUnlockHandler>(), "Continue");
            case "Temple":
                return WhenIdle(timeOnScreen, 1.5f) && Temple(c);
            case "Shop":
                return WhenIdle(timeOnScreen, 1f) && Shop(c);
            case "Event":
                return WhenIdle(timeOnScreen, 3f) && EventScreen(c);
            case "Styx":
                return WhenIdle(timeOnScreen, 1.5f) && Styx();
            case "GameOver":
            case "Success":
                if (timeOnScreen < 2f) return false;
                if (runsStarted >= targetRuns) { Finish("all runs done"); return true; }
                c.RestartGame();
                return true;
        }
        return false;
    }

    static bool WhenIdle(float timeOnScreen, float minSeconds)
    {
        if (timeOnScreen < minSeconds) return false;
        View v = View.Instance;
        return v == null || v.AnimationHandler == null || v.AnimationHandler.AnimationsComplete();
    }

    bool StartScreen(Controller c, float timeOnScreen)
    {
        if (!IsScreenActive(ScreenName.Start) || timeOnScreen < 2f) return false;
        if (runsStarted >= targetRuns) { Finish("all runs done"); return true; }
        runsStarted++;
        c.AbandonRun();
        c.OnNewRun();
        return true;
    }

    bool StarterBundle(Controller c)
    {
        StarterBundleHandler h = c.StarterBundleHandler;
        if (h == null || h.BundleBuckets.Count == 0) return false;
        StarterBundleBucket pick = h.BundleBuckets[rng.Next(h.BundleBuckets.Count)];
        h.BundleClicked(pick.ViewTarget);
        h.Continue();
        return true;
    }

    bool Overworld(Controller c)
    {
        OverworldMapController map = c.OverworldMapController;
        if (map == null) return false;
        MethodInfo canMove = typeof(OverworldMapController).GetMethod("CanMoveTo", AnyInstance);
        List<OverworldMapNode> options = new List<OverworldMapNode>();
        foreach (OverworldMapNode node in FindObjectsOfType<OverworldMapNode>())
        {
            if ((bool)canMove.Invoke(map, new object[] { node })) options.Add(node);
        }
        if (options.Count == 0) return false;
        OverworldMapNode target = options[rng.Next(options.Count)];
        return Call(map, "TryEnterNode", target);
    }

    bool Combat(Controller c)
    {
        View view = View.Instance;
        Player human = c.Player1;
        if (view == null || human == null || human.GameState == null) return false;
        if (human.Health <= 0 || (c.Player2 != null && c.Player2.Health <= 0)) return false;
        if (human.GameState.CurrentPlayer != human || !view.IsInteractible) return false;
        if (!view.AnimationHandler.AnimationsComplete()) return false;
        if (human.GameState.ActionHandler.ActionStack.Count > 0) return false;

        if (human.TurnNumber != lastTurnSeen)
        {
            lastTurnSeen = human.TurnNumber;
            discardsThisTurn = 0;
            botTurnsThisFight++;

            // Random play loses early; immortal keeps the run going so later floors, bosses and screens get covered.
            if (immortal && human.Health < ImmortalFloor / 2)
            {
                human.Health = ImmortalFloor;
                View.Instance.GetViewPlayer(human)?.SetHealth(human.Health);
                healthTopUps++;
            }
        }

        // A fight still going after MaxTurnsPerFight of the bot's turns is ended with a Dev Kill on the enemy (a real
        // spell, so the normal victory path runs). Immortal random play can otherwise stall a run for ever.
        // The enemy is dropped to 1 health first so the kill can't fall short, and it's retried every 3 turns.
        if (botTurnsThisFight >= MaxTurnsPerFight && c.Player2 != null && botTurnsThisFight >= nextForceTurn)
        {
            nextForceTurn = botTurnsThisFight + 3;
            if (!devKillQueued) fightsForced++;
            devKillQueued = true;
            string note = $"{fightEnemy}: ended after {botTurnsThisFight} bot turns, enemy health was {c.Player2.Health}, enemy row {c.Player2.BattleRow.Followers.Count}";
            forcedLog.Add(note);
            Debug.Log("SoakBot: " + note);
            c.Player2.Health = 1;
            DevKill kill = new DevKill();
            kill.Init(human);
            human.Hand.Add(kill);
            decisions++;
            Note("T" + botTurnsThisFight + " Dev Kill");
            human.TryPlaySpell(kill, c.Player2);
            return true;
        }

        List<PlayerDecision> options = HumanOptions(human, c.Player2, out List<PlayerDecision> faceAttacks);

        // Mostly play out the turn, sometimes stop early or discard, so more paths get exercised.
        // Half the time an attack on the enemy player is taken when one exists, so fights end instead of dragging on.
        if (options.Count > 0 && rng.NextDouble() < 0.92)
        {
            PlayerDecision pick = faceAttacks.Count > 0 && rng.NextDouble() < 0.5
                ? faceAttacks[rng.Next(faceAttacks.Count)]
                : options[rng.Next(options.Count)];
            decisions++;
            Note("T" + botTurnsThisFight + " " + pick.GetString());
            if (!human.DoDecision(pick)) decisionFailures++;
            return true;
        }

        if (discardsThisTurn == 0 && human.Hand.Count > 0 && rng.NextDouble() < 0.35)
        {
            discardsThisTurn++;
            Note("T" + botTurnsThisFight + " discard hand");
            c.DiscardPlayerHand();
            return true;
        }

        Note("T" + botTurnsThisFight + " end turn");
        c.TryEndTurn();
        return true;
    }

    void Note(string action)
    {
        recentActions.Enqueue(action);
        while (recentActions.Count > 8) recentActions.Dequeue();
    }

    List<PlayerDecision> HumanOptions(Player p, Player opponent, out List<PlayerDecision> faceAttacks)
    {
        List<PlayerDecision> options = new List<PlayerDecision>();
        faceAttacks = new List<PlayerDecision>();
        int opponentId = opponent != null ? opponent.GetID() : int.MinValue;
        foreach (Card card in p.GetPlayableCards())
        {
            if (card is Follower follower)
                options.Add(new PlayFollowerDecision(follower.ID, rng.Next(0, p.BattleRow.Followers.Count + 1)));
            else if (card is Spell spell)
                foreach (ITarget t in spell.GetTargets()) options.Add(new PlaySpellDecision(spell.ID, t.GetID()));
        }

        foreach (Ritual ritual in new[] { p.MajorRitual, p.MinorRitual })
        {
            if (ritual == null || !ritual.CanPlay()) continue;
            foreach (ITarget t in ritual.GetTargets()) options.Add(new UseRitualDecision(ritual.ID, t.GetID()));
        }

        foreach (Follower follower in p.BattleRow.Followers)
        {
            if (!follower.CanAttack()) continue;
            foreach (ITarget t in follower.GetAttackTargets())
            {
                AttackWithFollowerDecision attack = new AttackWithFollowerDecision(follower.ID, t.GetID());
                options.Add(attack);
                if (t.GetID() == opponentId) faceAttacks.Add(attack);
            }
        }
        return options;
    }

    bool CardRewards(Controller c)
    {
        CardGainRewardHandler h = c.CardGainRewardHandler;
        if (h == null) return false;
        foreach (CardRewardHolder holder in h.CardRewardHolders)
        {
            if (holder == null || !holder.gameObject.activeInHierarchy || rng.NextDouble() < 0.15) continue;
            List<CardReward> live = holder.CardRewards.FindAll(r => r != null && r.ViewCard != null && r.ViewCard.Card != null && r.ViewCard.gameObject.activeInHierarchy);
            if (live.Count == 0) continue;
            holder.CardClicked(live[rng.Next(live.Count)].ViewCard);
        }
        h.SelectCardsAndContinue();
        return true;
    }

    bool TrinketReward(Controller c)
    {
        TrinketRewardHandler h = c.TrinketRewardHandler;
        if (h == null) return false;
        ViewBuff[] buffs = h.GetComponentsInChildren<ViewBuff>(false);
        if (buffs.Length > 0) h.ViewBuffClicked(buffs[rng.Next(buffs.Length)]);
        h.Continue();
        return true;
    }

    bool Temple(Controller c)
    {
        TempleHandler h = c.TempleHandler != null ? c.TempleHandler : FindObjectOfType<TempleHandler>();
        if (h == null || (bool)(Get(h, "_busy") ?? false)) return false;
        List<ViewCard> cards = Get(h, "_activeViewCards") as List<ViewCard>;
        if (cards != null && cards.Count > 0 && rng.NextDouble() < 0.8)
        {
            Call(h, "SelectCard", rng.Next(cards.Count));
            h.AcceptSacrifice();
        }
        else
            h.RefuseSacrifice();
        return true;
    }

    bool Shop(Controller c)
    {
        ShopHandler h = c.ShopHandler != null ? c.ShopHandler : FindObjectOfType<ShopHandler>();
        if (h == null) return false;
        int buys = rng.Next(0, 3);
        for (int i = 0; i < buys; i++)
        {
            if (rng.NextDouble() < 0.7)
            {
                if (Get(h, "_cardViewToSlot") is Dictionary<ViewCard, int> cards && cards.Count > 0)
                {
                    List<ViewCard> keys = new List<ViewCard>(cards.Keys);
                    Call(h, "OnCardClicked", keys[rng.Next(keys.Count)]);
                }
            }
            else if (Get(h, "_trinketSlots") is ViewBuff[] trinkets && trinkets.Length > 0)
            {
                ViewBuff t = trinkets[rng.Next(trinkets.Length)];
                if (t != null) Call(h, "OnTrinketClicked", t);
            }
        }
        ShopScreenHandler screen = FindObjectOfType<ShopScreenHandler>();
        if (screen == null) return false;
        screen.LeaveShop();
        return true;
    }

    bool EventScreen(Controller c)
    {
        global::EventHandler h = c.EventHandler != null ? c.EventHandler : FindObjectOfType<global::EventHandler>();
        if (h == null || !(bool)(Get(h, "_eventRunning") ?? false)) return false;
        Pharmakos.Events.EventDefinition def = Get(h, "_currentDefinition") as Pharmakos.Events.EventDefinition;
        int count = def != null && def.Options != null ? def.Options.Count : 0;
        return Call(h, "OnOptionSelected", count > 0 ? rng.Next(count) : 0);
    }

    bool Styx()
    {
        StyxHandler h = FindObjectOfType<StyxHandler>();
        if (h == null) return false;
        if (h.Phase == StyxHandler.StyxPhase.Offering) { h.CrossStyx(); return true; }
        if (h.Phase == StyxHandler.StyxPhase.Choosing) { h.Continue(); return true; }
        return false;
    }

    bool PickFromDeck(Controller c)
    {
        if (!WhenIdle(Time.realtimeSinceStartup - screenEnteredAt, 1f)) return false;
        SelectableDeckViewerScreenHandler picker = FindObjectOfType<SelectableDeckViewerScreenHandler>();
        List<Card> deck = c.HumanPlayerDetails != null ? c.HumanPlayerDetails.DeckBlueprint[0] : null;
        if (picker == null || deck == null || deck.Count == 0) return false;
        return Call(picker, "Finish", deck[rng.Next(deck.Count)]);
    }

    // ---------------------------------------------------------------- reflection helpers

    static object Get(object target, string field) => target?.GetType().GetField(field, AnyInstance)?.GetValue(target);

    static bool Call(object target, string method, params object[] args)
    {
        if (target == null) return false;
        MethodInfo m = target.GetType().GetMethod(method, AnyInstance);
        if (m == null)
        {
            Debug.LogError($"SoakBot: {target.GetType().Name}.{method} not found.");
            return false;
        }
        m.Invoke(target, m.GetParameters().Length == 0 ? null : args);
        return true;
    }

    // ---------------------------------------------------------------- report

    static string ReportPath() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Claude", "Soak", "soak_report.md"));

    void WriteReport()
    {
        try
        {
            string path = ReportPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, BuildReport());
        }
        catch (Exception e)
        {
            Debug.LogWarning("SoakBot: could not write report: " + e.Message);
        }
    }

    string BuildReport()
    {
        StringBuilder sb = new StringBuilder();
        TimeSpan elapsed = DateTime.Now - startedAt;
        sb.AppendLine("# Soak report");
        sb.AppendLine();
        sb.AppendLine($"Started {startedAt:yyyy-MM-dd HH:mm}, ran {elapsed.TotalMinutes:F1} min at timeScale {timeScale}, seed {seed}.");
        sb.AppendLine($"Runs started {runsStarted}/{targetRuns}, won {runsWon}, lost {runsLost}, stalls {stalls}.");
        sb.AppendLine($"Fights won {fightsWon} ({fightsForced} ended by Dev Kill after {MaxTurnsPerFight} turns), lost {fightsLost}. Bot decisions {decisions} (failed {decisionFailures}).");
        sb.AppendLine(immortal ? $"Immortal: human topped up to {ImmortalFloor} health {healthTopUps} times (results show coverage, not difficulty)." : "Immortal off.");

        lock (logLock)
        {
            if (aiTimes.Count > 0)
            {
                float max = 0, sum = 0;
                foreach (float t in aiTimes) { sum += t; max = Mathf.Max(max, t); }
                sb.AppendLine($"AI planning: {aiTimes.Count} turns, avg {sum / aiTimes.Count:F2} s, max {max:F2} s, timeouts {aiTimeouts}, greedy fallbacks {aiGreedyFallbacks}.");
            }

            sb.AppendLine();
            sb.AppendLine($"## Errors and exceptions ({errors.Count} unique)");
            foreach (ErrorEntry e in errors.Values)
            {
                sb.AppendLine();
                sb.AppendLine($"- **x{e.Count}** on `{e.FirstScreen}` (enemy {e.FirstEnemy}): {Trim(e.Message, 400).Replace("\n", " ")}");
                if (!string.IsNullOrEmpty(e.Stack))
                {
                    sb.AppendLine("  ```");
                    foreach (string line in Trim(e.Stack, 900).Split('\n'))
                        if (line.Trim().Length > 0) sb.AppendLine("  " + line.TrimEnd());
                    sb.AppendLine("  ```");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine($"## Stalls ({stallLog.Count})");
        foreach (string s in stallLog) sb.AppendLine("- " + s);

        sb.AppendLine();
        sb.AppendLine($"## Fights ended by Dev Kill ({forcedLog.Count})");
        foreach (string s in forcedLog) sb.AppendLine("- " + s);

        sb.AppendLine();
        sb.AppendLine("## Fights by enemy (won / lost / avg enemy turns)");
        sb.AppendLine("| Enemy | Won | Lost | Avg turns |");
        sb.AppendLine("|---|---|---|---|");
        foreach (KeyValuePair<string, int[]> kv in enemyRecord)
        {
            int total = kv.Value[0] + kv.Value[1];
            sb.AppendLine($"| {kv.Key} | {kv.Value[0]} | {kv.Value[1]} | {(total > 0 ? kv.Value[2] / (float)total : 0):F1} |");
        }

        sb.AppendLine();
        sb.AppendLine("## Screens visited");
        foreach (KeyValuePair<string, int> kv in screenVisits) sb.AppendLine($"- {kv.Key}: {kv.Value}");
        sb.AppendLine();
        sb.AppendLine("The human side plays random legal moves, so win rates measure robustness, not balance.");
        return sb.ToString();
    }
}
#endif
