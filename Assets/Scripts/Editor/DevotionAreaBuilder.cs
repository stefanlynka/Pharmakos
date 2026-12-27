using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes the starting devotion area's own assets (Assets/DevotionArea): hand-cut stone blocks, a column cut out of the menu
/// temple, a light version of the brazier, and one statue prefab per god with the GodStatues list that names them. It
/// doesn't touch the shrine prefab or the scene, so rerunning it keeps whatever was arranged there. Tools > Devotion Area.
/// </summary>
public static class DevotionAreaBuilder
{
    const string Folder = "Assets/DevotionArea";
    const string StatueFolder = Folder + "/Statues";
    const string StatueList = "Assets/Resources/Content/GodStatues.asset";

    static readonly string[] Sculpted = { "Zeus", "Hera", "Athena", "Apollo", "Hermes", "Dionysus", "Poseidon", "Demeter", "Aphrodite", "Ares", "Hephaestus" };
    static readonly string[] Reliefs = { "Hestia", "Muse", "Hecate", "Pan", "Artemis", "Prometheus" };

    [MenuItem("Tools/Devotion Area/Build Stone")]
    public static void BuildStone()
    {
        // Sizes in the area's units; each is centred on x, stands on y = 0 and runs back from z = 0.
        Save(Block(new Vector3(18.6f, 12.4f, 15f), 0.4f, 11), "StepMiddle");
        Save(Block(new Vector3(4.3f, 12.4f, 15f), 0.4f, 23), "StepSideA");
        Save(Block(new Vector3(4.3f, 12.4f, 15f), 0.4f, 37), "StepSideB");
        Save(Block(new Vector3(14.6f, 3.4f, 11f), 0.35f, 41), "Pedestal");
        Save(Block(new Vector3(29f, 1.2f, 13f), 0.3f, 53), "CardStep");
        Save(Column(), "Column");
        Save(Lighter(0.022f), "Bowl");
        Save(Shadow(), "Shadow");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Devotion Area/Build Statues")]
    public static void BuildStatues()
    {
        Directory.CreateDirectory(StatueFolder);
        GodStatues list = AssetDatabase.LoadAssetAtPath<GodStatues>(StatueList);
        if (list == null)
        {
            list = ScriptableObject.CreateInstance<GodStatues>();
            AssetDatabase.CreateAsset(list, StatueList);
        }

        Transform pantheon = GameObject.Find("3DAreas").transform.Find("MenuTemple/Pantheon");
        foreach (string god in Sculpted)
        {
            Transform source = pantheon.Find(god + "/Statue");
            Note(list, god, SaveStatue(god, Object.Instantiate(source.gameObject), source.localRotation));
        }
        // Hades left his throne, so his shrine holds the empty one.
        Transform throne = GameObject.Find("3DAreas").transform.Find("MenuTemple/HadesThrone/Throne");
        Note(list, "Hades", SaveStatue("Hades", Object.Instantiate(throne.gameObject), throne.localRotation));

        foreach (string god in Reliefs)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(StatueFolder + "/God_" + god + ".obj");
            if (model == null) continue;
            GameObject body = Object.Instantiate(model);
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = ReliefMaterial(god);
            Note(list, god, SaveStatue(god, body, Quaternion.identity));
        }
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
    }

    static void Note(GodStatues list, string god, GameObject prefab)
    {
        GodStatues.Entry entry = list.For(god);
        if (entry == null) list.Statues.Add(entry = new GodStatues.Entry { God = god, Title = god == "Muse" ? "The Muse" : god });
        entry.Statue = prefab;
    }

