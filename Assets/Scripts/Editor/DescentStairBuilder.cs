using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The stone of the stair under the menu altar (DescentStair): three flights with a landing for each Descent, a fourth that
/// goes on into the dark, the masonry walls either side, the rim round the hole, and the temple floor with the hole cut in
/// it. Tools > Main Menu > Build Descent Stair writes the meshes to Assets/MenuTemple/Stair and doesn't touch the scene, so
/// rerunning it keeps whatever was arranged there.
///
/// Units are world units with y = 0 on the temple floor (the DescentStair object stands at (0, 988.74, 0)); the stair goes
/// down toward +z. Rebuild after rebuilding MenuTemple.fbx, and give Krepis and Plaza the cut meshes again.
/// </summary>
public static class DescentStairBuilder
{
    const string Folder = "Assets/MenuTemple/Stair";

    public const float Rise = 2.6f, Tread = 3.4f, Top = -7f;
    static readonly int[] Steps = { 24, 6, 7, 18 };            // in each flight
    static readonly float[] LandingDepth = { 15f, 18f, 22f };
    static readonly float[] LandingWidth = { 36f, 46f, 60f };  // the stair widens as it goes down

    /// <summary>The stones at a landing's ends, where its fires stand.</summary>
    public const float Side = 7.5f;

    // The hole in the floor, hidden under the altar (its foot covers x +-23.8, z -10.6..16.6).
    const float HoleX = 16f, HoleZ0 = -7f, HoleZ1 = 14f, Rim = 2.5f;

    const float StoneTile = 26f;

    /// <summary>A landing's box: x = half its width, y = its top, z from min to max.</summary>
    public static void Landing(int i, out float width, out float y, out float z0, out float z1)
    {
        y = 0f;
        z1 = Top;
        z0 = Top;
        for (int k = 0; k <= i; k++)
        {
            y -= (Steps[k] + 1) * Rise;
            z0 = z1 + Steps[k] * Tread;
            z1 = z0 + LandingDepth[k];
        }
        width = LandingWidth[i];
    }

    [MenuItem("Tools/Main Menu/Build Descent Stair")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        float y = 0f, z = Top;
        var shade = new Stone();
        for (int flight = 0; flight < Steps.Length; flight++)
        {
            var stone = new Stone();
            for (int i = 0; i < Steps[flight]; i++)
            {
                y -= Rise;
                Course(stone, Width(z + Tread * 0.5f), y, z, z + Tread, flight * 100 + i, 0.3f);
                Shade(shade, Width(z + Tread * 0.5f), y, z, 2.7f);
                z += Tread;
            }
            // A mesh of its own for each flight and landing, so each is lit by the few fires near it.
            Save(stone.Finish(), "Flight" + (flight + 1));
            if (flight >= LandingDepth.Length) continue;
            y -= Rise;
            var landing = new Stone();
            Paving(landing, LandingWidth[flight], y, z, z + LandingDepth[flight], flight);
            Shade(shade, LandingWidth[flight], y, z, 3.6f);
            Save(landing.Finish(), "Landing" + (flight + 1));
            z += LandingDepth[flight];
        }
        Save(shade.Finish(), "StepShade");

        foreach (int side in new[] { -1, 1 }) Save(Wall(side), side < 0 ? "WallLeft" : "WallRight");

        var rim = new Stone();
        rim.Row(-HoleX - Rim, HoleX + Rim, -1.2f, 0.14f, HoleZ0 - Rim, HoleZ0, 6, 501, 0.22f, dip: false);
        rim.Row(-HoleX - Rim, HoleX + Rim, -5f, 0.14f, HoleZ1, HoleZ1 + Rim, 5, 511, 0.3f, dip: false);
        rim.Block(new Vector3(-HoleX - Rim, -1.6f, HoleZ0), new Vector3(-HoleX, 0.14f, 3f), 0.22f, 521, dip: false);
        rim.Block(new Vector3(-HoleX - Rim, -1.6f, 3f), new Vector3(-HoleX, 0.14f, HoleZ1), 0.22f, 522, dip: false);
        rim.Block(new Vector3(HoleX, -1.6f, HoleZ0), new Vector3(HoleX + Rim, 0.14f, 5f), 0.22f, 523, dip: false);
        rim.Block(new Vector3(HoleX, -1.6f, 5f), new Vector3(HoleX + Rim, 0.14f, HoleZ1), 0.22f, 524, dip: false);
        Save(rim.Finish(), "Rim");

        CutFloor();
        AssetDatabase.SaveAssets();
    }

