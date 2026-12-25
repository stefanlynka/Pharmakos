#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// The test chamber's dev controls and their legend (top left; dev builds only). One row per thing you can switch,
/// each changed on its own: pick a row with Up / Down (or 1-8) and change it with Left / Right. F1 shows or hides the
/// legend. Rows: cue setups (CueTestSetups), showcase moments (ShowcaseSetups), the board, the player's two rituals
/// (one god's pair at a time), the cue / cast volume and Hubris (off, or on with a line; HubrisRules)
/// and the god a Hecatomb brings (the one you neglected, or a god at a given strength), and a real enemy or boss with
/// its own deck, row and health (Shift + Left / Right changes the floor it's met on). The legend is
/// drawn at 1080p size and scaled up with the screen, so it reads the same at 4K.
/// Called from Controller.HandleDevHotkeys and OnGUI.
/// </summary>
public static class TestChamberControls
{
    enum Row { Setup, Showcase, Board, Rituals, Audio, Hubris, God, Enemy }
    static readonly string[] RowNames = { "Setup", "Showcase", "Board", "Rituals", "Audio", "Hubris", "God", "Enemy" };

    const string ShownPref = "Dev.TestChamberLegend";
    static Row selected;
    static int ritualPair;
    static int board = -1;

    /// <summary>The legend is open (remembered between sessions).</summary>
    public static bool Shown
    {
        get => PlayerPrefs.GetInt(ShownPref, 1) == 1;
        set => PlayerPrefs.SetInt(ShownPref, value ? 1 : 0);
    }

    // The keys only work on the fight screen, with nothing over it (pause, compendium, deck viewers).
    static bool Active(Controller controller, bool fightScreen) =>
        controller.IsTestChamber && controller.GameRunning && fightScreen && View.Instance != null && !HoverGate.WorldCovered;

