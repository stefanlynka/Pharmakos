using UnityEngine;

/// <summary>
/// The thread (or pair of threads) a shop item hangs from on the loom: drawn straight up from this transform's
/// position, out past the top of the frame. A card hangs from one thread and a trinket from two, so the threads show
/// the price in heartstrings. <see cref="Lit"/> swaps in the lyre's glowing heartstring material (the shop lights the
/// hovered item's threads); <see cref="Retract"/> pulls the thread up off the item when it's bought.
/// Drawn with Graphics.DrawMesh (no child objects), so it shows in edit mode too.
/// </summary>
[ExecuteAlways]
public class HangingString : MonoBehaviour
{
    [Tooltip("1 for a card, 2 for a trinket: one thread per heartstring it costs.")]
    [Range(1, 4)] public int Count = 1;
    [Tooltip("Distance between neighbouring threads, along this transform's right.")]
    public float Spacing = 0.1f;
    [Tooltip("How far each thread rises above its anchor (past the top of the frame).")]
    public float Length = 1.2f;
    [Tooltip("Extra height on the outer threads of a pair, so they meet a round item's rim instead of its middle.")]
    public float OuterDrop = 0f;
    public float Width = 0.0032f;
    public float LitWidth = 0.0042f;

    [Header("Materials")]
    public Material RestMaterial;
    [Tooltip("The lyre's glowing heartstring (HeartstringGlowing), so a lit thread matches the lyre's lit strings.")]
    public Material LitMaterial;
    [Tooltip("The small knot where the thread meets the item.")]
    public Material KnotMaterial;
    public float KnotSize = 0.011f;

    [Header("Sway")]
    [Tooltip("How far the thread swings either side, in degrees, pivoting at its top (out of frame). The item hanging from it moves with it (ShopHandler).")]
    public float SwayDegrees = 0.6f;
    [Tooltip("Seconds for one full swing. Each thread gets its own phase and a slightly different period, so they never swing in step.")]
    public float SwayPeriod = 6f;

    [Header("Refusal (clicking an item you can't afford)")]
    [Tooltip("How far the item swings at first, in degrees, on top of the sway.")]
    public float JoltDegrees = 2.2f;
    [Tooltip("Seconds until the jolt has died away.")]
    public float JoltDuration = 0.7f;
    [Tooltip("Swings per second.")]
    public float JoltRate = 4.5f;

    float joltStart = float.NegativeInfinity;

    /// <summary>Swings the thread and its item sharply for a moment: the loom won't let this one go.</summary>
    public void Jolt() => joltStart = Time.time;

    float JoltAngle()
    {
        float t = Time.time - joltStart;
        if (JoltDuration <= 0f || t < 0f || t >= JoltDuration)
            return 0f;
        float fade = 1f - t / JoltDuration;
        return JoltDegrees * fade * fade * Mathf.Sin(t * JoltRate * Mathf.PI * 2f);
    }

    [Header("State (set by ShopHandler)")]
    public bool Lit;
    [Tooltip("Raises the whole thread (and the item, which follows HangOffset) along its up: the shop lowers its stock in on entry.")]
    public float Lift;
    [Tooltip("0 = reaching the item, 1 = pulled all the way up out of sight.")]
    [Range(0f, 1f)] public float Retract;
    public bool Hidden;

    static Mesh quad;
    static Mesh knot;

    static Mesh Quad
    {
        get
        {
            if (quad == null)
            {
                // A unit strip rising from the origin, facing -z (toward a camera looking along +z)
                quad = new Mesh { name = "HangingStringQuad", hideFlags = HideFlags.HideAndDontSave };
                quad.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) };
                quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quad.RecalculateBounds();
            }
            return quad;
        }
    }

    static Mesh Knot
    {
        get
        {
            if (knot == null)
            {
                // A small diamond bead
                knot = new Mesh { name = "HangingStringKnot", hideFlags = HideFlags.HideAndDontSave };
                knot.vertices = new[] { new Vector3(0f, -0.5f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0f, 0.5f, 0f), new Vector3(-0.5f, 0f, 0f) };
                knot.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                knot.uv = new[] { new Vector2(0.5f, 0), new Vector2(1, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 0.5f) };
                knot.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                knot.RecalculateBounds();
            }
            return knot;
        }
    }

    float Phase => Mathf.Repeat(transform.position.x * 7.31f + transform.position.y * 3.17f, 1f) * Mathf.PI * 2f;
    float Period => SwayPeriod * (0.85f + 0.3f * Mathf.Repeat(transform.position.x * 13.7f, 1f));

    /// <summary>The swing angle now, in degrees (0 in edit mode, so the scene view stays still).</summary>
    public float SwayAngle()
    {
        if (!Application.isPlaying)
            return 0f;
        float sway = SwayDegrees == 0f || Period <= 0f ? 0f : SwayDegrees * Mathf.Sin(Time.time * Mathf.PI * 2f / Period + Phase);
        return sway + JoltAngle();
    }

    Vector3 Pivot => transform.position + transform.up * (Lift + Length);

    /// <summary>Where the thread's end is now, relative to where it hangs at rest: its lift plus its swing. The item
    /// hanging from it is placed at its rest position plus this.</summary>
    public Vector3 HangOffset()
    {
        Quaternion swing = Quaternion.AngleAxis(SwayAngle(), transform.forward);
        Vector3 down = -transform.up * Length;
        return transform.up * Lift + (swing * down - down);
    }

    void LateUpdate()
    {
        if (Hidden || Retract >= 1f)
            return;

        Material material = Lit && LitMaterial != null ? LitMaterial : RestMaterial;
        if (material == null)
            return;

        float width = Lit ? LitWidth : Width;
        Quaternion swing = Quaternion.AngleAxis(SwayAngle(), transform.forward);
        Vector3 pivot = Pivot;
        Quaternion rotation = swing * transform.rotation;
        Vector3 right = transform.right, up = transform.up;
        Vector3 anchor = transform.position + up * Lift;
        int layer = gameObject.layer;

        for (int i = 0; i < Count; i++)
        {
            float offset = (i - (Count - 1) * 0.5f) * Spacing;
            bool outer = Count > 1 && (i == 0 || i == Count - 1);
            float drop = outer ? OuterDrop : 0f;
            float length = Length - drop;
            float lift = Retract * length;
            Vector3 bottom = anchor + right * offset + up * (drop + lift);
            bottom = pivot + swing * (bottom - pivot);

            Matrix4x4 strand = Matrix4x4.TRS(bottom, rotation, new Vector3(width, length - lift, 1f));
            Graphics.DrawMesh(Quad, strand, material, layer);

            if (KnotMaterial != null && Retract <= 0f)
            {
                Material knotMaterial = Lit && LitMaterial != null ? LitMaterial : KnotMaterial;
                Matrix4x4 bead = Matrix4x4.TRS(bottom - transform.forward * 0.001f, rotation, new Vector3(KnotSize, KnotSize * 1.3f, 1f));
                Graphics.DrawMesh(Knot, bead, knotMaterial, layer);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.8f);
        Vector3 right = transform.right, up = transform.up;
        for (int i = 0; i < Count; i++)
        {
            float offset = (i - (Count - 1) * 0.5f) * Spacing;
            Vector3 bottom = transform.position + right * offset;
            Gizmos.DrawLine(bottom, bottom + up * Length);
        }
    }
}
