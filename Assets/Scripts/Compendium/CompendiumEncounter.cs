using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DeckName = ProgressionHandler.DeckName;

/// <summary>
/// What an enemy's compendium page lists, read from its <see cref="PlayerDetails"/> in ProgressionHandler so the page
/// follows balance changes: portrait, rituals, starting trinkets, Twist of Fate gifts and interval, and its deck (one
/// entry per card). Enemies change by pool (how deep in the descent they're met); an item missing from the first pool
/// is marked as appearing later.
/// </summary>
public static class CompendiumEncounter
{
    public class Entry<T>
    {
        public T Item;
        public bool LaterOnly;
    }

    public class Info
    {
        public Sprite Portrait;
        public readonly List<Entry<Ritual>> Rituals = new List<Entry<Ritual>>();
        public readonly List<Entry<Trinket>> StartingTrinkets = new List<Entry<Trinket>>();
        public readonly List<Entry<Trinket>> TwistGifts = new List<Entry<Trinket>>();
        public readonly List<Entry<Card>> Deck = new List<Entry<Card>>();
        /// <summary>Turns between Twist of Fate, by pool (only pools that have one).</summary>
        public readonly SortedDictionary<int, int> TwistIntervals = new SortedDictionary<int, int>();
    }

    static ProgressionHandler definitions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => definitions = null;

    public static bool TryGet(string deckName, out Info info)
    {
        info = null;
        if (!System.Enum.TryParse(deckName, out DeckName deck)) return false;
        ProgressionHandler handler = Definitions();
        if (handler == null || !handler.DetailsByDeckName.TryGetValue(deck, out PlayerDetails details)) return false;

        info = new Info { Portrait = Resources.Load<Sprite>("Images/Portraits/" + details.PortraitName) };
        // The Fates and Archiereus are dressed at the start of their fight (your own deck; random devotion rituals),
        // so their pages describe them in prose instead.
        bool dynamic = deck == DeckName.Fates || deck == DeckName.Archiereus;
        if (!dynamic)
        {
            Collect(details.MajorRituals, r => new[] { r }, info.Rituals, r => r.GetType());
            Collect(details.MinorRituals, r => new[] { r }, info.Rituals, r => r.GetType());
            Collect(details.Trinkets, l => l, info.StartingTrinkets, t => t.GetType());
        }
        if (deck != DeckName.Fates)
        {
            Collect(details.TwistOfFateBuffs, l => l, info.TwistGifts, t => t.GetType());
            Collect(details.DeckBlueprint, l => l, info.Deck, c => c.GetType());
            if (details.TwistOfFateIntervals != null && details.TwistOfFateBuffs != null)
                foreach (var kv in details.TwistOfFateIntervals)
                    if (details.TwistOfFateBuffs.TryGetValue(kv.Key, out List<Trinket> gifts) && gifts != null && gifts.Count > 0)
                        info.TwistIntervals[kv.Key] = kv.Value;
        }

        info.Deck.Sort((a, b) =>
        {
            int cost = LibraryCatalog.Cost(a.Item).CompareTo(LibraryCatalog.Cost(b.Item));
            if (cost != 0) return cost;
            bool af = a.Item is Follower, bf = b.Item is Follower;
            if (af != bf) return af ? -1 : 1;
            return string.CompareOrdinal(a.Item.GetName(), b.Item.GetName());
        });
        return true;
    }

    // Unique items across pools, in first-seen order; LaterOnly when absent from the earliest pool.
    static void Collect<TValue, TItem>(Dictionary<int, TValue> byPool, System.Func<TValue, IEnumerable<TItem>> items,
        List<Entry<TItem>> into, System.Func<TItem, System.Type> key) where TItem : class
    {
        if (byPool == null || byPool.Count == 0) return;
        int first = byPool.Keys.Min();
        foreach (int pool in byPool.Keys.OrderBy(k => k))
        {
            TValue value = byPool[pool];
            if (value == null) continue;
            foreach (TItem item in items(value))
            {
                if (item == null) continue;
                Entry<TItem> existing = into.FirstOrDefault(e => key(e.Item) == key(item));
                if (existing == null)
                    into.Add(new Entry<TItem> { Item = item, LaterOnly = pool != first });
            }
        }
    }

    // The game's own definitions when a run has made them; otherwise a private copy, built without touching the
    // run's random numbers (ProgressionHandler rolls starting devotions on construction).
    static ProgressionHandler Definitions()
    {
        Controller controller = Controller.Instance;
        if (controller != null && controller.ProgressionHandler != null) return controller.ProgressionHandler;
        if (definitions != null) return definitions;
        if (controller == null) return null;

        CustomRandom meta = controller.MetaRNG;
        controller.MetaRNG = new CustomRandom(1);
        try
        {
            definitions = new ProgressionHandler();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Compendium: couldn't read enemy definitions: " + e.Message);
        }
        finally
        {
            controller.MetaRNG = meta;
        }
        return definitions;
    }
}
