using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A ritual being answered. Timed to the ritual's sound, whose notes fall on <see cref="MajorBeats"/> / <see cref="MinorBeats"/>
/// (Tools/Audio/build_ritual_sounds.py uses the same times):
///  1. Gathering (first notes): the board goes dark, motes in the ritual's offering colours stream from the altar into
///     the god's sigil, which forms over the target while a seal turns beneath it and a shaft of the god's light grows.
///     Each note pulses the sigil and the seal.
///  2. The boon (final note): flash, shockwave, the god's particles, screen shake, a tinted post-processing pulse
///     (and lightning for Zeus's Major, with storm bolts beside the target on the gathering notes). The animation queue is released just after, so the ritual's effect plays out over:
///  3. The tail: the sigil burns out, embers/petals/ash drift, the lights come back.
/// Look per god comes from its <see cref="RitualTheme"/>; Minor rituals play it smaller and quicker.
/// </summary>
public class RitualInvocationVfx : VfxEffect
{
    public static readonly float[] MajorBeats = { 0f, 0.40f, 0.90f };
    public static readonly float[] MinorBeats = { 0f, 0.60f };

    public Ritual Ritual;
    public RitualTheme Theme;
    public bool Major = true;
    public bool PlaySound = true;
    // Seconds after the final note before the animation queue moves on to the ritual's own effect.
    public float ReleaseAfterClimax = 0.15f;

    // The theme's Pace scales every timing: beats, tail, particles, shake, lights and post pulse.
    public float Pace => Theme != null ? Mathf.Clamp(Theme.Pace, 0.25f, 2f) : 1f;
    public float[] Beats
    {
        get
        {
            float[] standard = Major ? MajorBeats : MinorBeats;
            float[] beats = new float[standard.Length];
            for (int i = 0; i < beats.Length; i++)
                beats[i] = standard[i] * Pace;
            return beats;
        }
    }
    public float Climax => (Major ? MajorBeats[MajorBeats.Length - 1] : MinorBeats[MinorBeats.Length - 1]) * Pace;

    public RitualInvocationVfx(Ritual ritual)
    {
        Ritual = ritual;
        Theme = RitualTheme.For(ritual);
        Major = IsMajor(ritual);
        QueueHold = Climax + ReleaseAfterClimax * Pace;
        LiftTowardCamera = 0f;
    }

    // Majors get three notes and the full effect. Old Ones is a Minor by name but costs as much as a Major.
    public static bool IsMajor(Ritual ritual)
    {
        if (ritual == null)
            return true;
        string name = ritual.GetName();
        return name.EndsWith("Major") || name == "OldOnesMinor";
    }

    public override void Play(VfxContext context, Action onComplete)
    {
        QueueHold = Climax + ReleaseAfterClimax * Pace;

        GameObject root = new GameObject("RitualInvocation_" + (Ritual != null ? Ritual.GetName() : "?"));
        if (context.Field != null)
            root.transform.SetParent(context.Field, false);
        root.AddComponent<RitualInvocationRun>().Begin(this, context);

        CompleteAfterHold(onComplete);
    }
}

/// <summary>Drives one ritual invocation frame by frame and destroys itself when done. See RitualInvocationVfx.</summary>
public class RitualInvocationRun : MonoBehaviour
{
    const string AddMaterialPath = "VFX/Materials/RitualGlowAdd";
    const string AlphaMaterialPath = "VFX/Materials/RitualGlowAlpha";
    const string TexturePath = "Images/RitualFX/";
    const int SortingOrder = 9000;

    static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    static Mesh quadMesh;
    static Material addMaterial;
    static Material alphaMaterial;
    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
    static readonly Dictionary<(Texture2D, bool), Material> particleMaterials = new Dictionary<(Texture2D, bool), Material>();

    // Layout in world units (a follower card is about 6.6 x 9.1). Minors scale these by MinorScale.
    const float MinorScale = 0.78f;
    const float SigilSize = 17f;
    const float SigilLift = 9f;        // toward the camera, so the sigil hangs in front of the cards
    const float SealSize = 19f;
    const float BeamWidth = 13f;
    const float BeamLength = 46f;
    const float FlashSize = 24f;
    const float ScreenMargin = 0.03f;  // viewport fraction the sigil keeps from the screen edge
    const float ShockwaveSize = 46f;
    const float PlaneLift = 0.6f;      // keeps board-plane pieces just off the board
    const float ParticleSizeScale = 2f; // theme particle sizes are in card-ish units; this maps them to the board

    RitualInvocationVfx fx;
    RitualTheme theme;
    float scale;
    float[] beats;
    float climax;
    float elapsed;
    int nextBeat;
    bool climaxDone;
    float lifetime;
    float pace = 1f;

    Vector3 targetPos;
    Vector3 sigilPos;
    Vector3 up;
    Vector3 right;
    // Lightning still to come (storm bolts, re-strikes): when, where, and how hard.
    readonly List<(float time, Vector3 point, float flash, float shake)> pendingBolts = new List<(float, Vector3, float, float)>();
    int stormBoltsLeft;
    int stormSide;

    // Storm bolts land this far to the side of the target (world units; a card is ~6.6 wide), re-strikes this long apart.
    const float StormMinOffset = 9f;
    const float StormMaxOffset = 20f;
    const float RestrikeGap = 0.075f;
    Transform targetTransform;
    ViewTarget targetView;

    Glyph sigil;
    Glyph sigilEcho;
    Glyph seal;
    Glyph beam;
    Glyph flash;
    Glyph shockwave;
    readonly List<Mote> motes = new List<Mote>();

    float sigilPulse;
    float sealPulse;

    // Painted mode (RitualTheme.Painted): the sigil as living paint and stroke bursts, instead of the glow glyphs
    const string StrokeMaterialPath = "VFX/Materials/BrushStroke";
    const string StrokeSetPath = "Images/Particles/";
    SpriteRenderer paintedSigil;
    MaterialPropertyBlock paintedBlock;
    StrokeProjectileView painter;
    float paintedSeed;
    bool Painted => theme != null && theme.Painted;

    // Painted mode's big shapes (Resources/Images/RitualFX/Paint/<Set>/<Shape>, Tools/VFX/build_ritual_paint.py): a
    // ring painted round the target on the board, a swirl winding in behind the sigil over the gathering, and at the
    // final note one broad stroke slamming down onto the sigil and a splash flung across the board. They paint in the
    // order their Order map gives (BrushStrokeReveal's _USE_STROKE_ORDER) and char away like every stroke.
    const string PaintShapePath = "Images/RitualFX/Paint/";
    static readonly int StrokeOrderTexId = Shader.PropertyToID("_StrokeOrderTex");
    static readonly Dictionary<string, Material> orderedMaterials = new Dictionary<string, Material>();
    const float PaintRingSize = 26f;     // across, world units (a card is ~6.6 wide; the glow seal is 19)
    const float PaintSwirlSize = 30f;
    const float PaintSplashSize = 31f;
    const float PaintSlamLength = 34f;
    const float PaintLightRange = 48f;
    const float PaintLightPeak = 1600f;  // point light at the final note; the gathering builds to a fraction of it
    const float PaintLightHeight = 14f;  // above the board, toward the camera
    class PaintShape
    {
        public SpriteRenderer Renderer;
        public float Seed;
        public float Spin;
    }
    PaintShape paintRing;
    PaintShape paintSwirl;
    PaintShape paintSlam;
    PaintShape paintSplash;
    Light paintLight;
    Quaternion faceCamRot;
    Quaternion facePlaneRot;
    Vector3 planePosition;
    Vector3 toCamera;
    Vector3 sourcePosition;
    float slamStart = -1f;

