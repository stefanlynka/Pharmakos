using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ambient paint for a place: keeps a few painted strokes alive in a box, each painting in, drifting, then wiping out
/// and starting again somewhere else, so the effect never ends and never pops (Docs/StyleGuide.md "Effects (VFX)").
/// Strokes face the camera like the rest of the painted VFX and use the BrushStrokeReveal materials (state in the
/// vertex colour, see BrushStroke.EncodeState). Placed in the world, they are hidden behind solid things by the depth
/// test, so a mist laid round an altar's foot shows only where the floor does.
///
/// Used by the River Styx landing (mist off the river). Runs only while its camera renders, so a screen that is not
/// showing costs nothing; strokes start part-way through their lives, so the mist is already there on arrival.
/// </summary>
public class AmbientStrokes : MonoBehaviour
{
    [Header("Look")]
    [Tooltip("Resources folder of stroke sprites (e.g. Images/Particles/Foam)")]
    public string SpriteFolder = "Images/Particles/Foam";
    [Tooltip("A BrushStrokeReveal material (e.g. Resources/VFX/Materials/BrushStrokeFoam)")]
    public Material Material;
    [Tooltip("Opacity of each stroke at its fullest, picked between x and y")]
    public Vector2 Opacity = new Vector2(0.12f, 0.25f);
    [Tooltip("Size of a stroke, picked between x and y (world units across)")]
    public Vector2 Scale = new Vector2(8f, 14f);
    [Tooltip("How much longer than wide a stroke is drawn")]
    public float LengthStretch = 1f;
    [Tooltip("Roll on screen in degrees (0 = the stroke runs up the screen, 90 = across it)")]
    public float StrokeAngle = 90f;
    public float AngleJitter = 10f;

    [Header("Where, in this object's local space")]
    public Vector3 AreaCenter = Vector3.zero;
    public Vector3 AreaSize = new Vector3(20f, 2f, 20f);
    public int Count = 12;

    [Header("Life, in seconds")]
    public float PaintIn = 2.5f;
    [Tooltip("Seconds fully painted before the wipe starts, between x and y. Negative starts the wipe before Paint In ends: the paint-in eases out, so a stroke already looks whole about 60% of the way through it (at -0.4 x Paint In the wipe starts as it looks complete).")]
    public Vector2 Hold = new Vector2(2f, 4f);
    public float WipeOut = 3f;

    [Header("Motion")]
    [Tooltip("Drift in this object's local space, units per second")]
    public Vector3 Drift = new Vector3(1f, 0f, 0f);
    [Tooltip("Side to side sway, world units")]
    public float Sway = 0.5f;
    public float SwayFrequency = 0.15f;

    [Header("Drawing")]
    [Tooltip("The camera the strokes face and that must be on for them to run. Empty: Camera.main")]
    public Camera FacingCamera;
    public string SortingLayerName = "Default";
    [Tooltip("The first stroke's order; every further stroke takes the next one, so a full layer spans Count orders")]
    public int SortingOrder = 0;
    [Tooltip("The strokes lie in this object's own plane (paint on the ground) instead of facing the camera")]
    public bool LieFlat = false;

    class Stroke
    {
        public SpriteRenderer Renderer;
        public Vector3 Start;
        public float Age;
        public float Hold;
        public float Opacity;
        public float Seed;
        public float Roll;
        public float SwayPhase;
    }

    [Tooltip("Seconds the whole layer takes to fade in each time it's switched on (0 = shows at once). The card reward uses it so its smoke rises after the altar drop's camera move instead of popping in with the screen.")]
    public float FadeInOnEnable = 0f;

    /// <summary>Runtime multiplier on every stroke's opacity, for code that fades the whole layer (Zeus's storm). Not saved.</summary>
    [System.NonSerialized] public float Strength = 1f;

    readonly List<Stroke> strokes = new List<Stroke>();
    float enabledAt = -1f;

    void OnEnable()
    {
        enabledAt = Time.time;
    }
    Sprite[] sprites;

