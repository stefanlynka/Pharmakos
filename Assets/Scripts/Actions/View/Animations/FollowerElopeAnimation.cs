using System;
using UnityEngine;

/// <summary>
/// Aphrodite's Minor ritual (FollowerElopesAction): the follower and its closest enemy hop up off their rows, glide
/// together side by side, leaning in, then leap off the nearer side of the screen together, trailing painted hearts.
/// Neither dies, so there is no skull, dust or Bone token. Like FollowerDeathAnimation, the motion is applied to each
/// card's CardHolder (the root is placed by its battle row every frame) and undone before the cards go back to the pool.
/// Hearts: Resources/VFX/Materials/ParticleHearts (Tools/VFX/build_paint_hearts.py), sizes in CueVfxUtil.Unit.
/// </summary>
public class FollowerElopeAnimation : AnimationAction
{
    // Seconds on the human's turn; the AI's turn plays a little slower so the player can follow it.
    const float RiseDuration = 0.2f;
    const float MeetDuration = 0.32f;
    const float MeetPause = 0.12f;
    const float LeapDuration = 0.55f;
    const float AiTurnSlowdown = 1.25f;

    const float RiseHeight = 1.1f;          // in CueVfxUtil.Unit, out of the board
    const float SideBySide = 0.46f;         // each card's offset from the meeting point, in card widths
    const float LeanIn = 9f;                // degrees, toward each other once together
    const float LeapLean = 14f;             // degrees, toward where they're going
    const float FlyingSortingBoost = 200;   // drawn over every other card while airborne

    const string HeartMaterialPath = "VFX/Materials/ParticleHearts";
    const int HeartSheetTiles = 2;
    // Deep rose (Aphrodite's ramp), darkening to wine as they fade: warm, not pastel
    static readonly Color HeartColor = new Color(0.9f, 0.3f, 0.4f, 1f);
    static readonly Color HeartEndColor = new Color(0.45f, 0.06f, 0.16f, 0f);
    static Material heartMaterial;

    readonly Follower follower;
    readonly Follower partner;

    Card[] cards;
    ViewFollower[] views;
    Transform[] holders;
    Vector3[] holderLocalPositions;
    Quaternion[] holderLocalRotations;
    Vector3[] starts;
    Quaternion[] startRotations;
    Vector3[] meets;
    ParticleSystem[] trails;

    Vector3 lift;
    Vector3 meetCentre;
    Vector3 exitPoint;
    Vector3 leapControl;
    Vector3 cameraForward;
    float leapSide;

