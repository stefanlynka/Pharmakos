using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The card-shaped groove carved into the main-menu altar: where a menu card is dropped to burn it.
/// Its transform sits at the groove's centre on the altar's top face (local XY = the altar surface, -Z = up out of
/// the stone, toward the camera). Size/Depth describe the cut and must match the altar model's groove (the Meshy
/// HecatombSlab; the older built slab came from MenuAltarMeshBuilder).
/// While a card is held the rim glows like every other board drop target (LaneEdgeGlow.mat, Target preset, DropGlow
/// timing): pulsing, then steady and brighter while the held card is over the groove.
/// </summary>
public class AltarGroove : MonoBehaviour
{
    [Tooltip("Inner size of the groove (the card is 5.4 x 7.59).")]
    public Vector2 Size = new Vector2(5.9f, 8.1f);
    [Tooltip("How deep the groove's floor sits below the altar's top face.")]
    public float Depth = 0.4f;
    [Tooltip("Where a card rests in the groove: how far below the top face.")]
    public float SeatDepth = 0.3f;
    [Tooltip("Size of a card laid on the altar and seated in the groove, relative to its true size (5.4 x 7.59), so it fits "
        + "between the groove's walls.")]
    public float CardScale = 1f;
    [Tooltip("A dragged card counts as over the groove while its centre is within this margin of the groove's edge.")]
    public float DropMargin = 2.5f;

    [Header("Glow")]
    [Tooltip("Additive glow drawn round the rim while a card is held (LaneEdgeGlow.mat).")]
    public Material GlowMaterial;
    [Tooltip("Colour and pulse speed. Use the Target preset so the groove matches other drop targets.")]
    public MeshHighlightSettings GlowPreset;
    [Tooltip("How far the glow band reaches into the groove, and out over the stone round it.")]
    public float GlowInnerReach = 0.35f;
    public float GlowOuterReach = 0.55f;
    [Tooltip("Lift above the top face, to avoid z-fighting.")]
    public float GlowLift = 0.02f;
    public float PulseMin = 0.6f;
    public float PulseMax = 0.8f;
    public float HoverStrength = 1.2f;
    public float FadeSpeed = 6f;
    [Tooltip("Extra strength while a card is burning in the groove.")]
    public float BurnStrength = 1.6f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    readonly DropGlow glow = new DropGlow();
    Mesh mesh;
    MaterialPropertyBlock block;
    Vector2 builtSize;
    float builtInner = -1f, builtOuter = -1f, builtLift = -1f;
    float burnLevel, burnTarget;

    /// <summary>active = a card is held; hovered = the held card is over the groove.</summary>
    public void SetHighlight(bool active, bool hovered)
    {
        glow.Set(active, hovered);
    }

    /// <summary>Holds the rim at a bright flare (a card burning in it) until switched off.</summary>
    public void SetBurning(bool burning)
    {
        burnTarget = burning ? 1f : 0f;
    }

    /// <summary>World pose of a card resting in the groove.</summary>
    public Vector3 SeatPosition => transform.TransformPoint(new Vector3(0f, 0f, SeatDepth));
    public Quaternion SeatRotation => transform.rotation;

    /// <summary>True when a world point (a dragged card's centre) is over the groove, margin included.</summary>
    public bool Contains(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        return Mathf.Abs(local.x) <= Size.x * 0.5f + DropMargin
            && Mathf.Abs(local.y) <= Size.y * 0.5f + DropMargin;
    }

    void OnDisable()
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
            mesh = null;
        }
    }

    void LateUpdate()
    {
        float speed = GlowPreset != null ? GlowPreset.pulseSpeed : 0.3f;
        float strength = glow.Update(speed, PulseMin, PulseMax, HoverStrength, FadeSpeed);
        burnLevel = Mathf.MoveTowards(burnLevel, burnTarget, Time.unscaledDeltaTime * (burnTarget > burnLevel ? 4f : 1.2f));
        strength = Mathf.Max(strength, burnLevel * BurnStrength);
        if (strength <= 0.001f || GlowMaterial == null)
            return;

        if (mesh == null || builtSize != Size || builtInner != GlowInnerReach || builtOuter != GlowOuterReach || builtLift != GlowLift)
            Rebuild();

        Color color = GlowPreset != null ? GlowPreset.glowColor : new Color(1f, 0.46f, 0.14f);
        color.a = 1f;
        block ??= new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color * strength);
        Graphics.DrawMesh(mesh, transform.localToWorldMatrix, GlowMaterial, gameObject.layer, null, 0, block, false, false);
    }

    void Rebuild()
    {
        if (mesh == null)
            mesh = new Mesh { name = "AltarGrooveGlow", hideFlags = HideFlags.DontSave };

        // Same layout as LaneEdge's band: v = 0 on the side away from the stone (here: inside the groove),
        // v = 1 out on the stone, so LaneEdgeGlow's profile puts its light on the groove's lip.
        float z = -GlowLift;
        Vector2 half = Size * 0.5f;
        Vector2 inHalf = half - Vector2.one * GlowInnerReach;
        Vector2 outHalf = half + Vector2.one * GlowOuterReach;
        Vector3[] inner =
        {
            new Vector3(-inHalf.x, -inHalf.y, z), new Vector3(inHalf.x, -inHalf.y, z),
            new Vector3(inHalf.x, inHalf.y, z), new Vector3(-inHalf.x, inHalf.y, z),
        };
        Vector3[] outer =
        {
            new Vector3(-outHalf.x, -outHalf.y, z), new Vector3(outHalf.x, -outHalf.y, z),
            new Vector3(outHalf.x, outHalf.y, z), new Vector3(-outHalf.x, outHalf.y, z),
        };

        var vertices = new List<Vector3>(16);
        var uvs = new List<Vector2>(16);
        var triangles = new List<int>(24);
        for (int side = 0; side < 4; side++)
        {
            int next = (side + 1) % 4;
            int start = vertices.Count;
            vertices.Add(inner[side]);
            vertices.Add(inner[next]);
            vertices.Add(outer[next]);
            vertices.Add(outer[side]);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0f, 1f));
            // Faces point toward -Z (up out of the stone, at the camera).
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        if (mesh.normals.Length > 0 && mesh.normals[0].z > 0f)
        {
            triangles.Reverse();
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
        }
        mesh.RecalculateBounds();

        builtSize = Size;
        builtInner = GlowInnerReach;
        builtOuter = GlowOuterReach;
        builtLift = GlowLift;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.46f, 0.14f);
        Gizmos.DrawWireCube(new Vector3(0f, 0f, Depth * 0.5f), new Vector3(Size.x, Size.y, Depth));
        Gizmos.color = new Color(1f, 0.46f, 0.14f, 0.3f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(Size.x + DropMargin * 2f, Size.y + DropMargin * 2f, 0f));
    }
}
