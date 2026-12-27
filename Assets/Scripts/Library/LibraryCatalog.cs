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
    static HashSet<string> collectibleTrinkets;

    /// <summary>Builds the lists again when they're next asked for (the content switches changed).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget()
    {
        cards = null;
        rituals = null;
        trinkets = null;
        collectibleCards = null;
        collectibleTrinkets = null;
    }

    /// <summary>
    /// Whether a run can put this card in the player's deck: the starting deck, the starting devotion bundles, a won
    /// fight's card reward (every non-boss enemy's rewards; the Archiereus fight leads to trinkets instead) or the
    /// shop's pool. Event cards and tokens don't count. Of the Hubris content, only the draft cards
    /// (<see cref="IDraftContent"/>, the design pass's planned player cards) count, minus the tokens and companions
    /// listed in <see cref="LibrarySettings.TokenCards"/>; built Hubris cards are the gods'. The Library's "Yours" side.
    /// </summary>
    public static bool IsCollectible(Card card)
    {
        if (card == null) return false;
        if (card is IDraftContent) return !LibrarySettings.Instance.IsToken(card.GetType().Name);
        // Built Hubris cards count once a Hubris run can offer them (HubrisPools); tokens and a god's own cards don't.
        if (card is IHubrisContent) return HubrisPools.CanOffer(card.GetType());
        return CollectibleCards().Contains(card.GetType().Name);
    }

    /// <summary>
    /// Whether the player can own this trinket: the pool that trinket rewards, the shop and the starting bundles draw
    /// from, and the trinkets the Styx unlocks (taken at the start of a run). Event-only trinkets don't count, and
    /// Hubris content never does. The Library's "Yours" side.
    /// </summary>
    public static bool IsCollectible(Trinket trinket) =>
        trinket != null && !(trinket is IHubrisContent) && CollectibleTrinkets().Contains(trinket.GetType().Name);

    static HashSet<string> CollectibleCards()
    {
        if (collectibleCards != null) return collectibleCards;
        ProgressionHandler definitions = CompendiumEncounter.Definitions();
        if (definitions == null) return new HashSet<string>(); // no Controller yet: build it next time

        var names = new HashSet<string>();
        foreach (KeyValuePair<ProgressionHandler.DeckName, PlayerDetails> pair in definitions.DetailsByDeckName)
        {
            PlayerDetails details = pair.Value;
            if (details == null) continue;
            if (pair.Key == ProgressionHandler.DeckName.PlayerStarterDeck)
            {
                foreach (List<Card> deck in details.DeckBlueprint.Values)
                    AddNames(names, deck);
                continue;
            }
            if (details.IsBoss || pair.Key == ProgressionHandler.DeckName.Archiereus) continue;
            if (!details.IsFightableEnemy && pair.Key >= ProgressionHandler.DeckName.Argonauts) continue; // off in this build (ActSettings)
            AddNames(names, details.Rewards);
        }
        foreach (StarterBundle bundle in definitions.AllStarterBundles)
            if (bundle != null) AddNames(names, bundle.Cards);
        AddNames(names, definitions.GetShopCardPool());
        return collectibleCards = names;
    }

    static HashSet<string> CollectibleTrinkets()
    {
        if (collectibleTrinkets != null) return collectibleTrinkets;
        ProgressionHandler definitions = CompendiumEncounter.Definitions();
        if (definitions == null) return new HashSet<string>(); // no Controller yet: build it next time

        var names = new HashSet<string>();
        AddNames(names, definitions.FullTrinketPool());
        AddNames(names, BossBoons.Obtainable().ConvertAll(boon => boon.Make()));
        return collectibleTrinkets = names;
    }

    static void AddNames<T>(HashSet<string> names, IEnumerable<T> items) where T : class
    {
        if (items == null) return;
        foreach (T item in items)
            if (item != null) names.Add(item.GetType().Name);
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
        bool newGods = hubris && ActSettings.Get().NewGodsOn; // Poseidon's and Aphrodite's cards are both kinds
        bool acts = ActSettings.Get().ShownInLibrary;
        bool boons = BossBoons.On;
        List<T> all = CreateAll<T>()
            .Where(x => !settings.IsExcluded(kind, x.GetType().Name) && (x is IHubrisContent ? (x is IActContent ? newGods : hubris) : x is IBoonContent ? boons : acts || !(x is IActContent)))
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
        if (a is IHubrisTrinket draftA && b is IHubrisTrinket draftB && draftA.Kind != DraftTrinketKind.Trinket)
            return string.CompareOrdinal(draftA.SortKey, draftB.SortKey);
        return string.CompareOrdinal(a.Name, b.Name);
    }

    static int TrinketGroup(Trinket trinket)
    {
        if (LibrarySettings.Instance.IsEnemy(LibraryRecord.Kind.Trinket, trinket.GetType().Name)) return 4;
        if (trinket is IHubrisTrinket draft)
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
