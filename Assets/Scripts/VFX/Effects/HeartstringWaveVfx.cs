using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A heartstring breaks: a great wave of painted gold rolls out from the player's portrait and washes over the whole
/// field, off every edge of the screen. Layers of Gold strokes, each stroke born as the wave's front reaches it:
///   Wash    long streaks along the flow that fill in behind the front and thin away, so the board is soon clear again;
///   Crest   strokes lying along the front and carried with it, the wave's edge;
///   Spray   small flecks thrown ahead of the crest;
///   Flecks  a few left hanging in its wake.
/// A gold light flares over the portrait and swells with the wave, and embers fly off the break.
/// The strokes lie in a plane parallel to the board, lifted above the cards. Sizes are in world units (a board card is
/// about 6.6 wide); times are seconds. QueueHold releases the animation queue once the wave has crossed.
/// </summary>
public class HeartstringWaveVfx : VfxEffect
{
    public string StrokeSet = "Images/Particles/Gold";
    // The crest is the light heart of the wave; the wash behind it is the deep gold of the ramp's body
    const string CrestMaterial = "VFX/Materials/BrushStrokeGoldWave";
    const string WashMaterial = "VFX/Materials/BrushStrokeGoldWash";

    // Time the front takes from the portrait to the farthest corner of the screen; it starts fast and slows as it spreads
    public float SweepDuration = 1.15f;
    // How far the plane of the wave sits above the portrait, toward the camera: clear of cards and altars
    public float PlaneLift = 9f;
    // The front bulges and lags by up to this fraction of its radius, so it's a wave's edge and not a drawn circle
    public float Raggedness = 0.16f;

    public Color LightColor = new Color(1f, 0.78f, 0.4f);
    public float LightPeak = 1500f;
    public float LightRange = 60f;
    public float LightHeight = 14f;

    // A low rush that swells as the front crosses, in the key of the heartstring strum played with it. Rendered to
    // SweepDuration by Tools/Audio/build_heartstring_wave.py; empty for silence
    public string SoundPath = "Audio/SFX/HeartstringWave";
    public float SoundVolume = 1f;

    public string SortingLayerName = "CardLayer";
    public int SortingOrder = 9000;

    public class Layer
    {
        // Stroke length, and the spacing of strokes outward (Step) and along the front (Arc)
        public float Length = 8f;
        // Above 1 draws longer, thinner strokes
        public float Stretch = 1f;
        public string Material = CrestMaterial;
        public float Step = 4f;
        public float Arc = 4f;
        // Along the flow (true) or lying along the front (false)
        public bool AlongFlow;
        public float AngleJitter = 12f;
        // Seconds after the front passes; negative runs ahead of it
        public float Delay;
        public float PaintIn = 0.1f;
        public float Hold = 0.1f;
        public float WipeOut = 0.3f;
        // Fraction of the front's speed each stroke is carried outward at
        public float Carry = 0.3f;
        // Opacity at the portrait and at the far edge
        public float OpacityNear = 1f;
        public float OpacityFar = 1f;
        public int Order;
    }

    public Layer[] Layers =
    {
        // Wash
        new Layer { Length = 17f, Stretch = 1.8f, Step = 5f, Arc = 3f, AlongFlow = true, AngleJitter = 7f, Delay = 0.02f,
            PaintIn = 0.18f, Hold = 0.06f, WipeOut = 0.6f, Carry = 0.3f, OpacityNear = 0.92f, OpacityFar = 0.8f,
            Material = WashMaterial, Order = 0 },
        // Crest
        new Layer { Length = 11f, Stretch = 1.35f, Step = 3.2f, Arc = 5f, AngleJitter = 12f,
            PaintIn = 0.08f, Hold = 0.08f, WipeOut = 0.3f, Carry = 0.55f, Order = 3000 },
        // Spray
        new Layer { Length = 2.6f, Step = 5f, Arc = 6f, AlongFlow = true, AngleJitter = 30f, Delay = -0.05f,
            PaintIn = 0.05f, Hold = 0.08f, WipeOut = 0.25f, Carry = 0.9f, Order = 6000 },
        // Flecks left hanging in its wake
        new Layer { Length = 1.7f, Step = 7f, Arc = 8f, AlongFlow = true, AngleJitter = 60f, Delay = 0.3f,
            PaintIn = 0.1f, Hold = 0.35f, WipeOut = 0.8f, Carry = 0.06f, OpacityFar = 0.8f, Order = 9000 },
    };

