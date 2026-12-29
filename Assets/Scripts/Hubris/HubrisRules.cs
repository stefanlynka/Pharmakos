using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Hubris system (design in Docs/Hubris.md). Offerings the player spends on rituals in one turn count toward a line.
/// The activation that crosses it makes a Hecatomb: the fed god (that ritual's) is sated and its rival's Ire looms until
/// the turn ends, or until the enemy falls, which ends the turn. Then the rival comes down and replaces the enemy
/// (HubrisActions, HubrisGods), and the fight goes on against the god.
///
/// On in every run when HubrisSettings says so (by default: editor and development builds only); the test
/// chamber's Hubris row and the Ctrl+Shift+H hotkey switch it by hand. When it's off every hook below returns at once.
/// Run state (crossings, sated gods, the best turn) is saved with the run (RunSaveData.hubris*).
/// </summary>
public static class HubrisRules
{
    // ------------------------------------------------------------------------------- switches & numbers ---
    /// <summary>Hubris is on for this run (HubrisSettings, or switched by hand in dev builds).</summary>
    public static bool Enabled { get; private set; }
    /// <summary>The line before any Hecatomb this run (the first of HubrisSettings.Lines; the test chamber row's own).</summary>
    public static int StartingLine { get; private set; } = 10;
    /// <summary>The line for each Hecatomb of a run (HubrisSettings.Lines). Another starting line shifts them all.</summary>
    static int[] lines = { 10, 15, 20, 30 };
    /// <summary>A god's health, and what each earlier god adds (HubrisSettings; read here so simulation never loads it).</summary>
    public static int GodHealth { get; private set; } = 30;
    public static int GodHealthStep { get; private set; } = 10;
    public static int TutorialGodHealth { get; private set; } = 12;
    /// <summary>The god who comes for every Hecatomb (HubrisSettings.WhoComes), or null: the one you neglected.</summary>
    static string alwaysComes;
    /// <summary>Whether Poseidon and Aphrodite can come (ActSettings.NewGodsOn: not in the demo).</summary>
    static bool newGodsCome = true;
    /// <summary>The test chamber's God row: the god who comes there and how strong (0 = as at the 1st Hecatomb), or null / -1 for the game's own.</summary>
    public static string ChamberGod;
    public static int ChamberTier = -1;
    /// <summary>The test chamber row's line (0 = off). Kept across test chamber restarts.</summary>
    static int chamberLine;

    // ---------------------------------------------------------------------------------------- run state ---
    /// <summary>Gods that have come down this run.</summary>
    public static int Crossings { get; private set; }
    static readonly List<string> satedGods = new List<string>();
    public static IReadOnlyList<string> SatedGods => satedGods;
    public static int Line => TutorialHecatomb.Armed ? TutorialHecatomb.Line : LineAfter(Crossings);

    /// <summary>The line once this many gods have come down. Past the end of the list it keeps rising by the last gap.</summary>
    static int LineAfter(int crossings)
    {
        int last = lines.Length - 1;
        int line = lines[Mathf.Min(crossings, last)];
        if (crossings > last && last > 0)
            line += (lines[last] - lines[last - 1]) * (crossings - last);
        return line + StartingLine - lines[0];
    }

    // --------------------------------------------------------------------------------------- this turn ---
    /// <summary>Offerings spent on rituals this turn that count toward the line (sated gods' don't).</summary>
    public static int Count { get; private set; }
    /// <summary>The type of each offering in <see cref="Count"/>, in the order spent (the counter colours its marks).</summary>
    public static readonly List<OfferingType> CountedOfferings = new List<OfferingType>();
    /// <summary>The gods whose rituals paid into <see cref="Count"/>: none of them answers this turn's Hecatomb.</summary>
    static readonly List<string> countedGods = new List<string>();
    /// <summary>Every offering spent on rituals this turn, sated or not, counted or not (the turn log, the best turns).</summary>
    public static int SpentThisTurn { get; private set; }
    /// <summary>The type of each offering in <see cref="SpentThisTurn"/>.</summary>
    public static readonly List<OfferingType> SpentOfferings = new List<OfferingType>();
    /// <summary>The rituals activated this turn, by class name, in order (the turn log).</summary>
    public static readonly List<string> RitualsUsed = new List<string>();
    public static int RitualsThisTurn => RitualsUsed.Count;
    /// <summary>Most offerings spent on rituals in one turn this fight / this run (saved with the run).</summary>
    public static int BestTurnThisFight { get; private set; }
    public static int BestTurnThisRun { get; private set; }

