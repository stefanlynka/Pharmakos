using System;
using System.Collections.Generic;
using Pharmakos.Events;

/// <summary>
/// The Watchman, Argus's boon: the fight or event on a hex the player can go to next is decided when the map is shown
/// instead of on arrival, kept on the hex (OverworldMapNode.Waiting, saved with the map) and named over it
/// (WatchmanLabels). The draw has its own seed per hex, so looking from inside a fight and after it shows the same
/// thing, and MetaRNG's order is the same with the boon as without.
/// </summary>
public static class Watchman
{
    /// <summary>Decides what waits on each of these hexes, unless it's decided already. Neighbours get different things.</summary>
    public static void Foresee(List<OverworldMapNode> ahead)
    {
        if (ahead.Count == 0) return;
        ahead.Sort((a, b) => a.Q.CompareTo(b.Q));

        var seen = new HashSet<string>();
        foreach (OverworldMapNode node in ahead)
        {
            if (!IsStillThere(node)) node.Waiting = null;
            if (node.Waiting != null) seen.Add(node.Waiting);
        }

        foreach (OverworldMapNode node in ahead)
        {
            if (node.Waiting != null) continue;
            var rng = new CustomRandom(Seed(node));
            if (node.EncounterType == EncounterType.Combat)
                node.Waiting = Controller.Instance.ProgressionHandler.ForeseeEnemy(node.R, rng, seen);
            else if (node.EncounterType == EncounterType.Event)
                node.Waiting = Events != null ? Events.ForeseeEvent(rng, seen) : null;
            if (node.Waiting != null) seen.Add(node.Waiting);
        }
    }

    /// <summary>The name to show over a hex: its fight, boss or event. Null for stops with nothing to foresee.</summary>
    public static string NameOf(OverworldMapNode node)
    {
        ProgressionHandler progression = Controller.Instance.ProgressionHandler;
        if (ProgressionHandler.TryGetBossDeckName(node.EncounterType, out ProgressionHandler.DeckName boss))
            return progression.GetFightDisplayName(boss);
        if (node.Waiting == null) return null;
        if (node.EncounterType == EncounterType.Combat && Enum.TryParse(node.Waiting, out ProgressionHandler.DeckName enemy))
            return progression.GetFightDisplayName(enemy);
        EventDefinition waiting = node.EncounterType == EncounterType.Event && Events != null ? Events.FindWaiting(node.Waiting) : null;
        return waiting != null ? waiting.Title : null;
    }

    /// <summary>What to say about a hex when the pointer is on it: an enemy's paragraph from the Compendium, an event's choices.</summary>
    public static string Describe(OverworldMapNode node)
    {
        if (node.EncounterType == EncounterType.Event)
        {
            EventDefinition waiting = Events != null ? Events.FindWaiting(node.Waiting) : null;
            if (waiting == null) return "";
            var gifts = new List<string>();
            foreach (EventOptionData option in waiting.Options) gifts.Add(EventOutcomePreview.Describe(option.Outcome));
            return string.Join("\n<i>or</i>\n", gifts);
        }

        CompendiumPage page = EnemyPage(node);
        if (page == null) return "";
        foreach (CompendiumBlock block in page.Blocks)
            if (block.Type == CompendiumBlockType.Encounter && !string.IsNullOrEmpty(block.Caption)) return block.Caption;
        return "";
    }

    /// <summary>The Compendium page about what waits there, if the player has unlocked it by meeting it before.</summary>
    public static string PageOf(OverworldMapNode node)
    {
        CompendiumPage page = node.EncounterType == EncounterType.Event ? PageAbout("Event:" + node.Waiting) : EnemyPage(node);
        return page != null && page.IsVisible ? page.Id : null;
    }

    static CompendiumPage EnemyPage(OverworldMapNode node) =>
        PageAbout(ProgressionHandler.TryGetBossDeckName(node.EncounterType, out ProgressionHandler.DeckName boss) ? boss.ToString() : node.Waiting);

    static CompendiumPage PageAbout(string encounter)
    {
        CompendiumBook book = CompendiumBook.Instance;
        if (book == null || string.IsNullOrEmpty(encounter)) return null;
        foreach (CompendiumChapter chapter in book.Chapters)
        {
            CompendiumPage page = chapter != null ? chapter.Pages.Find(p => p.RequiresEncounter == encounter) : null;
            if (page != null) return page;
        }
        return null;
    }

    static bool IsStillThere(OverworldMapNode node)
    {
        if (node.Waiting == null) return true;
        if (node.EncounterType == EncounterType.Combat) return Controller.Instance.ProgressionHandler.IsStillWaiting(node.Waiting);
        return node.EncounterType == EncounterType.Event && Events != null && Events.FindWaiting(node.Waiting) != null;
    }

    static EventHandler Events
    {
        get
        {
            Controller controller = Controller.Instance;
            if (controller.EventHandler == null)
                controller.EventHandler = UnityEngine.Object.FindObjectOfType<EventHandler>(true);
            return controller.EventHandler;
        }
    }

    // CustomRandom's first draw follows its seed's low bits closely, so the hex has to be mixed in properly.
    static int Seed(OverworldMapNode node)
    {
        unchecked
        {
            uint h = (uint)Controller.Instance.RunSeed;
            h = (h ^ (uint)node.Q) * 0x85EBCA6B;
            h = (h ^ (h >> 13) ^ (uint)node.R) * 0xC2B2AE35;
            h ^= h >> 16;
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
