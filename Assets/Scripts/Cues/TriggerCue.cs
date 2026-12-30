using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One firing of a follower's triggered ability, for presentation only (canon game, never in AI simulations):
/// the follower flashes, its cue sound plays and the queue holds for a short beat, just before what the ability did.
/// ActionHandler opens one per trigger scope and stamps the actions added inside it (see Cues/CLAUDE.md).
///
/// Where it lands in the animation queue: right before the animations of its first action (its visible result). An
/// ability that acted without an action of its own (a reward stored for next turn) plays right after the action that
/// caused it; one whose actions all failed plays once they have run. A follower's own On Death cue is placed the
/// moment it fires, so it plays after the lethal damage and before the death animation. A cue whose ability did
/// nothing (no actions, no delayed reward) never plays.
/// </summary>
public class TriggerCue
{
    /// <summary>Turns trigger cues off (CueTestBench uses it to time combos with and without them). Never set in game.</summary>
    public static bool Disabled;

    public const string StartOfTurn = "StartOfTurn";
    public const string EndOfTurn = "EndOfTurn";

    public readonly Follower Source;
    public readonly string SourceName;
    public readonly string Trigger;
    /// <summary>The ability's effect def class (keyword-like abilities resolve by it, e.g. LifeSiphonEffectDef).</summary>
    public readonly string EffectDefName;
    public readonly bool ViaAlly;
    public readonly GameAction CausingAction;
    public readonly List<GameAction> Actions = new List<GameAction>();

    public bool Acted { get; private set; }
    public bool Placed { get; private set; }

    TriggerCueAnimation animation;
    bool placedOnOpen;
    bool closed;
    int pendingActions;
    CueDef def;

    public TriggerCue(Follower source, string trigger, bool viaAlly, GameAction causingAction, string effectDefName = null)
    {
        Source = source;
        SourceName = source != null ? source.GetType().Name : "";
        Trigger = trigger;
        EffectDefName = effectDefName;
        ViaAlly = viaAlly;
        CausingAction = causingAction;
    }

    public CueDef Def => def ??= CueLibrary.Resolve(this);

    bool PlacesOnOpen => Trigger == nameof(EffectTrigger.OnDeath) && !ViaAlly;

    static AnimationHandler Queue => View.Instance != null ? View.Instance.AnimationHandler : null;

    public void Open()
    {
        if (Disabled)
        {
            Placed = true;
            return;
        }
        if (!PlacesOnOpen || Queue == null)
            return;

        // Overlays the lethal damage animation, flashing a moment into it, and holds the death animation back.
        animation = new TriggerCueAnimation(this) { Stackable = true, PreDelay = TriggerCueAnimation.OwnDeathDelay };
        Queue.AddAnimationActionToQueue(animation);
        Placed = true;
        placedOnOpen = true;
    }

    public void AddAction(GameAction action)
    {
        action.Cue = this;
        Actions.Add(action);
        pendingActions++;
        Acted = true;
    }

    /// <summary>One of this cue's actions has executed. If none of them queued an animation, place the cue now.</summary>
    public void ActionExecuted()
    {
        pendingActions--;
        if (closed && pendingActions <= 0)
            PlaceNow();
    }

    /// <summary>For abilities that act without an action of their own right now (a reward stored for next turn).</summary>
    public void MarkActed()
    {
        Acted = true;
    }

    /// <summary>
    /// Called by AnimationHandler when one of this cue's actions queues its animations (firstResult: the first of
    /// them, or null). The cue overlays running stackable animations (deaths, damage numbers, tokens) so combos keep
    /// their pace, unless its result is itself a blocking animation (a projectile), when it waits so the flash sits
    /// right before the shot.
    /// </summary>
    public AnimationAction TakeAnimationForPlacement(AnimationAction firstResult)
    {
        if (Placed)
            return null;

        Placed = true;
        animation ??= new TriggerCueAnimation(this);
        animation.Stackable = firstResult == null || firstResult.Stackable;
        return animation;
    }

    /// <summary>Scope closed. Returns true when the cue still has to be placed after its causing action.</summary>
    public bool Close()
    {
        closed = true;
        if (!Acted)
        {
            if (placedOnOpen && animation != null)
                Queue?.AnimationActionQueue.Remove(animation);
            Placed = true;
            return false;
        }

        if (Placed)
            return false;

        // Its actions place it when they animate (or once they have all run).
        if (Actions.Count > 0)
        {
            if (pendingActions <= 0)
                PlaceNow();
            return false;
        }

        if (CausingAction == null)
        {
            PlaceNow();
            return false;
        }

        return true;
    }

    public void PlaceNow()
    {
        if (Placed || Queue == null)
            return;

        Placed = true;
        animation ??= new TriggerCueAnimation(this) { Stackable = true };
        Queue.AddAnimationActionToQueue(animation);
    }
}

/// <summary>A triggered ability's flash: the source follower glows votive gold and pulses, its sound plays, a beat.</summary>
public class TriggerCueAnimation : AnimationAction
{
    readonly TriggerCue cue;