    // -------------------------------------------------------------------------------------------- Ire ---
    /// <summary>The line was crossed this turn; the rival arrives when the turn ends.</summary>
    public static bool IrePending { get; private set; }
    public static string FedGod { get; private set; }
    /// <summary>The offerings the ritual that made the Hecatomb costs (its printed cost): the favour is one of them.</summary>
    public static readonly List<OfferingType> FedOfferings = new List<OfferingType>();
    public static string Rival { get; private set; }
    /// <summary>From the end of the Ire turn until the god is in place.</summary>
    public static bool ArrivalUnderway { get; private set; }
    /// <summary>This fight's enemy is now a god. No second Hecatomb in a god fight (for now).</summary>
    public static bool GodFight { get; private set; }
    public static string CurrentGod { get; private set; }
    static bool endTurnRequested;
    /// <summary>From the player's end-of-turn actions until their EndTurnAction: the turn is already ending.</summary>
    static bool humanTurnEnding;

    /// <summary>Raised when anything here changes (the counter listens).</summary>
    public static event Action Changed;
    static void Raise() => Changed?.Invoke();

    // ------------------------------------------------------------------------------------- run start ---
    /// <summary>
    /// Controller.StartGame and LoadTutorialNew: a fresh run. Runs (and the tutorial run) follow HubrisSettings; the test
    /// chamber follows its Hubris row (off until it's switched on there).
    /// </summary>
    public static void OnRunStart(bool testChamber)
    {
        HubrisSettings settings = ReadSettings();
        if (testChamber)
        {
            Enabled = chamberLine > 0;
            StartingLine = chamberLine > 0 ? chamberLine : RunLine();
        }
        else
        {
            Enabled = settings.OnInThisBuild;
            StartingLine = RunLine();
        }
        ResetRun();
        if (Enabled)
            HubrisHud.Ensure();
        Raise();
    }

    /// <summary>RunSave.Apply (Continue): the saved run's Hubris state, with today's settings.</summary>
    public static void ApplySave(RunSaveData save)
    {
        HubrisSettings settings = ReadSettings();
        Enabled = settings.OnInThisBuild;
        StartingLine = RunLine();
        ResetRun();
        if (save != null)
        {
            Crossings = Mathf.Max(0, save.hubrisCrossings);
            if (save.hubrisSatedGods != null)
                satedGods.AddRange(save.hubrisSatedGods);
            BestTurnThisRun = Mathf.Max(0, save.hubrisBestTurn);
            GodRewards.ApplySave(save);
        }
        if (Enabled)
            HubrisHud.Ensure();
        Raise();
    }

    /// <summary>RunSave.Capture.</summary>
    public static void WriteSave(RunSaveData save)
    {
        if (save == null)
            return;
        save.hubrisCrossings = Crossings;
        save.hubrisSatedGods = new List<string>(satedGods);
        save.hubrisBestTurn = BestTurnThisRun;
        GodRewards.WriteSave(save);
    }

    /// <summary>A run's starting line: ProgressionHandler.HUBRIS_OVERRIDE when it's set (testing), else the settings'.</summary>
    static int RunLine() =>
        ProgressionHandler.HUBRIS_OVERRIDE > 0 ? ProgressionHandler.HUBRIS_OVERRIDE : lines[0];

