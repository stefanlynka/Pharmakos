using UnityEngine;

/// <summary>
/// Lays a clean running key (meander) over the reward altar's carved key band. The Meshy sculpt carves the band as
/// uneven nested squares and its generated texture doesn't follow them, so up close the band read as splotches. This
/// draws four flat strips just above the carved tiles (between the rosette corners, which stay the sculpt's), with a
/// thin black skirt down their edges so no gap shows at an angle.
///
/// The altars are scaled unevenly from screen to screen, so the strips are rebuilt for the altar's current scale: each
/// strip repeats the key a whole number of times with cells as close to square as it can. Put it on the RewardAltar
/// root (its local space is the sculpt's native space); drawn with Graphics.DrawMesh, so it adds no child objects.
/// Texture: Tools/Altar/key_band.py.
/// </summary>
[ExecuteAlways]
public class AltarKeyBand : MonoBehaviour
{
    public Material BandMaterial;
    public Material SkirtMaterial;

    [Header("Band, in the altar's native units")]
    [Tooltip("Half extents (x, z) of the band's outer edge: the groove inside the altar's rounded rim.")]
    public Vector2 OuterHalfExtents = new Vector2(0.904f, 0.564f);
    [Tooltip("Half extents (x, z) of the band's inner edge, where the carved tiles end. Also where the rosette corner squares end.")]
    public Vector2 InnerHalfExtents = new Vector2(0.8016f, 0.4522f);
    [Tooltip("Height of the strips: just above the tallest carved tile.")]
    public float Top = 0.2747f;
    [Tooltip("How far the black skirt reaches down each edge.")]
    public float SkirtDepth = 0.005f;

    [Tooltip("One key period is this many times the band's width long (the tile is 8 units wide, 9 tall).")]
    public float PeriodPerWidth = 8f / 9f;

    Mesh bandMesh;
    Mesh skirtMesh;
    Vector3 builtScale;
    Vector4 builtShape;

    void OnDisable()
    {
        DestroyMesh(ref bandMesh);
        DestroyMesh(ref skirtMesh);
    }

    void OnValidate()
    {
        builtScale = Vector3.zero;
    }

    void LateUpdate()
    {
        if (BandMaterial == null) return;

        Vector3 scale = transform.lossyScale;
        Vector4 shape = new Vector4(OuterHalfExtents.x + InnerHalfExtents.x, OuterHalfExtents.y + InnerHalfExtents.y, Top, SkirtDepth + PeriodPerWidth);
        if (bandMesh == null || scale != builtScale || shape != builtShape)
        {
            Build(scale);
            builtScale = scale;
            builtShape = shape;
        }

        Matrix4x4 matrix = transform.localToWorldMatrix;
        int layer = gameObject.layer;
        Graphics.DrawMesh(bandMesh, matrix, BandMaterial, layer, null, 0, null, false, true);
        if (SkirtMaterial != null)
            Graphics.DrawMesh(skirtMesh, matrix, SkirtMaterial, layer, null, 0, null, false, true);
    }

    void Build(Vector3 scale)
    {
        if (bandMesh == null) bandMesh = NewMesh("AltarKeyBand");
        if (skirtMesh == null) skirtMesh = NewMesh("AltarKeyBandSkirt");

        var band = new MeshParts();
        var skirt = new MeshParts();
        float ox = OuterHalfExtents.x, oz = OuterHalfExtents.y;
        float ix = InnerHalfExtents.x, iz = InnerHalfExtents.y;

        // Clockwise round the frame seen from above, so the key runs the same way all round; v = 0 on the outer edge.
        // Far and near strips run between the corner squares along x, the side strips between them along z.
        AddStrip(band, skirt, scale, new Vector3(-ix, 0, oz), new Vector3(ix, 0, oz), new Vector3(0, 0, -1), oz - iz); // far
        AddStrip(band, skirt, scale, new Vector3(ox, 0, iz), new Vector3(ox, 0, -iz), new Vector3(-1, 0, 0), ox - ix); // right
        AddStrip(band, skirt, scale, new Vector3(ix, 0, -oz), new Vector3(-ix, 0, -oz), new Vector3(0, 0, 1), oz - iz); // near
        AddStrip(band, skirt, scale, new Vector3(-ox, 0, -iz), new Vector3(-ox, 0, iz), new Vector3(1, 0, 0), ox - ix); // left

        band.Apply(bandMesh);
        skirt.Apply(skirtMesh);
    }

    // start/end: the strip's outer edge; inward: unit direction toward the panel; width: native band width
    void AddStrip(MeshParts band, MeshParts skirt, Vector3 scale, Vector3 start, Vector3 end, Vector3 inward, float width)
    {
        Vector3 top = Vector3.up * Top;
        Vector3 a = start + top, b = end + top;
        Vector3 across = inward * width;

        float worldLength = Vector3.Scale(end - start, scale).magnitude;
        float worldWidth = Vector3.Scale(across, scale).magnitude;
        float periods = Mathf.Max(1f, Mathf.Round(worldLength / Mathf.Max(0.0001f, worldWidth * PeriodPerWidth)));

        band.Quad(a, b, b + across, a + across, Vector3.up, new Vector2(0, 0), new Vector2(periods, 0), new Vector2(periods, 1), new Vector2(0, 1));

        // Skirts on both long edges, facing out of the strip
        Vector3 down = Vector3.down * SkirtDepth;
        skirt.Quad(b, a, a + down, b + down, -inward, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        skirt.Quad(a + across, b + across, b + across + down, a + across + down, inward, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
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
        readonly System.Collections.Generic.List<Vector3> vertices = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Vector3> normals = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Vector2> uvs = new System.Collections.Generic.List<Vector2>();
        readonly System.Collections.Generic.List<int> triangles = new System.Collections.Generic.List<int>();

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
