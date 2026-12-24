using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class StartFightAnimation : AnimationAction
{
    private string fightName;
    const float BufferSeconds = 0.1f;

    public StartFightAnimation(GameAction gameAction, string fightName) : base(gameAction)
    {
        this.fightName = fightName;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        FightBanner banner = View.Instance.FightNumberBanner;
        banner.SetText(fightName);
        SetDarkness(1f);

        // The name is painted on the black, then the board comes up as the paint goes.
        banner.Show(() =>
        {
            Sequence bufferSequence = new Sequence();
            bufferSequence.Add(new Tween(Wait, 0, 1, BufferSeconds));
            bufferSequence.Add(new SequenceAction(AnimationOver));
            bufferSequence.Add(new SequenceAction(CallCallback));
            bufferSequence.Start();
        });

        Sequence darknessSequence = new Sequence();
        darknessSequence.Add(new Tween(Wait, 0, 1, banner.PaintSeconds + banner.HoldSeconds));
        darknessSequence.Add(new Tween(SetDarkness, 1, 0, banner.WipeSeconds));
        darknessSequence.Start();
    }

    private void Wait(float progress)
    {

    }
    private void SetDarkness(float progress)
    {
        View.Instance.DarknessHandler.SetDarkness(progress);
    }

    protected override void Log()
    {
        Debug.LogWarning("ShowBannerAnimation: Moving Banner");
    }

    private void AnimationOver()
    {
        View.Instance.TurnIsEnding = false;
        View.Instance.DoingEndOfTurnActions = false;
        //Debug.LogWarning(attackerViewFollower.Follower.GetName() + " attacked " + attackAction.Target.GetName() + " Animation end");
    }
}
