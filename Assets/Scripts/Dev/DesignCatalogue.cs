#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// Writes Docs/Design/Catalogue.md: every follower, spell, ritual and trinket with where a player gets it and which
/// enemies use it, then every enemy deck by pool. The design notes (Docs/Design) link to it instead of copying numbers
/// that go stale. Needs play mode with a ProgressionHandler (start the test chamber first). Run it after content changes:
/// MCP execute_code <c>return DesignCatalogue.Write();</c>, or Tools → Design Catalogue.
/// </summary>
public static class DesignCatalogue
{
    public static string OutputPath =>
#if UNITY_EDITOR
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Design", "Catalogue.md"));
#else
        Path.Combine(Application.persistentDataPath, "Catalogue.md");
#endif

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Design Catalogue")]
    static void MenuWrite() => Debug.Log(Write());
#endif

    static readonly ProgressionHandler.DeckName[] RunEnemies =
    {
        ProgressionHandler.DeckName.Cyclops, ProgressionHandler.DeckName.Bacchanalia, ProgressionHandler.DeckName.Labyrinth,
        ProgressionHandler.DeckName.Troy, ProgressionHandler.DeckName.Hunt, ProgressionHandler.DeckName.SeasideCliffs,
        ProgressionHandler.DeckName.Caves, ProgressionHandler.DeckName.Trials, ProgressionHandler.DeckName.Delphi,
        ProgressionHandler.DeckName.Argonauts, ProgressionHandler.DeckName.Calydon, ProgressionHandler.DeckName.Colchis,
        ProgressionHandler.DeckName.Gorgons, ProgressionHandler.DeckName.Aeaea, ProgressionHandler.DeckName.Asphodel,
        ProgressionHandler.DeckName.Tartarus, ProgressionHandler.DeckName.Furies, ProgressionHandler.DeckName.HouseOfSleep,
        ProgressionHandler.DeckName.Elysium,
        ProgressionHandler.DeckName.Lethe, ProgressionHandler.DeckName.Phlegethon, ProgressionHandler.DeckName.Crossroads,
        ProgressionHandler.DeckName.Garden, ProgressionHandler.DeckName.HundredHanders,
        ProgressionHandler.DeckName.Serpent, ProgressionHandler.DeckName.Argus, ProgressionHandler.DeckName.Judges,
        ProgressionHandler.DeckName.Thanatos, ProgressionHandler.DeckName.Eidolon, ProgressionHandler.DeckName.Unseen,
        ProgressionHandler.DeckName.Throne, ProgressionHandler.DeckName.TheGate, ProgressionHandler.DeckName.Archiereus,
        ProgressionHandler.DeckName.TutorialCombat1, ProgressionHandler.DeckName.TutorialCombat2,
    };

