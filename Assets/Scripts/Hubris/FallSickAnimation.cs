using System;
using UnityEngine;

/// <summary>A follower falls Sick: the haze gathers on it and stays while it's on the board.</summary>
public class FallSickAnimation : AnimationAction
{
    const float Seconds = 0.45f;
    readonly Follower follower;

    public FallSickAnimation(GameAction gameAction, Follower follower) : base(gameAction)
    {
        this.follower = follower;
        Stackable = true; // a spread to both neighbours reads as one step
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        if (!View.Instance.TryGetViewFollower(follower, out ViewFollower view))
        {
            CallCallback();
            return;
        }
        SickHaze.Show(view);
        HubrisSounds.FallSick();
        Sequence wait = new Sequence();
        wait.Add(new Tween(_ => { }, 0, 1, Seconds));
        wait.Add(new SequenceAction(CallCallback));
        wait.Start();
    }

    protected override void Log() => Debug.LogWarning("FallSickAnimation: " + follower.GetName());
}
