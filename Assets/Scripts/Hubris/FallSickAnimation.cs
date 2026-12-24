using System;
using System.Collections.Generic;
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
        // The Far-Shooter's mark is an arrow; a prayer and the spread are only the air going bad.
        if (GameAction != null && GameAction.SourceEffect is FarShooterEffectDef)
        {
            HubrisSounds.Loose();
            Missiles.ShootArrow(view, 0f, () => { HubrisSounds.ArrowHit(); Sicken(view); });
            return;
        }
        Sicken(view);
    }

    void Sicken(ViewFollower view)
    {
        SickHaze.Show(view);
        HubrisSounds.FallSick();
        Sequence wait = new Sequence();
        wait.Add(new Tween(_ => { }, 0, 1, Seconds));
        wait.Add(new SequenceAction(CallCallback));
        wait.Start();
    }

    protected override void Log() => Debug.LogWarning("FallSickAnimation: " + follower.GetName());
}

/// <summary>The sickness burns at the start of the enemy's turn: the haze thickens just before the damage shows.</summary>
public class SicknessBurnsAnimation : AnimationAction
{
    const float Seconds = 0.3f;
    readonly List<Follower> sick;

    public SicknessBurnsAnimation(GameAction gameAction, List<Follower> sick) : base(gameAction)
    {
        this.sick = sick;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        if (!SickHaze.Surge(sick))
        {
            CallCallback();
            return;
        }
        HubrisSounds.FallSick();
        Sequence wait = new Sequence();
        wait.Add(new Tween(_ => { }, 0, 1, Seconds));
        wait.Add(new SequenceAction(CallCallback));
        wait.Start();
    }

    protected override void Log() => Debug.LogWarning("SicknessBurnsAnimation: " + sick.Count);
}

/// <summary>Arrows of Smintheus: a golden arrow into every sick follower of the caster's enemy, all at once.</summary>
public class SmintheusVolleyVfx : VfxEffect
{
    readonly Player enemy;

    public SmintheusVolleyVfx(Player enemy)
    {
        this.enemy = enemy;
        QueueHold = 0.28f; // the flight: the damage shows as they land
    }

    public override void Play(VfxContext context, Action onComplete)
    {
        List<ViewFollower> targets = SickHaze.Showing(enemy);
        if (targets.Count > 0)
            HubrisSounds.Loose();
        bool heard = false;
        foreach (ViewFollower view in targets)
            Missiles.ShootArrow(view, UnityEngine.Random.Range(0f, 0.06f), () =>
            {
                if (!heard) HubrisSounds.ArrowHit();
                heard = true;
            });
        CompleteAfterHold(onComplete);
    }
}
