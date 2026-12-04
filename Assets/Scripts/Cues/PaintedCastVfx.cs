using System;
using UnityEngine;

/// <summary>Where a painted spell lands.</summary>
public enum PaintedCastLanding
{
    /// <summary>A painted comet flies from the cast card to the target (a follower, a portrait).</summary>
    Target,
    /// <summary>The spell strikes on its own card in the play zone (spells aimed at their caster: Scry).</summary>
    Card,
    /// <summary>A comet flies to the middle of the board and strikes there, larger (spells that hit every follower).</summary>
    Board,
    /// <summary>A comet flies to the middle of the target player's row (the caster's if the target is a follower of
    /// theirs, or none) and strikes along it: summons.</summary>
    Row,
}

/// <summary>
/// A spell cast in the painted language of the rituals, an Event-tier echo of a ritual invocation (Docs/StyleGuide.md
/// "Effects (VFX)"): strokes gather onto the cast card, a painted comet flies to the target, and on landing the spell's
/// motion (PaintMotions.cs) plays there with a small enso painted round it and a short flare of real light. Colour is
/// a stroke set chosen by what the spell means (every spell costs Gold, so the cost says nothing). Set up per spell in
/// SpellCues. The queue moves on just after the landing, so the spell's stat changes follow the strike.
/// </summary>
public class PaintedCastVfx : VfxEffect
{
    public string StrokeSet = "Gold";
    public PaintMotion Motion = PaintMotion.Burst;
    public PaintedCastLanding Landing = PaintedCastLanding.Target;
    /// <summary>The motion and the enso at the landing. Off when Then carries the strike itself (Drown's flood).</summary>
    public bool Strike = true;
    /// <summary>A cue (CuePlayer id) on landing: the damage spells keep their projectile's impact sound.</summary>
    public string ImpactSound;
    /// <summary>An effect of the spell's own, played on the landing with the same source and target (Panic's fear,
    /// Drown's flood); the queue waits for its hold too.</summary>
    public Func<VfxEffect> Then;

    public PaintedCastVfx()
    {
        QueueHold = PaintedCastRun.Gather + PaintedCastRun.Flight + 0.08f;
    }

    /// <summary>Seconds from the start to the landing.</summary>
    public float LandsAt => Landing == PaintedCastLanding.Card ? PaintedCastRun.Gather : PaintedCastRun.Gather + PaintedCastRun.Flight;

    public override void Play(VfxContext context, Action onComplete)
    {
        GameObject go = new GameObject("PaintedCast " + StrokeSet + " " + Motion);
        PaintedCastRun run = go.AddComponent<PaintedCastRun>();
        VfxEffect then = Then?.Invoke();
        run.Begin(this, context, then);
        float hold = LandsAt + (then != null ? then.QueueHold : QueueHold - PaintedCastRun.Gather - PaintedCastRun.Flight);
        CompleteAfter(hold, onComplete);
    }
}

/// <summary>Runs one PaintedCastVfx: gather, flight, strike, linger. Removes itself when done. View code only.</summary>
public class PaintedCastRun : MonoBehaviour
{
    // Timeline (seconds)
    public const float Gather = 0.2f;     // strokes spiral onto the cast card
    public const float Flight = 0.26f;    // the comet's flight to the target
    const float Lifetime = 2.2f;

    // Sizes in world units (a board card is ~6.6 wide, ~9.4 tall)
    const float GatherRadius = 1.5f;      // authoring units (CueVfxUtil.Unit), round the cast card
    const int GatherStrokes = 7;
    const float MotionRadius = 7f;
    const float BoardMotionRadius = 12f;
    const float RowMotionRadius = 10f;
    const float MotionCount = 0.75f;
    const float MotionStrokeScale = 1.15f;
    const float MotionLinger = 0.05f;
    const float RingSize = 18f;           // round a follower, just clear of its corner numbers
    const float CardRingSize = 16f;       // frames the cast card in the play zone
    const float BoardRingSize = 34f;
    const float RowRingSize = 26f;
    const float RingAlpha = 0.6f;         // sits back behind the motion, so it frames rather than covers
    const float PlaneLift = 0.6f;         // keeps the ring just off the board
    const float ArcHeight = 0.3f;         // of the flight's length, up the screen

