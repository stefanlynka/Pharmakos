using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Release builds for Steam (see Tools/Steam/README.md and the steam-push skill): pre-flight checks, the version bump
/// and a clean Windows release build into Builds/Steam/Windows. Also under Tools → Steam in the menu.
/// </summary>
public static class ReleaseBuild
{
    public const string OutputFolder = "Builds/Steam/Windows";
    public const string ExeName = "Hecatomb.exe";
    const string WebhookFile = "Assets/Resources/Secrets/DiscordWebhook.txt";

    [MenuItem("Tools/Steam/Pre-flight Check")]
    static void PreflightMenu()
    {
        string report = Preflight();
        Debug.Log(report);
        EditorUtility.DisplayDialog("Steam pre-flight", report, "OK");
    }

    [MenuItem("Tools/Steam/Build Release (Windows)")]
    static void BuildMenu()
    {
        string report = Build();
        Debug.Log(report);
        EditorUtility.DisplayDialog("Steam release build", report, "OK");
    }

    /// <summary>
    /// Everything that must be true before a public build. Returns a report whose first line is "PREFLIGHT OK" or
    /// "PREFLIGHT FAILED"; failures are lines starting with "FAIL", notes with "note".
    /// </summary>
    public static string Preflight()
    {
        var fails = new List<string>();
        var notes = new List<string>();

        if (EditorApplication.isPlaying) fails.Add("FAIL Play mode is on.");
        if (EditorApplication.isCompiling) fails.Add("FAIL Scripts are still compiling.");
        if (EditorUtility.scriptCompilationFailed) fails.Add("FAIL Scripts have compile errors.");

        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
        if (scenes.Length != 1 || scenes[0].path != "Assets/Scenes/GameScene.unity")
            fails.Add("FAIL Build scenes should be exactly Assets/Scenes/GameScene.unity (found: " + string.Join(", ", scenes.Select(s => s.path)) + ").");

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isDirty) fails.Add("FAIL Scene " + scene.path + " has unsaved changes (the build uses the saved file).");
        }

        // Test Chamber: no active button anywhere in the loaded scene may start it.
        foreach (Button button in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!button.gameObject.scene.IsValid() || EditorUtility.IsPersistent(button)) continue;
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) != "StartTestChamber") continue;
                if (IsSelfActiveUpToScreen(button.transform))
                    fails.Add("FAIL Test Chamber button is active: " + PathOf(button.transform));
            }
        }

        // Testing toggles in game code that players must never get: free movement on the map, forced run content.
        if (OverworldMapNode.DevMoveAnywhere)
            fails.Add("FAIL OverworldMapNode.DevMoveAnywhere is true: players could move to any map node.");
        foreach (string name in new[] { "FORCED_FIRST_EVENT", "FORCED_STARTER_BUNDLE_RITUAL" })
        {
            var field = typeof(ProgressionHandler).GetField(name,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (field == null) continue;
            string value = field.GetValue(null) as string;
            if (!string.IsNullOrEmpty(value))
                fails.Add("FAIL ProgressionHandler." + name + " is \"" + value + "\": every run would get it.");
        }
        if (ProgressionHandler.HUBRIS_OVERRIDE > 0)
            fails.Add("FAIL ProgressionHandler.HUBRIS_OVERRIDE is " + ProgressionHandler.HUBRIS_OVERRIDE + ": every run's Hecatomb line would be that.");

        // Not failures: which game this build is.
        ActSettings content = ActSettings.Get();
        notes.Add(content.Demo
            ? "note DEMO build: only the First Descent, with the old game's content plus Hubris (gods: " + (content.DemoHasNewGods ? "all five" : "Zeus, Ares, Apollo") + "). The launch content below is left out."
            : "note Not a demo build: the demo flag is off (ActSettings, Demo).");
        notes.Add("note Launch content in release builds: " + string.Join(", ", new[]
        {
            "encounters " + InRelease(content.Encounters), "bosses " + InRelease(content.Bosses), "act two " + InRelease(content.ActTwo),
            "events " + InRelease(content.Events), "boons " + InRelease(content.Boons), "Descents " + InRelease(content.Descents),
            "Hubris " + (HubrisSettings.Get().InRuns && (HubrisSettings.Get().InReleaseBuilds || content.Demo) ? "on" : "off"),
        }) + ".");

        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone);
        if (!string.IsNullOrEmpty(defines)) notes.Add("note Scripting define symbols: " + defines);
        if (EditorUserBuildSettings.development) notes.Add("note Development Build is ticked in Build Settings; the release build ignores it.");

        if (!File.Exists(WebhookFile))
            fails.Add("FAIL " + WebhookFile + " is missing: bug reports from this build could not reach Discord.");
        else if (!File.ReadAllText(WebhookFile).Trim().StartsWith("https://discord.com/api/webhooks/"))
            fails.Add("FAIL " + WebhookFile + " doesn't hold a Discord webhook URL.");

        var sb = new StringBuilder();
        sb.AppendLine(fails.Count == 0 ? "PREFLIGHT OK" : "PREFLIGHT FAILED");
        sb.AppendLine("Version " + PlayerSettings.bundleVersion + ", product " + PlayerSettings.productName + ", " + EditorUserBuildSettings.activeBuildTarget);
        foreach (string line in fails) sb.AppendLine(line);
        foreach (string line in notes) sb.AppendLine(line);
        return sb.ToString().TrimEnd();
    }

    /// <summary>Raises bundleVersion by 0.01 (0.79 → 0.80) and saves Project Settings. Returns the new version.</summary>
    public static string BumpVersion()
    {
        string current = PlayerSettings.bundleVersion;
        if (!decimal.TryParse(current, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
            throw new InvalidOperationException("bundleVersion '" + current + "' isn't a number like 0.79; set it by hand.");
        string next = (value + 0.01m).ToString("0.00", CultureInfo.InvariantCulture);
        PlayerSettings.bundleVersion = next;
        AssetDatabase.SaveAssets();
        return next;
    }

    /// <summary>
    /// A clean Windows 64-bit release (non-development) build into <see cref="OutputFolder"/>. The folder is emptied
    /// first, and Unity's *_DoNotShip debug folders are removed afterwards. Returns a report starting "BUILD OK" or "BUILD FAILED".
    /// </summary>
    public static string Build()
    {
        string preflight = Preflight();
        if (!preflight.StartsWith("PREFLIGHT OK"))
            return "BUILD FAILED (pre-flight)\n" + preflight;

        string folder = Path.GetFullPath(OutputFolder);
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(folder, ExeName),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        foreach (string dir in Directory.GetDirectories(folder, "*_DoNotShip"))
            Directory.Delete(dir, true);

        var sb = new StringBuilder();
        sb.AppendLine(summary.result == BuildResult.Succeeded ? "BUILD OK" : "BUILD FAILED (" + summary.result + ")");
        sb.AppendLine("Version " + PlayerSettings.bundleVersion + " → " + options.locationPathName);
        sb.AppendLine("Time " + summary.totalTime.ToString(@"m\:ss") + ", size " + (summary.totalSize / (1024 * 1024)) + " MB, errors " + summary.totalErrors + ", warnings " + summary.totalWarnings);
        if (summary.result != BuildResult.Succeeded)
        {
            foreach (BuildStep step in report.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        sb.AppendLine("  " + message.content);
        }
        return sb.ToString().TrimEnd();
    }

    static string InRelease(ActSettings.Where where) => where == ActSettings.Where.Everywhere ? "on" : "off";

    static bool IsSelfActiveUpToScreen(Transform t)
    {
        // Screens are toggled with CanvasGroups and stay active, so check every object up to the scene root.
        for (; t != null; t = t.parent)
            if (!t.gameObject.activeSelf) return false;
        return true;
    }

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (t = t.parent; t != null; t = t.parent) path = t.name + "/" + path;
        return path;
    }
}
