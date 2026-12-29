using System.Collections.Generic;
using Pharmakos.Events;
using UnityEngine;
using DeckName = ProgressionHandler.DeckName;

/// <summary>
/// Which enemies the player has ever fought, for the compendium's Enemies chapter (a page appears once its enemy has
/// been met). Permanent, in PlayerPrefs like <see cref="LibraryRecord"/>; never the run save. Entries are DeckName
/// names. Noted when a combat loads its enemy (<see cref="Controller"/>); tutorial fights count as their presented
/// enemy.
/// </summary>
public static class EncounterRecord
{
    const string Key = "Library.Encounters";
    const string VersionKey = "Library.Encounters.Version";
    const int Version = 2; // 2: events
    const string EventPrefix = "Event:";

    static HashSet<string> seen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => seen = null;

    /// <summary>Every enemy the compendium can describe, in the order its pages appear.</summary>
    public static readonly DeckName[] Listed =
    {
        DeckName.Cyclops, DeckName.Bacchanalia, DeckName.Labyrinth, DeckName.Troy, DeckName.Hunt,
        DeckName.SeasideCliffs, DeckName.Caves, DeckName.Trials, DeckName.Delphi, DeckName.Archiereus,
        DeckName.Fates, DeckName.TheGate, DeckName.Throne,
        // The launch content push (Assets/Scripts/Acts). The Unseen has no fight of its own: BossPhases notes it as it rises.
        DeckName.Argonauts, DeckName.Calydon, DeckName.Colchis, DeckName.Gorgons, DeckName.Aeaea,
        DeckName.Asphodel, DeckName.Tartarus, DeckName.Furies, DeckName.HouseOfSleep, DeckName.Elysium,
        DeckName.Lethe, DeckName.Phlegethon, DeckName.Crossroads, DeckName.Garden, DeckName.HundredHanders,
        DeckName.Serpent, DeckName.Argus, DeckName.Judges, DeckName.Thanatos, DeckName.Eidolon, DeckName.Unseen,
    };

    public static bool IsSeen(string deckName)
    {
        if (string.IsNullOrEmpty(deckName) || !IsInThisGame(deckName)) return false;
        if (LibraryRecord.DevRevealAll) return true;
        EnsureLoaded();
        return seen.Contains(deckName);
    }

    // The launch content's enemies have no pages while they're switched off (ActSettings; the demo has none of them), and
    // the demo's road ends long before the Throne.
    static bool IsInThisGame(string deckName)
    {
        if (deckName.StartsWith(EventPrefix))
        {
            EventDefinition definition = Resources.Load<EventDefinition>("Content/Events/" + deckName.Substring(EventPrefix.Length));
            return definition != null && (!definition.LaunchContent || ActSettings.Get().EventsOn);
        }
        if (!System.Enum.TryParse(deckName, out DeckName deck)) return true;
        if (deck == DeckName.Throne) return !Descents.Demo;
        if (deck < DeckName.Argonauts) return true;
        ActSettings settings = ActSettings.Get();
        return ActBosses.ActOf(deck) != 0 || deck == DeckName.Unseen ? settings.BossesOn : settings.EncountersOn;
    }

    /// <summary>Whether the player has really fought it: the editor's reveal-everything setting doesn't count.</summary>
    public static bool HasMet(DeckName deck)
    {
        EnsureLoaded();
        return seen.Contains(deck.ToString());
    }

    /// <summary>False until the player's first fight ever, tutorial included (the dev reveal doesn't count).</summary>
    public static bool AnyFought
    {
        get
        {
            EnsureLoaded();
            return seen.Count > 0;
        }
    }

    public static void Note(DeckName deck)
    {
        if (deck == DeckName.TutorialCombat1) deck = DeckName.Cyclops;
        else if (deck == DeckName.TutorialCombat2) deck = DeckName.Bacchanalia;
        if (System.Array.IndexOf(Listed, deck) < 0) return;

        EnsureLoaded();
        if (seen.Add(deck.ToString())) Save();
    }

    /// <summary>An event was met: its page appears (EventHandler.BeginEvent).</summary>
    public static void NoteEvent(string eventName)
    {
        EnsureLoaded();
        if (seen.Add(EventPrefix + eventName)) Save();
    }

    /// <summary>Dev: every enemy and event met (true) or none (false).</summary>
    public static void SetAll(bool met)
    {
        EnsureLoaded();
        seen.Clear();
        if (met)
        {
            foreach (DeckName deck in Listed) seen.Add(deck.ToString());
            foreach (EventDefinition definition in Resources.LoadAll<EventDefinition>("Content/Events"))
                seen.Add(EventPrefix + definition.name);
        }
        Save();
    }

    static void EnsureLoaded()
    {
        if (seen != null) return;
        seen = new HashSet<string>();
        foreach (string name in PlayerPrefs.GetString(Key, "").Split(','))
            if (name.Length > 0) seen.Add(name);

        if (PlayerPrefs.GetInt(VersionKey, 0) < Version)
        {
            Backfill();
            PlayerPrefs.SetInt(VersionKey, Version);
            Save();
        }
    }

    // First launch with the chapter: what a returning player has certainly met already.
    static void Backfill()
    {
        if (StyxUnlocks.StringsOfFateUnlocked) seen.Add(DeckName.Fates.ToString());
        if (StyxUnlocks.GatesBeyondUnlocked) seen.Add(DeckName.TheGate.ToString());

        if (!RunSave.TryLoad(out RunSaveData save) || save == null) return;
        if (save.encounteredEvents != null)
            foreach (string eventName in save.encounteredEvents) seen.Add(EventPrefix + eventName);
        if (!string.IsNullOrEmpty(save.lastFoughtEnemy) && System.Enum.TryParse(save.lastFoughtEnemy, out DeckName last)
            && System.Array.IndexOf(Listed, last) >= 0)
            seen.Add(last.ToString());

        // Regular enemies leave the run's pool as they're fought (until it refills), so any missing from a run
        // that has fought at least once has been met.
        if (save.enemyPool != null && save.currentFightNumber > 0 && save.enemyPool.Count > 0)
        {
            DeckName[] regulars = { DeckName.Cyclops, DeckName.Bacchanalia, DeckName.Labyrinth, DeckName.Troy, DeckName.Hunt,
                DeckName.SeasideCliffs, DeckName.Caves, DeckName.Trials, DeckName.Delphi };
            foreach (DeckName deck in regulars)
                if (!save.enemyPool.Contains(deck.ToString())) seen.Add(deck.ToString());
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(Key, string.Join(",", seen));
        PlayerPrefs.Save();
    }
}