    public FollowerElopeAnimation(GameAction gameAction, Follower follower, Follower partner) : base(gameAction)
    {
        this.follower = follower;
        this.partner = partner;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        Camera cam = Camera.main;
        cards = new Card[] { follower, partner };
        views = new ViewFollower[2];
        int found = 0;
        for (int i = 0; i < 2; i++)
        {
            if (cards[i] != null && View.Instance.TryGetViewFollower(cards[i], out views[i]) && views[i].CardHolder != null)
                found++;
            else
                views[i] = null;
        }
        if (found == 0 || cam == null)
        {
            RemoveViews();
            CallCallback();
            return;
        }

        float pace = View.Instance.IsHumansTurn ? 1f : AiTurnSlowdown;
        float unit = CueVfxUtil.Unit;
        cameraForward = cam.transform.forward;

        holders = new Transform[2];
        holderLocalPositions = new Vector3[2];
        holderLocalRotations = new Quaternion[2];
        starts = new Vector3[2];
        startRotations = new Quaternion[2];
        meets = new Vector3[2];
        trails = new ParticleSystem[2];

        Vector3 boardUp = Vector3.zero;
        float cardWidth = 2.5f * unit;
        for (int i = 0; i < 2; i++)
        {
            if (views[i] == null) continue;
            Transform holder = views[i].CardHolder.transform;
            holders[i] = holder;
            holderLocalPositions[i] = holder.localPosition;
            holderLocalRotations[i] = holder.localRotation;
            starts[i] = holder.position;
            startRotations[i] = holder.rotation;
            boardUp += -views[i].transform.forward;   // cards face -Z, out of the board
            if (views[i].CardCollider != null)
                cardWidth = views[i].CardCollider.bounds.size.x;
            views[i].SetHandSortingOrder(SortingOrderOf(views[i]) + (int)FlyingSortingBoost);
        }
        boardUp = boardUp.sqrMagnitude > 0f ? boardUp.normalized : -cameraForward;
        lift = boardUp * (RiseHeight * unit);

        // They meet halfway, side by side across the screen, each keeping the side it came from.
        Vector3 right = cam.transform.right;
        meetCentre = views[0] != null && views[1] != null ? (starts[0] + starts[1]) * 0.5f : starts[views[0] != null ? 0 : 1];
        meetCentre += lift;
        float order = views[0] != null && views[1] != null ? Mathf.Sign(Vector3.Dot(starts[0] - starts[1], right)) : 0f;
        if (order == 0f) order = 1f;
        for (int i = 0; i < 2; i++)
            meets[i] = meetCentre + right * ((i == 0 ? order : -order) * SideBySide * cardWidth);

        // Then off the nearer side of the screen, up and away, at the meeting point's depth.
        Vector3 meetViewport = cam.WorldToViewportPoint(meetCentre);
        leapSide = meetViewport.x < 0.5f ? -1f : 1f;
        exitPoint = cam.ViewportToWorldPoint(new Vector3(leapSide < 0f ? -0.45f : 1.45f, 1.2f, meetViewport.z));
        leapControl = meetCentre + lift * 2.5f + (exitPoint - meetCentre) * 0.15f;

        for (int i = 0; i < 2; i++)
        {
            if (views[i] != null)
                trails[i] = CreateTrail(views[i], unit);
        }

        Sequence sequence = new Sequence();
        sequence.Add(new Tween(Rise, 0f, 1f, RiseDuration * pace));
        sequence.Add(new SequenceAction(StartTrails));
        sequence.Add(new Tween(Meet, 0f, 1f, MeetDuration * pace));
        sequence.Add(new SequenceAction(Together));
        sequence.Add(new Tween(_ => { }, 0f, 1f, MeetPause * pace));
        sequence.Add(new SequenceAction(() => View.Instance?.AudioHandler?.PlaySoundEffect(AudioHandler.SoundEffectType.Whoosh)));
        sequence.Add(new Tween(Leap, 0f, 1f, LeapDuration * pace));
        sequence.Add(new SequenceAction(Finish));
        sequence.Add(new SequenceAction(CallCallback));
        sequence.Start();
    }

    static int SortingOrderOf(ViewFollower view)
    {
        UnityEngine.Rendering.SortingGroup group = view.GetComponent<UnityEngine.Rendering.SortingGroup>();
        return group != null ? group.sortingOrder : 0;
    }

    // Both hop up off their rows.
    void Rise(float t)
    {
        float e = EaseOut(t);
        for (int i = 0; i < 2; i++)
        {
            if (holders[i] == null) continue;
            holders[i].position = starts[i] + lift * e;
            holders[i].rotation = startRotations[i];
        }
    }

    // ...glide together, leaning in.
    void Meet(float t)
    {
        float e = EaseInOut(t);
        for (int i = 0; i < 2; i++)
        {
            if (holders[i] == null) continue;
            holders[i].position = Vector3.Lerp(starts[i] + lift, meets[i], e);
            holders[i].rotation = Lean(i, LeanIn * e, 0f);
        }
    }

    void Together()
    {
        for (int i = 0; i < 2; i++)
        {
            if (holders[i] == null) continue;
            holders[i].position = meets[i];
            holders[i].rotation = Lean(i, LeanIn, 0f);
        }
        BurstHearts(meetCentre, 16);
    }

    // ...and leap off the screen together, faster and faster.
    void Leap(float t)
    {
        float e = t * t * (1.4f - 0.4f * t);
        Vector3 path = Bezier(meetCentre, leapControl, exitPoint, e);
        for (int i = 0; i < 2; i++)
        {
            if (holders[i] == null) continue;
            holders[i].position = path + (meets[i] - meetCentre);
            holders[i].rotation = Lean(i, LeanIn * (1f - e), LeapLean * Mathf.Clamp01(t * 3f));
        }
    }

    // Each card tips toward the other (i 0 sits on the side `order` put it) and both toward where they're going.
    Quaternion Lean(int index, float inward, float travel)
    {
        Vector3 toCentre = meetCentre - meets[index];
        float towardCentre = Vector3.Dot(toCentre, Camera.main != null ? Camera.main.transform.right : Vector3.right) > 0f ? -1f : 1f;
        float angle = towardCentre * inward - leapSide * travel;
        return Quaternion.AngleAxis(angle, cameraForward) * startRotations[index];
    }

