using System;
using System.Reflection;
using Pharmakos.Events;
using UnityEngine;

public static class EventOutcomePreview
{
    public struct PopupVisibility
    {
        public bool Popup1;
        public bool Popup2;
    }

    public static bool SupportsPreview(EventOutcomeData outcome)
    {
        if (outcome == null) return false;

        switch (outcome.OutcomeType)
        {
            case EventOutcomeType.GainCard:
            case EventOutcomeType.GainTrinket:
            case EventOutcomeType.GainRituals:
            case EventOutcomeType.GainHeartstring:
                return true;
            default:
                return false;
        }
    }

    public static PopupVisibility Populate(EventOutcomeData outcome)
    {
        var visibility = new PopupVisibility();
        if (!SupportsPreview(outcome) || PopupHandler.Instance == null)
            return visibility;

        switch (outcome.OutcomeType)
        {
            case EventOutcomeType.GainCard:
                visibility = PopulateCards(outcome.RewardInfo);
                break;
            case EventOutcomeType.GainTrinket:
                visibility = PopulateTrinkets(outcome.RewardInfo);
                break;
            case EventOutcomeType.GainRituals:
                visibility = PopulateRituals(outcome.RewardInfo);
                break;
            case EventOutcomeType.GainHeartstring:
                PopupHandler.ShowHeartstring(PopupSlot.One);
                visibility.Popup1 = true;
                break;
        }

        return visibility;
    }

    static PopupVisibility PopulateCards(System.Collections.Generic.List<string> rewardInfo)
    {
        var visibility = new PopupVisibility();
        int slot = 0;

        foreach (string rewardName in rewardInfo)
        {
            Card card = TryCreateCard(rewardName);
            if (card == null) continue;

            if (slot == 0)
            {
                PopupHandler.ShowCard(PopupSlot.One, card);
                visibility.Popup1 = true;
            }
            else if (slot == 1)
            {
                PopupHandler.ShowCard(PopupSlot.Two, card);
                visibility.Popup2 = true;
                break;
            }

            slot++;
        }

        return visibility;
    }

    static PopupVisibility PopulateTrinkets(System.Collections.Generic.List<string> rewardInfo)
    {
        var visibility = new PopupVisibility();
        int slot = 0;

        foreach (string rewardName in rewardInfo)
        {
            Trinket trinket = TryCreateTrinket(rewardName);
            if (trinket == null) continue;

            if (slot == 0)
            {
                PopupHandler.ShowTrinket(PopupSlot.One, trinket);
                visibility.Popup1 = true;
            }
            else if (slot == 1)
            {
                PopupHandler.ShowTrinket(PopupSlot.Two, trinket);
                visibility.Popup2 = true;
                break;
            }

            slot++;
        }

        return visibility;
    }

    static PopupVisibility PopulateRituals(System.Collections.Generic.List<string> rewardInfo)
    {
        var visibility = new PopupVisibility();
        int slot = 0;

        foreach (string rewardName in rewardInfo)
        {
            Ritual ritual = TryCreateRitual(rewardName);
            if (ritual == null) continue;

            if (slot == 0)
            {
                PopupHandler.ShowRitual(PopupSlot.One, ritual);
                visibility.Popup1 = true;
            }
            else if (slot == 1)
            {
                PopupHandler.ShowRitual(PopupSlot.Two, ritual);
                visibility.Popup2 = true;
                break;
            }

            slot++;
        }

        return visibility;
    }

    public static void Apply(EventOutcomeData outcome)
    {
        if (outcome == null || Controller.Instance == null)
            return;

        switch (outcome.OutcomeType)
        {
            case EventOutcomeType.GainCard:
                ApplyGainCards(outcome.RewardInfo);
                break;
            case EventOutcomeType.GainTrinket:
                ApplyGainTrinkets(outcome.RewardInfo);
                break;
            case EventOutcomeType.GainHeartstring:
                ApplyGainHeartstrings(outcome.RewardInfo);
                break;
        }
    }

    /// <summary>
    /// A short line saying what a choice gives and costs ("Gain Pandora's Box", "Lose 1 Heartstring, gain First
    /// Flame"), made from the outcome so it never has to be typed into the option text.
    /// </summary>
    public static string Describe(EventOutcomeData outcome)
    {
        if (outcome == null)
            return "Nothing";

        string gain = DescribeGain(outcome);
        if (outcome.HeartstringCost <= 0)
            return gain;

        string cost = "Lose " + outcome.HeartstringCost + (outcome.HeartstringCost == 1 ? " Heartstring" : " Heartstrings");
        return gain == "Nothing" ? cost : cost + ", " + char.ToLowerInvariant(gain[0]) + gain.Substring(1);
    }

