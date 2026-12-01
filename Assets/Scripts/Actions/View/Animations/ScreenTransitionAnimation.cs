using System;
using UnityEngine;

/// <summary>
/// The fade through black between screens. Every screen change goes through this, in three phases:
/// <list type="number">
/// <item><b>Cover</b>: the Blank screen fades in over everything (<see cref="FadeOutDuration"/>).</item>
/// <item><b>Swap</b>: under full black, <c>halfwayAction</c> switches screens, then every screen fade still in
/// progress is snapped to its end so nothing is half-faded when the cover lifts. Held for
/// <see cref="HalfwayPauseDuration"/>.</item>
/// <item><b>Reveal</b>: the Blank fades out (<see cref="FadeInDuration"/>).</item>
/// </list>
/// From construction (it may wait in the animation queue) until the reveal ends, <see cref="InputGuard"/> blocks
/// clicks and <see cref="HoverGate"/> keeps hover popups off.
/// </summary>
public class ScreenTransitionAnimation : AnimationAction
{
    public const float HalfwayPauseDuration = 0.25f;

    /// <summary>How long the cover takes to fade in. Defaults to <see cref="Screen.ScreenChangeDuration"/>.</summary>
    public float FadeOutDuration = -1f;
    /// <summary>How long the cover takes to lift. Defaults to <see cref="Screen.ScreenChangeDuration"/>.</summary>
    public float FadeInDuration = -1f;

    private readonly Action halfwayAction;
    private readonly Action onFinishAction;
    private readonly Action onStartAction;
    private bool holdingInputLock;
    private Screen cover;

    public ScreenTransitionAnimation(GameAction gameAction, Action halfwayAction = null, Action onFinishAction = null, Action onStartAction = null) : base(gameAction)
    {
        this.halfwayAction = halfwayAction;
        this.onFinishAction = onFinishAction;
        this.onStartAction = onStartAction;

        // Lock input from the moment the transition is requested (it may wait in the animation
        // queue) until the new screen is revealed, so repeat clicks can't queue it twice.
        InputGuard.BeginTransition();
        holdingInputLock = true;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        InputGuard.RefreshTransition();

        if (FadeOutDuration <= 0f) FadeOutDuration = Screen.ScreenChangeDuration;
        if (FadeInDuration <= 0f) FadeInDuration = Screen.ScreenChangeDuration;

        Invoke(onStartAction, "start");

        ScreenHandler.Instance.TryGetScreen(ScreenName.Blank, out cover);
        ScreenHandler.Instance.KeepFadeCoverOnTop();
        if (cover != null)
            cover.SetFadeDuration(FadeOutDuration);
        ScreenHandler.Instance.ShowScreen(ScreenName.Blank, false, false);

        Sequence sequence = new Sequence();
        sequence.Add(new Tween(Wait, 0, 1, FadeOutDuration));
        sequence.Add(new SequenceAction(Swap));
        sequence.Add(new Tween(Wait, 0, 1, HalfwayPauseDuration));
        sequence.Add(new SequenceAction(Reveal));
        sequence.Add(new Tween(Wait, 0, 1, FadeInDuration));
        sequence.Add(new SequenceAction(Finish));
        sequence.Add(new SequenceAction(CallCallback));
        sequence.Start();
    }

    private void Wait(float progress)
    {
    }

    private void Swap()
    {
        InputGuard.RefreshTransition();

        // The tween and the cover's own fade run on the same clock but can land a frame apart; make sure
        // the screen is fully black before anything changes under it.
        if (cover != null)
            cover.SnapFade();

        Invoke(halfwayAction, "halfway");

        ScreenHandler.Instance.SnapFades(cover);
    }

    private void Reveal()
    {
        InputGuard.RefreshTransition();

        if (cover != null)
            cover.SetFadeDuration(FadeInDuration);
        ScreenHandler.Instance.HideScreen(ScreenName.Blank, false);
    }

    private void Finish()
    {
        if (cover != null)
            cover.SnapFade();

        ReleaseInputLock();
        Invoke(onFinishAction, "finish");
    }

    private void ReleaseInputLock()
    {
        if (!holdingInputLock) return;
        holdingInputLock = false;
        InputGuard.EndTransition();
    }

    // A callback that throws must not stop the sequence: the screen would stay black with input locked.
    private static void Invoke(Action action, string phase)
    {
        if (action == null) return;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Debug.LogError($"ScreenTransitionAnimation: the {phase} callback threw; the transition carries on.\n{exception}");
        }
    }

    protected override void Log()
    {
    }
}
