using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Hecatomb (prototype; design in Docs/Hecatomb.md). Offerings the player spends on rituals in one turn count
/// toward a line. The activation that crosses it makes a Hecatomb: the fed god (that ritual's) is sated and its rival's
/// Ire looms until the turn ends, or until the enemy falls, which ends the turn. Then the rival comes down and replaces
/// the enemy (HecatombActions, HecatombGods), and the fight goes on against the god.
///
/// Dev-only for now: <see cref="Enabled"/> is only ever set from dev code (TestChamberControls, the Ctrl+Shift+H
/// hotkey in Controller.HandleDevHotkeys), so in release builds every hook below returns at once. Run state (crossings,
/// sated gods) is static and not saved; it resets whenever the prototype is switched on.
/// </summary>
public static class HecatombRules
{
    // ------------------------------------------------------------------------------- switches & numbers ---
    /// <summary>The prototype is on. Set only by dev code.</summary>
    public static bool Enabled { get; private set; }
    /// <summary>The line before any Hecatomb this run (placeholder; read Claude/Hecatomb/turn_log.csv to set it).</summary>
    public static int StartingLine { get; private set; } = 15;
    /// <summary>How much the line rises after each Hecatomb (placeholder).</summary>
    public const int LineStep = 5;

    // ---------------------------------------------------------------------------------------- run state ---
    /// <summary>Gods that have come down this run.</summary>
    public static int Crossings { get; private set; }
    static readonly List<string> satedGods = new List<string>();
    public static IReadOnlyList<string> SatedGods => satedGods;
    public static int Line => StartingLine + LineStep * Crossings;

    // --------------------------------------------------------------------------------------- this turn ---
    /// <summary>Offerings spent on rituals this turn that count toward the line (sated gods' don't).</summary>
    public static int Count { get; private set; }
    /// <summary>The type of each offering in <see cref="Count"/>, in the order spent (the counter colours its marks).</summary>
    public static readonly List<OfferingType> CountedOfferings = new List<OfferingType>();
    /// <summary>Every offering spent on rituals this turn, sated or not (the turn log).</summary>
    public static int SpentThisTurn { get; private set; }
    public static int RitualsThisTurn { get; private set; }
    /// <summary>Most offerings spent on rituals in one turn this fight / since the prototype was switched on.</summary>
    public static int BestTurnThisFight { get; private set; }
    public static int BestTurnEver { get; private set; }

    // -------------------------------------------------------------------------------------------- Ire ---
    /// <summary>The line was crossed this turn; the rival arrives when the turn ends.</summary>
    public static bool IrePending { get; private set; }
    public static string FedGod { get; private set; }
    public static string Rival { get; private set; }
    /// <summary>From the end of the Ire turn until the god is in place.</summary>
    public static bool ArrivalUnderway { get; private set; }
    /// <summary>This fight's enemy is now a god. No second Hecatomb in a god fight (prototype rule).</summary>
    public static bool GodFight { get; private set; }
    public static string CurrentGod { get; private set; }
    static bool endTurnRequested;
    /// <summary>From the player's end-of-turn actions until their EndTurnAction: the turn is already ending.</summary>
    static bool humanTurnEnding;

    /// <summary>Raised when anything here changes (the counter listens).</summary>
    public static event Action Changed;
    static void Raise() => Changed?.Invoke();

    // ------------------------------------------------------------------------------------- dev switch ---
    /// <summary>Dev code only. Switching on (or changing the line) starts a fresh run state.</summary>
    public static void SetEnabled(bool on, int startingLine = -1)
    {
        Enabled = on;
        if (startingLine > 0)
            StartingLine = startingLine;
        ResetRun();

        Controller controller = Controller.Instance;
        if (controller != null && controller.IsTestChamber && controller.Player1 != null)
            controller.Player1.FreeRituals = !on;

        Debug.Log(on ? "Hecatomb prototype ON, line " + Line : "Hecatomb prototype OFF");
        if (on)
            HecatombHud.Ensure();
        Raise();
    }

    static void ResetRun()
    {
        Crossings = 0;
        satedGods.Clear();
        BestTurnEver = 0;
        ResetFight();
    }

    static void ResetFight()
    {
        ResetTurn();
        IrePending = false;
        ArrivalUnderway = false;
        GodFight = false;
        CurrentGod = null;
        FedGod = null;
        Rival = null;
        endTurnRequested = false;
        humanTurnEnding = false;
        BestTurnThisFight = 0;
    }

    static void ResetTurn()
    {
        Count = 0;
        CountedOfferings.Clear();
        SpentThisTurn = 0;
        RitualsThisTurn = 0;
    }