    static float Width(float z)
    {
        Landing(0, out float w1, out _, out float a0, out float a1);
        Landing(1, out float w2, out _, out float b0, out float b1);
        Landing(2, out float w3, out _, out float c0, out float c1);
        if (z < 24f) return HoleX * 2f;
        if (z < a0) return Mathf.Lerp(HoleX * 2f, w1, (z - 24f) / (a0 - 24f));
        if (z < a1) return w1;
        if (z < b0) return Mathf.Lerp(w1, w2, (z - a1) / (b0 - a1));
        if (z < b1) return w2;
        if (z < c0) return Mathf.Lerp(w2, w3, (z - b1) / (c0 - b1));
        return w3 + Mathf.Max(0f, z - c1) * 0.2f;
    }

    /// <summary>One step, of three or four blocks with the joints somewhere new each time.</summary>
    static void Course(Stone stone, float width, float y, float z0, float z1, int seed, float bevel)
    {
        stone.Row(-width * 0.5f, width * 0.5f, y - 7f, y, z0 - 0.6f, z1, 3 + (int)(Hash(seed) * 2f), seed, bevel);
    }

    /// <summary>A landing: a middle slab the name is laid in, with a row of stones round it.</summary>
    static void Paving(Stone stone, float width, float y, float z0, float z1, int index)
    {
        int seed = 900 + index * 40;
        float half = width * 0.5f, edge = 2.6f;
        stone.Row(-half, half, y - 9f, y, z0 - 0.6f, z0 + edge, 6, seed, 0.3f);
        stone.Row(-half, half, y - 9f, y, z1 - edge, z1, 5, seed + 10, 0.32f);
        float side = Side;
        foreach (int s in new[] { -1, 1 })
        {
            float a = s < 0 ? -half : half - side, b = a + side;
            float middle = Mathf.Lerp(z0 + edge, z1 - edge, 0.5f);
            stone.Block(new Vector3(a, y - 9f, z0 + edge), new Vector3(b, y + 0.03f, middle), 0.26f, seed + 20 + s);
            stone.Block(new Vector3(a, y - 9f, middle), new Vector3(b, y - 0.03f, z1 - edge), 0.26f, seed + 24 + s);
        }
        stone.Block(new Vector3(-half + side, y - 9f, z0 + edge), new Vector3(half - side, y, z1 - edge), 0.26f, seed + 30, dip: false);
    }

    /// <summary>The dark in the corner behind each step, drawn on the tread (the fires cast no shadows down here).</summary>
    static void Shade(Stone stone, float width, float y, float z, float reach)
    {
        const int cells = 16;
        for (int i = 0; i < cells; i++)
        {
            float x0 = Mathf.Lerp(-width * 0.5f, width * 0.5f, i / (float)cells), x1 = Mathf.Lerp(-width * 0.5f, width * 0.5f, (i + 1f) / cells);
            float y0 = y + 0.07f - Stone.Tread(x0), y1 = y + 0.07f - Stone.Tread(x1);
            stone.Quad(new Vector3(x0, y0, z - 0.1f), new Vector3(x0, y0, z + reach), new Vector3(x1, y1, z + reach), new Vector3(x1, y1, z - 0.1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f));
        }
    }

    // ---- The walls ----

