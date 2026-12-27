using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// A brazier's fire. Painted (the default): a bed of glowing coals filling the bowl and painted flame tongues rising
/// off it (Pharmakos/BrazierCoals and Pharmakos/PaintedFlame), drawn with Graphics.DrawMesh in the space of the sibling
/// "Brazier" model, so they fit its bowl whatever the instance's scale; plus a particle system of sparks. With Painted
/// off it falls back to the old soft flame billboards. The particle systems are children it builds itself.
/// No lights here: the torch light next to it is a TorchFlickerLight.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class FlickeringFireEffect : MonoBehaviour
{
    const string FlameMaterialPath = "Assets/VFX/Fire/Materials/Fire_Flames.mat";
    const string SparkMaterialPath = "Assets/VFX/Fire/Materials/Fire_Sparks.mat";

    const string FlamesChildName = "Flames";
    const string SparksChildName = "Sparks";

    [SerializeField]
    Material flameMaterial;

    [SerializeField]
    Material sparkMaterial;

    [Tooltip("Overall scale of the effect (approximate flame height / spread).")]
    [SerializeField]
    float effectScale = 1f;

    [Tooltip("How fast the particle simulation runs (1 = default). Affects motion, flicker, and overall pacing.")]
    [SerializeField]
    [Min(0.01f)]
    float animationSpeed = 1f;

    [Header("Painted fire")]
    [Tooltip("Coals and painted flames in the brazier's bowl instead of the old soft flame billboards.")]
    [SerializeField]
    bool painted = true;

    [Tooltip("Empty = Resources/VFX/Materials/PaintedFlame.")]
    [SerializeField]
    Material paintedFlameMaterial;

    [Tooltip("Empty = Resources/VFX/Materials/BrazierCoals.")]
    [SerializeField]
    Material coalMaterial;

    [Tooltip("Size of the painted flames relative to the bowl (1 = the temple's braziers).")]
    [SerializeField]
    [Min(0.05f)]
    float paintedFlameSize = 1f;

    [Tooltip("The bowl the coals fill and the flames rise from. Empty = the sibling named Brazier.")]
    [SerializeField]
    Transform bowl;

    const string PaintedFlameResource = "VFX/Materials/PaintedFlame";
    const string CoalResource = "VFX/Materials/BrazierCoals";

    ParticleSystem flames;
    ParticleSystem sparks;
    MaterialPropertyBlock paintedBlock;

    /// <summary>Runtime only: how high the painted fire burns, on top of its authored size. 1 = as authored, 0 = bare coals.</summary>
    public float Strength
    {
        get => strength;
        set
        {
            strength = Mathf.Max(0f, value);
            if (sparks == null) return;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.enabled = strength > 0.55f;
        }
    }
    float strength = 1f;

#if UNITY_EDITOR
    void Reset()
    {
        AssignDefaultMaterialsIfNeeded();
        ScheduleDeferredRebuild();
    }

    void OnValidate()
    {
        AssignDefaultMaterialsIfNeeded();
        if (flameMaterial != null && sparkMaterial != null)
            ScheduleDeferredRebuild();
    }

    void AssignDefaultMaterialsIfNeeded()
    {
        if (flameMaterial == null)
            flameMaterial = AssetDatabase.LoadAssetAtPath<Material>(FlameMaterialPath);
        if (sparkMaterial == null)
            sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
    }

    void ScheduleDeferredRebuild()
    {
        EditorApplication.delayCall -= DeferredRebuild;
        EditorApplication.delayCall += DeferredRebuild;
    }

    void DeferredRebuild()
    {
        if (this == null)
            return;

        Rebuild();
    }
#endif

    void Awake()
    {
        if (flameMaterial == null || sparkMaterial == null)
        {
            Debug.LogWarning(
                $"{nameof(FlickeringFireEffect)} on '{name}': assign flame and spark materials (defaults are applied automatically when using Reset in the editor).",
                this);
        }
    }

    void Start()
    {
        if (flameMaterial == null || sparkMaterial == null)
            return;

        Rebuild();
    }

    [ContextMenu("Rebuild particle systems")]
    void RebuildFromMenu()
    {
#if UNITY_EDITOR
        AssignDefaultMaterialsIfNeeded();
        if (!Application.isPlaying)
        {
            ScheduleDeferredRebuild();
            return;
        }
#endif
        Rebuild();
    }

    void Rebuild()
    {
        if (flameMaterial == null || sparkMaterial == null)
            return;

        effectScale = Mathf.Max(0.05f, effectScale);
        float speed = Mathf.Max(0.01f, animationSpeed);

        flames = GetOrCreateSystem(FlamesChildName, flameMaterial, (ps, s) => ConfigureFlames(ps, s, speed));
        sparks = GetOrCreateSystem(SparksChildName, sparkMaterial, (ps, s) => ConfigureSparks(ps, s, speed));

        flames.transform.localPosition = Vector3.zero;
        sparks.transform.localPosition = Vector3.zero;

        // The painted flames replace the billboards (kept, so turning Painted off brings them back)
        if (painted)
        {
            // Or they'd start again every time their screen is switched off and on.
            ParticleSystem.MainModule main = flames.main;
            main.playOnAwake = false;
            flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // ---- Painted fire ----
    // Everything below is in the Brazier model's own units: its bowl's floor is at y 0.26, the inside of the wall
    // reaches r 0.74 at y 0.42 and the rim is at y 0.57, r 0.85.

    const float CoalRadius = 0.74f;
    const float CoalEdgeHeight = 0.4f;
    const float CoalDome = 0.07f;

    static Mesh coalMesh;
    static Mesh flameMesh;

    void LateUpdate()
    {
        if (!painted) return;

        Transform frame = ResolveBowl();
        if (frame == null) return;

        Material flame = paintedFlameMaterial != null ? paintedFlameMaterial : Resources.Load<Material>(PaintedFlameResource);
        Material coals = coalMaterial != null ? coalMaterial : Resources.Load<Material>(CoalResource);
        if (flame == null || coals == null) return;

        if (coalMesh == null) coalMesh = BuildCoalMesh();
        if (flameMesh == null) flameMesh = BuildFlameMesh();

        if (paintedBlock == null)
        {
            paintedBlock = new MaterialPropertyBlock();
            // Each brazier burns out of step with the others
            Vector3 p = transform.position;
            paintedBlock.SetFloat("_Seed", Mathf.Repeat(p.x * 0.731f + p.y * 0.373f + p.z * 0.917f, 97f));
        }

        Matrix4x4 bowlMatrix = frame.localToWorldMatrix;
        Matrix4x4 flameMatrix = bowlMatrix
            * Matrix4x4.Translate(new Vector3(0f, CoalEdgeHeight, 0f))
            * Matrix4x4.Scale(Vector3.one * (paintedFlameSize * strength))
            * Matrix4x4.Translate(new Vector3(0f, -CoalEdgeHeight, 0f));
        int layer = gameObject.layer;
        Graphics.DrawMesh(coalMesh, bowlMatrix, coals, layer, null, 0, paintedBlock, false, false);
        if (strength > 0.01f)
            Graphics.DrawMesh(flameMesh, flameMatrix, flame, layer, null, 0, paintedBlock, false, false);
    }

    Transform ResolveBowl()
    {
        if (bowl != null) return bowl;
        return transform.parent != null ? transform.parent.Find("Brazier") : null;
    }

    static float CoalSurface(float r)
    {
        float k = Mathf.Clamp01(r / CoalRadius);
        return CoalEdgeHeight + CoalDome * (1f - k * k);
    }

    // A low dome of coals filling the bowl, a little lumpy so the chunks catch the light unevenly
    static Mesh BuildCoalMesh()
    {
        const int rings = 10;
        const int segments = 40;
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();

        vertices.Add(new Vector3(0f, CoalSurface(0f), 0f));
        for (int ring = 1; ring <= rings; ring++)
        {
            float r = CoalRadius * ring / rings;
            for (int s = 0; s < segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                float lump = ring < rings ? (Mathf.PerlinNoise(Mathf.Cos(a) * r * 9f + 3.1f, Mathf.Sin(a) * r * 9f + 7.7f) - 0.5f) * 0.035f : 0f;
                vertices.Add(new Vector3(Mathf.Cos(a) * r, CoalSurface(r) + lump, Mathf.Sin(a) * r));
            }
        }

        for (int s = 0; s < segments; s++)
        {
            int next = (s + 1) % segments;
            triangles.Add(0);
            triangles.Add(1 + next);
            triangles.Add(1 + s);
        }
        for (int ring = 1; ring < rings; ring++)
        {
            int inner = 1 + (ring - 1) * segments;
            int outer = 1 + ring * segments;
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                triangles.Add(inner + s);
                triangles.Add(inner + next);
                triangles.Add(outer + next);
                triangles.Add(inner + s);
                triangles.Add(outer + next);
                triangles.Add(outer + s);
            }
        }

        var mesh = new Mesh { name = "BrazierCoals", hideFlags = HideFlags.DontSave };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Flame tongues: x, z on the coals, height, width (bowl units), heat. Listed back to front (cameras look along +z)
    static readonly float[,] Tongues =
    {
        { -0.06f,  0.22f, 0.66f, 0.90f, 0.85f },
        {  0.26f,  0.10f, 0.46f, 0.70f, 0.75f },
        { -0.28f,  0.08f, 0.50f, 0.70f, 0.75f },
        {  0.00f,  0.00f, 0.88f, 1.00f, 1.0f },
        {  0.18f, -0.10f, 0.56f, 0.72f, 0.85f },
        { -0.17f, -0.12f, 0.52f, 0.72f, 0.85f },
        {  0.04f, -0.24f, 0.34f, 0.64f, 0.7f },
    };

    static Mesh BuildFlameMesh()
    {
        int count = Tongues.GetLength(0);
        var vertices = new Vector3[count * 4];
        var uvs = new Vector2[count * 4];
        var corners = new Vector2[count * 4];
        var colors = new Color[count * 4];
        var triangles = new int[count * 6];

        for (int i = 0; i < count; i++)
        {
            float x = Tongues[i, 0], z = Tongues[i, 1], height = Tongues[i, 2], width = Tongues[i, 3], heat = Tongues[i, 4];
            // Sunk a little into the coals, which hide the tongue's flat base so it grows out of the bed
            Vector3 pivot = new Vector3(x, CoalSurface(Mathf.Sqrt(x * x + z * z)) - 0.07f, z);
            Color data = new Color((i * 0.618f) % 1f, heat, 0f, 1f);
            for (int c = 0; c < 4; c++)
            {
                int v = i * 4 + c;
                float u = c % 2;
                float up = c / 2;
                vertices[v] = pivot;
                uvs[v] = new Vector2(u, up);
                corners[v] = new Vector2((u - 0.5f) * width, up * height);
                colors[v] = data;
            }
            int t = i * 6, b = i * 4;
            triangles[t] = b; triangles[t + 1] = b + 2; triangles[t + 2] = b + 1;
            triangles[t + 3] = b + 1; triangles[t + 4] = b + 2; triangles[t + 5] = b + 3;
        }

        var mesh = new Mesh { name = "PaintedFlame", hideFlags = HideFlags.DontSave };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.uv2 = corners;
        mesh.colors = colors;
        mesh.triangles = triangles;
        // The quads turn to face the camera in the shader, so the bounds must hold them whichever way they turn
        mesh.bounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(3f, 3f, 3f));
        return mesh;
    }

    ParticleSystem GetOrCreateSystem(string childName, Material mat, System.Action<ParticleSystem, float> configure)
    {
        Transform existing = transform.Find(childName);
        GameObject go;
        if (existing == null)
        {
            go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.AddComponent<ParticleSystem>();
        }
        else
            go = existing.gameObject;

        var ps = go.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var renderer = go.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingFudge = -4f;

        configure(ps, effectScale);
        ps.Play();

        return ps;
    }

    static void ConfigureFlames(ParticleSystem ps, float s, float animSpeed)
    {
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.simulationSpeed = animSpeed;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f * s, 1.05f * s);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f * s, 1.05f * s);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f * s, 0.52f * s);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI * 0.35f, Mathf.PI * 0.35f);
        main.gravityModifier = 0f;
        main.maxParticles = 200;
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(22f, 48f);

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.06f * s;
        shape.radiusThickness = 0f;
        shape.length = 0.12f * s;
        shape.arc = 360f;
        shape.randomDirectionAmount = 0.08f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(BuildFlameColorGradient());

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, BuildFlameSizeCurve());

        var rol = ps.rotationOverLifetime;
        rol.enabled = true;
        rol.separateAxes = true;
        rol.x = new ParticleSystem.MinMaxCurve(0f);
        rol.y = new ParticleSystem.MinMaxCurve(0f);
        rol.z = new ParticleSystem.MinMaxCurve(-32f, 32f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.12f * s, 0.38f * s);
        noise.frequency = 0.9f;
        noise.scrollSpeed = 0.42f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.High;
        noise.separateAxes = false;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f * s, 0.15f * s);
        vel.z = new ParticleSystem.MinMaxCurve(-0.15f * s, 0.15f * s);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0.35f * s);
    }

    static void ConfigureSparks(ParticleSystem ps, float s, float animSpeed)
    {
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.simulationSpeed = animSpeed;
        main.duration = 1.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f * s, 0.42f * s);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f * s, 3.8f * s);
        main.startSize = new ParticleSystem.MinMaxCurve(0.018f * s, 0.065f * s);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        main.gravityModifier = 0.35f;
        main.maxParticles = 120;
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(6f, 14f);

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.03f * s;
        shape.radiusThickness = 0f;
        shape.length = 0.05f * s;
        shape.randomDirectionAmount = 0.15f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(BuildSparkColorGradient());

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, BuildSparkSizeCurve());

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.08f * s;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 0.6f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Medium;
    }

    static Gradient BuildFlameColorGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.2f, 0.18f, 0.04f), 0f),
                new GradientColorKey(new Color(1.4f, 0.42f, 0.1f), 0.18f),
                new GradientColorKey(new Color(1.5f, 0.85f, 0.28f), 0.48f),
                new GradientColorKey(new Color(0.45f, 0.06f, 0.01f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.06f),
                new GradientAlphaKey(0.8f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    static AnimationCurve BuildFlameSizeCurve()
    {
        return new AnimationCurve(
            new Keyframe(0f, 0.3f),
            new Keyframe(0.12f, 1f),
            new Keyframe(0.55f, 0.88f),
            new Keyframe(1f, 0.02f));
    }

    static Gradient BuildSparkColorGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                // Pale gold cooling through terracotta (the style guide's embers; the old yellows read lime)
                new GradientColorKey(new Color(1f, 0.82f, 0.5f), 0f),
                new GradientColorKey(new Color(1f, 0.55f, 0.22f), 0.35f),
                new GradientColorKey(new Color(0.7f, 0.22f, 0.08f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.05f),
                new GradientAlphaKey(0.65f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        return g;
    }

    static AnimationCurve BuildSparkSizeCurve()
    {
        return new AnimationCurve(
            new Keyframe(0f, 0.4f),
            new Keyframe(0.2f, 1f),
            new Keyframe(1f, 0f));
    }
}