    // ------------------------------------------------------------------------------- hooks from the game ---
    /// <summary>Controller.LoadLevel, before the turn starts.</summary>
    public static void OnFightStart(Player human)
    {
        ResetFight();
        if (Enabled)
            HecatombHud.Ensure();
        // The test chamber's free rituals would make the count meaningless: real prices while the prototype is on.
        if (Enabled && human != null && Controller.Instance != null && Controller.Instance.IsTestChamber)
            human.FreeRituals = false;
        Raise();
    }

    /// <summary>
    /// Hecatombs can be made in this fight: the prototype is on, the fight isn't already a god fight, and it isn't a boss,
    /// Archiereus or the tutorial (those are open design questions; see the spec).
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
            if (controller.IsTutorialRun)
                return false;
            ProgressionHandler progression = controller.ProgressionHandler;
            if (progression == null)
                return true;
            return !progression.IsCurrentEnemyBoss()
                && progression.CurrentEnemy != ProgressionHandler.DeckName.Archiereus;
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
            int reduction = owner.RitualCostReductions.TryGetValue(cost.Key, out int r) ? r : 0;
            total += Mathf.Max(0, cost.Value - reduction);
        }
        return total;
    }

    static void AddOfferingTypes(Ritual ritual, Player owner, List<OfferingType> into)
    {
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
        {
            if (!ritual.Costs.TryGetValue(type, out int value))
                continue;
            int reduction = owner.RitualCostReductions.TryGetValue(type, out int r) ? r : 0;
            for (int i = 0; i < Mathf.Max(0, value - reduction); i++)
                into.Add(type);
        }
    }

    public static bool IsSated(string god) => !string.IsNullOrEmpty(god) && satedGods.Contains(god);

    /// <summary>
    /// Ritual.Play, after paying and before the ritual's effect is queued. cost is what was paid (taken before paying).
    /// Counts the player's real (non-simulated) activations only. Returns true when this activation makes the Hecatomb:
    /// the Ire starts now, so an enemy killed by this very ritual is already caught, and the caller queues the moment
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
        RitualsThisTurn++;
        BestTurnThisFight = Mathf.Max(BestTurnThisFight, SpentThisTurn);
        BestTurnEver = Mathf.Max(BestTurnEver, SpentThisTurn);

        if (!ActiveThisFight || IrePending || IsSated(ritual.God))
        {
            Raise();
            return false;
        }

        int before = Count;
        Count += cost;
        AddOfferingTypes(ritual, owner, CountedOfferings);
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
        Rival = RivalOf(FedGod);
        IrePending = true;
        if (!satedGods.Contains(FedGod))
            satedGods.Add(FedGod);

        string message = "Hecatomb: " + Count + "/" + Line + " offerings, " + FedGod + " fed, " + Rival + " comes";
        Debug.Log(message);
        BugReport.Step(message);
        HecatombLog.Event("hecatomb", FedGod + " fed, " + Rival + " comes, " + Count + "/" + Line);
    }

    /// <summary>Player.DoEndOfTurnActions for the human (real game only). Logs the turn and resets the count.</summary>
    public static void OnHumanTurnEnded(Player human)
    {
        if (human == null || human.GameState == null || human.GameState.IsSimulated)
            return;
        humanTurnEnding = true;
        HecatombLog.Turn(human, SpentThisTurn, RitualsThisTurn);
        ResetTurn();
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
        HecatombLog.Event("enemy fell", "during " + Rival + "'s Ire; the turn ends");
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
        state.ActionHandler.AddAction(new GodArrivesAction(enemy, owner, Rival, Crossings));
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
        Crossings++;
        HecatombLog.Event("arrival", god + " replaces the enemy; line now " + Line);
        Raise();
    }

    // ---------------------------------------------------------------------------------------- rivals ---
    /// <summary>The god who comes when this god is fed too much (placeholder table, Docs/Hecatomb.md).</summary>
    public static string RivalOf(string god)
    {
        switch (god)
        {
            case "Zeus": return "Hera";
            case "Hera": return "Zeus";
            case "Aphrodite": return "Athena";
            case "Ares": return "Athena";
            case "Athena": return "Poseidon";
            case "Poseidon": return "Athena";
            case "Demeter": return "Hades";
            case "Hades": return "Demeter";
            case "Dionysus": return "Hera";
            case "Apollo": return "Hermes";
            case "Hermes": return "Apollo";
            case "Hephaestus": return "Ares";
            case "Hestia": return "Poseidon";
            case "Muse": return "Hera";
            case "OldOnes": return "Zeus";
            default: return "Zeus";
        }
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
