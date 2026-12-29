using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paints a clean frame over the reward altar's carved key band. The Meshy sculpt carves the band as uneven nested
/// squares, with soft rosettes in the corners, and its generated texture doesn't follow them, so up close the band read
/// as splotches. The sculpt's band is almost flat (its relief is under a thousandth of the altar's height), so this
/// covers all of it with one flat frame just above it:
///   - an outer terracotta line all the way round, over the sculpt's own outer line;
///   - an inner terracotta line round the panel;
///   - between them, four strips of running key (or another band: <see cref="BandMaterial"/>), and in each corner a
///     black panel with a rosette, set off from the strips by a thin line;
///   - a thin black skirt down the frame's outer and inner edges, so no gap shows at an angle.
/// Lines keep one world thickness on every side (a fraction of the band's narrower side), so the uneven altar scales
/// don't make them thicker on two sides. Each strip repeats the key a whole number of times with cells as close to
/// square as it can, and the rosette stays round.
///
/// Put it on the RewardAltar root (its local space is the sculpt's native space); drawn with Graphics.DrawMesh, so it
/// adds no child objects. Textures: Tools/Altar/key_band.py (or wave_band.py) for the strips, Tools/Altar/band_frame.py
/// for the lines, corners and rosette.
/// </summary>
[ExecuteAlways]
public class AltarKeyBand : MonoBehaviour
{
    [Tooltip("The strips' pattern (the key; the Styx altar uses the wave).")]
    public Material BandMaterial;
    [Tooltip("Lines, corner panels and rosettes: the RewardAltar_BandFrame atlas.")]
    public Material FrameMaterial;
    public Material SkirtMaterial;
    [Tooltip("Optional: age laid over the whole top, band and panel (transparent; RewardAltar_Wear, Tools/Altar/altar_wear.py). None: as new.")]
    public Material WearMaterial;

    [Header("Band, in the altar's native units")]
    [Tooltip("Half extents (x, z) of the frame's outer edge: the outside of the sculpt's outer terracotta line, inside the altar's rounded rim.")]
    public Vector2 OuterHalfExtents = new Vector2(0.9085f, 0.5648f);
    [Tooltip("Half extents (x, z) of the frame's inner edge, where the band meets the panel.")]
    public Vector2 InnerHalfExtents = new Vector2(0.8016f, 0.4522f);
    [Tooltip("Height of the frame: just above the highest carving (the corner rosettes reach 0.2752).")]
    public float Top = 0.2756f;
    [Tooltip("How far the black skirt reaches down the frame's outer and inner edges.")]
    public float SkirtDepth = 0.005f;
    [Tooltip("Height of the panel inside the band; the wear lies just above it.")]
    public float PanelTop = 0.2661f;

    [Header("Frame, as fractions of the band's narrower side")]
    [Tooltip("Thickness of the outer and inner terracotta lines.")]
    public float LineFraction = 0.08f;
    [Tooltip("Thickness of the lines setting the corner panels off from the strips.")]
    public float SeparatorFraction = 0.05f;
    [Tooltip("Rosette diameter, as a fraction of the corner panel's shorter side.")]
    public float RosetteFill = 0.86f;

    [Tooltip("One key period is this many times the strip's width long (the tile is 8 units wide, 9 tall).")]
    public float PeriodPerWidth = 8f / 9f;

    // Where the frame atlas's pieces sit (see band_frame.py)
    static readonly Vector2 TerracottaUV = new Vector2(0.75f, 0.75f);
    static readonly Vector2 BlackUV = new Vector2(0.75f, 0.25f);
    const float RosetteU0 = 0f, RosetteU1 = 0.5f;
    // The rosette rides this far above the corner fill, so the two never fight
    const float RosetteLift = 0.0004f;
    // And the wear above that
    const float WearLift = 0.0008f;

    Mesh bandMesh;
    Mesh frameMesh;
    Mesh skirtMesh;
    Mesh wearMesh;
    Vector3 builtScale;
    int builtShape;

    void OnDisable()
    {
        DestroyMesh(ref bandMesh);
        DestroyMesh(ref frameMesh);
        DestroyMesh(ref skirtMesh);
        DestroyMesh(ref wearMesh);
    }

    void OnValidate()
    {
        builtScale = Vector3.zero;
    }

    void LateUpdate()
    {
        if (BandMaterial == null) return;

        Vector3 scale = transform.lossyScale;
        int shape = (OuterHalfExtents, InnerHalfExtents, Top, SkirtDepth, LineFraction, SeparatorFraction, RosetteFill, (PeriodPerWidth, PanelTop)).GetHashCode();
        if (bandMesh == null || scale != builtScale || shape != builtShape)
        {
            Build(scale);
            builtScale = scale;
            builtShape = shape;
        }

        Matrix4x4 matrix = transform.localToWorldMatrix;
        int layer = gameObject.layer;
        Graphics.DrawMesh(bandMesh, matrix, BandMaterial, layer, null, 0, null, false, true);
        if (FrameMaterial != null)
            Graphics.DrawMesh(frameMesh, matrix, FrameMaterial, layer, null, 0, null, false, true);
        if (SkirtMaterial != null)
            Graphics.DrawMesh(skirtMesh, matrix, SkirtMaterial, layer, null, 0, null, false, true);
        if (WearMaterial != null)
            Graphics.DrawMesh(wearMesh, matrix, WearMaterial, layer, null, 0, null, false, true);
    }