    static HubrisSettings ReadSettings()
    {
        HubrisSettings settings = HubrisSettings.Get();
        if (settings.Lines != null && settings.Lines.Length > 0)
            lines = (int[])settings.Lines.Clone();
        GodHealth = settings.GodHealth;
        GodHealthStep = settings.GodHealthStep;
        TutorialGodHealth = settings.TutorialGodHealth;
        alwaysComes = settings.WhoComes == HubrisSettings.GodChoice.TheNeglectedGod ? null : settings.WhoComes.ToString();
        newGodsCome = ActSettings.Get().NewGodsOn;
        return settings;
    }

    // ------------------------------------------------------------------------------------- dev switch ---
    /// <summary>
    /// Dev code only (the test chamber row, Ctrl+Shift+H). In the test chamber this starts a fresh run state at the given
    /// line and is remembered across test chamber restarts; in a run it switches Hubris on or off and keeps the run's
    /// state (crossings, sated gods).
    /// </summary>
    public static void SetEnabled(bool on, int startingLine = -1)
    {
        ReadSettings();
        Enabled = on;
        if (startingLine > 0)
            StartingLine = startingLine;

        Controller controller = Controller.Instance;
        bool chamber = controller != null && controller.IsTestChamber;
        if (chamber)
        {
            chamberLine = on ? StartingLine : 0;
            ResetRun();
            if (controller.Player1 != null)
                controller.Player1.FreeRituals = !on;
        }

        Debug.Log(on ? "Hubris ON, line " + Line : "Hubris OFF");
        if (on)
            HubrisHud.Ensure();
        Raise();
    }

    static void ResetRun()
    {
        Crossings = 0;
        satedGods.Clear();
        BestTurnThisRun = 0;
        GodRewards.ResetRun();
        ResetFight();
    }

    static void ResetFight()
    {
        TutorialHecatomb.Reset();
        GodStage.ResetFight();
        if (HubrisMoment.Instance != null)
            HubrisMoment.Instance.Hide();
        ResetTurn();
        IrePending = false;
        ArrivalUnderway = false;
        GodFight = false;
        CurrentGod = null;
        FedGod = null;
        FedOfferings.Clear();
        Rival = null;
        endTurnRequested = false;
        humanTurnEnding = false;
        BestTurnThisFight = 0;
    }

    static void ResetTurn()
    {
        Count = 0;
        CountedOfferings.Clear();
        countedGods.Clear();
        SpentThisTurn = 0;
        SpentOfferings.Clear();
        RitualsUsed.Clear();
    }

    // ------------------------------------------------------------------------------- hooks from the game ---
    /// <summary>Controller.LoadLevel, before the turn starts.</summary>
    public static void OnFightStart(Player human)
    {
        ResetFight();
        if (Enabled)
            HubrisHud.Ensure();
        // The test chamber's free rituals would make the count meaningless: real prices while Hubris is on.
        if (Enabled && human != null && Controller.Instance != null && Controller.Instance.IsTestChamber)
            human.FreeRituals = false;
        Raise();
    }

    /// <summary>
    /// Hecatombs can be made in this fight: Hubris is on, the fight isn't already a god fight, and it isn't a boss
    /// or Archiereus (those are open design questions; see the spec). In the tutorial's own fights only the scripted
    /// first Hecatomb (<see cref="TutorialHecatomb"/>); the road after them follows the normal rules.
    /// </summary>
    public static bool ActiveThisFight
    {
        get
        {
            if (!Enabled || GodFight)
                return false;
            Controller controller = Controller.Instance;
            if (controller == null)
                return false;
            if (controller.IsTestChamber)
                return true;
            if (InTutorialFight)
                return TutorialHecatomb.Opened;
            ProgressionHandler progression = controller.ProgressionHandler;
            if (progression == null)
                return true;
            return !progression.IsCurrentEnemyBoss()
                && progression.CurrentEnemy != ProgressionHandler.DeckName.Archiereus;
        }
    }

    /// <summary>One of the tutorial's two scripted fights (not the normal road that follows them).</summary>
    public static bool InTutorialFight
    {
        get
        {
            ProgressionHandler progression = Controller.Instance != null ? Controller.Instance.ProgressionHandler : null;
            return progression != null && Controller.Instance.IsTutorialRun
                && (progression.CurrentEnemy == ProgressionHandler.DeckName.TutorialCombat1
                    || progression.CurrentEnemy == ProgressionHandler.DeckName.TutorialCombat2);
        }
    }

