using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class StaticEffectReminders
{
    const string LifeSiphonText = "<b>Life Siphon</b>\nHeals you for the damage this deals.";

    // A trigger, not a keyword: it gets a reminder because its name doesn't say what it means. Not in
    // AllReminders (the compendium's Cards chapter already lists every trigger), and only for cards whose
    // text names it, so followers given a draw-blood effect by a ritual don't show it unexplained.
    const string DrawBloodText = "<b>On Draw Blood</b>\nTriggers when this deals damage to the enemy player.";
    static readonly Regex DrawBloodPattern = new Regex(@"\bon\s+draw\s+blood\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    // The same idea in a sentence ("When one of your Followers draws blood", Athena's ritual).
    const string DrawsBloodText = "<b>Draw Blood</b>\nA follower draws blood when it deals damage to the enemy player.";
    static readonly Regex DrawsBloodPattern = new Regex(@"\bdraws\s+blood\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    // A draft keyword from the Hubris design pass (Aged Wine, Pomegranate, Sealed Prophecy), not yet in the compendium.
    const string RipensText = "<b>Ripens</b>\nGets better for each turn it stays in your hand.";
    static readonly Regex RipensPattern = new Regex(@"\bripens\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    static readonly StaticEffect[] AllEffects = (StaticEffect[])Enum.GetValues(typeof(StaticEffect));
    static readonly KeywordMention[] Mentions;
    static readonly List<int> MentionOrder = new List<int>();
    static readonly List<int> MentionIndex = new List<int>();

    struct KeywordMention
    {
        public Regex Pattern;
        public string Reminder;
    }

    static StaticEffectReminders()
    {
        var mentions = new List<KeywordMention>();
        for (int i = 0; i < AllEffects.Length; i++)
        {
            StaticEffect effect = AllEffects[i];
            if (effect == StaticEffect.None)
                continue;

            mentions.Add(new KeywordMention
            {
                Pattern = BuildPattern(effect),
                Reminder = GetText(effect),
            });
        }

        mentions.Add(new KeywordMention
        {
            Pattern = new Regex(@"\blife\s+siphon\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            Reminder = LifeSiphonText,
        });

        mentions.Add(new KeywordMention
        {
            Pattern = DrawBloodPattern,
            Reminder = DrawBloodText,
        });

        mentions.Add(new KeywordMention
        {
            Pattern = DrawsBloodPattern,
            Reminder = DrawsBloodText,
        });

        mentions.Add(new KeywordMention
        {
            Pattern = RipensPattern,
            Reminder = RipensText,
        });

        Mentions = mentions.ToArray();
    }

    /// <summary>
    /// A card's keyword reminders: a follower's from its keywords (see the Follower overload), a spell's from
    /// the keywords its text names (Harpe of Perseus: "...and Frenzy").
    /// </summary>
    public static void Collect(Card card, List<string> results)
    {
        if (card is Follower follower)
            Collect(follower, results);
        else
            CollectFromText(card?.Text, results);
    }

    public static void Collect(Follower follower, List<string> results)
    {
        results.Clear();
        if (follower == null)
            return;

        for (int i = 0; i < AllEffects.Length; i++)
        {
            StaticEffect effect = AllEffects[i];
            if (effect == StaticEffect.None)
                continue;

            if (follower.HasStaticEffect(effect) || GrantsOrHasInnate(follower, effect))
            {
                string text = GetText(effect);
                if (effect == StaticEffect.Frenzy)
                    text = FrenzyText(follower) + AttacksLeftLine(follower);
                else if (effect == StaticEffect.Sick && follower.Owner != null)
                    text = SickText(Sickness.Damage(follower.Owner.GetOtherPlayer()));
                results.Add(text);
            }
        }

        if (HasLifeSiphon(follower))
            results.Add(LifeSiphonText);

        if (!string.IsNullOrEmpty(follower.Text) && DrawBloodPattern.IsMatch(follower.Text))
            results.Add(DrawBloodText);
    }

    /// <summary>
    /// Keyword reminders named in <paramref name="text"/>, in the order they appear.
    /// </summary>
    public static void CollectFromText(string text, List<string> results)
    {
        results.Clear();
        if (string.IsNullOrEmpty(text))
            return;

        MentionOrder.Clear();
        MentionIndex.Clear();
        for (int i = 0; i < Mentions.Length; i++)
        {
            Match match = Mentions[i].Pattern.Match(text);
            if (!match.Success)
                continue;

            int index = match.Index;
            int insert = MentionOrder.Count;
            while (insert > 0 && MentionOrder[insert - 1] > index)
                insert--;

            MentionOrder.Insert(insert, index);
            MentionIndex.Insert(insert, i);
        }

        for (int i = 0; i < MentionIndex.Count; i++)
            results.Add(Mentions[MentionIndex[i]].Reminder);
    }

    /// <summary>Every keyword's reminder ("&lt;b&gt;Name&lt;/b&gt;\nBody"), in declaration order: the compendium's glossary.</summary>
    public static IEnumerable<string> AllReminders()
    {
        for (int i = 0; i < AllEffects.Length; i++)
        {
            if ((AllEffects[i] == StaticEffect.Protected || AllEffects[i] == StaticEffect.Sick) && !HubrisContent.ShownInThisBuild)
                continue; // only Hubris content grants it
            if (AllEffects[i] != StaticEffect.None)
                yield return GetText(AllEffects[i]);
        }
        yield return LifeSiphonText;
    }

    static Regex BuildPattern(StaticEffect effect)
    {
        string phrase = effect.ToString();
        if (effect == StaticEffect.RangedAttacker)
            phrase = "Archer"; // StaticEffect.RangedAttacker keeps its old name in code
        else if (effect == StaticEffect.LowVision)
            phrase = "Low Vision";

        string body = Regex.Escape(phrase).Replace("\\ ", "\\s+");
        return new Regex(@"\b" + body + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public static string GetText(StaticEffect effect)
    {
        switch (effect)
        {
            case StaticEffect.Sprint:
                return "<b>Sprint</b>\nCan attack the turn it is played.";
            case StaticEffect.Shield:
                return "<b>Shield</b>\nTakes 1 less damage from all sources.";
            case StaticEffect.Unstoppable:
                return "<b>Unstoppable</b>\nTakes no damage when attacking.";
            case StaticEffect.Cleave:
                return "<b>Cleave</b>\nAlso deals its attack damage to adjacent enemies.";
            case StaticEffect.Taunt:
                return "<b>Taunt</b>\nMust be attacked before other followers.";
            case StaticEffect.RangedAttacker:
                return "<b>Archer</b>\nAttacks enemies outside melee range, ignoring <b>Taunt</b>, and takes no damage when attacking.";
            case StaticEffect.Frenzy:
                return "<b>Frenzy</b>\nCan attack an extra time each turn.";
            case StaticEffect.Immobile:
                return "<b>Immobile</b>\nCannot attack.";
            case StaticEffect.Protected:
                return "<b>Protected</b>\nCan't be damaged or destroyed until its owner's next turn.";
            case StaticEffect.Sick:
                return SickText(1);
            case StaticEffect.LowVision:
                return "<b>Low Vision</b>\nCan only attack followers directly in front of it.";
            default:
                return effect.ToString();
        }
    }

    /// <summary>
    /// For a follower on the board during its owner's turn, how many of this turn's attacks it still has
    /// ("\n1/2 attacks left this turn."). Empty for cards in hand, the library or the compendium.
    /// </summary>
    // Frenzy stacks: "Frenzy x2 / Can attack 2 extra times each turn." when a follower has more than one.
    static string FrenzyText(Follower follower)
    {
        int stacks = follower.GetStaticEffectCount(StaticEffect.Frenzy);
        if (stacks <= 1)
            return GetText(StaticEffect.Frenzy);
        return "<b>Frenzy x" + stacks + "</b>\nCan attack " + stacks + " extra times each turn.";
    }

    // Nine Days (Apollo's Twist of Fate) raises the damage, so a follower on the board shows what it will really take.
    static string SickText(int damage) =>
        "<b>Sick</b>\nAt the start of the enemy's turn, this takes " + damage + " Damage and its neighbours fall Sick.";

    static string AttacksLeftLine(Follower follower)
    {
        if (follower.Owner == null || follower.Owner.BattleRow == null || !follower.Owner.BattleRow.Followers.Contains(follower))
            return string.Empty;
        // Only on its owner's turn: the other side's followers can't attack now anyway.
        if (!follower.Owner.IsMyTurn)
            return string.Empty;

        int perTurn = follower.GetAttacksPerTurn();
        if (perTurn <= 0)
            return string.Empty;

        int left = follower.CanAttack() ? Math.Max(0, perTurn - follower.TimesThisAttackedThisTurn) : 0;
        return "\n" + left + "/" + perTurn + (perTurn == 1 ? " attack" : " attacks") + " left this turn.";
    }

    static bool GrantsOrHasInnate(Follower follower, StaticEffect effect)
    {
        if (follower.InnateEffects == null)
            return false;

        for (int i = 0; i < follower.InnateEffects.Count; i++)
        {
            FollowerEffect innate = follower.InnateEffects[i];
            if (innate is StaticEffectDef def
                && def.StaticEffectName == effect
                && def.StaticEffectName != StaticEffect.None)
                return true;

            if (innate == null || innate.EffectInstances == null)
                continue;

            for (int j = 0; j < innate.EffectInstances.Count; j++)
            {
                if (innate.EffectInstances[j] is GiveFollowerStaticEffectInstance grant
                    && grant.StaticEffectName == effect
                    && (grant.TargetType == EffectTarget.AdjacentAllies || grant.TargetType == EffectTarget.AllAllies))
                    return true;
            }
        }

        return false;
    }

    static bool HasLifeSiphon(Follower follower)
    {
        if (follower.InnateEffects != null)
        {
            for (int i = 0; i < follower.InnateEffects.Count; i++)
            {
                if (follower.InnateEffects[i] is LifeSiphonEffectDef)
                    return true;
            }
        }

        if (follower.OnDamageEffects == null)
            return false;

        foreach (TriggeredFollowerEffectInstance effect in follower.OnDamageEffects)
        {
            if (effect != null && effect.EffectDef is LifeSiphonEffectDef)
                return true;
        }

        return false;
    }
}
