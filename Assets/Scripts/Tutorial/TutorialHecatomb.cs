using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The guaranteed first Hecatomb: the tutorial's second fight ends with one, and a short fight against a gentle Zeus
/// (Docs/Hubris.md, "Guarantee the first Hecatomb"). Only while Hubris is on (HubrisSettings), so release builds keep
/// the old tutorial until it's switched on there.
///
/// The altars fill on the player's turn <see cref="HubrisSettings.TutorialGiftTurn"/>, or at once if the enemy would
/// die before that: until the Hecatomb is made the enemy can't fall below 1 health. The gift is exactly what the
/// player's ritual needs to reach the tutorial's own line, and comes again every turn until they do it.
///
/// It's a lesson, so it leaves the run as it found it: no god is sated or counted as beaten, and the line afterwards is
/// the normal first one. HubrisRules asks this class wherever the tutorial differs.
/// </summary>
public static class TutorialHecatomb
{
    /// <summary>The god of the lesson, whatever HubrisSettings.WhoComes says: the player has only Zeus's rituals.</summary>
    public const string God = "Zeus";

    /// <summary>This fight is the tutorial's Hecatomb fight, from its start to its end (the god fight included).</summary>
    public static bool Armed { get; private set; }
    /// <summary>The altars have been filled: the counter shows and rituals count.</summary>
    public static bool Opened { get; private set; }

    static int giftedOnTurn;
    static bool enemyAtBrink;
    static int line = 8, giftTurn = 4;

    /// <summary>The tutorial fight's own line, lower than a run's.</summary>
    public static int Line => line;

    public static void Reset()
    {
        Armed = false;
        Opened = false;
        giftedOnTurn = 0;
        enemyAtBrink = false;
    }

    /// <summary>TutorialCombatScript, as the tutorial's second fight starts. Needs a ritual to make a Hecatomb with.</summary>
    public static void Arm(Player human)
    {
        Reset();
        if (!HubrisRules.Enabled || GiftRitual(human) == null)
            return;
        HubrisSettings settings = HubrisSettings.Get();
        line = settings.TutorialLine;
        giftTurn = settings.TutorialGiftTurn;
        Armed = true;
    }

    static bool WaitingForHecatomb => Armed && !HubrisRules.IrePending && !HubrisRules.ArrivalUnderway && !HubrisRules.GodFight;

    /// <summary>
    /// Player.ChangeHealth, for the live enemy: a loss that would kill it before the Hecatomb leaves it at 1 instead, and
    /// fills the altars at once.
    /// </summary>
    public static int LimitEnemyLoss(Player enemy, int change)
    {
        if (!WaitingForHecatomb || change >= 0 || enemy.Health + change > 0)
            return change;

        enemyAtBrink = true;
        Player human = enemy.GetOtherPlayer();
        if (human != null && human.IsMyTurn)
            Give(human);
        return Mathf.Min(0, 1 - enemy.Health);
    }

    /// <summary>HumanPlayer.StartTurn, on the live game in the tutorial run.</summary>
    public static void OnHumanTurnStarted(Player human)
    {
        if (!Armed)
            return;
        if (HubrisRules.GodFight)
        {
            Cue(human, TutorialTrigger.GodTurnStarted);
            // The storm only gathers over a follower.
            if (human.BattleRow.Followers.Count > 0)
                Cue(human, TutorialTrigger.StormGathers);
            return;
        }
        if (WaitingForHecatomb && (Opened || enemyAtBrink || human.TurnNumber >= giftTurn))
            Give(human);
    }

    /// <summary>TutorialCombatScript, as the player plays a follower: against Zeus, the storm gathers over the strongest.</summary>
    public static void OnHumanFollowerPlayed(Player human)
    {
        if (Armed && HubrisRules.GodFight)
            Cue(human, TutorialTrigger.StormGathers);
    }

    /// <summary>Fills the altars, once a turn: enough for the player's ritual to reach the line on its own.</summary>
    static void Give(Player human)
    {
        if (giftedOnTurn == human.TurnNumber)
            return;
        Ritual ritual = GiftRitual(human);
        if (ritual == null)
            return;
        giftedOnTurn = human.TurnNumber;
        Opened = true;

        int casts = Mathf.CeilToInt(line / (float)HubrisRules.OfferingCost(ritual, human));
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
        {
            int amount = ritual.GetCost(type, human) * casts;
            if (amount > 0)
                human.GameState.ActionHandler.AddAction(new CreateOfferingAction(human, type, amount, human.ITargetID, human.ITargetID));
        }
        Cue(human, TutorialTrigger.AltarsFilled, enemyAtBrink ? 1 : 0);
        BugReport.Step("Tutorial: altars filled" + (enemyAtBrink ? ", enemy at the brink" : ""));
    }

    /// <summary>The ritual the gift is measured for: the damaging one if they took it, else the other.</summary>
    static Ritual GiftRitual(Player human)
    {
        if (human == null)
            return null;
        if (HubrisRules.OfferingCost(human.MajorRitual, human) > 0)
            return human.MajorRitual;
        return HubrisRules.OfferingCost(human.MinorRitual, human) > 0 ? human.MinorRitual : null;
    }

    static void Cue(Player human, TutorialTrigger trigger, int arg = -1) =>
        human.GameState.ActionHandler.AddAction(new TutorialCueAction(trigger, arg));
}

/// <summary>
/// Raises a tutorial prompt in turn with the animations, so it comes once what it talks about has been seen (the rules
/// run ahead of the animations). Changes nothing; only made on the live game.
/// </summary>
public class TutorialCueAction : GameAction
{
    readonly TutorialTrigger trigger;
    readonly int arg;

    public TutorialCueAction(TutorialTrigger trigger, int arg)
    {
        this.trigger = trigger;
        this.arg = arg;
    }

    public override GameAction DeepCopy(Player newOwner) => (TutorialCueAction)MemberwiseClone();

    public override List<AnimationAction> GetAnimationActions() =>
        new List<AnimationAction> { new TutorialCueAnimation(this, trigger, arg) };

    public override void LogAction() => Debug.LogWarning("TutorialCueAction: " + trigger);
}

public class TutorialCueAnimation : AnimationAction
{
    readonly TutorialTrigger trigger;
    readonly int arg;

    public TutorialCueAnimation(GameAction gameAction, TutorialTrigger trigger, int arg) : base(gameAction)
    {
        this.trigger = trigger;
        this.arg = arg;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        TutorialDirector.Raise(trigger, TutorialCombatScript.ActiveEncounter, arg);
        CallCallback();
    }
}
