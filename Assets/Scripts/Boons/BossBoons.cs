using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The boss boons (Docs/Design/StoryAndActs.md, section 7): which boss gives which, what's unlocked for good, and what the
/// run is carrying. ActSettings.Boons switches them on; off, only Strings of Fate and Gates Beyond exist and the player
/// brings any of them, as before. A carried boon works whatever the switch says, so saves survive a change of build.
/// </summary>
public static class BossBoons
{
    public sealed class Boon
    {
        public readonly ProgressionHandler.DeckName Boss;
        /// <summary>The boss's node on the map.</summary>
        public readonly EncounterType Node;
        readonly Func<Trinket> make;
        readonly Type type;
        readonly string key;

        public Boon(ProgressionHandler.DeckName boss, EncounterType node, string key, Func<Trinket> make)
        {
            Boss = boss;
            Node = node;
            this.key = key;
            this.make = make;
            type = make().GetType();
        }

        public Trinket Make() => make();

        public bool Gives(Trinket trinket) => trinket != null && trinket.GetType() == type;

        /// <summary>Its boss has been beaten, in any run (PlayerPrefs).</summary>
        public bool Unlocked => PlayerPrefs.GetInt(key, 0) == 1;

        public void SetUnlocked(bool unlocked)
        {
            if (unlocked) PlayerPrefs.SetInt(key, 1);
            else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        public bool IsCarried => CarriedTrinkets().Exists(Gives);

        /// <summary>Whether it would do anything in this run: Two Faces needs the gods, What You Leave Behind the river.</summary>
        public bool Usable =>
            (type != typeof(TwoFacesTrinket) || HubrisSettings.Get().OnInThisBuild)
            && (type != typeof(WhatYouLeaveBehindTrinket) || Descents.HasStyx);
    }

    // In the order they're laid out. The first two are the old Styx trinkets, with StyxUnlocks's keys.
    static readonly Boon[] all =
    {
        new Boon(ProgressionHandler.DeckName.Fates, EncounterType.BossFate, StyxUnlocks.StringsOfFateKey, () => new StringsOfFateTrinket()),
        new Boon(ProgressionHandler.DeckName.TheGate, EncounterType.BossGate, StyxUnlocks.GatesBeyondKey, () => new GatesBeyondTrinket()),
        new Boon(ProgressionHandler.DeckName.Serpent, EncounterType.BossSerpent, "BoonUnlock_WhatTheSerpentSaw", () => new WhatTheSerpentSawTrinket()),
        new Boon(ProgressionHandler.DeckName.Argus, EncounterType.BossArgus, "BoonUnlock_TheWatchman", () => new TheWatchmanTrinket()),
        new Boon(ProgressionHandler.DeckName.Judges, EncounterType.BossJudges, "BoonUnlock_ThreeJudgments", () => new ThreeJudgmentsTrinket()),
        new Boon(ProgressionHandler.DeckName.Eidolon, EncounterType.BossEidolon, "BoonUnlock_TwoFaces", () => new TwoFacesTrinket()),
        new Boon(ProgressionHandler.DeckName.Thanatos, EncounterType.BossThanatos, "BoonUnlock_WhatYouLeaveBehind", () => new WhatYouLeaveBehindTrinket()),
        new Boon(ProgressionHandler.DeckName.Throne, EncounterType.BossThrone, "BoonUnlock_TheRoadNotTaken", () => new TheRoadNotTakenTrinket()),
    };
    const int WithoutTheSwitch = 2;
    const int DrawnForTheRoad = 2;

    public static bool On => ActSettings.Get().BoonsOn;

    /// <summary>Every boon this build can unlock.</summary>
    public static List<Boon> Obtainable() => new List<Boon>(all).GetRange(0, On ? all.Length : WithoutTheSwitch);

    /// <summary>What the altar offers at the start of a run.</summary>
    public static List<Trinket> Offered()
    {
        bool everything = false;
#if UNITY_EDITOR
        everything = On && ActSettings.Get().AllBoonsInEditor;
#endif
        var offered = new List<Trinket>();
        foreach (Boon boon in Obtainable())
            if ((boon.Unlocked || everything) && boon.Usable)
                offered.Add(boon.Make());
        return offered;
    }

    /// <summary>A boss was beaten: unlocks its boon for good, and returns it the first time (null otherwise).</summary>
    public static Trinket UnlockFor(ProgressionHandler.DeckName boss)
    {
        Boon boon = Obtainable().Find(b => b.Boss == boss);
        if (boon == null || boon.Unlocked) return null;
        boon.SetUnlocked(true);
        return boon.Make();
    }

    public static bool AnyUnlockedInAct(int act) => Array.Exists(all, boon => boon.Unlocked && ActBosses.ActOf(boon.Boss) == act);

#if UNITY_EDITOR
    /// <summary>For trying the unlocks out: no boon is unlocked, on this machine.</summary>
    public static void Forget()
    {
        foreach (Boon boon in all) boon.SetUnlocked(false);
    }
#endif

    // ------------------------------------------------------------------------------------------- the run ---

    static List<Trinket> CarriedTrinkets()
    {
        PlayerDetails details = Controller.Instance != null ? Controller.Instance.HumanPlayerDetails : null;
        return details?.Trinkets != null && details.Trinkets.TryGetValue(0, out List<Trinket> trinkets) && trinkets != null
            ? trinkets
            : new List<Trinket>();
    }