    /// <summary>A follower's own On Death cue waits this long into the lethal damage before flashing.</summary>
    public const float OwnDeathDelay = 0.15f;
    public float PreDelay;

    public TriggerCueAnimation(TriggerCue cue) : base(null)
    {
        this.cue = cue;
        HoldsFollowing = true;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        float delay = PreDelay * (View.Instance != null && !View.Instance.IsHumansTurn ? 1.25f : 1f);
        if (delay > 0f)
            CuePlayer.Hold(delay, Fire);
        else
            Fire();
    }

    void Fire()
    {
        try
        {
            FireCue();
        }
        catch (Exception exception)
        {
            // Presentation must never stall the queue.
            Debug.LogException(exception);
            CallCallback();
        }
    }

    void FireCue()
    {
        CueDef def = cue.Def;
        int repeat = CuePlayer.Play(def.Sound);

        ViewFollower view = null;
        if (cue.Source != null && View.Instance != null)
            View.Instance.TryGetViewFollower(cue.Source, out view);

        float hold = CuePlayer.Beat(repeat) * def.BeatScale;
        if (view != null && def.Flash)
        {
            float pulse = TriggerFlash.Play(view, repeat);
            // A dying follower's card is about to be moved by its death animation: let the pulse finish first.
            if (!cue.Source.Alive)
                hold = Mathf.Max(hold, pulse);
        }

        if (def.Extra != null)
            hold = Mathf.Max(hold, def.Extra(cue, view));

        CuePlayer.Hold(hold, CallCallback);
    }

    protected override void Log()
    {
        Debug.LogWarning("TriggerCueAnimation: " + cue.SourceName + " " + cue.Trigger + " -> " + cue.Def.Sound);
    }
}

/// <summary>The trigger flash on a card: a votive-gold flare of its glow and a small scale pulse of its CardHolder.</summary>
public static class TriggerFlash
{
    public const float FlareDuration = 0.45f;
    const float PulseDuration = 0.22f;
    const float PulseScale = 1.07f;

    class PulseState
    {
        public Vector3 Resting;
        public int Running;
    }

    static readonly Dictionary<Transform, PulseState> pulses = new Dictionary<Transform, PulseState>();

    /// <summary>Returns the pulse's length in seconds.</summary>
    public static float Play(ViewCard view, int repeat = 0)
    {
        if (view == null)
            return 0f;

        HighlightPalette palette = HighlightPalette.Instance;
        TriggerFlashStyle style = palette != null ? palette.TriggerFlash : TriggerFlashStyle.Paint;
        if (style != TriggerFlashStyle.Glow)
            PaintFrame(view, repeat);
        if (style != TriggerFlashStyle.Paint && view.CardHighlightEffect != null)
        {
            if (palette != null && palette.Triggered != null)
                view.CardHighlightEffect.Flare(palette.Triggered, FlareDuration);
            else
                view.CardHighlightEffect.Flare();
        }

        Transform holder = view.CardHolder != null ? view.CardHolder.transform : null;
        if (holder == null)
            return 0f;

        // Repeats in a fast chain pulse a little less, so a combo reads as a ripple rather than a shake.
        float amount = (PulseScale - 1f) * Mathf.Max(0.45f, Mathf.Pow(0.8f, repeat));
        return Pulse(holder, 1f + amount, PulseDuration);
    }

    // ------------------------------------------------------------------------------------------ painted ---
    // The trigger tier of the painted language (a ritual strikes, a spell lands, an ability marks its card): votive-gold
    // strokes chase each other round the card's edge from one corner and char away, like a brush ticking the card.
    // No ring, no motion, no light: triggers come in chains, so they stay small and quick.
    const string FrameStrokes = "Images/Particles/Gold";
    const int FrameStrokeCount = 22;
    const float FrameSweep = 0.16f;        // first stroke to last, round the card
    const float FrameStrokePaint = 0.04f;
    const float FrameStrokeHold = 0.1f;
    const float FrameStrokeWipe = 0.28f;
    const float FrameStrokeSize = 0.3f;   // authoring units (CueVfxUtil.Unit)
    const float FrameOutset = 0.03f;       // of the card's width, just outside its edge
    const float FrameDrift = 0.25f;
    const int RoundStrokeCount = 14;
    const float RoundStrokeSize = 0.24f;

    static void PaintFrame(ViewCard view, int repeat)
    {
        BoxCollider box = view.GetComponentInChildren<BoxCollider>();
        Camera cam = Camera.main;
        if (box == null || cam == null)
            return;
        Vector3 right = cam.transform.right, up = cam.transform.up;
        // A row that has just closed up has moved its cards, but not yet their colliders
        Physics.SyncTransforms();
        Vector3 centre = box.bounds.center;
        float halfWidth = box.bounds.extents.x * (1f + FrameOutset);
        float halfHeight = box.bounds.extents.y + box.bounds.extents.x * FrameOutset;
        float perimeter = 4f * (halfWidth + halfHeight);
        // From one of the corners (as fractions of the way round from the top-left)
        float[] corners = { 0f, halfWidth * 2f / perimeter, 0.5f, 0.5f + halfWidth * 2f / perimeter };
        float from = corners[UnityEngine.Random.Range(0, corners.Length)];
        PaintAround(view.transform, centre, repeat, FrameStrokeCount, FrameStrokeSize, u =>
        {
            Vector3 point = RectPoint(from + u, halfWidth, halfHeight, perimeter, right, up, out Vector3 tangent);
            return (point, tangent);
        });
    }

