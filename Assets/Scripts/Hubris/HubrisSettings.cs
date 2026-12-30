using UnityEngine;

/// <summary>
/// The Hubris system's tuning (Resources/Content/Hubris/HubrisSettings). Read when a run starts or continues, so a
/// change applies from the next run (or the next Continue). The test chamber's Hubris row sets its own line.
/// </summary>
[CreateAssetMenu(fileName = "HubrisSettings", menuName = "Hecatomb/Hubris Settings")]
public class HubrisSettings : ScriptableObject
{
    const string ResourcePath = "Content/Hubris/HubrisSettings";

    [Header("Where it's on")]
    [Tooltip("Hubris is part of every run in the editor and in development builds.")]
    public bool InRuns = true;
    [Tooltip("Also in release builds (what Steam players get). Leave off until the system is ready to ship. The demo (ActSettings, Demo) has Hubris whatever this says.")]
    public bool InReleaseBuilds = false;

    [Header("The line")]
    [Tooltip("Offerings spent on rituals in one turn that make a Hecatomb: the run's first, second, third... After the last, the line keeps rising by the last gap (10, 15, 20, 30, then 40).")]
    public int[] Lines = { 10, 15, 20, 30 };

    [Header("The gods")]
    [Tooltip("A god's health when it comes down, before any other god this run.")]
    [Min(1)] public int GodHealth = 30;
    [Tooltip("Added to a god's health for every god already come down this run.")]
    [Min(0)] public int GodHealthStep = 10;
    [Tooltip("Who answers a Hecatomb. The Neglected God: the one whose two offerings the ritual doesn't take. Apollo for Blood (and Bone), Ares for Scroll (and Crop), Poseidon for Crop (and Blood), Aphrodite for Bone (and Scroll), Zeus for any other mix (a beaten god stays away until all five are beaten). Or one god every time.")]
    public GodChoice WhoComes = GodChoice.TheNeglectedGod;

    [Header("The first Hecatomb (the tutorial's second fight)")]
    [Tooltip("The tutorial's own line: low, so two casts of a Zeus ritual make it.")]
    [Min(1)] public int TutorialLine = 8;
    [Tooltip("The player's turn on which their altars are filled (sooner if the enemy would die first).")]
    [Min(1)] public int TutorialGiftTurn = 4;
    [Tooltip("The tutorial Ares's health: a short fight.")]
    [Min(1)] public int TutorialGodHealth = 12;

    [Header("Card pools")]
    [Tooltip("How likely a rare card (every Acolyte; Eosphorus, Hesperus, Persephone, Eileithyia) is to fill a card reward or shop slot, against 1 for any other card. 1/3: a third as likely.")]
    [Range(0.05f, 1f)] public float RareCardWeight = 1f / 3f;
    [Tooltip("How many of the card rewards after a fight hold at least one Acolyte. 1/3: one fight in three. The Archiereus's reward always holds one or two.")]
    [Range(0f, 0.9f)] public float AcolyteRewardChance = 1f / 3f;
    [Tooltip("The most often one card in the shop may be an Acolyte, all 18 together.")]
    [Range(0f, 0.5f)] public float AcolyteChance = 0.05f;

    [Header("Sound")]
    [Tooltip("The HECATOMB sting (Audio/SFX/Hubris/Hecatomb, on the SFX source).")]
    [Range(0f, 1f)] public float HecatombVolume = 0.5f;
    [Tooltip("The sting as the god's face is revealed (Audio/SFX/Hubris/GodArrives).")]
    [Range(0f, 1f)] public float ArrivalVolume = 0.5f;

    /// <summary>Names match the god keys (HubrisGods).</summary>
    public enum GodChoice { TheNeglectedGod, Zeus, Ares, Apollo, Poseidon, Aphrodite }

    /// <summary>On in runs for this build: InRuns, and a debug build (editor, development), the demo, or InReleaseBuilds.</summary>
    public bool OnInThisBuild => InRuns && (Debug.isDebugBuild || InReleaseBuilds || ActSettings.Get().IsDemo);

    static HubrisSettings loaded;

    /// <summary>The asset, or the defaults above if it's missing. Main thread only (Resources.Load).</summary>
    public static HubrisSettings Get()
    {
        if (loaded == null)
        {
            loaded = Resources.Load<HubrisSettings>(ResourcePath);
            if (loaded == null)
            {
                Debug.LogWarning("HubrisSettings: no asset at Resources/" + ResourcePath + "; using defaults");
                loaded = CreateInstance<HubrisSettings>();
            }
        }
        return loaded;
    }
}