    // The strike motion's strokes (RitualTheme.PaintMotion), many of them staggered after the final note
    struct QueuedStroke
    {
        public float Time;
        public Vector3 Position, Direction;
        public float Scale, Paint, Hold, Wipe, Drift;
    }
    readonly List<QueuedStroke> queuedStrokes = new List<QueuedStroke>();

    class Glyph
    {
        public Transform Transform;
        public MeshRenderer Renderer;
        public MaterialPropertyBlock Block;
        public Color Color;
        public float Intensity;

        public void Set(float alpha, float size)
        {
            Transform.localScale = new Vector3(size, size, 1f);
            SetRaw(alpha, Transform.localScale);
        }

        public void SetRaw(float alpha, Vector3 localScale)
        {
            Transform.localScale = localScale;
            Renderer.enabled = alpha > 0.002f;
            Color c = Color;
            c.a *= Mathf.Clamp01(alpha);
            Block.SetColor(ColorId, c);
            Block.SetFloat(IntensityId, Intensity);
            Renderer.SetPropertyBlock(Block);
        }
    }

    class Mote
    {
        public Glyph Glyph;
        public Glyph[] Trail;
        public Vector3 Start, Control, End;
        public float StartTime, Flight, Size;
    }

    public void Begin(RitualInvocationVfx effect, VfxContext context)
    {
        fx = effect;
        theme = effect.Theme;
        scale = effect.Major ? 1f : MinorScale;
        beats = effect.Beats;
        climax = effect.Climax;
        pace = effect.Pace;
        lifetime = climax + 2.6f * pace;

        Camera cam = Camera.main;
        targetTransform = context.GetAnchorTransform(VfxAnchor.Target);
        targetView = context.Target != null ? context.Target : context.Source;
        targetPos = targetTransform != null ? targetTransform.position : (context.Field != null ? context.Field.position : Vector3.zero);
        up = context.Field != null ? context.Field.up : Vector3.up;
        right = context.Field != null ? context.Field.right : Vector3.right;
        stormBoltsLeft = Lightning ? theme.StormBolts : 0;
        stormSide = UnityEngine.Random.value < 0.5f ? -1 : 1;
        Vector3 toCam = cam != null ? (cam.transform.position - targetPos).normalized : Vector3.back;
        sigilPos = targetPos + toCam * SigilLift;
        sigilPos = KeepOnScreen(cam, sigilPos, SigilSize * scale * (theme != null ? theme.SigilScale : 1f) * 1.15f);

        Color glow = theme != null ? theme.Glow : new Color(1f, 0.78f, 0.45f);
        Color accent = theme != null ? theme.Accent : Color.white;
        float intensity = theme != null ? theme.GlowIntensity : 2.2f;
        Texture2D sigilTexture = theme != null && theme.Sigil != null ? theme.Sigil : LoadTexture("Sigils/Default");

        Quaternion facePlane = context.Field != null ? context.Field.rotation : Quaternion.identity;
        Quaternion faceCam = cam != null ? Quaternion.LookRotation(sigilPos - cam.transform.position, cam.transform.up) : Quaternion.identity;
        Vector3 planePos = targetPos + toCam * PlaneLift;

        seal = MakeGlyph("Seal", LoadTexture("Halo"), true, glow, intensity * 0.8f, planePos, facePlane, 0);
        beam = MakeGlyph("Beam", LoadTexture("Beam"), true, glow, intensity * 0.55f, planePos + up * (BeamLength * scale * 0.5f), facePlane, 1);
        sigil = MakeGlyph("Sigil", sigilTexture, true, glow, intensity, sigilPos, faceCam, 3);
        sigilEcho = MakeGlyph("SigilEcho", sigilTexture, true, glow, intensity * 0.7f, sigilPos, faceCam, 2);
        flash = MakeGlyph("Flash", LoadTexture("Flash"), true, Color.Lerp(glow, accent, 0.35f), intensity * 0.9f, sigilPos + toCam * 0.5f, faceCam, 4);
        shockwave = MakeGlyph("Shockwave", LoadTexture("Ring"), true, Color.Lerp(glow, accent, 0.4f), intensity, planePos, facePlane, 2);
        foreach (Glyph g in new[] { seal, beam, sigil, sigilEcho, flash, shockwave })
            g.Set(0f, 0f);

        faceCamRot = faceCam;
        facePlaneRot = facePlane;
        planePosition = planePos;
        toCamera = toCam;
        sourcePosition = GetSourcePosition(context);
        if (Painted)
        {
            CreatePaintedSigil(sigilTexture, faceCam);
            CreatePaintedShapes(glow);
        }

        CreateMotes(context, glow, intensity);

        if (fx.PlaySound && fx.Ritual != null && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayRitualInvocation(fx.Ritual);

        PostFXPulse.RitualGather(climax);

        if (Controller.Instance != null && Controller.Instance.LightingHandler != null && targetTransform != null)
        {
            float tint = theme != null ? theme.SpotlightTint : 0.6f;
            Controller.Instance.LightingHandler.PlayRitualLighting(targetTransform.gameObject, Color.Lerp(Color.white, glow, tint),
                climax, effectMajor: fx.Major, pace: pace);
        }

        UpdateVisuals();
    }

    // ------------------------------------------------------------ timeline ---
    void Update()
    {
        elapsed += Time.deltaTime;

        if (Painted && slamStart < 0f && elapsed >= climax - PaintSlamLead * pace)
            StartSlam();

        while (nextBeat < beats.Length && elapsed >= beats[nextBeat])
        {
            OnBeat(nextBeat, nextBeat == beats.Length - 1);
            nextBeat++;
        }

        for (int i = pendingBolts.Count - 1; i >= 0; i--)
        {
            if (elapsed < pendingBolts[i].time)
                continue;
            var bolt = pendingBolts[i];
            pendingBolts.RemoveAt(i);
            Strike(bolt.point, bolt.flash);
            if (bolt.shake > 0f)
                ScreenShakeHandler.Shake(bolt.shake, 0.18f * pace);
        }

        for (int i = queuedStrokes.Count - 1; i >= 0; i--)
        {
            QueuedStroke s = queuedStrokes[i];
            if (elapsed < s.Time)
                continue;
            queuedStrokes.RemoveAt(i);
            StrokeProjectileView strokePainter = Painter();
            if (strokePainter != null)
                strokePainter.Paint(s.Position, s.Direction, s.Scale, s.Paint, s.Hold, s.Wipe, s.Drift);
        }

        UpdateVisuals();

        if (elapsed >= lifetime)
            Destroy(gameObject);
    }

    void OnBeat(int index, bool final)
    {
        if (!final)
        {
            sigilPulse = 1f;
            sealPulse = 1f;
            if (Painted)
                PaintedGather();
            if (index > 0)
                ScreenShakeHandler.Shake(0.12f * scale, 0.12f * pace);
            StormBolt(index);
            return;
        }

        climaxDone = true;
        float strength = theme != null ? theme.ShakeStrength : 1f;
        ScreenShakeHandler.Shake((fx.Major ? 0.75f : 0.45f) * strength, (fx.Major ? 0.5f : 0.32f) * pace);
        if (theme != null)
            PostFXPulse.Ritual(theme.Glow, fx.Major ? 1f : 0.7f, pace);
        else
            PostFXPulse.Ritual();

        if (Painted)
            PaintedStrike();
        else if (theme != null)
        {
            SpawnLayer(theme.Burst, "Burst");
            SpawnLayer(theme.Drift, "Drift");
            SpawnLayer(theme.Extra, "Extra");
        }

        if (Lightning)
        {
            Vector3 origin = targetPos + up * 48f;
            origin.z = LightningStrikeVfx.OriginZ;
            LightningStrikes.Instance.Strike(origin, targetPos);
            for (int i = 0; i < theme.ClimaxRestrikes; i++)
                pendingBolts.Add((elapsed + RestrikeGap * (i + 1) * (1f + 0.35f * i) * pace, targetPos, 0.55f / (i + 1), 0.3f / (i + 1)));
        }

        if (targetView is ViewPlayer && theme != null)
        {
            Color wash = theme.Glow;
            wash.a = 0.3f;
            VfxLibrary.PortraitColorFlash(wash, 0.9f * pace).Play(new VfxContext(null, targetView), null);
        }
    }

    // Lightning belongs to the Major ritual only (Zeus Minor answers without it).
    bool Lightning => theme != null && theme.LightningStrike && fx.Major && LightningStrikes.Instance != null;

    // Gathering note `index` (of beats.Length - 1) gets its share of the theme's storm bolts, alternating sides.
    void StormBolt(int index)
    {
        int gatheringNotes = beats.Length - 1;
        int count = stormBoltsLeft / Mathf.Max(1, gatheringNotes - index);
        if (index == gatheringNotes - 1)
            count = stormBoltsLeft;
        for (int i = 0; i < count; i++)
        {
            float offset = UnityEngine.Random.Range(StormMinOffset, StormMaxOffset) * stormSide;
            stormSide = -stormSide;
            Vector3 point = targetPos + right * offset + up * UnityEngine.Random.Range(-4f, 4f);
            pendingBolts.Add((elapsed + i * 0.09f * pace, point, 0.45f, 0.18f));
        }
        stormBoltsLeft -= count;
    }

    void Strike(Vector3 point, float flash)
    {
        if (LightningStrikes.Instance == null)
            return;
        Vector3 origin = point + up * 48f;
        origin.z = LightningStrikeVfx.OriginZ;
        LightningStrikes.Instance.Strike(origin, new[] { point }, false, flash);
    }

    void UpdateVisuals()
    {
        float t = elapsed;
        float dt = Time.deltaTime;
        sigilPulse = Mathf.MoveTowards(sigilPulse, 0f, dt * 4f / pace);
        sealPulse = Mathf.MoveTowards(sealPulse, 0f, dt * 3f / pace);

        float build = Mathf.Clamp01(t / climax);              // 0..1 over the gathering
        float after = Mathf.Max(0f, t - climax) / pace;       // seconds since the final note, at standard pace

        if (Painted)
        {
            UpdatePaintedSigil(build, after);
            UpdatePaintedShapes(t, build, after);
            UpdateMotes(t);
            return;
        }

        // Seal: unfolds under the target and turns slowly; flares and widens on the boon, then fades.
        float sealSize = SealSize * scale;
        float sealAlpha, sealGrow;
        if (!climaxDone)
        {
            sealAlpha = Smooth(0f, 0.6f, build) * 0.55f + sealPulse * 0.3f;
            sealGrow = Mathf.Lerp(0.55f, 1f, EaseOut(build));
        }
        else
        {
            sealAlpha = Mathf.Lerp(0.85f, 0f, Smooth(0f, 1.1f, after));
            sealGrow = 1f + 0.25f * EaseOut(Mathf.Clamp01(after / 1.1f));
        }
        seal.Transform.localRotation = Quaternion.Euler(0f, 0f, -t / pace * 14f);
        seal.Set(sealAlpha, sealSize * sealGrow);

        // Shaft of light from above onto the target.
        float beamAlpha = !climaxDone
            ? Smooth(0.1f, 1f, build) * 0.5f
            : Mathf.Lerp(1f, 0f, Smooth(0.05f, 0.9f, after));
        beam.SetRaw(beamAlpha, new Vector3(BeamWidth * scale * (climaxDone ? 1f + 0.4f * Smooth(0f, 0.2f, after) : 1f), BeamLength * scale, 1f));

        // Sigil: forms, tightening as the offerings pour in; on the boon it flares and burns out outward.
        float sigilSize = SigilSize * scale * (theme != null ? theme.SigilScale : 1f);
        if (!climaxDone)
        {
            float a = Smooth(0.08f, 0.85f, build) * 0.7f + sigilPulse * 0.25f;
            sigil.Set(a, sigilSize * Mathf.Lerp(1.3f, 1f, EaseOut(build)) * (1f + sigilPulse * 0.05f));
        }
        else
        {
            float burn = Mathf.Clamp01(after / 0.75f);
            sigil.Set((1f - Smooth(0.15f, 1f, burn)) * 1.25f, sigilSize * (1f + 0.25f * EaseOut(burn)));
            float echo = Mathf.Clamp01(after / 0.45f);
            sigilEcho.Set((1f - echo) * 0.8f, sigilSize * (1f + 0.9f * EaseOut(echo)));
        }

        // Flash: small on each note, full on the boon.
        if (!climaxDone)
            flash.Set(sigilPulse * 0.35f, FlashSize * scale * 0.4f);
        else
        {
            float f = Mathf.Clamp01(after / 0.22f);
            flash.Set((1f - Smooth(0f, 1f, f)) * 0.6f, FlashSize * scale * (0.45f + 0.55f * EaseOut(f)));
        }

        // Shockwave across the board.
        if (climaxDone)
        {
            float s = Mathf.Clamp01(after / 0.65f);
            shockwave.Set((1f - s) * 0.5f, ShockwaveSize * scale * (0.15f + EaseOut(s)));
        }

        UpdateMotes(t);
    }

    void OnDestroy()
    {
        // The painted sigil's sprite is made at runtime (Sprite.Create), so it isn't freed with the object
        if (paintedSigil != null && paintedSigil.sprite != null)
            Destroy(paintedSigil.sprite);
    }

    // --------------------------------------------------------------- painted ---
    // The sigil painted in the god's colour, painting in from the bottom over the gathering and charring away in the
    // tail. It's the focus among strokes of its own colour, so it's crisp (SigilsPainted/<God>: a Kiln Black outline
    // and incised detail baked in, which the tint can't lighten; Tools/RitualFX/build_ritual_textures.py) and painted
    // with BrushStrokeSigil (living paint streaks, but no torn edges or extra contour). Its paint colour sits at the
    // light end of the god's ramp, so it's the light heart among mid-value strokes.
    void CreatePaintedSigil(Texture2D texture, Quaternion faceCam)
    {
        if (texture == null)
            return;
        Texture2D crisp = Resources.Load<Texture2D>(TexturePath + "SigilsPainted/" + texture.name);
        if (crisp != null)
            texture = crisp;
        Material material = Resources.Load<Material>(StrokeMaterialPath + "Sigil");
        if (material == null)
            material = Resources.Load<Material>(StrokeMaterialPath + "Fire");
        if (material == null)
            return;

        GameObject go = new GameObject("PaintedSigil");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(sigilPos, faceCam);
        paintedSigil = go.AddComponent<SpriteRenderer>();
        paintedSigil.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
            texture.width, 0, SpriteMeshType.FullRect);
        paintedSigil.sharedMaterial = material;
        paintedSigil.sortingOrder = SortingOrder + 3;
        paintedBlock = new MaterialPropertyBlock();
        paintedSigil.GetPropertyBlock(paintedBlock);
        Color paint = theme.PaintColor;
        paint.a = 1f;
        paintedBlock.SetColor(ColorId, paint);
        paintedSigil.SetPropertyBlock(paintedBlock);
        paintedSeed = UnityEngine.Random.value;
        paintedSigil.color = BrushStroke.EncodeState(0f, 0f, paintedSeed, 1f);
    }