    void Start()
    {
        sprites = Resources.LoadAll<Sprite>(SpriteFolder);
        if (sprites.Length == 0 || Material == null)
        {
            Debug.LogWarning("AmbientStrokes on " + name + ": no sprites in '" + SpriteFolder + "' or no material.");
            enabled = false;
            return;
        }

        for (int i = 0; i < Count; i++)
        {
            var go = new GameObject("Stroke");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = Material;
            renderer.sortingLayerName = SortingLayerName;
            renderer.sortingOrder = SortingOrder + i;
            var stroke = new Stroke { Renderer = renderer };
            Respawn(stroke);
            // Already part-way through its life, so the place is never empty
            stroke.Age = Random.Range(0f, Lifetime(stroke));
            strokes.Add(stroke);
        }
    }

    float Lifetime(Stroke stroke) => PaintIn + stroke.Hold + WipeOut;

    void Respawn(Stroke stroke)
    {
        stroke.Start = AreaCenter + Vector3.Scale(AreaSize, new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f));
        stroke.Age = 0f;
        stroke.Hold = Random.Range(Hold.x, Hold.y);
        stroke.Opacity = Random.Range(Opacity.x, Opacity.y);
        stroke.Seed = Random.value;
        stroke.Roll = StrokeAngle + Random.Range(-AngleJitter, AngleJitter);
        stroke.SwayPhase = Random.Range(0f, 2f * Mathf.PI);

        stroke.Renderer.sprite = sprites[Random.Range(0, sprites.Length)];
        float size = Random.Range(Scale.x, Scale.y);
        // Sprites are sized in their own units; normalise to one world unit across before scaling
        float spriteWidth = Mathf.Max(0.0001f, stroke.Renderer.sprite.bounds.size.x);
        float s = size / spriteWidth;
        float flip = Random.value < 0.5f ? -1f : 1f;
        stroke.Renderer.transform.localScale = new Vector3(s * flip, s * LengthStretch, s);
    }

    void LateUpdate()
    {
        Camera cam = FacingCamera != null ? FacingCamera : Camera.main;
        if (cam == null || !cam.isActiveAndEnabled) return;

        float dt = Time.deltaTime;
        Quaternion facing = LieFlat ? transform.rotation : cam.transform.rotation;
        for (int i = 0; i < strokes.Count; i++)
        {
            Stroke stroke = strokes[i];
            stroke.Age += dt;
            float over = stroke.Age - Lifetime(stroke);
            if (over >= 0f)
            {
                Respawn(stroke);
                // Keep the time left over: after a long hitch every stroke is past its end, and starting them all from
                // zero would leave the whole layer painting and wiping in step
                stroke.Age = over % Lifetime(stroke);
            }

            float reveal = PaintIn > 0f ? BrushStroke.EaseOutCubic(Mathf.Clamp01(stroke.Age / PaintIn)) : 1f;
            float wipeAge = stroke.Age - PaintIn - stroke.Hold;
            float erase = wipeAge > 0f && WipeOut > 0f ? BrushStroke.EaseOutCubic(Mathf.Clamp01(wipeAge / WipeOut)) : 0f;
            float fade = FadeInOnEnable > 0f ? Mathf.SmoothStep(0f, 1f, (Time.time - enabledAt) / FadeInOnEnable) : 1f;
            stroke.Renderer.color = BrushStroke.EncodeState(reveal, erase, stroke.Seed, stroke.Opacity * fade * Strength);

            Transform t = stroke.Renderer.transform;
            float sway = Sway * Mathf.Sin(stroke.SwayPhase + 2f * Mathf.PI * SwayFrequency * stroke.Age);
            t.localPosition = stroke.Start + Drift * stroke.Age + new Vector3(sway, 0f, 0f);
            t.rotation = facing * Quaternion.Euler(0f, 0f, stroke.Roll);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.4f, 0.7f, 0.8f, 0.6f);
        Gizmos.DrawWireCube(AreaCenter, AreaSize);
    }
}