    /// <summary>What this ritual takes in offerings right now (its cost after reductions; Gold never counts).</summary>
    public static int OfferingCost(Ritual ritual, Player owner)
    {
        if (ritual == null || owner == null)
            return 0;
        int total = 0;
        foreach (KeyValuePair<OfferingType, int> cost in ritual.Costs)
        {
            if (cost.Key == OfferingType.Gold)
                continue;
            total += ritual.GetCost(cost.Key, owner);
        }
        return total;
    }

    static void AddOfferingTypes(Ritual ritual, Player owner, List<OfferingType> into)
    {
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
        {
            int paid = ritual.GetCost(type, owner);
            for (int i = 0; i < paid; i++)
                into.Add(type);
        }
    }

    public static bool IsSated(string god) => !string.IsNullOrEmpty(god) && satedGods.Contains(god);

    /// <summary>
    /// Ritual.Play, after paying and before the ritual's effect is queued. cost is what was paid (taken before paying).
    /// Counts the player's real (non-simulated) activations only, whether Hubris is on or not (the turn log and the
    /// best turns record every run). Returns true when this activation makes the Hecatomb: the Ire starts now, so an
    /// enemy killed by this very ritual is already caught, and the caller queues the moment
    /// (<see cref="QueueHecatombMoment"/>) after the ritual, so HECATOMB plays once its effect has.
    /// </summary>
    public static bool OnRitualPaid(Ritual ritual, int cost)
    {
        Player owner = ritual?.Owner;
        if (owner == null || !owner.IsHuman || owner.GameState == null || owner.GameState.IsSimulated)
            return false;
        if (Controller.Instance == null || owner.GameState != Controller.Instance.CanonGameState)
            return false;

        SpentThisTurn += cost;
        AddOfferingTypes(ritual, owner, SpentOfferings);
        RitualsUsed.Add(ritual.GetType().Name);
        BestTurnThisFight = Mathf.Max(BestTurnThisFight, SpentThisTurn);
        BestTurnThisRun = Mathf.Max(BestTurnThisRun, SpentThisTurn);

        if (!ActiveThisFight || IrePending || IsSated(ritual.God))
        {
            Raise();
            return false;
        }

        int before = Count;
        Count += cost;
        AddOfferingTypes(ritual, owner, CountedOfferings);
        if (!countedGods.Contains(ritual.God))
            countedGods.Add(ritual.God);
        bool crossed = before < Line && Count >= Line;
        if (crossed)
            Cross(ritual);
        Raise();
        return crossed;
    }

    /// <summary>Ritual.Play, after queuing a ritual that made a Hecatomb: the HECATOMB moment, in turn after the ritual.</summary>
    public static void QueueHecatombMoment(GameState state)
    {
        if (state == null || string.IsNullOrEmpty(Rival))
            return;
        state.ActionHandler.AddAction(new HecatombCrossAction(FedGod, Rival));
    }

    /// <summary>What the count would be after this ritual, and whether it would make a Hecatomb (the counter's preview).</summary>
    public static bool Preview(Ritual ritual, out int countAfter, out bool crosses)
    {
        countAfter = Count;
        crosses = false;
        if (ritual == null || ritual.Owner == null || !ActiveThisFight || IrePending)
            return false;
        if (IsSated(ritual.God))
            return true;
        countAfter = Count + OfferingCost(ritual, ritual.Owner);
        crosses = Count < Line && countAfter >= Line;
        return true;
    }

