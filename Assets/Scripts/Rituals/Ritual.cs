using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Ritual : ITarget
{
    public Player Owner;

    public Dictionary<OfferingType, int> Costs = new Dictionary<OfferingType, int>();

    public int ID = -1;
    public bool NeedsTargets = true;
    public string Name = "No Name";
    public string Description = "No Desc";
    public string ReminderText = "";

    /// <summary>
    /// The god this ritual belongs to, which picks its altar's look (see AltarStyle). Read from the class name:
    /// AphroditeMajor and AphroditeMinor both give "Aphrodite". Override if a ritual's class name doesn't follow that pattern.
    /// </summary>
    public virtual string God
    {
        get
        {
            string name = GetType().Name;
            if (name.EndsWith("Major") || name.EndsWith("Minor"))
                return name.Substring(0, name.Length - 5);
            return name;
        }
    }

    // Cards this ritual names, shown beside the hover summary. Empty when none apply.
    public virtual void CollectReferencedCards(List<Card> cards) { }

    protected static void CollectLastDeadFollower(List<Card> cards)
    {
        if (cards == null || !IsCombatBoardShowing())
            return;

        Follower last = Controller.Instance.CanonGameState != null
            ? Controller.Instance.CanonGameState.LastFollowerThatDied
            : null;
        if (last == null)
            return;

        if (last.MakeBaseCopy() is Follower copy)
            cards.Add(copy);
    }

    /// <summary>
    /// True while a combat is running and its board is on screen. Combat-only details (such as reminder text
    /// about the last follower that died) are hidden when a ritual is shown anywhere else.
    /// </summary>
    public static bool IsCombatBoardShowing()
    {
        if (Controller.Instance == null || !Controller.Instance.GameRunning)
            return false;

        // The play-history button is shown on top of combat and becomes ScreenHandler.CurrentScreen.
        // The board is still up as long as the game screen itself has not been exited.
        return ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.Game, out Screen gameScreen)
            && IsGameBoardVisible(gameScreen);
    }

    static bool IsGameBoardVisible(Screen gameScreen)
    {
        if (gameScreen == null)
            return false;

        if (gameScreen.Camera != null)
            return gameScreen.Camera.isActiveAndEnabled;

        return gameScreen.UIHolder != null && gameScreen.UIHolder.interactable;
    }

    //public Ritual(){ }

    public Ritual()
    {
    }

    public void Init(Player player)
    {
        Owner = player;
        Owner.GameState.TryAssignID(this);
    }

    public int GetID()
    {
        return ID;
    }
    public string GetName()
    {
        return GetType().Name;
    }

    public virtual List<ITarget> GetTargets()
    {
        var targets = new List<ITarget>();

        return targets;
    }

    public virtual bool CanPlay()
    {
        if (!Owner.CanPayForRitual(this)) return false;

        List<ITarget> targets = GetTargets();
        bool hasTargets = targets.Count > 0 || !NeedsTargets;
        if (!hasTargets) return false;

        return true;
    }

    public virtual void Play(ITarget target)
    {
        // Hubris counts what the player's rituals take (on or off: the turn log records every run); see HubrisRules.
        // OnRitualPaid ignores the AI and simulated copies.
        int hubrisCost = Owner != null && Owner.IsHuman ? HubrisRules.OfferingCost(this, Owner) : 0;
        Owner.PayRitualCosts(this);
        bool hecatomb = Owner != null && Owner.IsHuman && HubrisRules.OnRitualPaid(this, hubrisCost);

        GameAction action = new PlayRitualAction(this, target);
        if (hecatomb)
        {
            // HECATOMB plays straight after this ritual, ahead of anything its effect sets off (an end of turn).
            Owner.GameState.ActionHandler.AddAction(action, startEvaluating: false);
            HubrisRules.QueueHecatombMoment(Owner.GameState);
            return;
        }
        Owner.GameState.ActionHandler.AddAction(action);

        //GameAction action = new PlayRitualAction(this, target);
        //Owner.GameState.ActionHandler.AddAction(action);
        //AnimationAction animationAction = new
        //AnimationHandler.instance.AddAnimationActionToQueue(, true);
    }

    public virtual void ExecuteEffect(ITarget target)
    {
        // Each Ritual subclass should override this to define its effect
    }

    // Followers this ritual would destroy if played on the target, for the view's death preview (DeathPreview).
    // Null or empty = nothing to preview. Must not change any state.
    public virtual List<Follower> GetFollowersKilledBy(ITarget target)
    {
        return null;
    }

    // The god's answer: sound, sigil, light and boon (see RitualInvocationVfx and RitualTheme).
    public virtual VfxEffect GetPlayVfx(ITarget target)
    {
        return VfxLibrary.RitualInvocation(this);
    }

    public Ritual MakeBaseCopy()
    {
        // Get the type of the calling class
        Type callingType = this.GetType();

        // Create a new instance of the calling class
        return (Ritual)Activator.CreateInstance(callingType);
    }

    public Ritual DeepCopy(Player newOwner)
    {
        Ritual copy = MakeBaseCopy();
        copy.Owner = newOwner;
        copy.ID = ID;
        copy.Owner.GameState.TargetsByID[ID] = copy;
        return copy;
    }

    public int GetCost(OfferingType offeringType)
    {
        if (Owner == null) return Costs[offeringType];

        return Math.Max(0, Costs[offeringType] - Owner.RitualCostReductions[offeringType]);
    }
}