    static string DescribeGain(EventOutcomeData outcome)
    {
        var info = outcome.RewardInfo ?? new System.Collections.Generic.List<string>();
        switch (outcome.OutcomeType)
        {
            case EventOutcomeType.GainCard:
            {
                var names = new System.Collections.Generic.List<string>();
                foreach (string rewardName in info)
                {
                    Card card = TryCreateCard(rewardName);
                    if (card != null) names.Add(card.GetName());
                }
                return names.Count == 0 ? "Gain a card" : "Gain " + JoinCounted(names);
            }
            case EventOutcomeType.GainTrinket:
            {
                var names = new System.Collections.Generic.List<string>();
                foreach (string rewardName in info)
                {
                    Trinket trinket = TryCreateTrinket(rewardName);
                    if (trinket != null) names.Add(trinket.Name);
                }
                return names.Count == 0 ? "Gain a trinket" : "Gain " + JoinCounted(names);
            }
            case EventOutcomeType.GainRituals:
                return "Choose a new ritual";
            case EventOutcomeType.GainHeartstring:
            {
                int count = info.Count > 0 && int.TryParse(info[0], out int parsed) ? parsed : 1;
                return "Gain " + count + (count == 1 ? " Heartstring" : " Heartstrings");
            }
            case EventOutcomeType.CopyCardInDeck:
                return "Copy a card in your deck";
            case EventOutcomeType.RemoveCardFromDeck:
                return "Remove a card from your deck";
            case EventOutcomeType.RemoveAllSmallFollowers:
                return "Remove every 0 and 1 cost Follower from your deck";
            case EventOutcomeType.BecomeLastEnemy:
                return "Become the enemy you last fought";
            case EventOutcomeType.RebukeTheGods:
                return "Rebuke the Gods";
            default:
                return "Nothing";
        }
    }

    // "Drown" x2 → "2 Drown"; distinct names joined with "and".
    static string JoinCounted(System.Collections.Generic.List<string> names)
    {
        var counts = new System.Collections.Generic.Dictionary<string, int>();
        var order = new System.Collections.Generic.List<string>();
        foreach (string name in names)
        {
            if (!counts.ContainsKey(name)) { counts[name] = 0; order.Add(name); }
            counts[name]++;
        }
        var parts = new System.Collections.Generic.List<string>();
        foreach (string name in order)
            parts.Add(counts[name] > 1 ? counts[name] + " " + name : name);
        return string.Join(" and ", parts);
    }

    public static bool TryGetOfferedRituals(System.Collections.Generic.List<string> rewardInfo, out Ritual topReward, out Ritual bottomReward)
    {
        topReward = null;
        bottomReward = null;
        if (rewardInfo == null || rewardInfo.Count == 0)
            return false;

        int found = 0;
        foreach (string rewardName in rewardInfo)
        {
            Ritual ritual = TryCreateRitual(rewardName);
            if (ritual == null) continue;

            if (found == 0)
                topReward = ritual;
            else if (found == 1)
            {
                bottomReward = ritual;
                return true;
            }

            found++;
        }

        return topReward != null && bottomReward != null;
    }

    static void ApplyGainCards(System.Collections.Generic.List<string> rewardInfo)
    {
        var cards = new System.Collections.Generic.List<Card>();
        if (rewardInfo != null)
        {
            foreach (string rewardName in rewardInfo)
            {
                Card card = TryCreateCard(rewardName);
                if (card != null)
                    cards.Add(card.MakeBaseCopy());
            }
        }

        if (cards.Count > 0)
        {
            Controller.Instance.AddCardsToPlayerDeck(cards);
            return;
        }

        if (rewardInfo != null && rewardInfo.Count > 0)
            Debug.LogWarning("EventOutcomePreview: GainCard outcome had no valid card types in RewardInfo.");
    }

    static void ApplyGainTrinkets(System.Collections.Generic.List<string> rewardInfo)
    {
        int added = 0;
        if (rewardInfo != null)
        {
            foreach (string rewardName in rewardInfo)
            {
                Trinket trinket = TryCreateTrinket(rewardName);
                if (trinket == null) continue;

                Controller.Instance.AddTrinket(trinket.MakeBaseCopy());
                added++;
            }
        }

        if (added == 0 && rewardInfo != null && rewardInfo.Count > 0)
            Debug.LogWarning("EventOutcomePreview: GainTrinket outcome had no valid trinket types in RewardInfo.");
    }

    static void ApplyGainHeartstrings(System.Collections.Generic.List<string> rewardInfo)
    {
        Controller.Instance.AddHeartstrings(HeartstringAmount(rewardInfo));
    }

    /// <summary>How many heartstrings a GainHeartstring outcome gives: a number in its first entry, else one per entry, at least one.</summary>
    public static int HeartstringAmount(System.Collections.Generic.List<string> rewardInfo)
    {
        int amount = 1;
        if (rewardInfo != null && rewardInfo.Count > 0)
        {
            if (int.TryParse(rewardInfo[0]?.Trim(), out int parsed) && parsed > 0)
                amount = parsed;
            else
            {
                int namedEntries = 0;
                foreach (string entry in rewardInfo)
                {
                    if (!string.IsNullOrWhiteSpace(entry))
                        namedEntries++;
                }

                if (namedEntries > 0)
                    amount = namedEntries;
            }
        }
        return amount;
    }

    public static Card TryCreateCard(string typeName)
    {
        Type type = FindType(typeName);
        if (type == null || !typeof(Card).IsAssignableFrom(type))
            return null;

        return (Card)Activator.CreateInstance(type);
    }

    public static Ritual TryCreateRitual(string typeName)
    {
        Type type = FindType(typeName);
        if (type == null || !typeof(Ritual).IsAssignableFrom(type))
            return null;

        return (Ritual)Activator.CreateInstance(type);
    }

    public static Trinket TryCreateTrinket(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            return null;

        string trimmed = typeName.Trim();
        Type type = FindType(trimmed);
        if (type == null || !typeof(Trinket).IsAssignableFrom(type))
            type = FindType(trimmed + "Trinket");

        if (type == null || !typeof(Trinket).IsAssignableFrom(type))
            return null;

        return (Trinket)Activator.CreateInstance(type);
    }

    static Type FindType(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            return null;

        typeName = typeName.Trim();
        Type type = Type.GetType(typeName);
        if (type != null)
            return type;

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            type = assembly.GetType(typeName);
            if (type != null)
                return type;
        }

        return null;
    }
}
