using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// The Hecatomb turn log (editor and development builds only; compiled to nothing in release builds). Every player turn
/// appends a line to Claude/Hecatomb/turn_log.csv (editor) or turn_log.csv in persistentDataPath (dev build), whether
/// or not the prototype is on, so normal play shows how many offerings good turns spend on rituals: where the line
/// should sit. Hecatomb events (crossings, arrivals) are logged too.
/// </summary>
public static class HecatombLog
{
    const string Header = "utc,kind,mode,enemy,fight,turn,ritual_offerings,rituals_used,minor,major,hecatomb_on,line,detail";

    public static void Turn(Player human, int spent, int rituals)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (human == null || human.GameState == null || human.GameState.IsSimulated)
            return;
        Write("turn", human.TurnNumber.ToString(CultureInfo.InvariantCulture), spent.ToString(CultureInfo.InvariantCulture),
            rituals.ToString(CultureInfo.InvariantCulture), human.MinorRitual?.GetType().Name, human.MajorRitual?.GetType().Name, "");
#endif
    }

    public static void Event(string kind, string detail)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Player human = Controller.Instance != null ? Controller.Instance.Player1 : null;
        Write(kind, human != null ? human.TurnNumber.ToString(CultureInfo.InvariantCulture) : "", "", "",
            human?.MinorRitual?.GetType().Name, human?.MajorRitual?.GetType().Name, detail);
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    static void Write(string kind, string turn, string spent, string rituals, string minor, string major, string detail)
    {
        try
        {
            Controller controller = Controller.Instance;
            string mode = controller == null ? "?" : controller.IsTestChamber ? "chamber" : controller.IsTutorialRun ? "tutorial" : "run";
            string enemy = controller?.ProgressionHandler != null ? controller.ProgressionHandler.CurrentEnemy.ToString() : "?";
            if (HecatombRules.GodFight)
                enemy = HecatombRules.CurrentGod;
            string fight = controller?.ProgressionHandler != null
                ? controller.ProgressionHandler.CurrentFightNumber.ToString(CultureInfo.InvariantCulture) : "";

            string line = string.Join(",",
                DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                kind, mode, enemy, fight, turn, spent, rituals, minor ?? "", major ?? "",
                HecatombRules.Enabled ? "1" : "0",
                HecatombRules.Line.ToString(CultureInfo.InvariantCulture),
                Csv(detail));

            string path = LogPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool fresh = !File.Exists(path);
            using (StreamWriter writer = new StreamWriter(path, true))
            {
                if (fresh)
                    writer.WriteLine(Header);
                writer.WriteLine(line);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("HecatombLog: " + e.Message);
        }
    }

    static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        return "\"" + value.Replace("\"", "'") + "\"";
    }

    static string LogPath()
    {
#if UNITY_EDITOR
        return Path.GetFullPath(Path.Combine(Application.dataPath, "../Claude/Hecatomb/turn_log.csv"));
#else
        return Path.Combine(Application.persistentDataPath, "turn_log.csv");
#endif
    }
#endif
}
