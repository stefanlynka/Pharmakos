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

    [Header("Demo")]
    [Tooltip("Tick this for a demo build. Players only get the First Descent, with the old game's fights, bosses and events, plus Hubris. None of the content switched below is in it, whatever they say. The menu shows the other two Descents as coming in the full game, and winning ends on the demo's own words with a wishlist button. To playtest the demo without ticking this: Ctrl+Shift+D on the main menu, or Tools > Playtest.")]
    public bool Demo;
    [Tooltip("Poseidon and Aphrodite can answer a Hecatomb in the demo too. Off: only Zeus, Ares and Apollo do, and the other two wait for the full game.")]
    public bool DemoHasNewGods = false;
    [Tooltip("What the demo's wishlist button opens. steam://openurl/ opens the page inside Steam, where the player is signed in. This is the demo's own app number: put the full game's here, since that's the one players wishlist. Empty: no button.")]
    public string StorePage = "steam://openurl/https://store.steampowered.com/app/4820630/";

    [Header("Where each part is on")]
    [Tooltip("The ten new encounters (Argonauts, Calydon, Colchis, Gorgons, Aeaea; Asphodel, Tartarus, Furies, House of Sleep, Elysium), and their cards in rewards and the shop.")]
    public Where Encounters = Where.EditorAndDevBuilds;
    [Tooltip("The new act 1 bosses (the Serpent, Argus) join the Fates and the Gate, and the Throne gets its second fight (the Unseen).")]
    public Where Bosses = Where.EditorAndDevBuilds;
    [Tooltip("A second act as long as the first, ending in one act 2 boss, then the Styx, one last stop and the Throne. Needs Encounters and Bosses on too. Off: the map is the old one, and the five underworld encounters turn up on the late floors.")]
    public Where ActTwo = Where.EditorAndDevBuilds;
    [Tooltip("The ten new events about looking.")]
    public Where Events = Where.EditorAndDevBuilds;
    [Tooltip("The boss boons: every boss unlocks one, and the player brings one into a run. Needs Bosses on too. Off: only the Fates and the Gate unlock anything (Strings of Fate, Gates Beyond), and the player brings any of those.")]
    public Where Boons = Where.EditorAndDevBuilds;
    [Tooltip("The three Descents: a run is act 1, both acts, or the whole road to the Throne, and winning one unlocks the next for good. Needs Act Two on too. Off: every run is the whole road.")]
    public Where Descents = Where.EditorAndDevBuilds;

    [Header("Descents")]
    [Tooltip("In the editor, every Descent can be chosen, unlocked or not. Builds ignore this. Turn it off to see the locks; this asset's menu (top right) has Lock Descents And Boons Again.")]
    public bool AllDescentsInEditor = true;

    [Header("Boss boons")]
    [Tooltip("In the editor, every boon can be picked at the start of a run, unlocked or not. Builds ignore this.")]
    public bool AllBoonsInEditor = true;
    [Tooltip("The boss of the boon the player brings isn't on that run's map, so a run never leads to a boon it already has. The Road Not Taken always leaves its boons' bosses out.")]
    public bool BoonBossStaysAway = true;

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
    public bool BoonsOn => On(Boons) && BossesOn;
    public bool DescentsOn => IsDemo || (On(Descents) && ActTwoOn);
    public bool ShownInLibrary => EncountersOn || BossesOn;

    /// <summary>The demo is being played: a demo build, or the editor or a development build set to it (PlaytestMode).</summary>
    public bool IsDemo => Demo || PlaytestMode.Demo;
    /// <summary>Whether Poseidon and Aphrodite come down when Hubris is on.</summary>
    public bool NewGodsOn => !IsDemo || DemoHasNewGods;

    // The demo is the old game's content, so none of these parts is in it.
    bool On(Where where) => !IsDemo && (where == Where.Everywhere || (where == Where.EditorAndDevBuilds && Debug.isDebugBuild));

#if UNITY_EDITOR
    [ContextMenu("Lock Descents And Boons Again")]
    void ForgetUnlocks()
    {
        global::Descents.Forget();
        BossBoons.Forget();
        Debug.Log("ActSettings: only the First Descent is unlocked now, and no boss boons (on this machine).");
    }
#endif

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