    // Light: an Event-tier flare, well under a ritual's (range 48, peak 1600)
    const float LightRange = 24f;
    const float LightPeak = 420f;
    const float LightHeight = 8f;

    const string StrokeSetPath = "Images/Particles/";
    const string StrokeMaterialPath = "VFX/Materials/BrushStroke";
    const string PaintShapePath = "Images/RitualFX/Paint/";
    const int SortingOrder = 8900;        // just under a ritual's shapes
    static readonly int StrokeOrderTexId = Shader.PropertyToID("_StrokeOrderTex");

    PaintedCastVfx fx;
    VfxContext context;
    VfxEffect then;
    string folder;
    float elapsed;
    bool launched, landed;
    float landedAt = -1f;

    Vector3 sourcePoint, landPoint, planePoint, control;
    Quaternion ringRotation;
    float ringSize;
    StrokeProjectileView comet;
    SpriteRenderer ring;
    float ringSeed;
    Light flare;

    public void Begin(PaintedCastVfx effect, VfxContext context, VfxEffect then = null)
    {
        fx = effect;
        this.context = context;
        this.then = then;
        folder = StrokeSetPath + effect.StrokeSet;

        Camera cam = Camera.main;
        ViewTarget source = context.Source != null ? context.Source : context.Target;
        sourcePoint = CueVfxUtil.Point(source);

        Vector3 anchor;
        Quaternion plane = context.Field != null ? context.Field.rotation : Quaternion.identity;
        switch (effect.Landing)
        {
            case PaintedCastLanding.Card:
                landPoint = sourcePoint;
                anchor = source != null ? source.transform.position : sourcePoint;
                // The card stands toward the camera, so its ring faces the camera too
                plane = cam != null ? Quaternion.LookRotation(landPoint - cam.transform.position, cam.transform.up) : plane;
                break;
            case PaintedCastLanding.Board:
                anchor = BoardMiddle(context);
                landPoint = anchor + (cam != null ? (cam.transform.position - anchor).normalized : Vector3.back) * (CueVfxUtil.Lift * CueVfxUtil.Unit);
                break;
            case PaintedCastLanding.Row:
                anchor = RowMiddle(context, source);
                landPoint = anchor + (cam != null ? (cam.transform.position - anchor).normalized : Vector3.back) * (CueVfxUtil.Lift * CueVfxUtil.Unit);
                break;
            default:
                ViewTarget target = context.Target != null ? context.Target : source;
                landPoint = CueVfxUtil.Point(target);
                anchor = target != null ? target.transform.position : landPoint;
                break;
        }

        Vector3 toCam = cam != null ? (cam.transform.position - anchor).normalized : Vector3.back;
        planePoint = anchor + toCam * PlaneLift;
        ringRotation = plane;
        ringSize = effect.Landing == PaintedCastLanding.Board ? BoardRingSize
            : effect.Landing == PaintedCastLanding.Row ? RowRingSize
            : effect.Landing == PaintedCastLanding.Card ? CardRingSize : RingSize;

        Vector3 screenUp = CueVfxUtil.ScreenUp();
        control = Vector3.Lerp(sourcePoint, landPoint, 0.5f) + screenUp * (Vector3.Distance(sourcePoint, landPoint) * ArcHeight);

        PaintGather();
        if (effect.Strike)
            CreateRing();
        CreateLight(toCam);
    }

