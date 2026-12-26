using UnityEngine;

/// <summary>
/// A card or trinket of the launch content push. The Library leaves these out of a build where neither the encounters nor
/// the bosses are on (ActSettings); the Hecatomb gods' own cards among them follow Hubris instead (IHubrisContent).
/// </summary>
public interface IActContent { }

/// <summary>
/// Where the launch content push (Docs/Design/StoryAndActs.md) is switched on: Resources/Content/ActSettings. Each part
/// has its own switch, so the developer can ship one without the others. Read when a run starts or continues.
/// </summary>
[CreateAssetMenu(fileName = "ActSettings", menuName = "Hecatomb/Act Settings")]
public class ActSettings : ScriptableObject
{
    const string ResourcePath = "Content/ActSettings";

    public enum Where
    {
        Nowhere,
        EditorAndDevBuilds,
        /// <summary>Release builds too: what Steam players get.</summary>
        Everywhere,
    }

    [Header("Where each part is on")]
    [Tooltip("The ten new encounters (Argonauts, Calydon, Colchis, Gorgons, Aeaea; Asphodel, Tartarus, Furies, House of Sleep, Elysium), and their cards in rewards and the shop.")]
    public Where Encounters = Where.EditorAndDevBuilds;
    [Tooltip("The new act 1 bosses (the Serpent, Argus) join the Fates and the Gate, and the Throne gets its second fight (the Unseen).")]
    public Where Bosses = Where.EditorAndDevBuilds;
    [Tooltip("A second act as long as the first, ending in one act 2 boss, then the Styx, one last stop and the Throne. Needs Encounters and Bosses on too. Off: the map is the old one, and the five underworld encounters turn up on the late floors.")]
    public Where ActTwo = Where.EditorAndDevBuilds;
    [Tooltip("The ten new events about looking.")]
    public Where Events = Where.EditorAndDevBuilds;

    [Header("Without act two")]
    [Tooltip("The first floor the underworld encounters can turn up on when there's no act two.")]
    [Min(1)] public int UnderworldFromFloor = 7;

    [Header("Bosses")]
    [Tooltip("Health of the new act 1 bosses (the Serpent, Argus). The Fates and the Gate have 40.")]
    [Min(1)] public int ActOneBossHealth = 40;
    [Tooltip("Health of the act 2 bosses (the Judges, Thanatos, the Eidolon).")]
    [Min(1)] public int ActTwoBossHealth = 55;
    [Tooltip("Health of the Unseen, who stands up when the Throne falls.")]
    [Min(1)] public int UnseenHealth = 30;

    public bool EncountersOn => On(Encounters);
    public bool BossesOn => On(Bosses);
    public bool ActTwoOn => On(ActTwo) && EncountersOn && BossesOn;
    public bool EventsOn => On(Events);
    public bool ShownInLibrary => EncountersOn || BossesOn;

    static bool On(Where where) => where == Where.Everywhere || (where == Where.EditorAndDevBuilds && Debug.isDebugBuild);

    static ActSettings loaded;

    /// <summary>The asset, or the defaults above if it's missing. Main thread only (Resources.Load).</summary>
    public static ActSettings Get()
    {
        if (loaded == null)
        {
            loaded = Resources.Load<ActSettings>(ResourcePath);
            if (loaded == null)
            {
                Debug.LogWarning("ActSettings: no asset at Resources/" + ResourcePath + "; using defaults");
                loaded = CreateInstance<ActSettings>();
            }
        }
        return loaded;
    }
}