    // A stroke painter removes itself once its strokes are gone (and outlives this run), so get one per burst
    StrokeProjectileView Painter()
    {
        if (painter == null)
            painter = StrokeProjectileView.Create(StrokeSetPath + theme.StrokeSet, false);
        return painter;
    }

    void UpdatePaintedSigil(float build, float after)
    {
        if (paintedSigil == null)
            return;
        // Paint is opaque where glow was see-through, so the painted sigil is smaller and lets a little of the target through
        float size = SigilSize * scale * theme.SigilScale * PaintedSigilSize;
        float reveal = Smooth(0.05f, 0.8f, build);
        float erase = climaxDone ? Smooth(0.2f, 1.1f, after) : 0f;
        // On the final note the sigil is struck: it punches up, then settles a little larger than it gathered
        float punch = climaxDone ? Mathf.Lerp(1.35f, 1.12f, EaseOut(Mathf.Clamp01((after - 0.06f) / 0.3f))) * Mathf.Lerp(0.9f, 1f, Mathf.Clamp01(after / 0.06f)) : 1f;
        float grow = climaxDone ? punch : 1f + sigilPulse * 0.05f;
        paintedSigil.transform.localScale = new Vector3(size * grow, size * grow, 1f);
        paintedSigil.color = BrushStroke.EncodeState(reveal, erase, paintedSeed, PaintedSigilAlpha);
    }

