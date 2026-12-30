using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationHandler
{
    //public struct AnimationQueueItem
    //{
    //    public AnimationAction AnimationAction;
    //    public bool Stackable;
    //    public AnimationQueueItem(AnimationAction animationAction, bool stackable)
    //    {
    //        AnimationAction = animationAction;
    //        Stackable = stackable;
    //    }
    //}
    public List<AnimationAction> AnimationActionQueue = new List<AnimationAction>();
    public static bool IsAnimating { get { return ActiveAnimationCount > 0; } }
    public static int ActiveAnimationCount = 0;

    public bool CurrentAnimationIsStackable = false;

    // TODO: Check player lose state when this is called
    public Action OnAnimationFinish;

    public bool HasPlayerLost = false;

    public Action OnAllAnimationsFinished;
    public bool AnimationsDelayed = false;


    public void UpdateAnimations()
    {
        StartPerforming();


        if (AnimationsComplete())
        {
            DoAnimationCleanup();
        }
    }



    private void StartPerforming()
    {
        if (AnimationActionQueue.Count == 0)
        {
            if (View.Instance.TurnIsEnding && !View.Instance.WaitingForTurnBanner)
            {
                var endTurnAction = new EndTurnAction(Controller.Instance.CanonGameState.CurrentPlayer);
                Controller.Instance.CanonGameState.ActionHandler.AddAction(endTurnAction);
                View.Instance.WaitingForTurnBanner = true;
            }
            if (!IsAnimating) Controller.Instance.CheckForPlayerDeath();
            return;
        }

        if (AnimationsDelayed)
        {
            return;
        }

        // An animation that holds what follows (a trigger cue's beat) keeps everything after it waiting, even
        // stackable animations; anything already playing carries on.
        if (holdingAnimation != null)
        {
            // Safety cap: a hold must never stall the game (a cue's beat is a fraction of a second).
            if (Time.unscaledTime - holdingSince < MaxHoldSeconds) return;
            Debug.LogWarning("AnimationHandler: released a hold that ran over " + MaxHoldSeconds + "s (" + holdingAnimation.GetType().Name + ")");
            holdingAnimation = null;
        }

        // If a non-stackable animation is already playing and our next animation isn't stackable, early out
        bool nextActionIsStackable = AnimationActionQueue[0].Stackable;
        if (IsAnimating && (!nextActionIsStackable || !CurrentAnimationIsStackable)) return;

        //Debug.LogError("Start evaluating the first of " + AnimationActionQueue.Count + " animations");

        AnimationAction newAction = AnimationActionQueue[0];
        AnimationActionQueue.RemoveAt(0);
        ActiveAnimationCount++;
        
        if (newAction.Stackable)
        {
            CurrentAnimationIsStackable = true;
        }

        //Debug.LogError("Play: " + newAction.GetType().Name);
        if (newAction.HoldsFollowing)
        {
            holdingAnimation = newAction;
            holdingSince = Time.unscaledTime;
            newAction.Play(() =>
            {
                if (holdingAnimation == newAction) holdingAnimation = null;
                AnimationComplete();
            });
            return;
        }
        newAction.Play(AnimationComplete);
    }

    AnimationAction holdingAnimation;
    float holdingSince;
    const float MaxHoldSeconds = 3f;
    public void AnimationComplete()
    {
        //Debug.LogError("Animation Complete");
        ActiveAnimationCount--;
        //IsAnimating = false;
        if (ActiveAnimationCount <= 0) CurrentAnimationIsStackable = false;

        OnAnimationFinish?.Invoke();
    }

    /// <summary>The fight is over: nothing still waiting is shown. What's already playing finishes by itself.</summary>
    public void DropQueued()
    {
        AnimationActionQueue.Clear();
        holdingAnimation = null;
    }

    private void DoAnimationCleanup()
    {
        OnAllAnimationsFinished?.Invoke();
        OnAllAnimationsFinished = null;
    }

    public void AddGameActionToQueue(GameAction gameAction, bool backOfQueue = true)
    {
        //int index = backOfQueue ? AnimationActionQueue.Count : 0;
        CueLibrary.DecorateForView(gameAction);
        List<AnimationAction> animationActions = gameAction.GetAnimationActions();
        CueLibrary.DecorateAnimations(gameAction, animationActions);
        // A triggered ability's flash and sound play just before its first visible result.
        AnimationAction cueAnimation = gameAction.Cue?.TakeAnimationForPlacement(animationActions.Find(a => a != null));
        if (cueAnimation != null)
        {
            // Plays first for this action, so it carries the action's trinket flare (MarkSourceTriggered).
            cueAnimation.GameAction = gameAction;
            animationActions.Insert(0, cueAnimation);
        }
        if (!backOfQueue) animationActions.Reverse();

        AnimationAction playsFirst = null;
        foreach (AnimationAction animationAction in animationActions)
        {
            if (animationAction == null) continue;

            if (backOfQueue)
            {
                if (playsFirst == null)
                    playsFirst = animationAction;
                AnimationActionQueue.Add(animationAction);
            }
            else
            {
                playsFirst = animationAction;
                AnimationActionQueue.Insert(0, animationAction);
            }
            //AnimationActionQueue.Insert(index, animationStackItem);
        }

        if (playsFirst != null)
        {
            if (gameAction.SourceEffect != null)
                playsFirst.MarkSourceTriggered = true;
            return;
        }

        if (gameAction.SourceEffect == null)
            return;

        AnimationAction marker = new MarkSourceTriggeredAnimation(gameAction);
        if (backOfQueue)
            AnimationActionQueue.Add(marker);
        else
            AnimationActionQueue.Insert(0, marker);
    }

    public void AddAnimationActionToQueue(AnimationAction animationAction, bool immediate = false)
    {
        if (immediate)
        {
            AnimationActionQueue.Insert(0, animationAction);
        }
        else
        {
            AnimationActionQueue.Add(animationAction);
        }
    }

    // Starts an animation now, even if another one is already playing. A non-stackable one
    // keeps later queued animations from starting until it finishes.
    public void PlayAlongsideCurrent(AnimationAction animationAction)
    {
        if (animationAction == null)
            return;

        CurrentAnimationIsStackable = animationAction.Stackable;
        ActiveAnimationCount++;
        animationAction.Play(AnimationComplete);
    }

    /// <summary>
    /// Removes and returns queued animations that satisfy <paramref name="match"/>, scanning from the front of the
    /// queue and stopping at the first animation that satisfies <paramref name="stopAt"/>.
    /// The caller becomes responsible for playing them.
    /// </summary>
    public List<AnimationAction> TakeQueuedAnimations(Predicate<AnimationAction> match, Predicate<AnimationAction> stopAt)
    {
        List<AnimationAction> taken = new List<AnimationAction>();
        for (int i = 0; i < AnimationActionQueue.Count; i++)
        {
            AnimationAction animationAction = AnimationActionQueue[i];
            if (stopAt(animationAction)) break;
            if (!match(animationAction)) continue;

            taken.Add(animationAction);
            AnimationActionQueue.RemoveAt(i);
            i--;
        }
        return taken;
    }

    public bool AnimationsComplete()
    {
        return (!IsAnimating && AnimationActionQueue.Count == 0);
    }

}