    public static string Write()
    {
        ProgressionHandler progression = Controller.Instance != null ? Controller.Instance.ProgressionHandler : null;
        if (progression == null) return "DesignCatalogue: no ProgressionHandler. Enter play mode and start the test chamber first.";

        var details = progression.DetailsByDeckName;
        Assembly assembly = typeof(Card).Assembly;

        // Where things come from.
        var starterDeck = new Dictionary<string, int>();
        if (details.TryGetValue(ProgressionHandler.DeckName.PlayerStarterDeck, out PlayerDetails starter))
            foreach (Card card in Deck(starter, 0)) Count(starterDeck, card.GetType().Name);

        var bundleOf = new Dictionary<string, string>();
        foreach (StartingDevotion devotion in StartingDevotions.All)
        {
            string ritual = devotion.Ritual().GetType().Name;
            string god = ritual.EndsWith("Minor") ? ritual.Substring(0, ritual.Length - 5) : ritual;
            bundleOf[ritual] = god;
            foreach (Func<Card>[] group in devotion.Groups)
                foreach (Func<Card> make in group)
                {
                    string card = make().GetType().Name;
                    bundleOf[card] = bundleOf.TryGetValue(card, out string gods) ? gods + ", " + god : god;
                }
        }

        var shop = new HashSet<string>();
        try { foreach (Card card in progression.GetShopCardPool()) shop.Add(card.GetType().Name); }
        catch (Exception) { }

        var ritualRewards = new HashSet<string>();
        try { foreach (Ritual ritual in progression.GetPossibleRitualRewards()) ritualRewards.Add(ritual.GetType().Name); }
        catch (Exception) { }

        var trinketPool = new HashSet<string>();
        // The full pool, not availableTrinkets: that one shrinks as a run hands trinkets out.
        var available = typeof(ProgressionHandler).GetMethod("CreateFullTrinketPool", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(progression, null) as List<Trinket>;
        if (available != null) foreach (Trinket trinket in available) trinketPool.Add(trinket.GetType().Name);

        // Events name what they give by class name (EventOutcomeData.RewardInfo).
        eventOf.Clear();
        foreach (var ev in Resources.LoadAll<Pharmakos.Events.EventDefinition>("Content/Events"))
            foreach (var option in ev.Options)
                if (option?.Outcome?.RewardInfo != null)
                    foreach (string reward in option.Outcome.RewardInfo)
                        if (!string.IsNullOrEmpty(reward))
                        {
                            Add(eventOf, reward.Trim(), ev.name);
                            Add(eventOf, reward.Trim() + "Trinket", ev.name); // trinkets may be named without the suffix
                        }

        var rewardOf = new Dictionary<string, List<string>>();
        var usedBy = new Dictionary<string, SortedSet<string>>();
        foreach (var kvp in details)
        {
            string enemy = kvp.Key.ToString();
            PlayerDetails d = kvp.Value;
            if (!d.IsEnemy) continue;
            foreach (Card card in d.Rewards) Add(rewardOf, card.GetType().Name, enemy);
            foreach (var pool in d.DeckBlueprint) foreach (Card card in pool.Value) AddSet(usedBy, card.GetType().Name, enemy + " " + pool.Key);
            foreach (var pool in d.StartingBattleRow) foreach (Card card in pool.Value) AddSet(usedBy, card.GetType().Name, enemy + " " + pool.Key);
            foreach (var pool in d.MinorRituals) if (pool.Value != null) AddSet(usedBy, pool.Value.GetType().Name, enemy + " " + pool.Key);
            foreach (var pool in d.MajorRituals) if (pool.Value != null) AddSet(usedBy, pool.Value.GetType().Name, enemy + " " + pool.Key);
            foreach (var pool in d.Trinkets) foreach (Trinket t in pool.Value) AddSet(usedBy, t.GetType().Name, enemy + " " + pool.Key);
            foreach (var pool in d.TwistOfFateBuffs) foreach (Trinket t in pool.Value) AddSet(usedBy, t.GetType().Name, enemy + " " + pool.Key + " (twist)");
        }

        var followers = new List<Follower>();
        var spells = new List<Card>();
        foreach (Type type in assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(Card).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null) continue;
            if (type == typeof(Follower) || type == typeof(Spell)) continue;
            Card card;
            try { card = (Card)Activator.CreateInstance(type); }
            catch (Exception) { continue; }
            if (card is Follower f) followers.Add(f); else spells.Add(card);
        }
        var rituals = Make<Ritual>(assembly);
        var trinkets = Make<Trinket>(assembly);

        var sb = new StringBuilder();
        sb.AppendLine("# Content catalogue");
        sb.AppendLine();
        sb.AppendLine("Generated by `DesignCatalogue.Write()` (`Assets/Scripts/Dev/DesignCatalogue.cs`) on " + DateTime.UtcNow.ToString("yyyy-MM-dd") + ". Don't edit by hand: change the content, then regenerate.");
        sb.AppendLine();
        sb.AppendLine("**Get:** how a player obtains it. *Start* = the starter deck (count), *devotion: X* = the pool of X's starting devotion, *reward: enemies* = a card reward after beating them, *shop*, *temple* = a temple's ritual choice, *trinket pool* = trinket rewards, *event: X* = an option of event X.");
        sb.AppendLine("**Enemies:** decks, starting rows, altars and trinkets that use it, with the pool (1–4 by floor; bosses are always 4).");
        sb.AppendLine();

        sb.AppendLine("## Followers (" + followers.Count + ")");
        sb.AppendLine();
        sb.AppendLine("| Follower | Type | Gold | Atk/HP | Text | Get | Enemies |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (Follower f in followers.OrderBy(Gold).ThenBy(x => x.Type.ToString()).ThenBy(Name))
        {
            string cls = f.GetType().Name;
            sb.AppendLine("| " + Name(f) + NameNote(f) + " | " + f.Type + " | " + Gold(f) + " | " + f.BaseAttack + "/" + f.BaseHealth + " | " + Cell(f.Text) + " | "
                + Get(cls, starterDeck, bundleOf, rewardOf, shop) + " | " + Used(usedBy, cls) + " |");
        }
        sb.AppendLine();

        sb.AppendLine("## Spells (" + spells.Count + ")");
        sb.AppendLine();
        sb.AppendLine("| Spell | Gold | Text | Get | Enemies |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (Card s in spells.OrderBy(Gold).ThenBy(Name))
        {
            string cls = s.GetType().Name;
            sb.AppendLine("| " + Name(s) + NameNote(s) + " | " + Gold(s) + " | " + Cell(s.Text) + " | " + Get(cls, starterDeck, bundleOf, rewardOf, shop) + " | " + Used(usedBy, cls) + " |");
        }
        sb.AppendLine();

        sb.AppendLine("## Rituals (" + rituals.Count + ")");
        sb.AppendLine();
        sb.AppendLine("Costs are the shipping (Blitz) costs. Bl Blood, Bo Bone, Cr Crop, Sc Scroll.");
        sb.AppendLine();
        sb.AppendLine("| Ritual | God | Cost | Total | Text | Get | Enemies |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (Ritual r in rituals.OrderBy(x => x.God).ThenBy(x => x.GetType().Name))
        {
            string cls = r.GetType().Name;
            var get = new List<string>();
            if (ritualRewards.Contains(cls)) get.Add("temple");
            if (bundleOf.ContainsKey(cls)) get.Add("devotion");
            AddEvents(get, cls);
            sb.AppendLine("| " + cls + " | " + r.God + " | " + Costs(r.Costs) + " | " + Total(r.Costs) + " | " + Cell(r.Description) + " | " + string.Join(", ", get) + " | " + Used(usedBy, cls) + " |");
        }
        sb.AppendLine();

        sb.AppendLine("## Trinkets (" + trinkets.Count + ")");
        sb.AppendLine();
        sb.AppendLine("| Trinket | Offering | Text | Get | Enemies |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (Trinket t in trinkets.OrderBy(x => x.Name))
        {
            string cls = t.GetType().Name;
            var get = new List<string>();
            if (trinketPool.Contains(cls)) get.Add("trinket pool");
            if (t.AvailableAsStartingTrinket && trinketPool.Contains(cls)) get.Add("devotion");
            if (!t.RepeatTrinket) get.Add("once");
            AddEvents(get, cls);
            sb.AppendLine("| " + t.Name + " | " + (t.RelevantOffering == OfferingType.None ? "" : t.RelevantOffering.ToString()) + " | " + Cell(t.Description) + " | " + string.Join(", ", get) + " | " + Used(usedBy, cls) + " |");
        }
        sb.AppendLine();

        sb.AppendLine("## Enemies");
        sb.AppendLine();
        sb.AppendLine("Run enemies' health is set by floor (`GetEnemyHealthForFloor`: 10 on floors 1–2, +5 every two floors) and gold and Twist of Fate by pool (`EnemyPools.cs`): pool 1 on floors 1–5, 2 on 6–11, 3 on 12–16, 4 from 17. Bosses are always pool 4, with fixed health. Enemies have no offerings and don't use rituals: the ones listed are what \"become your last enemy\" gives the player.");
        sb.AppendLine();
        foreach (ProgressionHandler.DeckName name in RunEnemies)
        {
            if (!details.TryGetValue(name, out PlayerDetails d)) continue;
            sb.AppendLine("### " + name + (d.IsBoss ? " (boss)" : !d.IsFightableEnemy ? " (not in the pool)" : ""));
            sb.AppendLine();
            foreach (int pool in d.DeckBlueprint.Keys.OrderBy(p => p))
            {
                var parts = new List<string>();
                string minor = d.MinorRituals.TryGetValue(pool, out Ritual mi) && mi != null ? mi.GetType().Name : "";
                string major = d.MajorRituals.TryGetValue(pool, out Ritual ma) && ma != null ? ma.GetType().Name : "";
                if (minor != "" || major != "") parts.Add("rituals (unused) " + string.Join(" + ", new[] { minor, major }.Where(x => x != "")));
                if (d.Trinkets.TryGetValue(pool, out var tr) && tr.Count > 0) parts.Add("trinkets " + string.Join(", ", tr.Select(x => x.Name)));
                if (d.TwistOfFateBuffs.TryGetValue(pool, out var tw) && tw.Count > 0)
                    parts.Add(Twists(d, pool) + ": " + string.Join(", ", tw.Select(x => x.Name)));
                if (d.StartingBattleRow.TryGetValue(pool, out var row) && row.Count > 0) parts.Add("row " + Counts(row.Cast<Card>()));
                sb.AppendLine("- **Pool " + pool + "** (" + Deck(d, pool).Count + " cards): " + Counts(Deck(d, pool)) + (parts.Count > 0 ? ". " + string.Join("; ", parts) + "." : "."));
            }
            if (d.Rewards.Count > 0) sb.AppendLine("- **Rewards:** " + string.Join(", ", d.Rewards.Select(Name)));
            sb.AppendLine();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        File.WriteAllText(OutputPath, sb.ToString());
        return "DesignCatalogue: wrote " + followers.Count + " followers, " + spells.Count + " spells, " + rituals.Count + " rituals, " + trinkets.Count + " trinkets to " + OutputPath;
    }

    static string Twists(PlayerDetails details, int pool)
    {
        (int first, int every) = ProgressionHandler.TwistTurns(details, pool);
        return "twist on turn " + first + (every == 1 ? " and every turn after" : ", then every " + every);
    }

    static List<T> Make<T>(Assembly assembly) where T : class
    {
        var list = new List<T>();
        foreach (Type type in assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(T).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null) continue;
            try { list.Add((T)Activator.CreateInstance(type)); }
            catch (Exception) { }
        }
        return list;
    }

    static List<Card> Deck(PlayerDetails d, int pool) =>
        d.DeckBlueprint.TryGetValue(pool, out List<Card> deck) && deck != null ? deck : new List<Card>();

    static string Name(Card c) => !string.IsNullOrEmpty(c.OverrideName) ? c.OverrideName : c.GetType().Name;
    static string NameNote(Card c) => !string.IsNullOrEmpty(c.OverrideName) && c.OverrideName.Replace(" ", "") != c.GetType().Name ? " (`" + c.GetType().Name + "`)" : "";
    static int Gold(Card c) => c.Costs.TryGetValue(OfferingType.Gold, out int g) ? g : 0;
    static int Total(Dictionary<OfferingType, int> costs) => costs.Where(kv => kv.Key != OfferingType.Gold).Sum(kv => kv.Value);

    static string Costs(Dictionary<OfferingType, int> costs) =>
        string.Join(" ", costs.Where(kv => kv.Value != 0).Select(kv => kv.Key.ToString().Substring(0, 2) + kv.Value));

    static string Cell(string text) => (text ?? "").Replace("\r", "").Replace("\n", " / ").Replace("|", "\\|").Trim();

    static string Get(string cls, Dictionary<string, int> starterDeck, Dictionary<string, string> bundleOf, Dictionary<string, List<string>> rewardOf, HashSet<string> shop)
    {
        var get = new List<string>();
        if (starterDeck.TryGetValue(cls, out int n)) get.Add("start ×" + n);
        if (bundleOf.TryGetValue(cls, out string bundle)) get.Add("devotion: " + bundle);
        if (rewardOf.TryGetValue(cls, out var enemies)) get.Add("reward: " + string.Join(", ", enemies));
        if (shop.Contains(cls)) get.Add("shop");
        AddEvents(get, cls);
        return string.Join("; ", get);
    }

    static readonly Dictionary<string, List<string>> eventOf = new Dictionary<string, List<string>>();

    static void AddEvents(List<string> get, string cls)
    {
        if (eventOf.TryGetValue(cls, out var events)) get.Add("event: " + string.Join(", ", events));
    }

    static string Used(Dictionary<string, SortedSet<string>> usedBy, string cls) =>
        usedBy.TryGetValue(cls, out var set) ? string.Join(", ", set) : "";

    static string Counts(IEnumerable<Card> cards) =>
        string.Join(", ", cards.GroupBy(Name).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => (g.Count() > 1 ? g.Count() + "× " : "") + g.Key));

    static void Count(Dictionary<string, int> d, string key) => d[key] = d.TryGetValue(key, out int n) ? n + 1 : 1;

    static void Add(Dictionary<string, List<string>> d, string key, string value)
    {
        if (!d.TryGetValue(key, out var list)) d[key] = list = new List<string>();
        if (!list.Contains(value)) list.Add(value);
    }

    static void AddSet(Dictionary<string, SortedSet<string>> d, string key, string value)
    {
        if (!d.TryGetValue(key, out var set)) d[key] = set = new SortedSet<string>();
        set.Add(value);
    }
}
#endif