    // Each gathering note: strokes rush in from a ring onto the sigil
    void PaintedGather()
    {
        StrokeProjectileView painter = Painter();
        if (painter == null)
            return;
        Camera cam = Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 axis = cam != null ? cam.transform.up : Vector3.up;
        int count = fx.Major ? 9 : 6;
        float radius = SigilSize * scale * 0.9f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * 360f / count + UnityEngine.Random.Range(-15f, 15f);
            Vector3 outward = Quaternion.AngleAxis(angle, forward) * axis;
            // In along a spiral, turning the same way as the swirl behind the sigil
            Vector3 inward = Quaternion.AngleAxis(-50f, forward) * -outward;
            painter.Paint(sigilPos + outward * radius, inward, UnityEngine.Random.Range(0.55f, 0.85f) * scale,
                0.06f * pace, 0.08f * pace, 0.3f * pace, radius / CueVfxUtil.Unit * 1.4f / pace);
        }
    }

    // The final note: the splash is flung out and the god's strokes fly in its own motion (RitualTheme.PaintMotion),
    // then drift and wipe away. Everything is at the sigil's depth, so a raised portrait doesn't hide it; the splash and
    // the slam carry the weight and the ring opens round the target, so the target itself stays readable (rule 7).
    void PaintedStrike()
    {
        if (paintSplash != null)
            paintSplash.Renderer.enabled = true;
        PaintedMotion();
    }

    // The motion's strokes are big and reach past the splash, so the god's motion reads over the shared shapes
    const float MotionStrokeScale = 1.7f;
    const float MotionReach = 1.25f;
    const float MotionLinger = 0.1f;   // extra hold (standard pace), so the motion lingers rather than pops (rule 4)

    // The splash is radial: under a motion with a direction of its own (a wave, a spray) it's smaller, so it doesn't
    // fight it. Burst and Rays are radial themselves and keep it full size.
    float SplashScale => theme == null || theme.PaintMotion == RitualPaintMotion.Burst || theme.PaintMotion == RitualPaintMotion.Rays ? 1f : 0.75f;

    // Strike-motion frame: the sigil's depth, the camera's axes on screen, the sigil's size and a count multiplier
    Vector3 strikeOrigin, strikeRight, strikeUp, strikeForward;
    float strikeRadius, strikeCount;

    int Count(int major) => Mathf.Max(3, Mathf.RoundToInt(major * strikeCount));
    Vector3 Turn(Vector3 v, float degrees) => Quaternion.AngleAxis(degrees, strikeForward) * v;
    Vector3 OnScreen(float x, float y) => strikeRight * (x * strikeRadius) + strikeUp * (y * strikeRadius);
    static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);

    void BurstFlecks(int count, float strokeScale, float spread, float drift)
    {
        StrokeProjectileView strokePainter = Painter();
        if (strokePainter != null)
            strokePainter.Burst(strikeOrigin, up, count, strokeScale * scale, spread, drift);
    }

    // One stroke of the motion, `delay` seconds (standard pace) after the final note, at `offset` from the sigil.
    // Scale and drift are in the stroke painter's card-relative units; times are scaled by the god's pace.
    void QueueStroke(float delay, Vector3 offset, Vector3 direction, float strokeScale, float paint, float hold, float wipe, float drift)
    {
        queuedStrokes.Add(new QueuedStroke
        {
            Time = elapsed + delay * pace,
            Position = strikeOrigin + offset,
            Direction = direction,
            Scale = strokeScale * scale * MotionStrokeScale,
            Paint = paint * pace,
            Hold = (hold + MotionLinger) * pace,
            Wipe = wipe * pace,
            Drift = drift / pace,
        });
    }

    void PaintedMotion()
    {
        Camera cam = Camera.main;
        strikeRight = cam != null ? cam.transform.right : right;
        strikeUp = cam != null ? cam.transform.up : up;
        strikeForward = cam != null ? cam.transform.forward : Vector3.forward;
        strikeOrigin = sigilPos - toCamera * 0.5f;
        strikeRadius = SigilSize * scale * (theme != null ? theme.SigilScale : 1f) * MotionReach;
        strikeCount = fx.Major ? 1f : 0.7f;
        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;

        switch (theme.PaintMotion)
        {
            case RitualPaintMotion.Wave:
                // Three crests sweep across from one side, rising at the front and curling over, then foam thrown up
                for (int c = 0; c < 3; c++)
                {
                    int n = Count(9);
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (float)(n - 1);
                        float a = Mathf.Lerp(55f, -35f, u) * Mathf.Deg2Rad;
                        Vector3 dir = strikeRight * (side * Mathf.Cos(a)) + strikeUp * Mathf.Sin(a);
                        Vector3 at = OnScreen(side * Mathf.Lerp(-1.1f, 1.1f, u), (c - 1) * 0.28f + Mathf.Sin(u * Mathf.PI) * 0.12f);
                        QueueStroke(c * 0.06f + u * 0.16f, at, dir, Rand(0.6f, 0.9f), 0.05f, 0.12f, 0.35f, 5f);
                    }
                }
                for (int i = 0; i < Count(9); i++)
                    QueueStroke(Rand(0.1f, 0.32f), OnScreen(Rand(-0.9f, 0.9f), Rand(0.25f, 0.45f)), Turn(strikeUp, Rand(-30f, 30f)),
                        Rand(0.3f, 0.45f), 0.05f, 0.1f, 0.35f, Rand(3f, 5f));
                break;

            case RitualPaintMotion.Rays:
                // Long rays: each a chain of strokes painted outward, thinning toward its end
                for (int i = 0, n = Count(12); i < n; i++)
                {
                    Vector3 dir = Turn(strikeUp, i * 360f / n + Rand(-6f, 6f));
                    for (int k = 0; k < 4; k++)
                        QueueStroke(k * 0.035f, dir * (strikeRadius * (0.25f + 0.3f * k)), dir, 0.9f - 0.15f * k, 0.04f, 0.1f, 0.35f, 3f);
                }
                break;

            case RitualPaintMotion.Sparks:
                // A fast fan of sparks thrown up off the anvil, then a smaller, wider spray
                for (int i = 0; i < Count(28); i++)
                {
                    Vector3 dir = Turn(strikeUp, Rand(-60f, 60f));
                    QueueStroke(Rand(0f, 0.1f), OnScreen(Rand(-0.2f, 0.2f), 0.25f) + dir * (strikeRadius * Rand(0.05f, 0.25f)), dir,
                        Rand(0.3f, 0.55f), 0.03f, 0.05f, 0.25f, Rand(12f, 20f));
                }
                for (int i = 0; i < Count(10); i++)
                {
                    Vector3 dir = Turn(strikeUp, Rand(-80f, 80f));
                    QueueStroke(Rand(0.12f, 0.22f), OnScreen(0f, 0.2f) + dir * (strikeRadius * 0.15f), dir, Rand(0.25f, 0.4f), 0.03f, 0.05f, 0.25f, Rand(7f, 11f));
                }
                break;

            case RitualPaintMotion.Embers:
                // The hearth flares, then embers rise slowly all round the target
                BurstFlecks(Count(8), 1.6f, 2.4f, 4f);
                for (int i = 0; i < Count(26); i++)
                    QueueStroke(Rand(0f, 0.6f), OnScreen(Rand(-0.8f, 0.8f), Rand(-0.6f, 0.2f)), Turn(strikeUp, Rand(-20f, 20f)),
                        Rand(0.3f, 0.55f), 0.08f, 0.25f, 0.4f, Rand(3.5f, 6f));
                break;

            case RitualPaintMotion.Spray:
            {
                // A cone of blood sprayed from the caster's side through the target, spattering beyond it
                Vector3 dirS = Vector3.ProjectOnPlane(targetPos - sourcePosition, strikeForward);
                dirS = dirS.sqrMagnitude > 0.01f ? dirS.normalized : -strikeUp;
                Vector3 across = Vector3.Cross(dirS, strikeForward).normalized;
                for (int i = 0; i < Count(26); i++)
                {
                    Vector3 dir = Turn(dirS, Rand(-24f, 24f));
                    QueueStroke(Rand(0f, 0.07f), -dirS * (strikeRadius * Rand(0.4f, 0.8f)) + across * (strikeRadius * Rand(-0.15f, 0.15f)), dir,
                        Rand(0.6f, 1f), 0.03f, 0.08f, 0.3f, Rand(14f, 22f));
                }
                for (int i = 0; i < Count(12); i++)
                    QueueStroke(Rand(0.08f, 0.18f), dirS * (strikeRadius * Rand(0.6f, 1.3f)) + across * (strikeRadius * Rand(-0.5f, 0.5f)),
                        Turn(dirS, Rand(-70f, 70f)), Rand(0.35f, 0.6f), 0.03f, 0.25f, 0.35f, 2f);
                break;
            }

            case RitualPaintMotion.Petals:
                // Strokes drift out and fall slowly, turned every way like petals
                for (int i = 0; i < Count(18); i++)
                {
                    Vector3 outward = Turn(strikeUp, Rand(0f, 360f));
                    QueueStroke(Rand(0f, 0.35f), outward * (strikeRadius * Rand(0.1f, 0.4f)), (outward - strikeUp * 0.6f).normalized,
                        Rand(0.35f, 0.6f), 0.07f, 0.35f, 0.45f, Rand(2f, 4f));
                }
                break;

            case RitualPaintMotion.Ash:
                // Heavy drips run down off the sigil while ash rises slowly from it
                for (int i = 0; i < Count(9); i++)
                    QueueStroke(Rand(0f, 0.15f), OnScreen(Rand(-0.4f, 0.4f), Rand(-0.6f, -0.4f)), Turn(-strikeUp, Rand(-6f, 6f)),
                        Rand(0.6f, 0.9f), 0.1f, 0.35f, 0.5f, Rand(3f, 5f));
                for (int i = 0; i < Count(14); i++)
                    QueueStroke(Rand(0.1f, 0.9f), OnScreen(Rand(-0.5f, 0.5f), Rand(-0.4f, 0.4f)), Turn(strikeUp, Rand(-35f, 35f)),
                        Rand(0.25f, 0.4f), 0.08f, 0.3f, 0.5f, Rand(1.2f, 2.2f));
                break;

            case RitualPaintMotion.Spiral:
                // Two arms winding outward from the sigil, each stroke along the arm
                for (int i = 0, n = Count(22); i < n; i++)
                {
                    int k = i / 2;
                    Vector3 outward = Turn(strikeUp, (i % 2) * 180f + k * 38f * side);
                    Vector3 tangent = Turn(outward, -90f * side);
                    QueueStroke(k * 0.025f, outward * (strikeRadius * (0.12f + 0.07f * k)), tangent, Rand(0.5f, 0.75f), 0.04f, 0.1f, 0.35f, 3.5f);
                }
                break;

            case RitualPaintMotion.Dash:
                // Fast streaks dashing across the target, all the same way
                for (int i = 0; i < Count(20); i++)
                    QueueStroke(Rand(0f, 0.14f), OnScreen(-side * Rand(0.3f, 1f), Rand(-0.6f, 0.6f)), Turn(strikeRight * side, Rand(-5f, 5f)),
                        Rand(0.6f, 1f), 0.025f, 0.08f, 0.25f, Rand(16f, 24f));
                break;

            case RitualPaintMotion.Fan:
                // Rows of strokes opening upward like a peacock's tail, the middle first
                for (int r = 0; r < 3; r++)
                {
                    int n = Count(9);
                    for (int j = 0; j < n; j++)
                    {
                        float a = Mathf.Lerp(-75f, 75f, j / (float)(n - 1));
                        Vector3 dir = Turn(strikeUp, a);
                        QueueStroke(r * 0.05f + Mathf.Abs(a) / 75f * 0.06f, dir * (strikeRadius * (0.3f + 0.22f * r)) - strikeUp * (strikeRadius * 0.15f),
                            dir, 0.55f + 0.12f * r, 0.05f, 0.2f, 0.4f, 1.2f);
                    }
                }
                break;

            case RitualPaintMotion.Laurel:
                // Two branches painted up either side of the sigil, leaves turned out and in along them: a wreath
                for (int s = -1; s <= 1; s += 2)
                {
                    int n = Count(10);
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (float)(n - 1);
                        float a = Mathf.Lerp(-100f, 75f, u) * Mathf.Deg2Rad;
                        Vector3 at = (strikeRight * (s * Mathf.Cos(a)) + strikeUp * Mathf.Sin(a)) * (strikeRadius * 0.62f);
                        Vector3 along = strikeRight * (-s * Mathf.Sin(a)) + strikeUp * Mathf.Cos(a);
                        QueueStroke(u * 0.18f, at, Turn(along, (j % 2 == 0 ? 35f : -35f) * s), Rand(0.5f, 0.7f), 0.05f, 0.25f, 0.4f, 0.6f);
                    }
                }
                break;

            case RitualPaintMotion.Sprout:
                // Stalks growing up from below the target, each painted from the root
                for (int i = 0, n = Count(6); i < n; i++)
                {
                    float x = Mathf.Lerp(-0.7f, 0.7f, n > 1 ? i / (float)(n - 1) : 0.5f) + Rand(-0.06f, 0.06f);
                    float start = Rand(0f, 0.08f);
                    for (int k = 0; k < 4; k++)
                        QueueStroke(start + k * 0.04f, OnScreen(x + x * 0.08f * k, -0.55f + 0.22f * k), Turn(strikeUp, -x * 14f + Rand(-8f, 8f)),
                            0.7f - 0.1f * k, 0.05f, 0.25f, 0.4f, 1f);
                }
                break;

            default:
                // Flecks flung wide off the sigil
                BurstFlecks(Count(16), 2.2f, 3.2f, 6f);
                break;
        }
    }

    const float PaintSlamLead = 0.09f; // the slam starts this long (standard pace) before the final note and lands on it

    void CreatePaintedShapes(Color glow)
    {
        bool alt = UnityEngine.Random.value < 0.5f;
        paintRing = MakePaintShape(alt ? "RingB" : "RingA", planePosition, facePlaneRot, 0);
        paintSwirl = MakePaintShape("Swirl", sigilPos - toCamera * 1.2f, faceCamRot, 1);
        paintSlam = MakePaintShape("Slam", sigilPos, faceCamRot, 2);
        paintSplash = MakePaintShape(alt ? "SplashB" : "SplashA", sigilPos - toCamera * 0.8f,
            faceCamRot * Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)), 1);
        if (paintSplash != null)
            paintSplash.Renderer.enabled = false;

        // Paint is flat; its light is real (rule 5): a point light in the god's colour over the target, building
        // through the gathering and flaring on the final note, lights the cards and board round it
        GameObject lightObject = new GameObject("PaintLight");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.position = targetPos + toCamera * PaintLightHeight * scale;
        paintLight = lightObject.AddComponent<Light>();
        paintLight.type = LightType.Point;
        paintLight.color = glow;
        paintLight.range = PaintLightRange * scale;
        paintLight.intensity = 0f;
        paintLight.shadows = LightShadows.None;
    }

    PaintShape MakePaintShape(string shape, Vector3 position, Quaternion rotation, int order)
    {
        Sprite sprite = Resources.Load<Sprite>(PaintShapePath + theme.StrokeSet + "/" + shape);
        if (sprite == null)
            sprite = Resources.Load<Sprite>(PaintShapePath + "Gold/" + shape);
        Material material = OrderedMaterial(theme.StrokeSet);
        if (sprite == null || material == null)
            return null;

        GameObject go = new GameObject("Paint" + shape);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(position, rotation);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sharedMaterial = material;
        r.sortingOrder = SortingOrder + order;
        Texture2D orderMap = Resources.Load<Texture2D>(PaintShapePath + "Order/" + shape);
        if (orderMap != null)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetTexture(StrokeOrderTexId, orderMap);
            r.SetPropertyBlock(block);
        }
        PaintShape paint = new PaintShape { Renderer = r, Seed = UnityEngine.Random.value };
        SetPaintShape(paint, 0f, 0f, 0f, 1f);
        return paint;
    }

    // The set's living-paint material with paint order on (BrushStroke<Set>Ritual: a narrower contour for these big
    // shapes). Real assets, not runtime copies, so builds keep the shader variant and the values show in the inspector.
    static Material OrderedMaterial(string set)
    {
        if (orderedMaterials.TryGetValue(set, out Material cached) && cached != null)
            return cached;
        Material m = Resources.Load<Material>(StrokeMaterialPath + set + "Ritual");
        if (m == null)
            m = Resources.Load<Material>(StrokeMaterialPath + "FireRitual");
        orderedMaterials[set] = m;
        return m;
    }

    // size is the shape's longer side in world units
    static void SetPaintShape(PaintShape paint, float size, float reveal, float erase, float alpha)
    {
        if (paint == null)
            return;
        Vector3 bounds = paint.Renderer.sprite.bounds.size;
        float s = size / Mathf.Max(0.001f, Mathf.Max(bounds.x, bounds.y));
        paint.Renderer.transform.localScale = new Vector3(s, s, 1f);
        paint.Renderer.color = BrushStroke.EncodeState(Mathf.Clamp01(reveal), Mathf.Clamp01(erase), paint.Seed, alpha);
    }

    void StartSlam()
    {
        slamStart = elapsed;
    }

    void UpdatePaintedShapes(float t, float build, float after)
    {
        float k = scale * (theme != null ? theme.SigilScale : 1f);

        // Ring: painted round the target over the gathering, flung open and charred away after the final note
        if (paintRing != null)
        {
            float open = climaxDone ? EaseOut(Mathf.Clamp01(after / 0.5f)) : 0f;
            float ringSize = PaintRingSize * scale * (1f + 0.04f * sigilPulse + 0.5f * open);
            SetPaintShape(paintRing, ringSize, Smooth(0.02f, 0.8f, build), climaxDone ? Smooth(0.1f, 0.8f, after) : 0f, 0.92f);
        }

        // Swirl: winds in behind the sigil from the outside, turning faster and tightening; gone in the strike
        if (paintSwirl != null)
        {
            paintSwirl.Spin = -260f * build * build;
            paintSwirl.Renderer.transform.rotation = faceCamRot * Quaternion.Euler(0f, 0f, paintSwirl.Spin);
            float swirlSize = PaintSwirlSize * k * Mathf.Lerp(1.05f, 0.75f, build);
            SetPaintShape(paintSwirl, swirlSize, Smooth(0.2f, 0.95f, build), climaxDone ? Smooth(0f, 0.14f, after) : 0f, 0.8f);
        }

        // Slam: one broad stroke from above, painted top-down in a blink, its foot on the sigil
        if (paintSlam != null)
        {
            if (slamStart < 0f)
                SetPaintShape(paintSlam, 0f, 0f, 0f, 0f);
            else
            {
                float since = (t - slamStart) / pace;
                float length = PaintSlamLength * k;
                Camera cam = Camera.main;
                Vector3 camUp = cam != null ? cam.transform.up : up;
                paintSlam.Renderer.transform.position = sigilPos + camUp * (length * 0.42f) - toCamera * 0.3f;
                SetPaintShape(paintSlam, length, Smooth(0f, PaintSlamLead, since), Smooth(PaintSlamLead + 0.2f, PaintSlamLead + 0.65f, since), 1f);
            }
        }

        // Splash: flung out from the middle the moment the note lands, held, then charred away
        if (paintSplash != null && climaxDone)
        {
            float splashSize = PaintSplashSize * k * SplashScale * Mathf.Lerp(0.55f, 1f, EaseOut(Mathf.Clamp01(after / 0.16f)));
            SetPaintShape(paintSplash, splashSize, Smooth(0f, 0.13f, after), Smooth(0.28f, 0.9f, after), 0.9f);
        }

        if (paintLight != null)
        {
            float level = climaxDone
                ? Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(after / 0.04f)) * Mathf.Exp(-Mathf.Max(0f, after - 0.04f) * 3.2f)
                : 0.25f * build * build + 0.06f * sigilPulse;
            paintLight.intensity = PaintLightPeak * scale * scale * level;
        }
    }

    // -------------------------------------------------------- offering motes ---
    void CreateMotes(VfxContext context, Color glow, float intensity)
    {
        // The sacrifice: motes in the ritual's offering colours rise from its altar and pour into the sigil.
        Vector3 source = GetSourcePosition(context);
        List<Color> colors = new List<Color>();
        if (fx.Ritual != null && fx.Ritual.Costs != null)
        {
            foreach (KeyValuePair<OfferingType, int> cost in fx.Ritual.Costs)
            {
                for (int i = 0; i < Mathf.Clamp(cost.Value, 0, 6); i++)
                    colors.Add(OfferingHandler.GetOfferingColor(cost.Key));
            }
        }
        if (colors.Count == 0)
            colors.Add(glow);

        // Painted: each offering is a fleck of paint (one of the particle dabs, turned at random) in its own colour,
        // alpha-blended at intensity 1, instead of a glowing dot lifted toward white
        Texture2D moteTexture = Painted ? PaintDabs() : LoadTexture("Glow");
        int count = fx.Major ? 30 : 18;
        float lastArrival = climax - 0.08f;
        System.Random rng = new System.Random(fx.Ritual != null ? fx.Ritual.GetID() * 31 + 7 : 7);
        for (int i = 0; i < count; i++)
        {
            Color c = Painted ? colors[i % colors.Count] : Color.Lerp(colors[i % colors.Count], Color.white, 0.25f);
            float flight = Mathf.Lerp(0.38f, 0.55f, (float)rng.NextDouble()) * (fx.Major ? 1f : 0.85f) * pace;
            float startTime = Mathf.Lerp(0.02f, Mathf.Max(0.05f, lastArrival - flight), (float)i / Mathf.Max(1, count - 1));
            startTime += ((float)rng.NextDouble() - 0.5f) * 0.06f * pace;
            Vector3 jitter = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, 0f) * 3f;
            Vector3 start = source + jitter;
            Vector3 end = sigilPos + new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, 0f) * 2f;
            Vector3 control = Vector3.Lerp(start, end, 0.35f) + up * (10f + (float)rng.NextDouble() * 8f);

            Quaternion roll = sigil.Transform.rotation;
            if (Painted)
                roll *= Quaternion.Euler(0f, 0f, (float)rng.NextDouble() * 360f);
            Mote mote = new Mote
            {
                Glyph = Painted ? MakeGlyph("Mote", moteTexture, false, c, 1f, start, roll, 5)
                    : MakeGlyph("Mote", moteTexture, true, c, intensity * 1.3f, start, sigil.Transform.rotation, 5),
                Start = start,
                Control = control,
                End = end,
                StartTime = Mathf.Max(0f, startTime),
                Flight = flight,
                Size = Mathf.Lerp(3.2f, 5f, (float)rng.NextDouble()) * scale * (Painted ? PaintedMoteSize : 1f),
            };
            if (Painted)
                PickDab(mote.Glyph, rng);
            mote.Trail = new Glyph[MoteTrail];
            for (int k = 0; k < MoteTrail; k++)
            {
                mote.Trail[k] = Painted ? MakeGlyph("MoteTrail", moteTexture, false, c, 1f, start, roll, 4)
                    : MakeGlyph("MoteTrail", moteTexture, true, c, intensity * 0.9f, start, sigil.Transform.rotation, 4);
                if (Painted)
                    PickDab(mote.Trail[k], rng);
                mote.Trail[k].Set(0f, 0f);
            }
            mote.Glyph.Set(0f, 0f);
            motes.Add(mote);
        }
    }

    // Moves a camera-facing quad of the given world size so it sits fully on screen (targets at the top edge, such as
    // the enemy portrait, would otherwise cut the sigil off).
    static Vector3 KeepOnScreen(Camera cam, Vector3 position, float size)
    {
        if (cam == null)
            return position;
        Vector3 vp = cam.WorldToViewportPoint(position);
        if (vp.z <= 0f)
            return position;
        float viewHeight = 2f * vp.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfY = size * 0.5f / viewHeight;
        float halfX = halfY / Mathf.Max(0.1f, cam.aspect);
        float minY = ScreenMargin + halfY, maxY = 1f - ScreenMargin - halfY;
        float minX = ScreenMargin + halfX, maxX = 1f - ScreenMargin - halfX;
        vp.x = minX < maxX ? Mathf.Clamp(vp.x, minX, maxX) : 0.5f;
        vp.y = minY < maxY ? Mathf.Clamp(vp.y, minY, maxY) : 0.5f;
        return cam.ViewportToWorldPoint(vp);
    }

    Vector3 GetSourcePosition(VfxContext context)
    {
        if (context.Source != null && context.Source != targetView)
            return context.Source.transform.position;
        // Rituals the opponent uses have no altar on screen: the offerings come from its portrait.
        if (fx.Ritual != null && fx.Ritual.Owner != null && View.Instance != null)
        {
            ViewTarget owner = View.Instance.GetViewTargetByID(fx.Ritual.Owner.GetID());
            if (owner != null)
                return owner.transform.position;
        }
        return targetPos + up * 30f;
    }

    const float PaintedSigilSize = 0.8f;
    const float PaintedSigilAlpha = 0.96f;
    const float PaintedMoteSize = 0.5f; // a dab fills its quad; a glow dot is mostly soft falloff

    static Texture2D paintDabs;

    // The 2x2 painted dab sheet small particles use (ParticleDefault's texture, Tools/VFX/build_paint_dabs.py)
    static Texture2D PaintDabs()
    {
        if (paintDabs == null)
        {
            Material particles = Resources.Load<Material>("VFX/Materials/ParticleDefault");
            if (particles != null && particles.HasProperty("_BaseMap"))
                paintDabs = particles.GetTexture("_BaseMap") as Texture2D;
        }
        return paintDabs != null ? paintDabs : LoadTexture("Glow");
    }

    static void PickDab(Glyph g, System.Random rng)
    {
        if (paintDabs == null)
            return;
        int dab = rng.Next(4);
        g.Block.SetVector(MainTexStId, new Vector4(0.5f, 0.5f, (dab % 2) * 0.5f, (dab / 2) * 0.5f));
    }

    const int MoteTrail = 4;
    const float MoteTrailSpacing = 0.045f; // flight fraction between trail pieces

    void UpdateMotes(float t)
    {
        foreach (Mote m in motes)
        {
            float p = (t - m.StartTime) / m.Flight;
            PlaceMote(m, m.Glyph, p, 1f);
            for (int k = 0; k < m.Trail.Length; k++)
            {
                float f = 1f - (k + 1f) / (m.Trail.Length + 1f);
                PlaceMote(m, m.Trail[k], p - (k + 1) * MoteTrailSpacing, f * 0.7f);
            }
        }
    }

    void PlaceMote(Mote m, Glyph g, float p, float weight)
    {
        if (p < 0f || p > 1f)
        {
            g.Renderer.enabled = false;
            return;
        }
        float e = p * p * (3f - 2f * p);
        e = Mathf.Lerp(e, p * p, 0.5f); // accelerate into the sigil
        Vector3 a = Vector3.Lerp(m.Start, m.Control, e);
        Vector3 b = Vector3.Lerp(m.Control, m.End, e);
        g.Transform.position = Vector3.Lerp(a, b, e);
        float alpha = Smooth(0f, 0.15f, p) * (1f - Smooth(0.85f, 1f, p)) * weight;
        g.Set(alpha, m.Size * Mathf.Lerp(1f, 0.55f, p) * Mathf.Lerp(0.5f, 1f, weight));
    }

    // ----------------------------------------------------------- particles ---
    void SpawnLayer(RitualParticleLayer layer, string name)
    {
        if (layer == null || !layer.Enabled || layer.Count <= 0)
            return;

        Texture2D texture = layer.Texture != null ? layer.Texture : LoadTexture("Glow");
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = Vector3.Lerp(targetPos, sigilPos, 0.6f);
        go.transform.rotation = transform.parent != null ? transform.parent.rotation : Quaternion.identity;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        int count = Mathf.Max(1, Mathf.RoundToInt(layer.Count * (fx.Major ? 1f : 0.6f)));
        float speedScale = fx.Major ? 1f : 0.8f;

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = Mathf.Max(0.05f, layer.Duration * pace);
        main.startDelay = Mathf.Max(0f, layer.Delay * pace);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Lifetime.x * pace, layer.Lifetime.y * pace);
        main.startSpeed = new ParticleSystem.MinMaxCurve(layer.Speed.x * speedScale, layer.Speed.y * speedScale);
        main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x * scale * ParticleSizeScale, layer.Size.y * scale * ParticleSizeScale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(layer.ColorA, layer.ColorB);
        main.gravityModifier = layer.Gravity;
        main.maxParticles = count;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        if (layer.Duration <= 0f)
        {
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }
        else
        {
            emission.rateOverTime = count / (layer.Duration * pace);
        }

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        switch (layer.Shape)
        {
            case RitualParticleShape.Radial:
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 1.5f * scale;
                break;
            case RitualParticleShape.Sphere:
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 1.5f * scale;
                break;
            case RitualParticleShape.Rise:
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 35f;
                shape.radius = 4f * scale;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                break;
            case RitualParticleShape.Fall:
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(22f * scale, 2f, 2f);
                shape.position = new Vector3(0f, 16f * scale, 0f);
                shape.rotation = new Vector3(90f, 0f, 0f);
                break;
        }

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.6f));

        if (layer.Spin != Vector2.zero)
        {
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(layer.Spin.x * Mathf.Deg2Rad, layer.Spin.y * Mathf.Deg2Rad);
        }

        if (layer.Drag > 0f)
        {
            ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1000f;
            limit.drag = layer.Drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = layer.Stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        if (layer.Stretch)
        {
            psr.velocityScale = 0.06f;
            psr.lengthScale = 1.5f;
        }
        psr.sortMode = ParticleSystemSortMode.Distance;
        psr.sortingOrder = SortingOrder + 6;
        psr.sharedMaterial = GetParticleMaterial(texture, layer.Additive, layer.Additive ? layer.Intensity : 1f);

        ps.Play();
    }

    static Material GetParticleMaterial(Texture2D texture, bool additive, float intensity)
    {
        if (particleMaterials.TryGetValue((texture, additive), out Material cached) && cached != null)
        {
            cached.SetFloat(IntensityId, intensity);
            return cached;
        }
        Material baseMaterial = additive ? AddMaterial : AlphaMaterial;
        Material m = new Material(baseMaterial) { name = baseMaterial.name + "_" + texture.name };
        m.SetTexture(MainTexId, texture);
        m.SetFloat(IntensityId, intensity);
        particleMaterials[(texture, additive)] = m;
        return m;
    }

    // ------------------------------------------------------------- helpers ---
    Glyph MakeGlyph(string name, Texture2D texture, bool additive, Color color, float intensity, Vector3 position, Quaternion rotation, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = additive ? AddMaterial : AlphaMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = SortingOrder + order;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        if (texture != null)
            block.SetTexture(MainTexId, texture);
        return new Glyph { Transform = go.transform, Renderer = r, Block = block, Color = color, Intensity = intensity };
    }

    static Texture2D LoadTexture(string name)
    {
        if (!textures.TryGetValue(name, out Texture2D t) || t == null)
        {
            t = Resources.Load<Texture2D>(TexturePath + name);
            textures[name] = t;
        }
        return t;
    }

    static Material AddMaterial
    {
        get
        {
            if (addMaterial == null)
                addMaterial = Resources.Load<Material>(AddMaterialPath);
            return addMaterial;
        }
    }

    static Material AlphaMaterial
    {
        get
        {
            if (alphaMaterial == null)
                alphaMaterial = Resources.Load<Material>(AlphaMaterialPath);
            return alphaMaterial;
        }
    }

    static Mesh QuadMesh
    {
        get
        {
            if (quadMesh != null)
                return quadMesh;
            quadMesh = new Mesh { name = "RitualQuad" };
            quadMesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
            quadMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quadMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quadMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quadMesh.RecalculateBounds();
            return quadMesh;
        }
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float EaseOut(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }
}