    // Strokes spiral in onto the cast card from round it, as onto a ritual's sigil
    void PaintGather()
    {
        StrokeProjectileView painter = StrokeProjectileView.Create(folder, false);
        if (painter == null)
            return;
        Camera cam = Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 up = CueVfxUtil.ScreenUp();
        float radius = GatherRadius * CueVfxUtil.Unit;
        float start = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < GatherStrokes; i++)
        {
            Vector3 outward = Quaternion.AngleAxis(start + i * 360f / GatherStrokes, forward) * up;
            Vector3 inward = Quaternion.AngleAxis(-50f, forward) * -outward;
            painter.Paint(sourcePoint + outward * radius, inward, UnityEngine.Random.Range(0.5f, 0.7f),
                0.05f + 0.015f * i, 0.04f, 0.2f, GatherRadius * 1.6f);
        }
    }

    void CreateRing()
    {
        string set = fx.StrokeSet;
        string shape = UnityEngine.Random.value < 0.5f ? "RingA" : "RingB";
        Sprite sprite = Resources.Load<Sprite>(PaintShapePath + set + "/" + shape);
        if (sprite == null)
            sprite = Resources.Load<Sprite>(PaintShapePath + "Gold/" + shape);
        Material material = Resources.Load<Material>(StrokeMaterialPath + set + "Ritual");
        if (material == null)
            material = Resources.Load<Material>(StrokeMaterialPath + "GoldRitual");
        if (sprite == null || material == null)
            return;

        GameObject go = new GameObject("PaintRing");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(planePoint, ringRotation * Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)));
        ring = go.AddComponent<SpriteRenderer>();
        ring.sprite = sprite;
        ring.sharedMaterial = material;
        ring.sortingOrder = SortingOrder;
        Texture2D orderMap = Resources.Load<Texture2D>(PaintShapePath + "Order/" + shape);
        if (orderMap != null)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            ring.GetPropertyBlock(block);
            block.SetTexture(StrokeOrderTexId, orderMap);
            ring.SetPropertyBlock(block);
        }
        ringSeed = UnityEngine.Random.value;
        SetRing(0f, 0f, 0f);
    }

    // Paint is flat; its light is real: a short flare in the set's light colour lights the cards round the strike
    void CreateLight(Vector3 toCam)
    {
        GameObject go = new GameObject("PaintLight");
        go.transform.SetParent(transform, false);
        go.transform.position = planePoint + toCam * LightHeight;
        flare = go.AddComponent<Light>();
        flare.type = LightType.Point;
        flare.color = LightColor(fx.StrokeSet);
        flare.range = LightRange * (fx.Landing == PaintedCastLanding.Board ? 1.6f : 1f);
        flare.intensity = 0f;
        flare.shadows = LightShadows.None;
    }

    /// <summary>The warm light end of each stroke set's ramp, for the flare.</summary>
    public static Color LightColor(string set)
    {
        switch (set)
        {
            case "Fire": return new Color(1f, 0.72f, 0.42f);
            case "Sea": return new Color(0.62f, 0.76f, 0.86f);
            case "Blood": return new Color(0.96f, 0.4f, 0.3f);
            case "Ink": return new Color(0.86f, 0.8f, 0.7f);
            case "Growth": return new Color(0.72f, 0.86f, 0.5f);
            default: return new Color(1f, 0.86f, 0.56f);
        }
    }

    void SetRing(float size, float reveal, float erase)
    {
        if (ring == null)
            return;
        Vector3 bounds = ring.sprite.bounds.size;
        float s = size / Mathf.Max(0.001f, Mathf.Max(bounds.x, bounds.y));
        ring.transform.localScale = new Vector3(s, s, 1f);
        ring.enabled = reveal > 0.001f;
        ring.color = BrushStroke.EncodeState(Mathf.Clamp01(reveal), Mathf.Clamp01(erase), ringSeed, RingAlpha);
    }

    bool Flies => fx.Landing != PaintedCastLanding.Card;

    void Update()
    {
        elapsed += Time.deltaTime;

        if (Flies && !launched && elapsed >= Gather * 0.6f)
        {
            launched = true;
            comet = StrokeProjectileView.Create(folder, true);
        }

        float landAt = Flies ? Gather + Flight : Gather;
        if (comet != null && !landed)
        {
            float u = Mathf.Clamp01((elapsed - Gather * 0.6f) / (landAt - Gather * 0.6f));
            float e = u * u * (3f - 2f * u) * 0.35f + u * 0.65f;   // a little ease, mostly constant speed
            comet.MoveHead(Bezier(e), BezierTangent(e));
        }

        if (!landed && elapsed >= landAt)
            Land();

        float after = landed ? elapsed - landedAt : -1f;
        if (landed)
        {
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(after / 0.6f), 3f);
            // On the cast card the ring chars away with the card, not after it (a bare ring left in the play zone)
            bool onCard = fx.Landing == PaintedCastLanding.Card;
            SetRing(ringSize * (0.85f + 0.25f * open), Smooth(0f, 0.18f, after),
                onCard ? Smooth(0.2f, 0.6f, after) : Smooth(0.35f, 1.1f, after));
        }

        if (flare != null)
        {
            float level = landed
                ? Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(after / 0.04f)) * Mathf.Exp(-Mathf.Max(0f, after - 0.04f) * 4f)
                : 0.3f * Mathf.Clamp01(elapsed / landAt);
            flare.intensity = LightPeak * level * (fx.Landing == PaintedCastLanding.Board ? 1.6f : 1f);
        }

        if (elapsed >= Lifetime)
            Destroy(gameObject);
    }

    void Land()
    {
        landed = true;
        landedAt = elapsed;
        if (comet != null)
        {
            comet.MoveHead(landPoint, BezierTangent(1f));
            comet.Release();
            comet = null;
        }

        if (!string.IsNullOrEmpty(fx.ImpactSound))
            CuePlayer.Play(fx.ImpactSound);
        if (then != null)
            then.Play(context, null);
        if (!fx.Strike)
            return;

        // On the board the motion is bigger; on the cast card it's lighter, so the card's text still shows through
        Vector3 travel = Flies ? landPoint - sourcePoint : -CueVfxUtil.ScreenUp();
        switch (fx.Landing)
        {
            case PaintedCastLanding.Row:
                PaintMotionRun.Play(fx.Motion, folder, landPoint, RowMotionRadius, count: 1f, strokeScale: 1.5f, linger: MotionLinger, travel: travel);
                break;
            case PaintedCastLanding.Board:
                PaintMotionRun.Play(fx.Motion, folder, landPoint, BoardMotionRadius, count: 1.2f, strokeScale: 2f, linger: MotionLinger, travel: travel);
                break;
            case PaintedCastLanding.Card:
                PaintMotionRun.Play(fx.Motion, folder, landPoint, MotionRadius, count: 0.5f, strokeScale: 0.9f, linger: MotionLinger, travel: travel);
                break;
            default:
                PaintMotionRun.Play(fx.Motion, folder, landPoint, MotionRadius, count: MotionCount, strokeScale: MotionStrokeScale, linger: MotionLinger, travel: travel);
                break;
        }
    }

    // The middle of a player's battle row, at the field's depth (see BoardMiddle): the target player's, the owner's of a
    // targeted follower, else the caster's
    static Vector3 RowMiddle(VfxContext context, ViewTarget source)
    {
        Vector3 field = context.Field != null ? context.Field.position : Vector3.zero;
        View view = View.Instance;
        if (view == null)
            return field;
        Player player = null;
        if (context.Target is ViewPlayer targetPlayer)
            player = targetPlayer.Player;
        else if (context.Target is ViewFollower follower && follower.Follower != null)
            player = follower.Follower.Owner;
        else if (source is ViewCard card && card.Card != null)
            player = card.Card.Owner;
        ViewPlayer row = player != null ? view.GetViewPlayer(player) : null;
        if (row == null || row.BattleRow == null)
            return field;
        Vector3 middle = row.BattleRow.transform.position;
        Vector3 normal = context.Field != null ? context.Field.forward : Vector3.forward;
        return middle - normal * Vector3.Dot(middle - field, normal);
    }

    // Between the two battle rows (the GameField's own origin sits nearer the player's side), at the field's depth: the
    // rows' transforms sit behind the board's surface, where the board would hide everything
    static Vector3 BoardMiddle(VfxContext context)
    {
        Vector3 field = context.Field != null ? context.Field.position : Vector3.zero;
        View view = View.Instance;
        if (view == null || view.Player1 == null || view.Player2 == null || view.Player1.BattleRow == null || view.Player2.BattleRow == null)
            return field;
        Vector3 middle = Vector3.Lerp(view.Player1.BattleRow.transform.position, view.Player2.BattleRow.transform.position, 0.5f);
        Vector3 normal = context.Field != null ? context.Field.forward : Vector3.forward;
        return middle - normal * Vector3.Dot(middle - field, normal);
    }

    Vector3 Bezier(float t)
    {
        float s = 1f - t;
        return s * s * sourcePoint + 2f * s * t * control + t * t * landPoint;
    }

    Vector3 BezierTangent(float t)
    {
        Vector3 d = 2f * (1f - t) * (control - sourcePoint) + 2f * t * (landPoint - control);
        return d.sqrMagnitude > 0.0001f ? d.normalized : CueVfxUtil.ScreenUp();
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / Mathf.Max(0.0001f, b - a));
        return t * t * (3f - 2f * t);
    }
}