    void Build(Vector3 scale)
    {
        if (bandMesh == null) bandMesh = NewMesh("AltarKeyBand");
        if (frameMesh == null) frameMesh = NewMesh("AltarKeyBandFrame");
        if (skirtMesh == null) skirtMesh = NewMesh("AltarKeyBandSkirt");
        if (wearMesh == null) wearMesh = NewMesh("AltarKeyBandWear");

        var band = new MeshParts();
        var frame = new MeshParts();
        var skirt = new MeshParts();

        float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x)), sz = Mathf.Max(0.0001f, Mathf.Abs(scale.z));
        float ox = OuterHalfExtents.x, oz = OuterHalfExtents.y;
        float ix = InnerHalfExtents.x, iz = InnerHalfExtents.y;

        // One world thickness for every side, from the narrower side of the band
        float bandWorld = Mathf.Min((ox - ix) * sx, (oz - iz) * sz);
        float lx = bandWorld * LineFraction / sx, lz = bandWorld * LineFraction / sz;
        float px = bandWorld * SeparatorFraction / sx, pz = bandWorld * SeparatorFraction / sz;

        // The frame's lines
        Rect(frame, -ox, ox, oz - lz, oz, TerracottaUV);                 // outer: far
        Rect(frame, -ox, ox, -oz, -oz + lz, TerracottaUV);               // outer: near
        Rect(frame, ox - lx, ox, -oz + lz, oz - lz, TerracottaUV);       // outer: right
        Rect(frame, -ox, -ox + lx, -oz + lz, oz - lz, TerracottaUV);     // outer: left
        Rect(frame, -ix - lx, ix + lx, iz, iz + lz, TerracottaUV);       // inner: far
        Rect(frame, -ix - lx, ix + lx, -iz - lz, -iz, TerracottaUV);     // inner: near
        Rect(frame, ix, ix + lx, -iz, iz, TerracottaUV);                 // inner: right
        Rect(frame, -ix - lx, -ix, -iz, iz, TerracottaUV);               // inner: left

        // Between the lines: x0..x1 / z0..z1 is the open band
        float x0 = ix + lx, x1 = ox - lx, z0 = iz + lz, z1 = oz - lz;

        // Corner panels: a separator on the two sides that meet the strips, black fill, the rosette
        for (int cx = -1; cx <= 1; cx += 2)
        for (int cz = -1; cz <= 1; cz += 2)
        {
            Rect(frame, Span(cx, x0, x0 + px), Span2(cx, x0, x0 + px), Span(cz, z0, z1), Span2(cz, z0, z1), TerracottaUV);
            Rect(frame, Span(cx, x0 + px, x1), Span2(cx, x0 + px, x1), Span(cz, z0, z0 + pz), Span2(cz, z0, z0 + pz), TerracottaUV);
            float fx0 = x0 + px, fz0 = z0 + pz;
            Rect(frame, Span(cx, fx0, x1), Span2(cx, fx0, x1), Span(cz, fz0, z1), Span2(cz, fz0, z1), BlackUV);

            // Round in world: the shorter world side sets the size, the other native extent follows from it
            float panelWorld = Mathf.Min((x1 - fx0) * sx, (z1 - fz0) * sz) * RosetteFill;
            float rx = panelWorld / sx * 0.5f, rz = panelWorld / sz * 0.5f;
            float mx = cx * (fx0 + x1) * 0.5f, mz = cz * (fz0 + z1) * 0.5f;
            Vector3 lift = Vector3.up * (Top + RosetteLift);
            frame.Quad(new Vector3(mx - rx, 0, mz - rz) + lift, new Vector3(mx + rx, 0, mz - rz) + lift,
                new Vector3(mx + rx, 0, mz + rz) + lift, new Vector3(mx - rx, 0, mz + rz) + lift, Vector3.up,
                new Vector2(RosetteU0, 0), new Vector2(RosetteU1, 0), new Vector2(RosetteU1, 1), new Vector2(RosetteU0, 1));
        }

        // The strips, clockwise round the frame seen from above so the key runs the same way all round; v = 0 on the
        // outer edge
        AddStrip(band, scale, new Vector3(-x0, 0, z1), new Vector3(x0, 0, z1), new Vector3(0, 0, -1), z1 - z0); // far
        AddStrip(band, scale, new Vector3(x1, 0, z0), new Vector3(x1, 0, -z0), new Vector3(-1, 0, 0), x1 - x0); // right
        AddStrip(band, scale, new Vector3(x0, 0, -z1), new Vector3(-x0, 0, -z1), new Vector3(0, 0, 1), z1 - z0); // near
        AddStrip(band, scale, new Vector3(-x1, 0, -z0), new Vector3(-x1, 0, z0), new Vector3(1, 0, 0), x1 - x0); // left

        // Skirts round the frame's outer and inner edges, facing out of the frame
        Vector3 top = Vector3.up * Top, down = Vector3.down * SkirtDepth;
        Ring(skirt, ox, oz, top, down, true);
        Ring(skirt, ix, iz, top, down, false);

        // The wear: one picture over the whole top, seen from above, stepping down from the band to the panel
        var wear = new MeshParts();
        WearRect(wear, -ox, ox, iz, oz, Top);
        WearRect(wear, -ox, ox, -oz, -iz, Top);
        WearRect(wear, ix, ox, -iz, iz, Top);
        WearRect(wear, -ox, -ix, -iz, iz, Top);
        WearRect(wear, -ix, ix, -iz, iz, PanelTop);
        wear.Apply(wearMesh);

        band.Apply(bandMesh);
        frame.Apply(frameMesh);
        skirt.Apply(skirtMesh);
    }

    // Corner spans: side -1 mirrors a positive range
    static float Span(int side, float a, float b) => side > 0 ? a : -b;
    static float Span2(int side, float a, float b) => side > 0 ? b : -a;

    void Rect(MeshParts parts, float xa, float xb, float za, float zb, Vector2 uv)
    {
        Vector3 top = Vector3.up * Top;
        parts.Quad(new Vector3(xa, 0, za) + top, new Vector3(xb, 0, za) + top, new Vector3(xb, 0, zb) + top, new Vector3(xa, 0, zb) + top,
            Vector3.up, uv, uv, uv, uv);
    }

    void WearRect(MeshParts parts, float xa, float xb, float za, float zb, float height)
    {
        Vector3 up = Vector3.up * (height + WearLift);
        float u0 = xa / OuterHalfExtents.x * 0.5f + 0.5f, u1 = xb / OuterHalfExtents.x * 0.5f + 0.5f;
        float v0 = za / OuterHalfExtents.y * 0.5f + 0.5f, v1 = zb / OuterHalfExtents.y * 0.5f + 0.5f;
        parts.Quad(new Vector3(xa, 0, za) + up, new Vector3(xb, 0, za) + up, new Vector3(xb, 0, zb) + up, new Vector3(xa, 0, zb) + up,
            Vector3.up, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
    }

    static void Ring(MeshParts skirt, float hx, float hz, Vector3 top, Vector3 down, bool outward)
    {
        Vector3[] corners = { new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, -hz) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = corners[i] + top, b = corners[(i + 1) % 4] + top;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 normal = new Vector3(mid.x, 0, mid.z);
            normal = Mathf.Abs(normal.x) * hz > Mathf.Abs(normal.z) * hx ? new Vector3(Mathf.Sign(normal.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(normal.z));
            if (!outward) normal = -normal;
            skirt.Quad(a, b, b + down, a + down, normal, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }
    }

    // start/end: the strip's outer edge; inward: unit direction toward the panel; width: native strip width
    void AddStrip(MeshParts band, Vector3 scale, Vector3 start, Vector3 end, Vector3 inward, float width)
    {
        Vector3 top = Vector3.up * Top;
        Vector3 a = start + top, b = end + top;
        Vector3 across = inward * width;

        float worldLength = Vector3.Scale(end - start, scale).magnitude;
        float worldWidth = Vector3.Scale(across, scale).magnitude;
        float periods = Mathf.Max(1f, Mathf.Round(worldLength / Mathf.Max(0.0001f, worldWidth * PeriodPerWidth)));

        band.Quad(a, b, b + across, a + across, Vector3.up, new Vector2(0, 0), new Vector2(periods, 0), new Vector2(periods, 1), new Vector2(0, 1));
    }

    static Mesh NewMesh(string name)
    {
        return new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
    }

    static void DestroyMesh(ref Mesh mesh)
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
        mesh = null;
    }

    class MeshParts
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        // Corners in order round the quad; the side facing `normal` is the front
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3)
        {
            int i = vertices.Count;
            vertices.Add(p0); vertices.Add(p1); vertices.Add(p2); vertices.Add(p3);
            for (int k = 0; k < 4; k++) normals.Add(normal);
            uvs.Add(uv0); uvs.Add(uv1); uvs.Add(uv2); uvs.Add(uv3);

            bool facesNormal = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) > 0f;
            if (facesNormal)
            {
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }
            else
            {
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 1);
                triangles.Add(i); triangles.Add(i + 3); triangles.Add(i + 2);
            }
        }

        public void Apply(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }
    }
}