    static void Cross(Ritual ritual)
    {
        FedGod = ritual.God;
        FedOfferings.Clear();
        foreach (KeyValuePair<OfferingType, int> cost in ritual.Costs)
            if (cost.Key != OfferingType.Gold && cost.Value > 0)
                FedOfferings.Add(cost.Key);
        Rival = TutorialHecatomb.Armed ? TutorialHecatomb.God
            : InChamber && ChamberGod != null ? ChamberGod : ComingFor(FedOfferings, GodRewards.BeatenGods, countedGods);
        IrePending = true;
        // The tutorial's Hecatomb is a lesson: it doesn't sate the only rituals the player has.
        if (!TutorialHecatomb.Armed && !satedGods.Contains(FedGod))
            satedGods.Add(FedGod);

        string message = "Hecatomb: " + Count + "/" + Line + " offerings, " + FedGod + " fed, " + Rival + " comes";
        Debug.Log(message);
        BugReport.Step(message);
        HubrisLog.Event("hecatomb", FedGod + " fed, " + Rival + " comes, " + Count + "/" + Line);
    }

    /// <summary>Player.DoEndOfTurnActions for the human (real game only). Logs the turn and resets the count.</summary>
    public static void OnHumanTurnEnded(Player human)
    {
        if (human == null || human.GameState == null || human.GameState.IsSimulated)
            return;
        humanTurnEnding = true;
        HubrisLog.Turn(human);
        ResetTurn();
        Raise();
    }

    /// <summary>
    /// Controller, as a fight is won (the defeat fade starts) or lost. A fight won on the player's turn never reaches the
    /// end of that turn, and it's often the biggest turn of the fight, so it's logged here.
    /// </summary>
    public static void OnFightEnded(bool won)
    {
        Controller controller = Controller.Instance;
        Player human = controller != null ? controller.Player1 : null;
        if (won && human != null && human.GameState != null && !human.GameState.IsSimulated && human.IsMyTurn)
        {
            HubrisLog.Turn(human);
            ResetTurn();
        }
        HubrisLog.Event(won ? "won" : "lost", "best turn " + BestTurnThisFight + " this fight, " + BestTurnThisRun + " this run");
        // A god beaten: its reward replaces the enemy's (GodRewards; Controller shows it after the fade).
        if (won && GodFight)
            GodRewards.OnGodFightWon(CurrentGod, FedGod, FedOfferings);
        Raise();
    }

    // --------------------------------------------------------------------------------------- the enemy ---
    /// <summary>
    /// While the Ire looms (and while the god arrives), the enemy's death doesn't end the fight: Controller's death
    /// checks and defeat fade wait, and the god takes the enemy's place instead.
    /// </summary>
    public static bool HoldsEnemyDeath => Enabled && (IrePending || ArrivalUnderway);

    /// <summary>Player.ChangeHealth on the live enemy. If it falls during the Ire, the turn ends at once.</summary>
    public static void OnEnemyHealthChanged(Player enemy)
    {
        if (!Enabled || !IrePending || endTurnRequested || humanTurnEnding || enemy == null || enemy.Health > 0)
            return;
        GameState state = enemy.GameState;
        if (state == null || state.IsSimulated || !state.Human.IsMyTurn)
            return;

        endTurnRequested = true;
        HubrisLog.Event("enemy fell", "during " + Rival + "'s Ire; the turn ends");
        Controller.Instance.TryEndTurn();
    }

    /// <summary>
    /// EndTurnAction, at the end of the human's turn. If the Ire is pending, queues the god's arrival (it strikes,
    /// sweeps the enemy's row, takes their place) followed by a fresh EndTurnAction, and returns true: the caller then
    /// stops without ending the turn.
    /// </summary>
    public static bool TryQueueArrival(Player owner, bool simulated)
    {
        if (simulated || owner == null || !owner.IsHuman)
            return false;
        humanTurnEnding = false;
        if (!Enabled || !IrePending)
            return false;

        GameState state = owner.GameState;
        Player enemy = state.AI;
        IrePending = false;
        ArrivalUnderway = true;

        state.ActionHandler.AddAction(new GodStrikesAction(enemy, Rival));
        if (enemy.BattleRow.Followers.Count > 0)
            state.ActionHandler.AddAction(new GodSweepAction(enemy.BattleRow.Followers));
        int tier = TutorialHecatomb.Armed ? HubrisGods.TutorialTier : InChamber && ChamberTier >= 0 ? ChamberTier : Crossings;
        state.ActionHandler.AddAction(new GodArrivesAction(enemy, owner, Rival, tier));
        Raise();
        return true;
    }

