using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Everything the Library can list: one fresh instance of every concrete card, ritual and trinket class (minus the
/// exclusions in <see cref="LibrarySettings"/>), sorted the way the Library shows them. Built once and cached; the
/// instances are display templates only, never put into play.
/// </summary>
public static class LibraryCatalog
{
    static List<Card> cards;
    static List<Ritual> rituals;
    static List<Trinket> trinkets;
    static HashSet<string> collectibleCards;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cards = null;
        rituals = null;
        trinkets = null;
        collectibleCards = null;
    }

    /// <summary>
    /// Whether a player can add this card to their deck from a won fight or the shop: every non-boss enemy's card
    /// rewards (what the card reward screen offers; the Archiereus fight leads to trinkets instead) and the shop's pool.
    /// Starting decks, starter bundles, events and tokens don't count, and Hubris content never does. The Library's
    /// "Yours" side.
    /// </summary>
    public static bool IsCollectible(Card card) =>
        card != null && !(card is IHubrisContent) && CollectibleCards().Contains(card.GetType().Name);

    static HashSet<string> CollectibleCards()
    {
        if (collectibleCards != null) return collectibleCards;
        ProgressionHandler definitions = CompendiumEncounter.Definitions();
        if (definitions == null) return new HashSet<string>(); // no Controller yet: build it next time

        var names = new HashSet<string>();
        foreach (KeyValuePair<ProgressionHandler.DeckName, PlayerDetails> pair in definitions.DetailsByDeckName)
        {
            PlayerDetails details = pair.Value;
            if (details == null || details.IsBoss || details.Rewards == null) continue;
            if (pair.Key == ProgressionHandler.DeckName.Archiereus) continue;
            foreach (Card card in details.Rewards)
                if (card != null) names.Add(card.GetType().Name);
        }
        foreach (Card card in definitions.GetShopCardPool())
            if (card != null) names.Add(card.GetType().Name);
        return collectibleCards = names;
    }

    public static IReadOnlyList<Card> Cards => cards ??= Build<Card>(LibraryRecord.Kind.Card, CompareCards);
    public static IReadOnlyList<Ritual> Rituals => rituals ??= Build<Ritual>(LibraryRecord.Kind.Ritual, CompareRituals);
    public static IReadOnlyList<Trinket> Trinkets => trinkets ??= Build<Trinket>(LibraryRecord.Kind.Trinket, CompareTrinkets);

    public static IEnumerable<string> ClassNames(LibraryRecord.Kind kind)
    {
        switch (kind)
        {
            case LibraryRecord.Kind.Card: return Cards.Select(c => c.GetType().Name);
            case LibraryRecord.Kind.Ritual: return Rituals.Select(r => r.GetType().Name);
            default: return Trinkets.Select(t => t.GetType().Name);
        }
    }

    public static int Count(LibraryRecord.Kind kind)
    {
        switch (kind)
        {
            case LibraryRecord.Kind.Card: return Cards.Count;
            case LibraryRecord.Kind.Ritual: return Rituals.Count;
            default: return Trinkets.Count;
        }
    }

    public static int SeenCount(LibraryRecord.Kind kind) => ClassNames(kind).Count(n => LibraryRecord.IsSeen(kind, n));

    /// <summary>One instance of every concrete subclass of <typeparamref name="T"/> with a parameterless constructor.</summary>
    public static List<T> CreateAll<T>() where T : class
    {
        var result = new List<T>();
        foreach (Type type in typeof(T).Assembly.GetTypes())
        {
            if (type.IsAbstract || type.ContainsGenericParameters || !typeof(T).IsAssignableFrom(type)) continue;
            if (type == typeof(Follower) || type == typeof(Spell)) continue;
            if (type.GetConstructor(Type.EmptyTypes) == null) continue;
            try
            {
                result.Add((T)Activator.CreateInstance(type));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Library: couldn't create " + type.Name + ": " + e.Message);
            }
        }
        return result;
    }

    static List<T> Build<T>(LibraryRecord.Kind kind, Comparison<T> order) where T : class
    {
        LibrarySettings settings = LibrarySettings.Instance;
        bool hubris = HubrisContent.ShownInThisBuild;
        List<T> all = CreateAll<T>()
            .Where(x => !settings.IsExcluded(kind, x.GetType().Name) && (hubris || !(x is IHubrisContent)))
            .ToList();
        all.Sort(order);
        return all;
    }

    // Cost, then followers before spells, then name (as the deck viewers sort).
    static int CompareCards(Card a, Card b)
    {
        int cost = Cost(a).CompareTo(Cost(b));
        if (cost != 0) return cost;
        bool aFollower = a is Follower, bFollower = b is Follower;
        if (aFollower != bFollower) return aFollower ? -1 : 1;
        return string.CompareOrdinal(a.GetName(), b.GetName());
    }

    public static int Cost(Card card) =>
        card.Costs != null && card.Costs.TryGetValue(OfferingType.Gold, out int gold) ? gold : 0;

    // By god, Major before Minor.
    static int CompareRituals(Ritual a, Ritual b)
    {
        int god = string.CompareOrdinal(a.God, b.God);
        if (god != 0) return god;
        return IsMajor(b).CompareTo(IsMajor(a));
    }

    public static bool IsMajor(Ritual ritual) => ritual.GetType().Name.EndsWith("Major");

    // The player's trinkets first, then Hubris's favours, blessings and anathemas (each in design-page order), then the
    // enemies'; otherwise by name.
    static int CompareTrinkets(Trinket a, Trinket b)
    {
        int group = TrinketGroup(a).CompareTo(TrinketGroup(b));
        if (group != 0) return group;
        if (a is DraftTrinket draftA && b is DraftTrinket draftB && draftA.Kind != DraftTrinketKind.Trinket)
            return string.CompareOrdinal(draftA.SortKey, draftB.SortKey);
        return string.CompareOrdinal(a.Name, b.Name);
    }

    static int TrinketGroup(Trinket trinket)
    {
        if (LibrarySettings.Instance.IsEnemy(LibraryRecord.Kind.Trinket, trinket.GetType().Name)) return 4;
        if (trinket is DraftTrinket draft)
        {
            switch (draft.Kind)
            {
                case DraftTrinketKind.Favour: return 1;
                case DraftTrinketKind.Blessing: return 2;
                case DraftTrinketKind.Anathema: return 3;
            }
        }
        return 0;
    }
}
