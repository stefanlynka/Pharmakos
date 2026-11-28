using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the main-menu altar slab (Resources/Content/MainMenu/MenuAltar.asset): a stone block whose top face lies in
/// local XY at z = 0 facing -Z (the board's convention), with a softened outer edge and a card-shaped groove cut into it.
/// Submesh 0 = the top (and the groove), UV'd once across the whole face for the AltarTop texture set from
/// Tools/MainMenu/altar_top.py; submesh 1 = the sides, UV'd in world units for a tiling stone.
/// The numbers below must match the texture script's layout block.
/// </summary>
public static class MenuAltarMeshBuilder
{
    const string MeshPath = "Assets/Resources/Content/MainMenu/MenuAltar.asset";

    const float SlabWidth = 51.2f;
    const float SlabHeight = 32f;
    const float SlabY0 = -17f;
    const float Thickness = 6f;
    const float EdgeBevel = 0.25f;
    static readonly Vector2 GrooveCenter = new Vector2(0f, -1.5f);
    static readonly Vector2 GrooveSize = new Vector2(5.9f, 8.1f);
    const float GrooveDepth = 0.4f;
    const float GrooveChamfer = 0.14f;
    const float SideTile = 6f;

    [MenuItem("Tools/Main Menu/Build Altar Mesh")]
    public static void Build()
    {
        var top = new MeshPart();
        var sides = new MeshPart();

        float x0 = -SlabWidth / 2f, x1 = SlabWidth / 2f;
        float y0 = SlabY0, y1 = SlabY0 + SlabHeight;
        float b = EdgeBevel;

        // Groove rims: the chamfer's outer edge on the top face, its inner edge at the top of the walls.
        Vector2 gh = GrooveSize * 0.5f;
        Rect rim = Rect.MinMaxRect(GrooveCenter.x - gh.x - GrooveChamfer, GrooveCenter.y - gh.y - GrooveChamfer,
                                   GrooveCenter.x + gh.x + GrooveChamfer, GrooveCenter.y + gh.y + GrooveChamfer);
        Rect wall = Rect.MinMaxRect(GrooveCenter.x - gh.x, GrooveCenter.y - gh.y, GrooveCenter.x + gh.x, GrooveCenter.y + gh.y);

        // Top face (inset by the bevel) minus the groove's rim: four strips.
        float tx0 = x0 + b, tx1 = x1 - b, ty0 = y0 + b, ty1 = y1 - b;
        TopQuad(top, tx0, ty0, tx1, rim.yMin);                 // in front of the groove
        TopQuad(top, tx0, rim.yMax, tx1, ty1);                 // behind it
        TopQuad(top, tx0, rim.yMin, rim.xMin, rim.yMax);       // left
        TopQuad(top, rim.xMax, rim.yMin, tx1, rim.yMax);       // right

        // Chamfer down into the groove, the walls, and its floor.
        float cz = GrooveChamfer;
        Vector3[] rimRing = Ring(rim, 0f);
        Vector3[] wallTop = Ring(wall, cz);
        Vector3[] wallBottom = Ring(wall, GrooveDepth);
        for (int i = 0; i < 4; i++)
        {
            int n = (i + 1) % 4;
            AddQuad(top, rimRing[i], rimRing[n], wallTop[n], wallTop[i], PlanarUV);
            AddQuad(top, wallTop[i], wallTop[n], wallBottom[n], wallBottom[i], WallUV);
        }
        Vector3[] floor = Ring(wall, GrooveDepth);
        AddQuad(top, floor[0], floor[1], floor[2], floor[3], PlanarUV);

        // Softened outer edge: from the top face's border down to the sides.
        Vector3[] topEdge = { V(tx0, ty0, 0f), V(tx1, ty0, 0f), V(tx1, ty1, 0f), V(tx0, ty1, 0f) };
        Vector3[] sideTop = { V(x0, y0, b), V(x1, y0, b), V(x1, y1, b), V(x0, y1, b) };
        Vector3[] sideBottom = { V(x0, y0, Thickness), V(x1, y0, Thickness), V(x1, y1, Thickness), V(x0, y1, Thickness) };
        for (int i = 0; i < 4; i++)
        {
            int n = (i + 1) % 4;
            AddQuad(top, topEdge[i], topEdge[n], sideTop[n], sideTop[i], PlanarUV);
            AddQuad(sides, sideTop[i], sideTop[n], sideBottom[n], sideBottom[i], SideUV);
        }

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "MenuAltar";

        var vertices = new List<Vector3>(top.Vertices);
        vertices.AddRange(sides.Vertices);
        var uvs = new List<Vector2>(top.Uvs);
        uvs.AddRange(sides.Uvs);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(top.Triangles, 0);
        var sideTriangles = new List<int>(sides.Triangles.Count);
        foreach (int index in sides.Triangles) sideTriangles.Add(index + top.Vertices.Count);
        mesh.SetTriangles(sideTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        Debug.Log("Built " + MeshPath + " (" + vertices.Count + " vertices)");
    }

    class MeshPart
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Vector3[] Ring(Rect r, float z) =>
        new[] { V(r.xMin, r.yMin, z), V(r.xMax, r.yMin, z), V(r.xMax, r.yMax, z), V(r.xMin, r.yMax, z) };

    static void TopQuad(MeshPart part, float xa, float ya, float xb, float yb)
    {
        AddQuad(part, V(xa, ya, 0f), V(xb, ya, 0f), V(xb, yb, 0f), V(xa, yb, 0f), PlanarUV);
    }

    // Top-face texture: once across the whole slab.
    static Vector2 PlanarUV(Vector3 p, Vector3 normal) =>
        new Vector2((p.x + SlabWidth / 2f) / SlabWidth, (p.y - SlabY0) / SlabHeight);

    // Groove walls: planar, pushed sideways by the depth so the texture doesn't smear to a line.
    static Vector2 WallUV(Vector3 p, Vector3 normal) =>
        PlanarUV(p + new Vector3(-normal.x, -normal.y, 0f) * p.z * 0.5f, normal);

    static Vector2 SideUV(Vector3 p, Vector3 normal) =>
        Mathf.Abs(normal.x) > Mathf.Abs(normal.y)
            ? new Vector2(p.y / SideTile, p.z / SideTile)
            : new Vector2(p.x / SideTile, p.z / SideTile);

    /// <summary>Adds a quad wound so it faces away from the slab's inside (toward -Z on top, outward on the sides).</summary>
    static void AddQuad(MeshPart part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, System.Func<Vector3, Vector3, Vector2> uv)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        Vector3 centre = (a + b + c + d) * 0.25f;
        // Outward = up out of the top (-Z) or away from the slab's centre line; flip winding if it points inward.
        Vector3 inside = new Vector3(GrooveOrSlabCentre(centre).x, GrooveOrSlabCentre(centre).y, Thickness * 0.5f);
        bool inGroove = IsGrooveFace(centre);
        Vector3 desired = inGroove ? (V(GrooveCenter.x, GrooveCenter.y, -10f) - centre) : (centre - inside);
        if (!inGroove && centre.z <= 0.001f) desired = Vector3.back;
        if (Vector3.Dot(normal, desired) < 0f)
        {
            (b, d) = (d, b);
            normal = -normal;
        }

        int start = part.Vertices.Count;
        foreach (Vector3 p in new[] { a, b, c, d })
        {
            part.Vertices.Add(p);
            part.Uvs.Add(uv(p, normal));
        }
        part.Triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
    }

    static Vector2 GrooveOrSlabCentre(Vector3 p) => new Vector2(0f, SlabY0 + SlabHeight / 2f);

    static bool IsGrooveFace(Vector3 centre)
    {
        Vector2 gh = GrooveSize * 0.5f + Vector2.one * (GrooveChamfer + 0.01f);
        return centre.z > 0.001f
            && Mathf.Abs(centre.x - GrooveCenter.x) <= gh.x
            && Mathf.Abs(centre.y - GrooveCenter.y) <= gh.y;
    }
}
