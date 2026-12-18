using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Which cards, rituals and trinkets the player has ever seen face-up, for the Library. Permanent (PlayerPrefs, like
/// <see cref="StyxUnlocks"/>), never part of the run save. Entries are class names, so renaming a class forgets it.
///
/// View code reports what it shows (<see cref="NoteCard"/>, <see cref="NoteRitual"/>, <see cref="NoteEffect"/>);
/// the Library wraps its own drawing in <see cref="Suppress"/> so browsing doesn't discover anything.
/// Main thread only (view code); nothing here runs during AI simulation.
/// </summary>
public static class LibraryRecord
{
    public enum Kind { Card, Ritual, Trinket }

    const string VersionKey = "Library.Version";
    const int Version = 1;
    static readonly string[] Keys = { "Library.Cards", "Library.Rituals", "Library.Trinkets" };

    static HashSet<string>[] seen;
    static int suppressDepth;
    static Dictionary<Type, string> trinketByEffect;
    static bool devRevealHidden;

    /// <summary>Raised when something is seen for the first time.</summary>
    public static event Action<Kind, string> Discovered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        seen = null;
        suppressDepth = 0;
        trinketByEffect = null;
        devRevealHidden = false;
        Discovered = null;
    }

    /// <summary>
    /// Editor only: everything counts as seen (Library entries and enemy pages) while
    /// <see cref="LibrarySettings.RevealAllInEditor"/> is on, unless <see cref="SetDevReveal"/> hid it for the session.
    /// Always false in builds. The saved record underneath is unaffected.
    /// </summary>
    public static bool DevRevealAll
    {
        get
        {
#if UNITY_EDITOR
            return !devRevealHidden && LibrarySettings.Instance.RevealAllInEditor;
#else
            return false;
#endif
        }
    }

    /// <summary>Dev: show (true) or hide (false) the editor's reveal-all for the rest of the session.</summary>
    public static void SetDevReveal(bool shown) => devRevealHidden = !shown;

    public static bool IsSeen(Kind kind, string className)
    {
        if (string.IsNullOrEmpty(className)) return false;
        if (DevRevealAll) return true;
        EnsureLoaded();
        return seen[(int)kind].Contains(className);
    }

    public static int SeenCount(Kind kind)
    {
        EnsureLoaded();
        return seen[(int)kind].Count;
    }

    public static void NoteCard(Card card)
    {
        if (card != null) Note(Kind.Card, card.GetType().Name);
    }

    public static void NoteRitual(Ritual ritual)
    {
        if (ritual != null) Note(Kind.Ritual, ritual.GetType().Name);
    }

    /// <summary>A player effect was shown (a trinket's ViewBuff). Effects that aren't a trinket's are ignored.</summary>
    public static void NoteEffect(StaticPlayerEffect effect)
    {
        if (effect == null || suppressDepth > 0) return;
        if (TrinketForEffect(effect.GetType(), out string trinket))
            Note(Kind.Trinket, trinket);
    }

    public static void Note(Kind kind, string className)
    {
        if (suppressDepth > 0 || string.IsNullOrEmpty(className)) return;
        EnsureLoaded();
        if (!seen[(int)kind].Add(className)) return;
        Save(kind);
        Discovered?.Invoke(kind, className);
    }

    /// <summary>While the returned scope is open, nothing shown counts as seen (the Library drawing itself).</summary>
    public static IDisposable Suppress()
    {
        suppressDepth++;
        return new SuppressScope();
    }

    sealed class SuppressScope : IDisposable
    {
        bool disposed;
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            suppressDepth = Mathf.Max(0, suppressDepth - 1);
        }
    }

    /// <summary>Dev: marks every catalogue entry seen (true) or forgets everything (false).</summary>
    public static void SetAll(bool revealed)
    {
        EnsureLoaded();
        for (int i = 0; i < seen.Length; i++)
        {
            seen[i].Clear();
            if (revealed)
                foreach (string name in LibraryCatalog.ClassNames((Kind)i))
                    seen[i].Add(name);
            Save((Kind)i);
        }
    }

    static void EnsureLoaded()
    {
        if (seen != null) return;
        seen = new HashSet<string>[Keys.Length];
        for (int i = 0; i < Keys.Length; i++)
        {
            seen[i] = new HashSet<string>();
            foreach (string name in PlayerPrefs.GetString(Keys[i], "").Split(','))
                if (name.Length > 0) seen[i].Add(name);
        }

        if (PlayerPrefs.GetInt(VersionKey, 0) < Version)
        {
            Backfill();
            PlayerPrefs.SetInt(VersionKey, Version);
            for (int i = 0; i < Keys.Length; i++) Save((Kind)i, flush: false);
            PlayerPrefs.Save();
        }
    }

    // First launch with the Library: count what the player has demonstrably seen already (the starting deck, and
    // everything in a run in progress), so returning players don't open an empty book.
    static void Backfill()
    {
        foreach (string name in new[] { "Peltast", "Sheep", "Ekdromos", "Hoplite", "Thureophoros", "Chariot", "Hippeis",
                     "Myrmidon", "PriceOfProfit", "Blessing", "ThrowStone", "Scry" })
            seen[(int)Kind.Card].Add(name);

        if (RunSave.TryLoad(out RunSaveData save) && save != null)
        {
            AddAll(Kind.Card, save.deck);
            AddAll(Kind.Card, save.styxCards);
            AddAll(Kind.Card, save.sacrificedFollowers);
            AddAll(Kind.Ritual, save.styxRituals);
            AddAll(Kind.Ritual, save.seenRituals);
            Add(Kind.Ritual, save.majorRitual);
            Add(Kind.Ritual, save.minorRitual);
            AddAll(Kind.Trinket, save.trinkets);
            AddAll(Kind.Trinket, save.styxTrinkets);
        }

        if (StyxUnlocks.StringsOfFateUnlocked) Add(Kind.Trinket, "StringsOfFateTrinket");
        if (StyxUnlocks.GatesBeyondUnlocked) Add(Kind.Trinket, "GatesBeyondTrinket");
    }

    static void AddAll(Kind kind, List<string> names)
    {
        if (names == null) return;
        foreach (string name in names) Add(kind, name);
    }

    static void Add(Kind kind, string name)
    {
        if (!string.IsNullOrEmpty(name)) seen[(int)kind].Add(name);
    }

    static void Save(Kind kind, bool flush = true)
    {
        PlayerPrefs.SetString(Keys[(int)kind], string.Join(",", seen[(int)kind]));
        if (flush) PlayerPrefs.Save();
    }

    static bool TrinketForEffect(Type effectType, out string trinketClass)
    {
        if (trinketByEffect == null)
        {
            trinketByEffect = new Dictionary<Type, string>();
            foreach (Trinket trinket in LibraryCatalog.CreateAll<Trinket>())
            {
                Type effect = trinket.MyEffect != null ? trinket.MyEffect.GetType() : null;
                if (effect != null && !trinketByEffect.ContainsKey(effect))
                    trinketByEffect[effect] = trinket.GetType().Name;
            }
        }
        return trinketByEffect.TryGetValue(effectType, out trinketClass);
    }
}