    /// <summary>fightScreen: the Controller's current screen is the fight (ScreenName.Game).</summary>
    public static void HandleKeys(Controller controller, bool fightScreen)
    {
        if (!Active(controller, fightScreen))
            return;

        if (Input.GetKeyDown(KeyCode.F1))
            Shown = !Shown;

        for (int i = 0; i < RowNames.Length; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                selected = (Row)i;
        }
        int rowStep = Input.GetKeyDown(KeyCode.DownArrow) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0;
        if (rowStep != 0)
            selected = (Row)(((int)selected + rowStep + RowNames.Length) % RowNames.Length);

        int step = Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0;
        if (step == 0)
            return;

        switch (selected)
        {
            case Row.Setup: controller.LoadCueTestSetup(step); break;
            case Row.Showcase: controller.LoadCueTestSetup(step, showcase: true); break;
            case Row.Board: StepBoard(step); break;
            case Row.Rituals: StepRituals(controller, step); break;
            case Row.Audio: CueTestSetups.StepVolume(step); break;
            case Row.Hubris: StepHubris(step); break;
            case Row.God: StepGod(step); break;
            case Row.Enemy: StepEnemy(controller, step, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)); break;
        }
    }

    // ------------------------------------------------------------------------------------------- hubris ---
    // Off, or on with this line (offerings spent on rituals in one turn). The low lines are for testing the flow.
    static readonly int[] HubrisLines = { 0, 6, 8, 10, 12, 15, 20, 25, 30, 40, 50 };

    static void StepHubris(int step)
    {
        int index = System.Array.IndexOf(HubrisLines, HubrisRules.Enabled ? HubrisRules.StartingLine : 0);
        if (index < 0) index = 0;
        index = ((index + step) % HubrisLines.Length + HubrisLines.Length) % HubrisLines.Length;
        int line = HubrisLines[index];
        HubrisRules.SetEnabled(line > 0, line);
    }

    // 0 = the game's own choice; then each god at each Hecatomb's strength.
    const int GodTiers = 3;

    static int GodIndex => HubrisRules.ChamberGod == null ? 0
        : 1 + System.Array.IndexOf(HubrisGods.Order, HubrisRules.ChamberGod) * GodTiers + HubrisRules.ChamberTier;

    static void StepGod(int step)
    {
        int count = 1 + HubrisGods.Order.Length * GodTiers;
        int index = (GodIndex + step + count) % count;
        HubrisRules.ChamberGod = index == 0 ? null : HubrisGods.Order[(index - 1) / GodTiers];
        HubrisRules.ChamberTier = index == 0 ? -1 : (index - 1) % GodTiers;
    }

    // ------------------------------------------------------------------------------------------ enemies ---
    const int LastFloor = 20;
    static int enemyFloor;

    /// <summary>Every enemy a run can meet, in the order they're defined. The Unseen comes when the Throne falls.</summary>
    static List<ProgressionHandler.DeckName> Enemies(Controller controller)
    {
        var enemies = new List<ProgressionHandler.DeckName>();
        foreach (var entry in controller.ProgressionHandler.DetailsByDeckName)
            if (entry.Value != null && (entry.Value.IsFightableEnemy || entry.Value.IsBoss) && entry.Key != ProgressionHandler.DeckName.Unseen)
                enemies.Add(entry.Key);
        return enemies;
    }

    static void StepEnemy(Controller controller, int step, bool floor)
    {
        List<ProgressionHandler.DeckName> enemies = Enemies(controller);
        int index = enemies.IndexOf(controller.ProgressionHandler.CurrentEnemy);
        if (floor && index >= 0)
        {
            enemyFloor = Mathf.Clamp(enemyFloor + step, 1, LastFloor);
        }
        else
        {
            index = index < 0 ? (step > 0 ? 0 : enemies.Count - 1) : (index + step + enemies.Count) % enemies.Count;
            PlayerDetails details = controller.ProgressionHandler.DetailsByDeckName[enemies[index]];
            enemyFloor = details.IsBoss ? (details.Act == 2 ? 19 : 11) : details.Act == 2 ? 15 : 8;
        }
        controller.LoadChamberEnemy(enemies[index], enemyFloor);
    }

    // ------------------------------------------------------------------------------------------- boards ---
    static List<string> Boards()
    {
        var boards = new List<string>();
        foreach (string name in View.Instance.backgroundNamesByDeckName.Values)
            if (!boards.Contains(name))
                boards.Add(name);
        return boards;
    }

    static void StepBoard(int step)
    {
        List<string> boards = Boards();
        if (boards.Count == 0)
            return;
        board = board < 0 ? (step > 0 ? 0 : boards.Count - 1) : ((board + step) % boards.Count + boards.Count) % boards.Count;
        View.Instance.ShowBoard(boards[board]);
    }

    // ------------------------------------------------------------------------------------------ rituals ---
    // Gods with both rituals come together; gods with only one share a pair. The first pair is the test deck's own
    // (Old Ones + Zeus Major).
    static readonly (string Minor, string Major)[] RitualPairs =
    {
        ("OldOnesMinor", "ZeusMajor"),
        ("ZeusMinor", "ZeusMajor"),
        ("PoseidonMinor", "PoseidonMajor"),
        ("HadesMinor", "HadesMajor"),
        ("AresMinor", "AresMajor"),
        ("ApolloMinor", "ApolloMajor"),
        ("AphroditeMinor", "AphroditeMajor"),
        ("DemeterMinor", "DemeterMajor"),
        ("HermesMinor", "HermesMajor"),
        ("DionysusMinor", "AthenaMajor"),
        ("HestiaMinor", "HephaestusMajor"),
        ("MuseMinor", "HeraMajor"),
        ("HecateMinor", "HecateMajor"),
        ("PanMinor", "PanMajor"),
        ("ArtemisMinor", "ArtemisMajor"),
        ("AthenaMinor", "DionysusMajor"),
        ("HeraMinor", "HestiaMajor"),
        ("HephaestusMinor", "MuseMajor"),
        ("PrometheusMinor", "MuseMajor"),
    };

    static void StepRituals(Controller controller, int step)
    {
        // Swapping mid-aim would strand the selection
        Player human = controller.Player1;
        if (human == null || View.Instance.Player1 == null)
            return;
        if (View.Instance.SelectionHandler != null && View.Instance.SelectionHandler.IsSelectingTarget())
            return;

        ritualPair = ((ritualPair + step) % RitualPairs.Length + RitualPairs.Length) % RitualPairs.Length;
        var pair = RitualPairs[ritualPair];
        human.LoadRitual(MakeRitual(pair.Minor), 0);
        human.LoadRitual(MakeRitual(pair.Major), 1);
        View.Instance.Player1.ViewMinorRitual.Init(human.MinorRitual);
        View.Instance.Player1.ViewMajorRitual.Init(human.MajorRitual);
    }

    static Ritual MakeRitual(string className)
    {
        System.Type type = typeof(Ritual).Assembly.GetType(className);
        return (Ritual)System.Activator.CreateInstance(type);
    }

    // ------------------------------------------------------------------------------------------- legend ---
    static string Spaced(string className) => Regex.Replace(className ?? "", "(?<=[a-z])(?=[A-Z])", " ");

    static string Value(Controller controller, Row row)
    {
        switch (row)
        {
            case Row.Setup:
                return !CueTestSetups.ShowcaseMode && CueTestSetups.Active != null
                    ? (CueTestSetups.Current + 1) + "/" + CueTestSetups.Setups.Length + "  " + CueTestSetups.Active.Name
                    : "off  (" + CueTestSetups.Setups.Length + " benches)";
            case Row.Showcase:
                return CueTestSetups.ShowcaseMode && CueTestSetups.Active != null
                    ? (CueTestSetups.Current + 1) + "/" + ShowcaseSetups.Setups.Length + "  " + CueTestSetups.Active.Name
                    : "off  (" + ShowcaseSetups.Setups.Length + " moments)";
            case Row.Board:
            {
                List<string> boards = Boards();
                return board >= 0 && board < boards.Count ? (board + 1) + "/" + boards.Count + "  " + Spaced(boards[board]) : "the deck's own";
            }
            case Row.Rituals:
            {
                Player human = controller.Player1;
                string minor = human?.MinorRitual != null ? Spaced(human.MinorRitual.GetType().Name) : "none";
                string major = human?.MajorRitual != null ? Spaced(human.MajorRitual.GetType().Name) : "none";
                return minor + "  +  " + major;
            }
            case Row.Hubris:
                return HubrisRules.Enabled
                    ? "on, line " + HubrisRules.Line + (HubrisRules.Crossings > 0 ? "  (" + HubrisRules.Crossings + " come down)" : "")
                        + ",  best turn " + HubrisRules.BestTurnThisFight
                    : "off  (Ctrl+Shift+H anywhere)";
            case Row.God:
                return HubrisRules.ChamberGod == null ? "the one you neglected"
                    : HubrisRules.ChamberGod + ",  as at Hecatomb " + (HubrisRules.ChamberTier + 1);
            case Row.Enemy:
            {
                ProgressionHandler progression = controller.ProgressionHandler;
                List<ProgressionHandler.DeckName> enemies = Enemies(controller);
                int index = enemies.IndexOf(progression.CurrentEnemy);
                return index < 0 ? "off  (" + enemies.Count + " enemies)"
                    : (index + 1) + "/" + enemies.Count + "  " + progression.GetCurrentFightDisplayName() + ",  floor " + progression.CurrentFightNumber + "  (Shift: floor)";
            }
            default:
            {
                AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
                return audio != null ? "cues " + audio.CueVolume.ToString("0.00") + ",  casts " + audio.SpellCastVolume.ToString("0.00") : "-";
            }
        }
    }

    static GUIStyle text, title, faint;

    static void MakeStyles()
    {
        if (text != null)
            return;
        Color parchment = new Color(0.91f, 0.86f, 0.76f);
        text = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false, richText = true };
        text.normal.textColor = parchment;
        title = new GUIStyle(text) { fontStyle = FontStyle.Bold };
        faint = new GUIStyle(text) { fontSize = 13, wordWrap = true };
        faint.normal.textColor = new Color(0.72f, 0.68f, 0.6f);
    }

    public static void Draw(Controller controller, bool fightScreen)
    {
        if (!controller.IsTestChamber || !controller.GameRunning || !fightScreen || CaptureMode.HideDevOverlays)
            return;
        MakeStyles();
        // Laid out at 1080p and scaled with the screen (at 4K, 15 px text is unreadable).
        Matrix4x4 matrix = GUI.matrix;
        float scale = Mathf.Max(1f, UnityEngine.Screen.height / 1080f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        DrawLegend(controller);
        GUI.matrix = matrix;
    }

    static void DrawLegend(Controller controller)
    {
        if (!Shown)
        {
            Rect tag = new Rect(12, 8, 230, 24);
            Panel(tag, 0.5f);
            GUI.Label(tag, "  F1  test chamber controls", text);
            return;
        }

        const float width = 620f, line = 22f, nameWidth = 110f;
        // Hubris's counter sits top left (HubrisHud): the open legend moves right of it.
        float x = HubrisRules.Enabled ? 316f : 14f, y = 10f;
        CueTestSetups.Setup setup = CueTestSetups.Active;
        string hint = setup != null ? setup.Hint : "Pick Setup (1) or Showcase (2) and press Right to load one.";
        string keys = "Up / Down or 1-8  pick a row      Left / Right  change it      F1  hide\n"
            + "Capture: F5 push-in   F6 slow   F7 hide UI   F8 still      F11 loudness meter";
        float hintHeight = faint.CalcHeight(new GUIContent(hint), width - 8f);
        float keysHeight = faint.CalcHeight(new GUIContent(keys), width - 8f);
        float height = line + RowNames.Length * line + 8f + hintHeight + 6f + keysHeight + 10f;
        Panel(new Rect(x - 6f, y - 4f, width + 12f, height), 0.8f);

        GUI.Label(new Rect(x, y, width, line), "TEST CHAMBER", title);
        y += line;

        Color terracotta = new Color(0.83f, 0.45f, 0.3f);
        for (int i = 0; i < RowNames.Length; i++)
        {
            bool on = (int)selected == i;
            if (on)
            {
                GUI.color = new Color(terracotta.r, terracotta.g, terracotta.b, 0.28f);
                GUI.DrawTexture(new Rect(x - 4f, y + 1f, width + 8f, line - 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            string name = (i + 1) + "  " + RowNames[i];
            GUI.Label(new Rect(x, y, nameWidth, line), on ? "<b>" + name + "</b>" : name, text);
            string value = Value(controller, (Row)i);
            GUI.Label(new Rect(x + nameWidth, y, width - nameWidth, line), on ? "<b>◀  " + value + "  ▶</b>" : value, text);
            y += line;
        }

        y += 8f;
        GUI.Label(new Rect(x, y, width - 8f, hintHeight), hint, faint);
        y += hintHeight + 6f;
        GUI.Label(new Rect(x, y, width - 8f, keysHeight), keys, faint);
    }

    static void Panel(Rect rect, float alpha)
    {
        GUI.color = new Color(0.05f, 0.04f, 0.035f, alpha);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
#endif