    /// <summary>A prefab one unit tall, standing on its origin and facing -Z.</summary>
    static GameObject SaveStatue(string god, GameObject body, Quaternion rotation)
    {
        var root = new GameObject(god);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * rotation;
        Bounds bounds = body.GetComponentInChildren<Renderer>().bounds;
        body.transform.localScale *= 1f / bounds.size.y;
        bounds = body.GetComponentInChildren<Renderer>().bounds;
        body.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, StatueFolder + "/" + god + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static Material ReliefMaterial(string god)
    {
        string path = StatueFolder + "/God_" + god + ".mat";
        Texture2D picture = AssetDatabase.LoadAssetAtPath<Texture2D>(StatueFolder + "/God_" + god + "_BaseColor.png");
        Texture2D fire = AssetDatabase.LoadAssetAtPath<Texture2D>(StatueFolder + "/God_" + god + "_Fire.png");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            // The sculpted gods' material, so the light treats both the same way.
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/MenuTemple/Materials/God_Demeter.mat"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", picture);
        material.SetTexture("_MainTex", picture);
        material.SetFloat("_AlphaClip", 1f);
        material.SetFloat("_Cutoff", 0.45f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        if (fire != null)
        {
            material.SetTexture("_EmissionMap", fire);
            material.SetColor("_EmissionColor", Color.white * 1.6f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---- Stone ----

    static void Save(Mesh mesh, string name)
    {
        if (mesh == null) return;
        Directory.CreateDirectory(Folder + "/Models");
        string path = Folder + "/Models/" + name + ".asset";
        mesh.name = name;
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null)
        {
            // Through the mesh itself: EditorUtility.CopySerialized leaves the old shape on the graphics card.
            old.Clear();
            old.indexFormat = mesh.indexFormat;
            old.SetVertices(mesh.vertices);
            old.SetNormals(mesh.normals);
            old.SetTangents(mesh.tangents);
            old.SetUVs(0, mesh.uv);
            old.SetTriangles(mesh.triangles, 0);
            old.RecalculateBounds();
            EditorUtility.SetDirty(old);
        }
        else AssetDatabase.CreateAsset(mesh, path);
    }

    const float StoneTile = 26f; // units one repeat of the stone texture covers

    /// <summary>A stone block with worn, rounded edges, slightly wavering faces and a few chips along its edges.</summary>
    static Mesh Block(Vector3 size, float bevel, int seed)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        Vector3 half = size * 0.5f;
        Vector3[] normals = { Vector3.back, Vector3.up, Vector3.left, Vector3.right, Vector3.forward };
        Vector3[] rights = { Vector3.right, Vector3.right, Vector3.back, Vector3.forward, Vector3.left };
        for (int face = 0; face < normals.Length; face++)
        {
            Vector3 n = normals[face], r = rights[face], u = Vector3.Cross(n, r);
            float w = Mathf.Abs(Vector3.Dot(size, r)), h = Mathf.Abs(Vector3.Dot(size, u)), d = Mathf.Abs(Vector3.Dot(half, n));
            List<float> xs = Lines(w, bevel), ys = Lines(h, bevel);
            int start = vertices.Count;
            foreach (float y in ys)
                foreach (float x in xs)
                {
                    Vector3 p = n * d + r * (x - w * 0.5f) + u * (y - h * 0.5f);
                    vertices.Add(Wear(p, half, bevel, seed) + Vector3.up * half.y + Vector3.forward * half.z);
                    uvs.Add(new Vector2(x + seed * 3.7f, y + seed * 1.9f) / StoneTile);
                }
            for (int j = 0; j < ys.Count - 1; j++)
                for (int i = 0; i < xs.Count - 1; i++)
                {
                    int a = start + j * xs.Count + i, b = a + 1, c = a + xs.Count, e = c + 1;
                    bool flip = Vector3.Dot(Vector3.Cross(r, u), n) > 0f;
                    triangles.AddRange(flip ? new[] { a, b, c, b, e, c } : new[] { a, c, b, b, c, e });
                }
        }
        return Finish(vertices, uvs, triangles);
    }

    static List<float> Lines(float length, float bevel)
    {
        var lines = new List<float> { 0f, bevel * 0.35f, bevel };
        int cells = Mathf.Max(1, Mathf.RoundToInt((length - 2f * bevel) / 0.55f));
        for (int i = 1; i < cells; i++) lines.Add(bevel + (length - 2f * bevel) * i / cells);
        lines.Add(length - bevel);
        lines.Add(length - bevel * 0.35f);
        lines.Add(length);
        return lines;
    }

    static Vector3 Wear(Vector3 p, Vector3 half, float bevel, int seed)
    {
        Vector3 inner = new Vector3(
            Mathf.Clamp(p.x, -half.x + bevel, half.x - bevel),
            Mathf.Clamp(p.y, -half.y + bevel, half.y - bevel),
            Mathf.Clamp(p.z, -half.z + bevel, half.z - bevel));
        Vector3 out_ = p - inner;
        Vector3 dir = out_.sqrMagnitude > 1e-8f ? out_.normalized : Vector3.zero;
        Vector3 q = inner + dir * bevel;
        // The faces waver a little; edges lose the odd chip.
        q += dir * ((Noise(p * 0.22f, seed) - 0.5f) * 0.16f);
        bool edge = (Mathf.Abs(out_.x) > 0.01f ? 1 : 0) + (Mathf.Abs(out_.y) > 0.01f ? 1 : 0) + (Mathf.Abs(out_.z) > 0.01f ? 1 : 0) > 1;
        if (edge)
        {
            float chip = Mathf.InverseLerp(0.6f, 0.8f, Noise(p * 0.55f, seed + 9));
            q -= dir * (chip * bevel * 0.75f);
        }
        return q;
    }

    static float Noise(Vector3 p, int seed)
    {
        float o = seed * 13.17f + 100f;
        return (Mathf.PerlinNoise(p.x + o, p.y + o) + Mathf.PerlinNoise(p.y + o * 1.3f, p.z + o) + Mathf.PerlinNoise(p.z + o, p.x + o * 0.7f)) / 3f;
    }

    // Normals shared by every vertex at the same point, so faces run into the rounded edges without a seam.
    static Mesh Finish(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        var sums = new Dictionary<Vector3Int, Vector3>();
        System.Func<Vector3, Vector3Int> key = v => Vector3Int.RoundToInt(v * 200f);
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
            Vector3 n = Vector3.Cross(b - a, c - a);
            for (int k = 0; k < 3; k++)
            {
                Vector3Int at = key(vertices[triangles[i + k]]);
                sums.TryGetValue(at, out Vector3 sum);
                sums[at] = sum + n;
            }
        }
        var normals = new List<Vector3>();
        foreach (Vector3 v in vertices) normals.Add(sums.TryGetValue(key(v), out Vector3 sum) ? sum.normalized : Vector3.up);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A flat disc, 1 across, for the AltarContactShadow material: dark in the middle, gone at the rim.</summary>
    static Mesh Shadow()
    {
        const int segments = 40;
        var vertices = new List<Vector3> { Vector3.zero };
        var uvs = new List<Vector2> { Vector2.zero };
        var triangles = new List<int>();
        foreach (float r in new[] { 0.22f, 0.5f })
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                uvs.Add(new Vector2(0f, r > 0.3f ? 1f : 0f));
            }
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments, a = 1 + i, b = 1 + next, c = a + segments, d = b + segments;
            triangles.AddRange(new[] { 0, b, a, a, b, c, b, d, c });
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>The first column of the menu temple's peristyle on its own: 1 unit across at its widest, standing on y = 0.</summary>
    static Mesh Column()
    {
        Mesh source = GameObject.Find("3DAreas").transform.Find("MenuTemple/Temple/Peristyle").GetComponent<MeshFilter>().sharedMesh;
        Vector3[] from = source.vertices, fromNormals = source.normals;
        Vector2[] fromUv = source.uv;
        int[] tris = source.triangles;
        var area = new Bounds(new Vector3(28.2f, 9.95f, -100.2f), new Vector3(3.6f, 17.2f, 3.6f));
        var map = new Dictionary<int, int>();
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            if (!area.Contains(from[tris[i]]) || !area.Contains(from[tris[i + 1]]) || !area.Contains(from[tris[i + 2]])) continue;
            for (int k = 0; k < 3; k++)
            {
                int v = tris[i + k];
                if (!map.TryGetValue(v, out int at))
                {
                    map[v] = at = vertices.Count;
                    Vector3 p = from[v] - new Vector3(28.2f, 1.5f, -100.2f);
                    vertices.Add(p / 3.48f);
                    normals.Add(fromNormals[v]);
                    uvs.Add(fromUv[v]);
                }
                triangles.Add(at);
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>The brazier's sculpt with its vertices merged on a grid: the full one is 330,000 vertices, too many for three.</summary>
    static Mesh Lighter(float cell)
    {
        Mesh source = GameObject.Find("3DAreas").transform.Find("MenuTemple/AltarBraziers/BrazierLeft/Brazier").GetComponent<MeshFilter>().sharedMesh;
        Vector3[] from = source.vertices, fromNormals = source.normals;
        Vector2[] fromUv = source.uv;
        int[] tris = source.triangles;

        // The pieces of the texture: vertices joined by triangles. A merged vertex never spans two, or it would smear one
        // across the other; its position is shared by every piece in the same cell, so the seams stay closed.
        var island = new int[from.Length];
        for (int i = 0; i < island.Length; i++) island[i] = i;
        System.Func<int, int> find = v =>
        {
            while (island[v] != v) v = island[v] = island[island[v]];
            return v;
        };
        for (int i = 0; i < tris.Length; i += 3)
        {
            island[find(tris[i + 1])] = find(tris[i]);
            island[find(tris[i + 2])] = find(tris[i]);
        }

        var places = new Dictionary<Vector3Int, (Vector3 sum, int count)>();
        var cells = new Dictionary<(Vector3Int, int), int>();
        var placeOf = new List<Vector3Int>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var counts = new List<int>();
        var to = new int[from.Length];
        for (int i = 0; i < from.Length; i++)
        {
            Vector3Int place = Vector3Int.RoundToInt(from[i] / cell);
            places.TryGetValue(place, out (Vector3 sum, int count) soFar);
            places[place] = (soFar.sum + from[i], soFar.count + 1);
            var key = (place, find(i));
            if (!cells.TryGetValue(key, out int at))
            {
                cells[key] = at = placeOf.Count;
                placeOf.Add(place);
                normals.Add(Vector3.zero);
                uvs.Add(Vector2.zero);
                counts.Add(0);
            }
            normals[at] += fromNormals[i];
            uvs[at] += fromUv[i];
            counts[at]++;
            to[i] = at;
        }
        var positions = new List<Vector3>();
        for (int i = 0; i < placeOf.Count; i++)
        {
            positions.Add(places[placeOf[i]].sum / places[placeOf[i]].count);
            normals[i] = normals[i].normalized;
            uvs[i] /= counts[i];
        }
        var triangles = new List<int>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            int a = to[tris[i]], b = to[tris[i + 1]], c = to[tris[i + 2]];
            if (a != b && b != c && a != c) triangles.AddRange(new[] { a, b, c });
        }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }
}