    public HeartstringWaveVfx()
    {
        QueueHold = 1.1f;
    }

    public override void Play(VfxContext context, Action onComplete)
    {
        PlaySound();

        Sprite[] sprites = Resources.LoadAll<Sprite>(StrokeSet);
        Camera cam = Camera.main;
        if (sprites.Length > 0 && cam != null && context.Field != null)
        {
            GameObject go = new GameObject("HeartstringWaveVfx");
            go.transform.SetParent(context.Field, false);
            go.AddComponent<HeartstringWaveRun>().Begin(this, Origin(context), cam, context.Field, sprites);
        }
        else
        {
            Debug.LogWarning("HeartstringWaveVfx: missing strokes, camera or field.");
        }

        CompleteAfterHold(onComplete);
    }

    void PlaySound()
    {
        if (string.IsNullOrEmpty(SoundPath) || View.Instance == null || View.Instance.AudioHandler == null)
            return;

        AudioClip clip = Resources.Load<AudioClip>(SoundPath);
        if (clip == null)
            Debug.LogWarning("HeartstringWaveVfx: missing sound Resources/" + SoundPath);
        View.Instance.AudioHandler.PlayOneShot(clip, SoundVolume);
    }

    // The middle of the portrait, not of the ViewPlayer that holds it
    Vector3 Origin(VfxContext context)
    {
        ViewPlayer player = (Anchor == VfxAnchor.Target ? context.Target : context.Source) as ViewPlayer;
        if (player != null && player.ViewPlayerPortrait != null && player.ViewPlayerPortrait.PortraitContainer != null)
            return player.ViewPlayerPortrait.PortraitContainer.position;
        Transform anchor = context.GetAnchorTransform(Anchor);
        return anchor != null ? anchor.position : context.Field.position;
    }
}

/// <summary>One playing HeartstringWaveVfx; destroys itself when the last stroke is gone.</summary>
public class HeartstringWaveRun : MonoBehaviour
{
    const float ScreenMargin = 0.12f;   // strokes centred this far (viewport fraction) off the screen are skipped
    const float FallbackReach = 70f;

    class Stroke
    {
        public HeartstringWaveVfx.Layer Layer;
        public float Born;
        public Vector3 Position;    // local to the run: XY in the wave's plane
        public Vector3 Velocity;
        public float Angle;
        public float Opacity;
        public float Seed;
        public Sprite Sprite;
        public int Order;
        public SpriteRenderer Renderer;
    }

    HeartstringWaveVfx fx;
    readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    int sortingLayerID;
    // Soonest first; strokes before `next` have been born
    readonly List<Stroke> strokes = new List<Stroke>();
    readonly List<Stroke> alive = new List<Stroke>();
    readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
    int next;
    float elapsed;
    float reach;
    float raggedSeed;
    Light waveLight;