    /// <summary>GodArrivesAction, once the god is in the enemy's place.</summary>
    public static void OnArrivalDone(string god)
    {
        ArrivalUnderway = false;
        endTurnRequested = false;
        GodFight = true;
        CurrentGod = god;
        if (TutorialHecatomb.Armed)
            TutorialCombatScript.OnGodArrived();
        else
            Crossings++;
        HubrisLog.Event("arrival", god + " replaces the enemy; line now " + Line);
        Raise();
    }

    // ---------------------------------------------------------------------------------------- who comes ---
    static bool InChamber => Controller.Instance != null && Controller.Instance.IsTestChamber;

    /// <summary>
    /// Who comes for a Hecatomb: the god whose two offerings you neglected (Docs/Design/GodFights.md G1). Blood, or Blood
    /// and Bone, brings Apollo (Crop, Scroll); Scroll, or Crop and Scroll, brings Ares (Blood, Bone); Crop, or Blood and
    /// Crop, brings Poseidon (Bone, Scroll); Bone, or Bone and Scroll, brings Aphrodite (Blood, Crop); any other mix brings
    /// Zeus. A god already beaten this run gives way to the next in HubrisGods.Order until all are beaten. A god whose
    /// rituals helped reach the line (<paramref name="used"/>) always gives way, to a beaten one if need be: you don't
    /// anger the god you're feeding.
    /// HubrisSettings.WhoComes can name one god for every Hecatomb instead.
    ///
    /// Without Poseidon and Aphrodite (the demo; ActSettings.NewGodsOn) it's split as it was before them: only Blood and
    /// Bone brings Apollo, only Crop and Scroll brings Ares, a mix of both kinds Zeus.
    /// </summary>
    public static string ComingFor(ICollection<OfferingType> fedOfferings, IReadOnlyList<string> beaten, IReadOnlyList<string> used)
    {
        if (alwaysComes != null)
            return alwaysComes;
        bool blood = fedOfferings.Contains(OfferingType.Blood), bone = fedOfferings.Contains(OfferingType.Bone);
        bool crop = fedOfferings.Contains(OfferingType.Crop), scroll = fedOfferings.Contains(OfferingType.Scroll);
        string god = blood && !crop && !scroll ? "Apollo"
            : scroll && !blood && !bone ? "Ares"
            : crop && !bone && !scroll ? "Poseidon"
            : bone && !blood && !crop ? "Aphrodite"
            : "Zeus";
        if (!newGodsCome)
            god = (blood || bone) == (crop || scroll) ? "Zeus" : blood || bone ? "Apollo" : "Ares";

        string[] order = HubrisGods.Order;
        int at = Array.IndexOf(order, god);
        string beatenGod = null;
        for (int i = 0; i < order.Length; i++)
        {
            string next = order[(at + i) % order.Length];
            if (Contains(used, next) || (!newGodsCome && HubrisGods.IsNew(next)))
                continue;
            if (!Contains(beaten, next))
                return next;
            if (beatenGod == null)
                beatenGod = next;
        }
        return beatenGod ?? god;
    }

    static bool Contains(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i] == value)
                return true;
        return false;
    }

    /// <summary>Player-facing name for a god key ("OldOnes" reads "the Old Ones").</summary>
    public static string DisplayName(string god)
    {
        if (god == "OldOnes") return "The Old Ones";
        if (god == "Muse") return "The Muses";
        return god;
    }

    /// <summary>The god's light (its RitualTheme glow), for the Ire and the counter.</summary>
    public static Color ColourOf(string god)
    {
        RitualTheme theme = string.IsNullOrEmpty(god) ? null : Resources.Load<RitualTheme>("Content/RitualThemes/" + god);
        return theme != null ? theme.Glow : new Color(0.85f, 0.45f, 0.3f);
    }
}