    /// <summary>
    /// The trigger tier round something round (a trinket, a ritual buff): the same votive-gold strokes chasing round
    /// a circle of `radius` (world) about `centre`, following `follow`.
    /// </summary>
    public static void PaintRound(Transform follow, Vector3 centre, float radius, int repeat = 0)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Vector3 right = cam.transform.right, up = cam.transform.up;
        float from = UnityEngine.Random.value;
        PaintAround(follow, centre, repeat, RoundStrokeCount, RoundStrokeSize, u =>
        {
            float a = (from + u) * Mathf.PI * 2f;
            Vector3 outward = right * Mathf.Cos(a) + up * Mathf.Sin(a);
            return (outward * radius, right * -Mathf.Sin(a) + up * Mathf.Cos(a));
        });
    }

    // Strokes chasing once round a closed shape on screen: shape(u) gives the offset from centre and the way round at
    // fraction u. One way or the other at random, painted over FrameSweep, lifted along the camera rays so they keep
    // their place on screen and draw in front of the thing they mark
    static void PaintAround(Transform follow, Vector3 centre, int repeat, int strokes, float strokeSize, Func<float, (Vector3, Vector3)> shape)
    {
        Camera cam = Camera.main;
        StrokeProjectileView painter = StrokeProjectileView.Create(FrameStrokes, false);
        if (painter == null || cam == null)
            return;
        painter.Follow(follow);

        // Repeats in a fast chain paint a lighter mark, so a combo reads as a ripple
        float weight = Mathf.Max(0.6f, Mathf.Pow(0.85f, repeat));
        int count = Mathf.Max(8, Mathf.RoundToInt(strokes * weight));
        float way = UnityEngine.Random.value < 0.5f ? 1f : -1f;
        float lift = CueVfxUtil.Lift * CueVfxUtil.Unit;
        for (int i = 0; i < count; i++)
        {
            float u = way * (i + UnityEngine.Random.Range(-0.15f, 0.15f)) / count;
            (Vector3 offset, Vector3 tangent) = shape(u - Mathf.Floor(u));
            Vector3 point = centre + offset;
            point += (cam.transform.position - point).normalized * lift;
            Vector3 direction = Quaternion.AngleAxis(UnityEngine.Random.Range(-6f, 6f), cam.transform.forward) * tangent * way;
            painter.PaintLater(FrameSweep * i / count, point, direction,
                strokeSize * weight * UnityEngine.Random.Range(0.85f, 1.15f), FrameStrokePaint, FrameStrokeHold, FrameStrokeWipe, FrameDrift);
        }
    }

    // A point at fraction u (wrapping) round a card-sized rectangle on screen, starting at its top-left corner and
    // going clockwise, and the way round there
    static Vector3 RectPoint(float u, float halfWidth, float halfHeight, float perimeter, Vector3 right, Vector3 up, out Vector3 tangent)
    {
        u -= Mathf.Floor(u);
        float d = u * perimeter;
        float w = 2f * halfWidth, h = 2f * halfHeight;
        if (d < w) { tangent = right; return right * (-halfWidth + d) + up * halfHeight; }
        d -= w;
        if (d < h) { tangent = -up; return right * halfWidth + up * (halfHeight - d); }
        d -= h;
        if (d < w) { tangent = -right; return right * (halfWidth - d) - up * halfHeight; }
        d -= w;
        tangent = up;
        return -right * halfWidth + up * (-halfHeight + d);
    }

    /// <summary>Scales the transform up and back over the duration; overlapping pulses share one resting scale.</summary>
    public static float Pulse(Transform target, float peakScale, float duration)
    {
        if (target == null)
            return 0f;

        if (!pulses.TryGetValue(target, out PulseState state))
        {
            state = new PulseState { Resting = target.localScale };
            pulses[target] = state;
        }
        state.Running++;

        Sequence sequence = new Sequence();
        sequence.Add(new Tween(t =>
        {
            if (target == null)
                return;
            target.localScale = state.Resting * Mathf.Lerp(1f, peakScale, Mathf.Sin(t * Mathf.PI));
        }, 0f, 1f, duration));
        sequence.Add(new SequenceAction(() =>
        {
            state.Running--;
            if (state.Running > 0)
                return;
            if (target != null)
                target.localScale = state.Resting;
            pulses.Remove(target);
        }));
        sequence.Start();
        return duration;
    }
}