    /// <summary>Whether the player is carrying this boon.</summary>
    public static bool Carrying<T>() where T : Trinket, IBoonContent => CarriedTrinkets().Exists(trinket => trinket is T);

    /// <summary>Boons, favours, blessings and anathemas: what a boss or a god gave.</summary>
    public static bool IsGift(Trinket trinket)
    {
        if (trinket == null) return false;
        if (trinket is IHubrisTrinket hubris) return hubris.Kind != DraftTrinketKind.Trinket;
        return Array.Exists(all, boon => boon.Gives(trinket));
    }

    /// <summary>Whether the river leaves this with the player (Controller.ApplyStyxExchange, StyxHandler).</summary>
    public static bool CrossesStyx(Trinket trinket) =>
        trinket is IBoonContent || trinket.GivenByBoss || (On && IsGift(trinket));

    /// <summary>The Road Not Taken's two boons: any two others that do something in this run, unlocked or not.</summary>
    public static List<Trinket> DrawForTheRoad(CustomRandom rng)
    {
        var pool = new List<Boon>();
        foreach (Boon boon in all)
            if (boon.Usable && boon.Boss != ProgressionHandler.DeckName.Throne) pool.Add(boon);

        var drawn = new List<Trinket>();
        while (drawn.Count < DrawnForTheRoad && pool.Count > 0)
        {
            int index = rng.Next(0, pool.Count);
            drawn.Add(pool[index].Make());
            pool.RemoveAt(index);
        }
        return drawn;
    }

    /// <summary>
    /// The boon a beaten boss gives for the rest of the run: an act boss's, in a Descent that goes on past it (act 1's in the
    /// Second and Third, act 2's in the Third). Null if it gives none, or the player already carries it.
    /// </summary>
    public static Trinket GivenBy(ProgressionHandler.DeckName boss)
    {
        int act = ActBosses.ActOf(boss);
        if (!On || act == 0 || (int)Descents.ThisRun <= act) return null; // the Descent's number is the act it ends with, or the Throne's
        Boon boon = Array.Find(all, b => b.Boss == boss);
        return boon != null && boon.Usable && !boon.IsCarried ? boon.Make() : null;
    }

    /// <summary>Act 2's boss also gives a pick of trinkets, after its boon, when the run goes on past it (the Third Descent). The Styx
    /// is the very next stop, so the one picked crosses with the player (Trinket.GivenByBoss).</summary>
    public static bool GivesTrinketPick(ProgressionHandler.DeckName boss) =>
        ActBosses.ActOf(boss) == 2 && Descents.ThisRun == Descent.Third;

    /// <summary>
    /// The bosses a new map leaves out: those whose boons the run starts with. The Road Not Taken always does this;
    /// for a boon the player brought, ActSettings.BoonBossStaysAway decides. Act 1 keeps at least two of its four bosses
    /// and act 2 at least one of its three, which is what the map needs.
    /// </summary>
    public static HashSet<EncounterType> BossesLeftOut()
    {
        var left = new HashSet<EncounterType>();
        if (!On || (!Carrying<TheRoadNotTakenTrinket>() && !ActSettings.Get().BoonBossStaysAway)) return left;
        foreach (Boon boon in all)
            if (boon.IsCarried) left.Add(boon.Node);
        return left;
    }

    /// <summary>The bosses whose boon is still to be won.</summary>
    public static List<EncounterType> BossesStillLocked() =>
        Obtainable().FindAll(boon => !boon.Unlocked).ConvertAll(boon => boon.Node);

    // ------------------------------------------------------------------------------- What You Leave Behind ---

    static readonly List<Trinket> devotionsNotTaken = new List<Trinket>();

    /// <summary>The starting devotions the player turned down. Kept until the run starts, since that empties the Styx.</summary>
    public static void NoteDevotionsNotTaken(IEnumerable<Trinket> trinkets)
    {
        devotionsNotTaken.Clear();
        devotionsNotTaken.AddRange(trinkets);
    }

    /// <summary>Controller.StartGame, once the Styx is empty.</summary>
    public static void OnRunStart(bool testChamber)
    {
        if (!testChamber) LeaveBehind(devotionsNotTaken);
        devotionsNotTaken.Clear();
    }

    /// <summary>
    /// Trinkets offered and not taken (starting devotions, the shop, the Archiereus, act 2's boss): with What You Leave Behind they wait
    /// at the Styx. A trinket you can only have one of waits once. Gods' gifts don't count.
    /// </summary>
    public static void LeaveBehind(IEnumerable<Trinket> trinkets)
    {
        Controller controller = Controller.Instance;
        if (controller == null || controller.IsTutorialRun || !Carrying<WhatYouLeaveBehindTrinket>()) return;
        StyxRunState styx = controller.StyxRunState;
        if (styx.HasCrossed) return;

        foreach (Trinket trinket in trinkets)
        {
            if (trinket == null) continue;
            if (!trinket.RepeatTrinket && styx.RemovedTrinkets.Exists(waiting => waiting.GetType() == trinket.GetType())) continue;
            styx.RecordRemovedTrinket(trinket.MakeBaseCopy());
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => devotionsNotTaken.Clear();
}
