using UnityEditor;
using UnityEngine;

/// <summary>Tools > Soak Bot: start or stop the unattended run tester (play mode only). See SoakBot.</summary>
public static class SoakBotMenu
{
    [MenuItem("Tools/Soak Bot/Start 10 Runs (x4 speed)")]
    static void Start10() => SoakBot.Begin(10, System.Environment.TickCount, 4f);

    [MenuItem("Tools/Soak Bot/Start 50 Runs (x8 speed)")]
    static void Start50() => SoakBot.Begin(50, System.Environment.TickCount, 8f);

    [MenuItem("Tools/Soak Bot/Stop and Write Report")]
    static void Stop() => SoakBot.End();

    [MenuItem("Tools/Soak Bot/Start 10 Runs (x4 speed)", true)]
    [MenuItem("Tools/Soak Bot/Start 50 Runs (x8 speed)", true)]
    [MenuItem("Tools/Soak Bot/Stop and Write Report", true)]
    static bool InPlayMode() => Application.isPlaying;
}