    public void Begin(HeartstringWaveVfx effect, Vector3 origin, Camera cam, Transform field, Sprite[] sprites)
    {
        fx = effect;
        sortingLayerID = SortingLayer.NameToID(fx.SortingLayerName);
        raggedSeed = UnityEngine.Random.value * 100f;

        // A plane parallel to the board above the cards, met where the portrait appears on screen
        Vector3 normal = field.forward;
        if (Vector3.Dot(normal, cam.transform.position - origin) < 0f)
            normal = -normal;
        Plane plane = new Plane(normal, origin + normal * fx.PlaneLift);
        Ray toPortrait = new Ray(cam.transform.position, origin - cam.transform.position);
        Vector3 start = plane.Raycast(toPortrait, out float distance) ? toPortrait.GetPoint(distance) : origin;
        transform.SetPositionAndRotation(start, Quaternion.LookRotation(-normal, field.up));
        // World-sized strokes whatever the field's scale
        Vector3 parentScale = field.lossyScale;
        transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);

        reach = FarthestCorner(cam, plane, start);
        foreach (HeartstringWaveVfx.Layer layer in fx.Layers)
            Lay(layer, cam, sprites);
        strokes.Sort((a, b) => a.Born.CompareTo(b.Born));

        // Paint is flat; its light is real
        GameObject lightObject = new GameObject("WaveLight");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.position = origin + normal * fx.LightHeight;
        waveLight = lightObject.AddComponent<Light>();
        waveLight.type = LightType.Point;
        waveLight.color = fx.LightColor;
        waveLight.range = fx.LightRange;
        waveLight.intensity = 0f;
        waveLight.shadows = LightShadows.None;
    }

    static float FarthestCorner(Camera cam, Plane plane, Vector3 start)
    {
        float farthest = 0f;
        for (int i = 0; i < 4; i++)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(i % 2, i / 2, 0f));
            if (!plane.Raycast(ray, out float distance))
                return FallbackReach;
            farthest = Mathf.Max(farthest, Vector3.Distance(start, ray.GetPoint(distance)));
        }
        return farthest;
    }

    // Rings of strokes from the portrait to the farthest corner, each born when the front gets there
    void Lay(HeartstringWaveVfx.Layer layer, Camera cam, Sprite[] sprites)
    {
        int order = 0;
        for (float ring = layer.Step * 0.5f; ring < reach * 1.05f; ring += layer.Step)
        {
            int count = Mathf.Max(5, Mathf.RoundToInt(2f * Mathf.PI * ring / layer.Arc));
            float turn = UnityEngine.Random.value;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + turn + UnityEngine.Random.Range(-0.3f, 0.3f)) / count * 2f * Mathf.PI;
                float radius = ring + UnityEngine.Random.Range(-0.4f, 0.4f) * layer.Step;
                Vector3 outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 position = outward * radius;
                Vector3 view = cam.WorldToViewportPoint(transform.TransformPoint(position));
                if (view.z <= 0f || view.x < -ScreenMargin || view.x > 1f + ScreenMargin || view.y < -ScreenMargin || view.y > 1f + ScreenMargin)
                    continue;

                float progress = Mathf.Clamp01(radius / reach);
                float x = FrontTime(Mathf.Clamp01(progress * Bulge(angle)));
                float speed = reach / fx.SweepDuration * (1.5f - x);
                // Sprites paint along their own up: outward for the wash, along the front (either way) for the crest
                float facing = angle * Mathf.Rad2Deg - 90f;
                if (!layer.AlongFlow)
                    facing += UnityEngine.Random.value < 0.5f ? 90f : -90f;

                strokes.Add(new Stroke
                {
                    Layer = layer,
                    Born = Mathf.Max(0f, x * fx.SweepDuration + layer.Delay),
                    Position = position,
                    Velocity = outward * (speed * layer.Carry),
                    Angle = facing + UnityEngine.Random.Range(-layer.AngleJitter, layer.AngleJitter),
                    Opacity = Mathf.Lerp(layer.OpacityNear, layer.OpacityFar, progress),
                    Seed = UnityEngine.Random.value,
                    Sprite = sprites[UnityEngine.Random.Range(0, sprites.Length)],
                    Order = fx.SortingOrder + layer.Order + order++ % 3000,
                });
            }
        }
    }

    // The front's radius is reach * x * (1.5 - x / 2) at x = 0-1 through the sweep; this is x for a 0-1 radius
    static float FrontTime(float radius)
    {
        return 1.5f - Mathf.Sqrt(2.25f - 2f * radius);
    }

    // Above 1 the front lags in this direction, below 1 it runs ahead; smooth and seamless round the circle
    float Bulge(float angle)
    {
        float noise = Mathf.PerlinNoise(raggedSeed + Mathf.Cos(angle) * 2.2f, raggedSeed + Mathf.Sin(angle) * 2.2f);
        return 1f + (noise - 0.5f) * 2f * fx.Raggedness;
    }

    void Update()
    {
        elapsed += Time.deltaTime;

        while (next < strokes.Count && strokes[next].Born <= elapsed)
            Birth(strokes[next++]);

        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (!Paint(alive[i]))
            {
                alive[i].Renderer.gameObject.SetActive(false);
                free.Push(alive[i].Renderer);
                alive.RemoveAt(i);
            }
        }

        // Flares as the string snaps, then dies away as the wave leaves
        float flare = Mathf.Clamp01(elapsed / 0.08f) * Mathf.Pow(1f - Mathf.Clamp01(elapsed / (fx.SweepDuration * 1.5f)), 2f);
        waveLight.intensity = fx.LightPeak * flare * GameSettings.ScreenFlashScale;

        if (next >= strokes.Count && alive.Count == 0 && flare <= 0f)
            Destroy(gameObject);
    }

    // Leaving the fight mid-wave switches the field off: don't come back half-played with the next one
    void OnDisable()
    {
        Destroy(gameObject);
    }

    void Birth(Stroke stroke)
    {
        SpriteRenderer strokeRenderer;
        if (free.Count > 0)
        {
            strokeRenderer = free.Pop();
            strokeRenderer.gameObject.SetActive(true);
        }
        else
        {
            GameObject go = new GameObject("Stroke");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            strokeRenderer = go.AddComponent<SpriteRenderer>();
            strokeRenderer.sortingLayerID = sortingLayerID;
        }

        strokeRenderer.sharedMaterial = MaterialFor(stroke.Layer);
        strokeRenderer.sprite = stroke.Sprite;
        strokeRenderer.sortingOrder = stroke.Order;
        float scale = stroke.Layer.Length / Mathf.Max(0.01f, stroke.Sprite.bounds.size.y) * UnityEngine.Random.Range(0.8f, 1.2f);
        float width = scale / stroke.Layer.Stretch;
        strokeRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, stroke.Angle);
        strokeRenderer.transform.localScale = new Vector3(UnityEngine.Random.value < 0.5f ? -width : width, scale, 1f);
        stroke.Renderer = strokeRenderer;
        alive.Add(stroke);
    }

    Material MaterialFor(HeartstringWaveVfx.Layer layer)
    {
        if (!materials.TryGetValue(layer.Material, out Material material))
        {
            material = Resources.Load<Material>(layer.Material);
            if (material == null)
                material = BrushStrokeFlurryVfx.GetDefaultMaterial();
            materials[layer.Material] = material;
        }
        return material;
    }

    // False once the stroke has wiped out
    bool Paint(Stroke stroke)
    {
        HeartstringWaveVfx.Layer layer = stroke.Layer;
        float age = elapsed - stroke.Born;
        float wipeAge = age - layer.PaintIn - layer.Hold;
        if (wipeAge >= layer.WipeOut)
            return false;

        float reveal = BrushStroke.EaseOutCubic(age / layer.PaintIn);
        float erase = wipeAge > 0f ? BrushStroke.EaseOutCubic(wipeAge / layer.WipeOut) : 0f;
        stroke.Renderer.color = BrushStroke.EncodeState(reveal, erase, stroke.Seed, stroke.Opacity);
        stroke.Renderer.transform.localPosition = stroke.Position + stroke.Velocity * age;
        return true;
    }
}