    void Finish()
    {
        for (int i = 0; i < 2; i++)
        {
            if (trails[i] == null) continue;
            // The hearts already out finish drifting; the system destroys itself once they're gone.
            trails[i].transform.SetParent(null, true);
            trails[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        RemoveViews();
    }

    void RemoveViews()
    {
        if (View.Instance == null) return;

        for (int i = 0; i < 2; i++)
        {
            ViewFollower view = views != null ? views[i] : null;
            if (view == null) continue;

            if (holders != null && holders[i] != null)
            {
                holders[i].localPosition = holderLocalPositions[i];
                holders[i].localRotation = holderLocalRotations[i];
            }
            view.ClearHandLayering();

            // The fight may already have cleared this card once the screen went black.
            if (View.Instance.TryGetViewFollower(cards[i], out ViewFollower current) && current == view)
                View.Instance.RemoveViewCard(view);
        }
    }

    // ---- Hearts ----

    ParticleSystem CreateTrail(ViewFollower view, float unit)
    {
        GameObject trailObject = new GameObject("EloperHearts");
        trailObject.layer = view.gameObject.layer;
        trailObject.transform.SetParent(view.CardHolder.transform, false);

        ParticleSystem particles = trailObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ConfigureHearts(particles, view, unit, 0, -1);

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.55f * unit;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 0f;
        return particles;
    }

    void StartTrails()
    {
        float unit = CueVfxUtil.Unit;
        foreach (ParticleSystem trail in trails)
        {
            if (trail == null) continue;
            ParticleSystem.EmissionModule emission = trail.emission;
            emission.rateOverTime = 18f;
            emission.rateOverDistance = 1.6f / unit;
            trail.Play();
        }
    }

    void BurstHearts(Vector3 position, int count)
    {
        ViewFollower anchor = views[0] != null ? views[0] : views[1];
        if (anchor == null) return;

        float unit = CueVfxUtil.Unit;
        GameObject burstObject = new GameObject("EloperHeartBurst");
        burstObject.layer = anchor.gameObject.layer;
        burstObject.transform.position = position;
        ParticleSystem particles = burstObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ConfigureHearts(particles, anchor, unit, count, 1);

        ParticleSystem.MainModule main = particles.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * unit, 5f * unit);

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.9f * unit;
        shape.rotation = Quaternion.LookRotation(cameraForward).eulerAngles;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 1.2f;
        drag.multiplyDragByParticleSize = false;
        drag.multiplyDragByParticleVelocity = false;

        particles.Play();
    }

    // sortingOffset: -1 draws under the flying cards (a trail coming out from behind them), 1 over them
    static void ConfigureHearts(ParticleSystem particles, ViewFollower view, float unit, int burst, int sortingOffset)
    {
        ParticleSystem.MainModule main = particles.main;
        main.loop = burst == 0;
        main.playOnAwake = false;
        main.duration = burst == 0 ? 5f : 0.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f * unit, 0.8f * unit);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f * unit, 1f * unit);
        // Upright on screen, give or take a tilt: an upside-down heart reads as something else
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        main.startColor = Color.white;
        main.maxParticles = 200;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(HeartColor, 0f), new GradientColorKey(HeartColor, 0.4f), new GradientColorKey(HeartEndColor, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.55f)));

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sharedMaterial = HeartMaterial();
        UnityEngine.Rendering.SortingGroup group = view.GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (group != null)
        {
            particleRenderer.sortingLayerID = group.sortingLayerID;
            particleRenderer.sortingOrder = group.sortingOrder + (int)FlyingSortingBoost + sortingOffset;
        }

        ParticleSystem.TextureSheetAnimationModule sheet = particles.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = HeartSheetTiles;
        sheet.numTilesY = HeartSheetTiles;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, HeartSheetTiles * HeartSheetTiles - 0.001f);
        sheet.cycleCount = 1;
    }

    static Material HeartMaterial()
    {
        if (heartMaterial != null) return heartMaterial;

        heartMaterial = Resources.Load<Material>(HeartMaterialPath);
        if (heartMaterial == null)
        {
            Debug.LogWarning("FollowerElopeAnimation: missing Resources/" + HeartMaterialPath + "; using the paint dabs.");
            heartMaterial = ParticleBurstVfx.GetDefaultMaterial();
        }
        return heartMaterial;
    }

    // ---- Curves ----

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    static float EaseOut(float t)
    {
        float r = 1f - Mathf.Clamp01(t);
        return 1f - r * r * r;
    }

    static float EaseInOut(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    protected override void Log()
    {
        Debug.LogWarning("FollowerElopeAnimation: " + (follower != null ? follower.GetName() : "?") + " runs away with "
            + (partner != null ? partner.GetName() : "?"));
    }
}
