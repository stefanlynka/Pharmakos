using UnityEngine;

/// <summary>How far down a run goes. Saved in run saves and PlayerPrefs as numbers: don't renumber.</summary>
public enum Descent
{
    /// <summary>The whole road in one run: Descents off, a save from before them, or the test chamber.</summary>
    None = 0,
    /// <summary>Act 1.</summary>
    First = 1,
    /// <summary>Acts 1 and 2.</summary>
    Second = 2,
    /// <summary>Acts 1 and 2, the Styx, and the Throne.</summary>
    Third = 3,
}

/// <summary>
/// The three Descents (Docs/Design/StoryAndActs.md, section 8): which one this run is, what that leaves out, and which are
/// unlocked for good. Winning one ends the run and unlocks the next. ActSettings.Descents switches them on; a run already
/// under way keeps its own whatever the switch says.
/// </summary>
public static class Descents
{
    const string UnlockedKey = "DescentUnlocked"; // PlayerPrefs: the furthest one, as its number

    public static readonly Descent[] All = { Descent.First, Descent.Second, Descent.Third };

    public static bool On => ActSettings.Get().DescentsOn;

    /// <summary>A demo build (ActSettings.Demo): only the First Descent can be played.</summary>
    public static bool Demo => ActSettings.Get().Demo;

    // ------------------------------------------------------------------------------------------- the run ---

    public static Descent ThisRun { get; private set; }

    /// <summary>The Descent this run's victory unlocked, for the success screen; None if it was already open.</summary>
    public static Descent JustUnlocked { get; private set; }

    public static bool HasActTwo => ThisRun != Descent.First;

    /// <summary>
    /// Whether this run reaches the river. Without it nothing given in tribute is kept track of (StyxRunState) and the
    /// status screen has no Styx tab.
    /// </summary>
    public static bool HasStyx => ThisRun == Descent.None || ThisRun == Descent.Third;

    /// <summary>
    /// A new run is being set up, before the starting devotion: the boons offered depend on it. Without a choice it's the
    /// furthest Descent that's open.
    /// </summary>
    public static void Begin(Descent chosen)
    {
        JustUnlocked = Descent.None;
        if (!On) ThisRun = Descent.None;
        else ThisRun = chosen != Descent.None ? chosen : FurthestOpen();
    }

    /// <summary>A saved run (its own Descent), or the test chamber (None).</summary>
    public static void Resume(Descent saved)
    {
        JustUnlocked = Descent.None;
        ThisRun = saved;
    }

    /// <summary>Whether beating this boss wins the run.</summary>
    public static bool EndsWith(ProgressionHandler.DeckName boss)
    {
        switch (ThisRun)
        {
            case Descent.First: return ActBosses.ActOf(boss) == 1;
            case Descent.Second: return ActBosses.ActOf(boss) == 2;
            default: return boss == ProgressionHandler.DeckName.Throne;
        }
    }

    /// <summary>The run is won: the next Descent is open from now on.</summary>
    public static void NoteWin()
    {
        if (ThisRun == Descent.None || ThisRun == Descent.Third) return;
        Descent next = ThisRun + 1;
        if (Unlocked() >= next) return;
        SetUnlocked(next); // in the demo too: the full game finds it already earned
        if (IsOpen(next)) JustUnlocked = next;
    }

    // -------------------------------------------------------------------------------------- the unlocks ---

    /// <summary>Whether the player can choose it.</summary>
    public static bool IsOpen(Descent descent)
    {
        if (Demo) return descent == Descent.First;
#if UNITY_EDITOR
        if (ActSettings.Get().AllDescentsInEditor) return true;
#endif
        return descent <= Unlocked();
    }

    static Descent FurthestOpen()
    {
        Descent furthest = Descent.First;
        foreach (Descent descent in All)
            if (IsOpen(descent)) furthest = descent;
        return furthest;
    }

    static Descent Unlocked()
    {
        if (!PlayerPrefs.HasKey(UnlockedKey)) SetUnlocked(EarnedBefore());
        return (Descent)Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey), (int)Descent.First, (int)Descent.Third);
    }

    static void SetUnlocked(Descent furthest)
    {
        PlayerPrefs.SetInt(UnlockedKey, (int)furthest);
        PlayerPrefs.Save();
    }

    // Asked once, the first time the game runs with Descents: nobody loses a part of the road they've already walked.
    static Descent EarnedBefore()
    {
        if (EncounterRecord.HasMet(ProgressionHandler.DeckName.Throne) || BossBoons.AnyUnlockedInAct(2)) return Descent.Third;
        return BossBoons.AnyUnlockedInAct(1) ? Descent.Second : Descent.First;
    }

#if UNITY_EDITOR
    /// <summary>For trying the unlocks out: back to only the First Descent, on this machine.</summary>
    public static void Forget() => SetUnlocked(Descent.First);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Resume(Descent.None);
}
