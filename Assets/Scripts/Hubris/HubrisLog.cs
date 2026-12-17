using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// The Hubris turn log (editor and development builds only; compiled to nothing in release builds). Every player turn
/// appends a line to Claude/Hubris/hubris_log.csv (editor) or hubris_log.csv in persistentDataPath (dev build), whether
/// or not Hubris is on, so normal play shows how many offerings turns spend on rituals: where the line should sit.
/// Hecatomb events (crossings, arrivals) and fight ends are logged too. Tools/Hubris/hubris_report.py summarises it.
/// </summary>
public static class HubrisLog
{
    const string FileName = "hubris_log.csv";
    const string Header = "utc,kind,mode,run,act,fight,enemy,turn,hubris,spent,blood,bone,crop,scroll,rituals_used,rituals,"
        + "unspent,minor,major,on,line,detail";

    /// <summary>Player.DoEndOfTurnActions, through HubrisRules.OnHumanTurnEnded: one line per player turn.</summary>
    public static void Turn(Player human)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (human == null || human.GameState == null || human.GameState.IsSimulated)
            return;
        int blood = 0, bone = 0, crop = 0, scroll = 0;
        foreach (OfferingType type in HubrisRules.SpentOfferings)
        {
            if (type == OfferingType.Blood) blood++;
            else if (type == OfferingType.Bone) bone++;
            else if (type == OfferingType.Crop) crop++;
            else if (type == OfferingType.Scroll) scroll++;
        }
        int unspent = 0;
        foreach (KeyValuePair<OfferingType, int> pair in human.Offerings)
            if (pair.Key != OfferingType.Gold)
                unspent += Mathf.Max(0, pair.Value);

        Write("turn", human, I(HubrisRules.Count), I(HubrisRules.SpentThisTurn), I(blood), I(bone), I(crop), I(scroll),
            I(HubrisRules.RitualsThisTurn), string.Join("+", HubrisRules.RitualsUsed), I(unspent), "");
#endif
    }

    /// <summary>A Hubris event (hecatomb, arrival, enemy fell) or a fight's end (won, lost).</summary>
    public static void Event(string kind, string detail)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Player human = Controller.Instance != null ? Controller.Instance.Player1 : null;
        Write(kind, human, "", "", "", "", "", "", "", "", "", detail);
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    static string I(int value) => value.ToString(CultureInfo.InvariantCulture);

    static void Write(string kind, Player human, string hubris, string spent, string blood, string bone, string crop,
        string scroll, string ritualsUsed, string rituals, string unspent, string detail)
    {
        try
        {
            Controller controller = Controller.Instance;
            // Bot and scripted play are marked, so the report can keep to the developer's own runs.
            string mode = controller == null ? "?"
                : SoakBot.Instance != null ? "soak"
                : ClipDirector.Busy ? "clip"
                : controller.IsTestChamber ? "chamber"
                : controller.IsTutorialRun ? "tutorial" : "run";
            ProgressionHandler progression = controller != null ? controller.ProgressionHandler : null;
            string enemy = progression != null ? progression.CurrentEnemy.ToString() : "?";
            if (HubrisRules.GodFight)
                enemy = HubrisRules.CurrentGod;

            string line = string.Join(",",
                DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                kind, mode,
                controller != null ? I(controller.RunSeed) : "",
                progression != null ? I(progression.CurrentLevel) : "",
                progression != null ? I(progression.CurrentFightNumber) : "",
                enemy,
                human != null ? I(human.TurnNumber) : "",
                hubris, spent, blood, bone, crop, scroll, ritualsUsed, rituals, unspent,
                human?.MinorRitual?.GetType().Name ?? "", human?.MajorRitual?.GetType().Name ?? "",
                HubrisRules.Enabled ? "1" : "0",
                I(HubrisRules.Line),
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
            Debug.LogWarning("HubrisLog: " + e.Message);
        }
    }

    static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        return "\"" + value.Replace("\"", "'") + "\"";
    }

    public static string LogPath()
    {
#if UNITY_EDITOR
        return Path.GetFullPath(Path.Combine(Application.dataPath, "../Claude/Hubris/" + FileName));
#else
        return Path.Combine(Application.persistentDataPath, FileName);
#endif
    }
#endif
}