    static float WallX(float z)
    {
        float away = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 80f, z));
        return Width(z) * 0.5f + 0.1f + away * 11f;
    }

    /// <summary>Tight to the stair under the floor, then drawing back from it: rough masonry that bulges and sinks.</summary>
    static Mesh Wall(int side)
    {
        const float cell = 2.2f, length = 235f, height = 200f;
        int nz = Mathf.CeilToInt(length / cell), ny = Mathf.CeilToInt(height / cell);
        var stone = new Stone();
        var grid = new Vector3[nz + 1, ny + 1];
        for (int i = 0; i <= nz; i++)
            for (int j = 0; j <= ny; j++)
            {
                float z = HoleZ0 - 0.5f + i * cell, y = -j * cell;
                float away = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 80f, z));
                var p = new Vector3(side * 40f, y, z);
                float big = Stone.Noise(p * 0.035f, 61 + side) - 0.5f, small = Stone.Noise(p * 0.16f, 71 + side) - 0.5f;
                float x = WallX(z) - (big * 13f + small * 2.2f) * away - small * 0.5f + away * 2f;
                grid[i, j] = new Vector3(side * Mathf.Max(x, Width(z) * 0.5f + 0.1f), y, z);
            }
        for (int i = 0; i < nz; i++)
            for (int j = 0; j < ny; j++)
            {
                Vector3 a = grid[i, j], b = grid[i + 1, j], c = grid[i + 1, j + 1], d = grid[i, j + 1];
                Vector2 A = new Vector2(a.z, a.y) / StoneTile, B = new Vector2(b.z, b.y) / StoneTile, C = new Vector2(c.z, c.y) / StoneTile, D = new Vector2(d.z, d.y) / StoneTile;
                if (side < 0) stone.Quad(a, b, c, d, A, B, C, D);
                else stone.Quad(b, a, d, c, B, A, D, C);
            }
        return stone.Finish();
    }

    // ---- The floor ----

    /// <summary>The temple's floor and the levels under it, with room for the stair cut out of each.</summary>
    static void CutFloor()
    {
        Transform temple = GameObject.Find("3DAreas").transform.Find("MenuTemple/Temple");
        float floor = temple.parent.position.y;
        foreach (string name in new[] { "Krepis", "Plaza" })
        {
            MeshFilter filter = temple.Find(name).GetComponent<MeshFilter>();
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MenuTemple/Models/MenuTemple.fbx");
            Mesh source = model.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
            Save(Cut(source, filter.transform.localToWorldMatrix, y => y > floor - 1f
                ? Rect.MinMaxRect(-HoleX - 1f, HoleZ0 - 1f, HoleX + 1f, HoleZ1 + 1f)
                : Rect.MinMaxRect(-140f, -12f, 140f, 420f)), "Temple" + name);
        }
    }

    struct Corner
    {
        public Vector3 P, N;
        public Vector4 T;
        public Vector2 U;
        public Vector3 World;

        public static Corner Lerp(Corner a, Corner b, float k) => new Corner
        {
            P = Vector3.Lerp(a.P, b.P, k), N = Vector3.Lerp(a.N, b.N, k).normalized, T = Vector4.Lerp(a.T, b.T, k),
            U = Vector2.Lerp(a.U, b.U, k), World = Vector3.Lerp(a.World, b.World, k),
        };
    }

    /// <summary>Takes a rectangle (world x, z; chosen by the face's height) out of a mesh's level faces.</summary>
    static Mesh Cut(Mesh source, Matrix4x4 toWorld, System.Func<float, Rect> hole)
    {
        Vector3[] p = source.vertices, n = source.normals;
        Vector4[] t = source.tangents;
        Vector2[] u = source.uv;
        var corners = new List<Corner>();
        var submeshes = new List<List<int>>();
        for (int s = 0; s < source.subMeshCount; s++)
        {
            var triangles = new List<int>();
            submeshes.Add(triangles);
            int[] from = source.GetTriangles(s);
            for (int i = 0; i < from.Length; i += 3)
            {
                var face = new List<Corner>();
                for (int k = 0; k < 3; k++)
                {
                    int v = from[i + k];
                    face.Add(new Corner { P = p[v], N = n[v], T = t.Length > 0 ? t[v] : Vector4.zero, U = u[v], World = toWorld.MultiplyPoint3x4(p[v]) });
                }
                Vector3 normal = Vector3.Cross(face[1].World - face[0].World, face[2].World - face[0].World).normalized;
                if (Mathf.Abs(normal.y) < 0.99f)
                {
                    Add(corners, triangles, face);
                    continue;
                }
                Rect r = hole(face[0].World.y);
                System.Func<Corner, float>[] outside = { c => r.xMin - c.World.x, c => c.World.x - r.xMax, c => r.yMin - c.World.z, c => c.World.z - r.yMax };
                foreach (System.Func<Corner, float> side in outside)
                {
                    Add(corners, triangles, Clip(face, side));
                    face = Clip(face, c => -side(c));
                }
            }
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(corners.ConvertAll(c => c.P));
        mesh.SetNormals(corners.ConvertAll(c => c.N));
        if (t.Length > 0) mesh.SetTangents(corners.ConvertAll(c => c.T));
        mesh.SetUVs(0, corners.ConvertAll(c => c.U));
        mesh.subMeshCount = submeshes.Count;
        for (int s = 0; s < submeshes.Count; s++) mesh.SetTriangles(submeshes[s], s);
        mesh.RecalculateBounds();
        return mesh;
    }

    static List<Corner> Clip(List<Corner> face, System.Func<Corner, float> keep)
    {
        var result = new List<Corner>();
        for (int i = 0; i < face.Count; i++)
        {
            Corner a = face[i], b = face[(i + 1) % face.Count];
            float da = keep(a), db = keep(b);
            if (da >= 0f) result.Add(a);
            if (da > 0f && db < 0f || da < 0f && db > 0f) result.Add(Corner.Lerp(a, b, da / (da - db)));
        }
        return result;
    }

    static void Add(List<Corner> corners, List<int> triangles, List<Corner> face)
    {
        for (int i = 2; i < face.Count; i++)
        {
            if (Vector3.Cross(face[i - 1].World - face[0].World, face[i].World - face[0].World).sqrMagnitude < 1e-8f) continue;
            triangles.Add(corners.Count);
            triangles.Add(corners.Count + 1);
            triangles.Add(corners.Count + 2);
            corners.Add(face[0]);
            corners.Add(face[i - 1]);
            corners.Add(face[i]);
        }
    }

    static float Hash(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.547f, 1f);

    static void Save(Mesh mesh, string name)
    {
        string path = Folder + "/" + name + ".asset";
        mesh.name = name;
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return;
        }
        // Through the mesh itself: EditorUtility.CopySerialized leaves the old shape on the graphics card.
        old.Clear();
        old.indexFormat = mesh.indexFormat;
        old.SetVertices(mesh.vertices);
        old.SetNormals(mesh.normals);
        old.SetTangents(mesh.tangents);
        old.SetUVs(0, mesh.uv);
        old.subMeshCount = mesh.subMeshCount;
        for (int s = 0; s < mesh.subMeshCount; s++) old.SetTriangles(mesh.GetTriangles(s), s);
        old.RecalculateBounds();
        EditorUtility.SetDirty(old);
    }

    // ---- Worn stone ----

    class Stone
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        /// <summary>How far feet have worn a tread down, deepest in the middle of the stair.</summary>
        public static float Tread(float x) => 0.34f * Mathf.Exp(-x * x / 70f);

        /// <summary>Blocks side by side along x, their joints and heights a little uneven.</summary>
        public void Row(float x0, float x1, float y0, float y1, float z0, float z1, int count, int seed, float bevel, bool dip = true)
        {
            float from = x0;
            for (int i = 0; i < count; i++)
            {
                float to = i == count - 1 ? x1 : Mathf.Lerp(x0, x1, (i + 1 + (Hash(seed * 7 + i) - 0.5f) * 0.55f) / count);
                float lift = (Hash(seed * 13 + i) - 0.5f) * 0.12f, push = (Hash(seed * 17 + i) - 0.5f) * 0.22f;
                Block(new Vector3(from, y0, z0), new Vector3(to, y1 + lift, z1 + push), bevel, seed * 31 + i, dip);
                from = to;
            }
        }

        /// <summary>A block with rounded, chipped edges. Its underside and the face toward -z, which nothing sees, are left out.</summary>
        public void Block(Vector3 min, Vector3 max, float bevel, int seed, bool dip = true)
        {
            Vector3 size = max - min, half = size * 0.5f, centre = min + half;
            Vector3[] normals = { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            Vector3[] rights = { Vector3.right, Vector3.back, Vector3.forward, Vector3.left, Vector3.right };
            for (int face = 0; face < normals.Length; face++)
            {
                Vector3 n = normals[face], r = rights[face], u = Vector3.Cross(n, r);
                float w = Mathf.Abs(Vector3.Dot(size, r)), h = Mathf.Abs(Vector3.Dot(size, u)), d = Mathf.Abs(Vector3.Dot(half, n));
                List<float> xs = Lines(w, bevel), ys = Lines(h, bevel);
                int start = vertices.Count;
                foreach (float y in ys)
                    foreach (float x in xs)
                    {
                        Vector3 q = Wear(n * d + r * (x - w * 0.5f) + u * (y - h * 0.5f), half, bevel, seed) + centre;
                        if (dip && q.y > max.y - 1f) q.y -= Tread(q.x);
                        vertices.Add(q);
                        uvs.Add(new Vector2(x + Hash(seed) * 90f, y + Hash(seed + 5) * 90f) / StoneTile);
                    }
                bool flip = Vector3.Dot(Vector3.Cross(r, u), n) > 0f;
                for (int j = 0; j < ys.Count - 1; j++)
                    for (int i = 0; i < xs.Count - 1; i++)
                    {
                        int a = start + j * xs.Count + i, b = a + 1, c = a + xs.Count, e = c + 1;
                        triangles.AddRange(flip ? new[] { a, b, c, b, e, c } : new[] { a, c, b, b, c, e });
                    }
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uvs.AddRange(new[] { ua, ub, uc, ud });
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        static List<float> Lines(float length, float bevel)
        {
            var lines = new List<float> { 0f, bevel * 0.35f, bevel };
            int cells = Mathf.Max(1, Mathf.RoundToInt((length - 2f * bevel) / 1.3f));
            for (int i = 1; i < cells; i++) lines.Add(bevel + (length - 2f * bevel) * i / cells);
            lines.Add(length - bevel);
            lines.Add(length - bevel * 0.35f);
            lines.Add(length);
            return lines;
        }

        static Vector3 Wear(Vector3 p, Vector3 half, float bevel, int seed)
        {
            var inner = new Vector3(Mathf.Clamp(p.x, -half.x + bevel, half.x - bevel), Mathf.Clamp(p.y, -half.y + bevel, half.y - bevel),
                Mathf.Clamp(p.z, -half.z + bevel, half.z - bevel));
            Vector3 away = p - inner;
            Vector3 dir = away.sqrMagnitude > 1e-8f ? away.normalized : Vector3.zero;
            Vector3 q = inner + dir * (bevel + (Noise(p * 0.22f, seed) - 0.5f) * 0.2f);
            int sides = (Mathf.Abs(away.x) > 0.01f ? 1 : 0) + (Mathf.Abs(away.y) > 0.01f ? 1 : 0) + (Mathf.Abs(away.z) > 0.01f ? 1 : 0);
            if (sides > 1) q -= dir * (Mathf.InverseLerp(0.55f, 0.75f, Noise(p * 0.5f, seed + 9)) * bevel * 1.1f);
            return q;
        }

        public static float Noise(Vector3 p, int seed)
        {
            float o = Mathf.Repeat(seed * 13.17f, 900f) + 100f;
            return (Mathf.PerlinNoise(p.x + o, p.y + o) + Mathf.PerlinNoise(p.y + o * 1.3f, p.z + o) + Mathf.PerlinNoise(p.z + o, p.x + o * 0.7f)) / 3f;
        }

        /// <summary>Normals are shared by every vertex at the same point, so faces run into the rounded edges without a seam.</summary>
        public Mesh Finish()
        {
            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            var sums = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++)
                {
                    Vector3Int at = Vector3Int.RoundToInt(vertices[triangles[i + k]] * 200f);
                    sums.TryGetValue(at, out Vector3 sum);
                    sums[at] = sum + n;
                }
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(vertices.ConvertAll(v => sums.TryGetValue(Vector3Int.RoundToInt(v * 200f), out Vector3 sum) ? sum.normalized : Vector3.up));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
