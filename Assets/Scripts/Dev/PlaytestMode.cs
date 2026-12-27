using UnityEngine;

/// <summary>
/// Playing the demo without making a demo build: Ctrl+Shift+D on the main menu, or Tools > Playtest, switches the editor
/// or a development build between the full game and exactly what a demo build holds (ActSettings.IsDemo). The asset's own
/// Demo box isn't touched, so a switch made for testing can't reach a build. Remembered on this machine.
///
/// Each keeps its own saved run, so a long run in the full game waits while the demo is played. Unlocks and the Library
/// are shared. Release builds never read any of this.
/// </summary>
public static class PlaytestMode
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    const string Key = "Dev.PlaytestDemo";
    static bool? demo;

    /// <summary>Whether the demo is being playtested. Main thread only (PlayerPrefs).</summary>
    public static bool Demo => demo ?? (demo = PlayerPrefs.GetInt(Key, 0) == 1).Value;

    /// <summary>Switches, and reloads the scene if the game is running: everything reads the switch as it starts.</summary>
    public static void Set(bool playDemo)
    {
        demo = playDemo;
        PlayerPrefs.SetInt(Key, playDemo ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log("Playtest: " + Name);

        LibraryCatalog.Forget();
        CompendiumEncounter.Forget();
        if (Application.isPlaying && Controller.Instance != null)
            Controller.Instance.RestartGame();
    }

    public static void Toggle() => Set(!Demo);

    /// <summary>What's being played, for the main menu's label.</summary>
    static string Name => ActSettings.Get().IsDemo ? "THE DEMO" : "THE FULL GAME";

    static GUIStyle style;

    /// <summary>A line at the bottom of the main menu (from Controller.OnGUI). Hidden with the rest of the UI by F7.</summary>
    public static void DrawLabel()
    {
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, richText = true };
        style.fontSize = Mathf.Max(12, UnityEngine.Screen.height / 55);

        string text = "Playing <b>" + Name + "</b>   " + (ActSettings.Get().Demo
            ? "(Demo is ticked in ActSettings)"
            : "Ctrl+Shift+D: " + (Demo ? "the full game" : "the demo"));
        float margin = UnityEngine.Screen.height * 0.015f;
        var place = new Rect(margin, UnityEngine.Screen.height - style.fontSize * 2f - margin, UnityEngine.Screen.width * 0.6f, style.fontSize * 2f);

        style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(place.x + 1.5f, place.y + 1.5f, place.width, place.height), text, style);
        style.normal.textColor = new Color(0.93f, 0.87f, 0.75f, 0.9f);
        GUI.Label(place, text, style);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        demo = null;
        style = null;
    }
#else
    public const bool Demo = false;
#endif

    /// <summary>The run's save file: the demo's own while it's being playtested, the game's otherwise.</summary>
    public static string SaveFile => Demo ? "run-save-demo.json" : RunSave.FileName;

#if UNITY_EDITOR
    const string FullGameItem = "Tools/Playtest/The Full Game";
    const string DemoItem = "Tools/Playtest/The Demo";

    [UnityEditor.MenuItem(FullGameItem, priority = 1)]
    static void PlayFullGame() => Set(false);

    [UnityEditor.MenuItem(DemoItem, priority = 2)]
    static void PlayDemo() => Set(true);

    [UnityEditor.MenuItem(FullGameItem, validate = true)]
    static bool CheckFullGame()
    {
        UnityEditor.Menu.SetChecked(FullGameItem, !Demo);
        UnityEditor.Menu.SetChecked(DemoItem, Demo);
        return true;
    }
#endif
}
