using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Hubris > Build God Stage: makes Resources/Hubris/GodStage.prefab (the gods' marble portrait holder, the old
/// holder's shards, the storm and the god's light; see GodStage) and Tools > Hubris > Add Moment To HUD puts the
/// Hecatomb's dark, eyes and titles (HubrisMoment) on HubrisHUD.prefab; Build Counter makes the counter's dish there.
/// Textures: Tools/Hubris/make_god_stage.py and make_sprites.py. Running any again
/// replaces what it made, so hand edits to those objects are lost: after the first build, prefer editing the prefab.
/// </summary>
public static class GodStageBuilder
{
    internal const string Folder = "Assets/Resources/Hubris/GodStage";
    internal const string PrefabPath = "Assets/Resources/Hubris/GodStage.prefab";
    const string HudPath = "Assets/Resources/Hubris/HubrisHUD.prefab";
    static readonly Vector3 Place = new Vector3(0f, 28.4f, 31.6f);

    // ------------------------------------------------------------------------------------------ meshes ---
    internal class Shape
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        /// <summary>A flat-shaded polygon (its own vertices). Points clockwise seen from outside.</summary>
        public void Face(Vector2[] uv, params Vector3[] p)
        {
            int at = V.Count;
            Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            for (int i = 0; i < p.Length; i++)
            {
                V.Add(p[i]);
                // Stone is mapped by position, so its veins run on from piece to piece
                U.Add(uv != null ? uv[i] : Mathf.Abs(n.z) > 0.5f ? new Vector2(p[i].x, p[i].y) * 0.09f
                    : Mathf.Abs(n.y) > 0.5f ? new Vector2(p[i].x, p[i].z) * 0.09f : new Vector2(p[i].z, p[i].y) * 0.09f);
            }
            for (int i = 1; i < p.Length - 1; i++) { T.Add(at); T.Add(at + i); T.Add(at + i + 1); }
        }

        /// <summary>A block with worn (bevelled) front edges, its corners nudged so no two are ruler-straight.</summary>
        public void Block(Vector3 centre, Vector3 size, float bevel = 0.12f, float roll = 0f, float wear = 0.05f)
        {
            Vector3 h = size * 0.5f;
            Quaternion turn = Quaternion.Euler(0f, 0f, roll);
            var r = new System.Random(Mathf.RoundToInt(centre.x * 131f + centre.y * 717f + size.x * 53f));
            System.Func<float> j = () => ((float)r.NextDouble() - 0.5f) * 2f * wear;
            System.Func<float, float, float, Vector3> at = (x, y, z) => centre + turn * new Vector3(x + j(), y + j(), z);
            float b = Mathf.Min(bevel, Mathf.Min(h.x, h.y) * 0.6f);
            Vector3 f0 = at(-h.x + b, -h.y + b, -h.z), f1 = at(-h.x + b, h.y - b, -h.z), f2 = at(h.x - b, h.y - b, -h.z), f3 = at(h.x - b, -h.y + b, -h.z);
            Vector3 m0 = at(-h.x, -h.y, -h.z + b), m1 = at(-h.x, h.y, -h.z + b), m2 = at(h.x, h.y, -h.z + b), m3 = at(h.x, -h.y, -h.z + b);
            Vector3 back = Vector3.forward * (size.z - b);
            Face(null, f0, f1, f2, f3);
            Face(null, m0, m1, f1, f0); Face(null, f1, m1, m2, f2); Face(null, f3, f2, m2, m3); Face(null, m0, f0, f3, m3);
            Face(null, m0 + back, m1 + back, m1, m0); Face(null, m1, m1 + back, m2 + back, m2);
            Face(null, m3, m2, m2 + back, m3 + back); Face(null, m0 + back, m0, m3, m3 + back);
        }

        /// <summary>A turned piece round an upright axis: (radius, y) up the profile; flutes cut into it.</summary>
        public void Turned(Vector3 foot, Vector2[] profile, int sides, int flutes, float depth)
        {
            for (int k = 0; k < profile.Length - 1; k++)
                for (int i = 0; i < sides; i++)
                {
                    System.Func<int, int, Vector3> at = (ring, side) =>
                    {
                        float a = side * Mathf.PI * 2f / sides;
                        float cut = flutes > 0 ? depth * Mathf.Abs(Mathf.Sin(a * flutes * 0.5f)) - depth : 0f;
                        float radius = profile[ring].x + cut;
                        return foot + new Vector3(Mathf.Cos(a) * radius, profile[ring].y, Mathf.Sin(a) * radius);
                    };
                    Vector3 p0 = at(k, i), p1 = at(k + 1, i), p2 = at(k + 1, i + 1), p3 = at(k, i + 1);
                    System.Func<Vector3, Vector2> uv = p => new Vector2(p.x + p.z * 0.6f, p.y) * 0.09f;
                    Face(new[] { uv(p0), uv(p1), uv(p2), uv(p3) }, p0, p1, p2, p3);
                }
        }

        public Mesh Save(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(V); mesh.SetUVs(0, U); mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = Folder + "/" + name + ".asset";
            Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null)
            {
                old.Clear();
                EditorUtility.CopySerialized(mesh, old);
                return old;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }

    internal static Material Stone(string name, string texture, Color colour, float smooth, Color glow)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m; // keeps what was tuned in the inspector
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (texture != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture));
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        if (glow.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", glow);
            if (texture != null) m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    internal static GameObject Part(string name, Transform parent, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static void TextureImport(string file, bool sprite)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "/" + file);
        if (importer == null) return;
        importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = sprite;
        importer.wrapMode = sprite ? TextureWrapMode.Clamp : file == "GodMarble.png" ? TextureWrapMode.Mirror : TextureWrapMode.Repeat; // mirrored: the veins meet at every tile
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------------------------------- stage ---
    /// <summary>Drops the gods' own sets (GodSetBuilder) and the per-god looks: build and set those again afterwards.</summary>
    [MenuItem("Tools/Hubris/Build God Stage")]
    public static void Build()
    {
        TextureImport("GodMarble.png", false);
        TextureImport("GodKey.png", false);

        Material marble = Stone("GodMarble", "GodMarble.png", new Color(0.62f, 0.6f, 0.57f), 0.25f, Color.black);
        Material black = Stone("GodBlack", null, new Color(0.045f, 0.038f, 0.036f), 0.35f, Color.black);
        Material gold = Stone("GodGold", null, new Color(0.62f, 0.42f, 0.14f), 0.4f, new Color(0.06f, 0.036f, 0.008f));
        Material key = Stone("GodKey", "GodKey.png", Color.white, 0.3f, new Color(0.12f, 0.12f, 0.12f));
        Material clay = Stone("ShardClay", null, new Color(0.3f, 0.115f, 0.05f), 0.15f, Color.black);

        var root = new GameObject("GodStage");
        root.transform.position = Place;
        var stage = root.AddComponent<GodStage>();
        var holder = new GameObject("Holder").transform;
        holder.SetParent(root.transform, false);

        // Three worn steps
        var steps = new Shape();
        steps.Block(new Vector3(0f, -5.35f, 0.1f), new Vector3(20.4f, 0.62f, 3.2f));
        steps.Block(new Vector3(0f, -5.95f, 0f), new Vector3(21.8f, 0.62f, 3.6f));
        steps.Block(new Vector3(0f, -6.55f, -0.1f), new Vector3(23.2f, 0.62f, 4f));
        Part("Steps", holder, steps.Save("GodSteps"), marble);

        // Behind the columns: black, so the board doesn't show through
        var wall = new Shape();
        wall.Block(new Vector3(0f, 0.4f, 1.3f), new Vector3(20f, 11.4f, 0.5f));
        Part("Wall", holder, wall.Save("GodWall"), black);

        // Four fluted columns with gold at the neck
        var columns = new Shape();
        var necks = new Shape();
        foreach (float x in new[] { -9.05f, -7.0f, 7.0f, 9.05f })
        {
            Vector3 foot = new Vector3(x, -5.05f, -0.15f);
            columns.Turned(foot, new[] { new Vector2(1.02f, 0f), new Vector2(1.06f, 0.2f), new Vector2(0.98f, 0.42f) }, 40, 0, 0f);
            columns.Turned(foot, new[] { new Vector2(0.92f, 0.42f), new Vector2(0.93f, 3.5f), new Vector2(0.88f, 7f), new Vector2(0.78f, 9.35f) }, 96, 16, 0.13f);
            columns.Turned(foot, new[] { new Vector2(0.76f, 9.6f), new Vector2(0.95f, 9.95f), new Vector2(1.08f, 10.2f) }, 40, 0, 0f);
            columns.Block(foot + new Vector3(0f, 10.4f, 0f), new Vector3(2.1f, 0.42f, 2.1f), 0.06f, 0f, 0.02f);
            necks.Turned(foot, new[] { new Vector2(0.78f, 9.3f), new Vector2(0.86f, 9.42f), new Vector2(0.86f, 9.54f), new Vector2(0.76f, 9.64f) }, 40, 0, 0f);
        }
        Part("Columns", holder, columns.Save("GodColumns"), marble);
        Part("Column Necks", holder, necks.Save("GodNecks"), gold);

        // The beam: marble with the gold key band let into its face
        var beam = new Shape();
        beam.Block(new Vector3(0f, 6.28f, 0f), new Vector3(20.6f, 1.36f, 3f), 0.1f);
        Part("Beam", holder, beam.Save("GodBeam"), marble);
        var band = new Shape();
        float bw = 9.9f, y0 = 5.86f, y1 = 6.72f, z = -1.56f, turns = 9f;
        band.Face(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(turns / 2f, 1), new Vector2(turns / 2f, 0) },
            new Vector3(-bw, y0, z), new Vector3(-bw, y1, z), new Vector3(bw, y1, z), new Vector3(bw, y0, z));
        Part("Key Band", holder, band.Save("GodKeyBand"), key);

        // The pediment: a black field for the sigil under two raking cornices
        var field = new Shape();
        field.Face(null, new Vector3(-half + 0.5f, baseY, -1.5f), new Vector3(0f, peak - 0.1f, -1.5f), new Vector3(half - 0.5f, baseY, -1.5f));
        Part("Pediment Field", holder, field.Save("GodPedimentField"), black);
        var cornice = new Shape();
        cornice.Block(new Vector3(-half * 0.5f, (baseY + peak) * 0.5f, -0.2f), new Vector3(length, 0.62f, 3.4f), 0.1f, slope);
        cornice.Block(new Vector3(half * 0.5f, (baseY + peak) * 0.5f, -0.2f), new Vector3(length, 0.62f, 3.4f), 0.1f, -slope);
        cornice.Block(new Vector3(0f, baseY, -0.15f), new Vector3(half * 2f + 0.6f, 0.36f, 3.3f), 0.08f);
        Part("Cornices", holder, cornice.Save("GodCornices"), marble);
        Part("Gold Trim", holder, PedimentTrim(), gold);
        Transform pictureFrame = BuildPictureFrame(holder, black, gold);

        var sigil = new GameObject("Sigil").AddComponent<SpriteRenderer>();
        sigil.transform.SetParent(holder, false);
        sigil.transform.localPosition = new Vector3(0f, 8.12f, -1.62f);
        sigil.color = new Color(0.85f, 0.65f, 0.3f);

        var light = new GameObject("God Light").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0f, -9f, -19f);
        light.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 10.5f, 19f));
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.86f, 0.62f);
        light.intensity = 900f;
        light.range = 45f;
        light.spotAngle = 66f;
        light.innerSpotAngle = 44f;

        Material cloud = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/GodStorm.mat");
        if (cloud == null)
        {
            cloud = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Hubris/BrushStrokeStorm.mat"));
            cloud.SetColor("_Color", new Color(0.085f, 0.1f, 0.155f));
            cloud.SetColor("_ContourColor", new Color(0.012f, 0.014f, 0.024f));
            AssetDatabase.CreateAsset(cloud, Folder + "/GodStorm.mat");
        }
        AmbientStrokes[] storm =
        {
            Clouds("Storm Top", root.transform, new Vector3(0f, 9.5f, -1.5f), new Vector3(110f, 3.5f, 1f), 44, new Vector2(12f, 20f), new Vector3(0.7f, 0f, 0f)),
            Clouds("Storm Left", root.transform, new Vector3(-48f, -8f, -1.5f), new Vector3(9f, 30f, 1f), 20, new Vector2(11f, 18f), new Vector3(0.3f, 0.5f, 0f)),
            Clouds("Storm Right", root.transform, new Vector3(54f, -10f, -0.5f), new Vector3(8f, 34f, 1f), 20, new Vector2(11f, 18f), new Vector3(-0.3f, 0.5f, 0f)),
        };

        BuildShards(root.transform, clay, out Transform[] shards, out Transform[] rests);

        var so = new SerializedObject(stage);
        so.FindProperty("holder").objectReferenceValue = holder;
        so.FindProperty("pictureFrame").objectReferenceValue = pictureFrame;
        so.FindProperty("sigil").objectReferenceValue = sigil;
        so.FindProperty("godLight").objectReferenceValue = light;
        Fill(so.FindProperty("storm"), storm);
        Fill(so.FindProperty("shards"), shards);
        Fill(so.FindProperty("shardRests"), rests);
        so.ApplyModifiedPropertiesWithoutUndo();

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("GodStage built");
    }

    // The pediment's half width, foot and peak
    const float half = 10.9f, baseY = 7.05f, peak = 9.35f;
    static readonly float slope = Mathf.Atan2(peak - baseY, half) * Mathf.Rad2Deg, length = new Vector2(half, peak - baseY).magnitude + 0.5f;

    /// <summary>The gold under the cornices and the palmettes at the eaves.</summary>
    static Mesh PedimentTrim()
    {
        var trim = new Shape();
        trim.Block(new Vector3(-half * 0.5f, (baseY + peak) * 0.5f - 0.42f, -1.55f), new Vector3(length - 1.6f, 0.13f, 0.4f), 0.03f, slope, 0.015f);
        trim.Block(new Vector3(half * 0.5f, (baseY + peak) * 0.5f - 0.42f, -1.55f), new Vector3(length - 1.6f, 0.13f, 0.4f), 0.03f, -slope, 0.015f);
        // Palmettes at the eaves
        foreach (float x in new[] { -half, half })
            for (int leaf = -2; leaf <= 2; leaf++)
            {
                Vector3 dir = Quaternion.Euler(0f, 0f, leaf * 27f) * Vector3.up;
                trim.Block(new Vector3(x, baseY + 0.55f, -1.1f) + dir * 0.62f, new Vector3(0.3f, 1.15f - Mathf.Abs(leaf) * 0.16f, 0.36f), 0.13f, leaf * 27f, 0.02f);
            }
        return trim.Save("GodTrim");
    }

    /// <summary>The portrait's own frame: gold on black, square where the mortals' is clay. Its origin is the portrait's
    /// centre and it leans as the portrait does, so no part of the picture comes through it. GodStage keeps it on the
    /// portrait, which is about 10 across at this size (GodStage's Picture Size).</summary>
    static Transform BuildPictureFrame(Transform holder, Material black, Material gold)
    {
        var root = new GameObject("Picture Frame").transform;
        root.SetParent(holder, false);
        root.localRotation = Quaternion.Euler(-PortraitLean, 0f, 0f);
        var trim = new Shape();
        var frame = new Shape();
        foreach (float s in new[] { -1f, 1f })
        {
            // The lower rail is shallow: the health seal sits on it
            float front = s < 0f ? 0.2f : 0.5f;
            trim.Block(new Vector3(s * 4.75f, 0f, -0.1f), new Vector3(0.24f, 9.75f, 0.8f), 0.06f, 0f, 0.02f);
            trim.Block(new Vector3(0f, s * 4.75f, (0.3f - front) * 0.5f), new Vector3(9.75f, 0.24f, 0.3f + front), 0.06f, 0f, 0.02f);
            frame.Block(new Vector3(s * 5.3f, 0f, -0.15f), new Vector3(1.05f, 11.7f, 1.1f), 0.14f);
            frame.Block(new Vector3(0f, s * 5.33f, (0.25f - front) * 0.5f), new Vector3(9.7f, 1.05f, 0.55f + front), 0.14f);
        }
        Part("Portrait Trim", root, trim.Save("GodPictureTrim"), gold);
        Part("Portrait Frame", root, frame.Save("GodFrame"), black);
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
        return root;
    }

    // The portrait leans 19 degrees, less what its parents' uneven scale takes off
    const float PortraitLean = 13.2f;

    /// <summary>Remakes only the portrait's frame on the prefab; everything else there (the gods' sets, the looks) stays.</summary>
    [MenuItem("Tools/Hubris/Rebuild Picture Frame")]
    public static void RebuildPictureFrame()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        Transform holder = root.transform.Find("Holder");
        foreach (string old in new[] { "Picture Frame", "Portrait Frame" })
            if (holder.Find(old) != null) Object.DestroyImmediate(holder.Find(old).gameObject);
        PedimentTrim(); // held the portrait's gold too, before the frame came apart from the temple
        Transform frame = BuildPictureFrame(holder, AssetDatabase.LoadAssetAtPath<Material>(Folder + "/GodBlack.mat"),
            AssetDatabase.LoadAssetAtPath<Material>(Folder + "/GodGold.mat"));
        var so = new SerializedObject(root.GetComponent<GodStage>());
        so.FindProperty("pictureFrame").objectReferenceValue = frame;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
    }

    internal static void Fill<T>(SerializedProperty array, T[] items) where T : Object
    {
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static AmbientStrokes Clouds(string name, Transform parent, Vector3 at, Vector3 area, int count, Vector2 scale, Vector3 drift)
    {
        var clouds = new GameObject(name).AddComponent<AmbientStrokes>();
        clouds.transform.SetParent(parent, false);
        clouds.transform.localPosition = at;
        clouds.SpriteFolder = "Images/Particles/Ink";
        clouds.Material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/GodStorm.mat");
        clouds.Opacity = new Vector2(0.55f, 0.95f);
        clouds.Scale = scale;
        clouds.LengthStretch = 0.5f;
        clouds.StrokeAngle = 90f;
        clouds.AngleJitter = 16f;
        clouds.AreaSize = area;
        clouds.Count = count;
        clouds.PaintIn = 1.4f;
        clouds.Hold = new Vector2(1.5f, 4f);
        clouds.WipeOut = 2f;
        clouds.Drift = drift;
        clouds.SortingOrder = -60; // under the cards, the portrait's sprites and the buffs
        return clouds;
    }

    /// <summary>The clay frame cut into sixteen jagged pieces, and where each comes to rest: at the holder's feet, in the
    /// strip between the lanes and in the board's margins, clear of the cards.</summary>
    static void BuildShards(Transform root, Material clay, out Transform[] shards, out Transform[] rests)
    {
        Material band = AssetDatabase.LoadAssetAtPath<Material>("Assets/MeshyImports/RewardAltar/RewardAltar_KeyBand.mat");
        var from = new GameObject("Shards").transform; from.SetParent(root, false);
        var to = new GameObject("Shard Rests").transform; to.SetParent(root, false);
        Vector2[] places =
        {
            new Vector2(-24.5f, -5.2f), new Vector2(-28.5f, -4.8f), new Vector2(36.4f, -8.6f), new Vector2(-37f, -14.6f),
            new Vector2(-33.5f, -7f), new Vector2(-35.5f, -11f), new Vector2(-32.8f, -15.5f), new Vector2(-36f, -18.5f),
            new Vector2(33.8f, -5.5f), new Vector2(34.6f, -12f), new Vector2(33.4f, -17f),
            new Vector2(-21f, -17.6f), new Vector2(-9f, -17.8f), new Vector2(13f, -17.5f), new Vector2(24f, -17.7f), new Vector2(29f, -17.4f),
        };
        var r = new System.Random(7);
        System.Func<float, float, float> range = (a, b) => a + (float)r.NextDouble() * (b - a);
        shards = new Transform[16];
        rests = new Transform[16];
        for (int i = 0; i < 16; i++)
        {
            int side = i / 4;
            float u0 = -5.75f + (i % 4) * 2.875f, u1 = u0 + 2.875f;
            // A piece of the frame's band with broken ends: seven points round it, in its own space
            Vector2[] p =
            {
                new Vector2(-1.4f + range(-0.35f, 0.35f), -0.75f), new Vector2(-1.4f + range(-0.5f, 0.6f), range(-0.2f, 0.2f)), new Vector2(-1.4f + range(-0.3f, 0.3f), 0.75f),
                new Vector2(1.4f + range(-0.35f, 0.35f), 0.75f), new Vector2(1.4f + range(-0.6f, 0.5f), range(-0.2f, 0.2f)), new Vector2(1.4f + range(-0.35f, 0.35f), -0.75f),
            };
            var face = new Shape();
            var body = new Shape();
            var uv = new Vector2[p.Length];
            var front = new Vector3[p.Length];
            for (int k = 0; k < p.Length; k++)
            {
                uv[k] = new Vector2(p[k].x * 0.32f + i * 0.37f, p[k].y / 1.5f + 0.5f);
                front[k] = new Vector3(p[k].x, p[k].y, -0.5f);
            }
            face.Face(uv, front);
            for (int k = 0; k < p.Length; k++)
            {
                Vector3 a = front[k], b = front[(k + 1) % p.Length], depth = Vector3.forward * range(0.85f, 1.1f);
                body.Face(null, a, a + depth, b + depth, b);
            }
            var shard = new GameObject("Shard " + (i + 1)).transform;
            shard.localScale = Vector3.one * range(0.7f, 1.2f);
            shard.SetParent(from, false);
            float along = (u0 + u1) * 0.5f;
            shard.localPosition = side == 0 ? new Vector3(along, 5.05f, 0f) : side == 1 ? new Vector3(along, -5.05f, 0f) : side == 2 ? new Vector3(-5.05f, along, 0f) : new Vector3(5.05f, along, 0f);
            shard.localRotation = Quaternion.Euler(0f, 0f, side < 2 ? 0f : 90f);
            Part("Clay", shard, body.Save("ShardBody" + (i + 1)), clay);
            Part("Band", shard, face.Save("ShardFace" + (i + 1)), band != null ? band : clay);
            shards[i] = shard;

            var rest = new GameObject("Rest " + (i + 1)).transform;
            rest.SetParent(to, false);
            int at = (i * 7) % 16;
            rest.localPosition = new Vector3(places[at].x, places[at].y, 0.75f);
            rest.localRotation = Quaternion.Euler(range(-14f, 14f), range(-14f, 14f), range(0f, 360f));
            rests[i] = rest;
        }
    }

    // --------------------------------------------------------------------------------------- the moment ---
    [MenuItem("Tools/Hubris/Add Moment To HUD")]
    public static void AddMoment()
    {
        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        Transform old = hud.transform.Find("Moment");
        TMP_FontAsset font = old.Find("Title").GetComponent<TMP_Text>().font;
        TMP_FontAsset textFont = old.Find("Subtitle").GetComponent<TMP_Text>().font;
        Object.DestroyImmediate(old.gameObject);

        RectTransform root = Rect("Moment", hud.transform, Vector2.zero, Vector2.zero);
        Stretch(root);
        root.SetAsLastSibling();
        // Its own canvas, over the combat screen's: the lights go out on the whole table
        var canvas = root.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = MomentOrder;
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 0f;
        var moment = root.gameObject.AddComponent<HubrisMoment>();

        const string matPath = "Assets/Resources/Hubris/HubrisEyes.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Pharmakos/HubrisEyes"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        Image eyes = Picture("Dark And Eyes", root, null, Vector2.zero, Vector2.zero);
        Stretch(eyes.rectTransform);
        eyes.material = mat;
        TMP_Text word = Words("Hecatomb", root, font, 190f, new Vector2(0f, -150f), new Vector2(1800f, 240f), Color.white);
        word.characterSpacing = 14f;
        TMP_Text coming = Words("Is Coming", root, font, 64f, new Vector2(0f, -290f), new Vector2(1500f, 100f), Color.white);
        AtTop(word.rectTransform);
        AtTop(coming.rectTransform);

        Image dark = Picture("Dark", root, null, Vector2.zero, Vector2.zero);
        Stretch(dark.rectTransform);
        dark.color = new Color(0.03f, 0.025f, 0.03f, 0f);
        TMP_Text title = Words("Title", root, font, 170f, new Vector2(0f, -160f), new Vector2(1800f, 220f), new Color(0.91f, 0.86f, 0.76f));
        title.characterSpacing = 12f;
        TMP_Text line = Words("Subtitle", root, textFont, 44f, new Vector2(0f, -285f), new Vector2(1500f, 80f), new Color(0.85f, 0.45f, 0.25f));

        var so = new SerializedObject(moment);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("eyes").objectReferenceValue = eyes;
        so.FindProperty("hecatombText").objectReferenceValue = word;
        so.FindProperty("comingText").objectReferenceValue = coming;
        so.FindProperty("dark").objectReferenceValue = dark;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = line;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(hud, HudPath);
        PrefabUtility.UnloadPrefabContents(hud);
        Debug.Log("HubrisMoment added to the HUD");
    }

    const int MomentOrder = 50;

    static void AtTop(RectTransform rect)
    {
        Vector2 at = rect.anchoredPosition;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = at;
    }

    /// <summary>Makes the counter's dish on HubrisHUD.prefab (textures: Tools/Hubris/make_sprites.py). Replaces the old one.</summary>
    [MenuItem("Tools/Hubris/Build Counter")]
    public static void BuildCounter()
    {
        foreach (string name in new[] { "CounterDisc", "CounterRing", "CounterGlow", "Bucranium" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Hubris/" + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true; // drawn at well under half size
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        Transform old = hud.transform.Find("Counter");
        int place = old.GetSiblingIndex();
        Object.DestroyImmediate(old.gameObject);

        const float size = 196f;
        RectTransform counter = Rect("Counter", hud.transform, new Vector2(124f, -196f), new Vector2(size, size));
        counter.SetSiblingIndex(place);
        counter.anchorMin = counter.anchorMax = new Vector2(0f, 1f);
        counter.anchoredPosition = new Vector2(124f, -196f);
        var group = counter.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        Image glow = CounterPicture("Glow", counter, "CounterGlow", size * 1.5f);
        glow.color = Color.clear;
        CounterPicture("Dish", counter, "CounterDisc", size);
        RectTransform marks = Rect("Marks", counter, Vector2.zero, new Vector2(size, size));
        Image mark = CounterPicture("MarkTemplate", marks, "CounterRing", size);
        mark.type = Image.Type.Filled;
        mark.fillMethod = Image.FillMethod.Radial360;
        mark.fillOrigin = (int)Image.Origin360.Top;
        mark.fillClockwise = true;
        mark.gameObject.SetActive(false);
        Image skull = CounterPicture("Skull", counter, "Bucranium", size * 0.36f);
        var sigil = Rect("God Sigil", counter, Vector2.zero, Vector2.one * size * 0.42f).gameObject.AddComponent<RawImage>();
        sigil.raycastTarget = false;
        sigil.enabled = false;

        var so = new SerializedObject(hud.GetComponent<HubrisHud>());
        so.FindProperty("counterGroup").objectReferenceValue = group;
        so.FindProperty("counter").objectReferenceValue = counter;
        so.FindProperty("markTemplate").objectReferenceValue = mark;
        so.FindProperty("marks").objectReferenceValue = marks;
        so.FindProperty("skull").objectReferenceValue = skull;
        so.FindProperty("sigil").objectReferenceValue = sigil;
        so.FindProperty("glow").objectReferenceValue = glow;
        // Copy and colours that changed meaning with the redesign
        so.FindProperty("emptyMark").colorValue = new Color(0.17f, 0.145f, 0.125f);
        so.FindProperty("previewAlpha").floatValue = 0.6f;
        so.FindProperty("idleStatus").stringValue = "Spend {0} offerings on rituals in one turn";
        so.FindProperty("progressStatus").stringValue = "{0} so far";
        so.FindProperty("ireStatus").stringValue = "{0} comes when your turn ends";
        so.FindProperty("godFightStatus").stringValue = "{0} has come down";
        so.FindProperty("inactiveStatus").stringValue = "No Hecatomb in this fight";
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(hud, HudPath);
        PrefabUtility.UnloadPrefabContents(hud);
        Debug.Log("Hubris counter built");
    }

    static Image CounterPicture(string name, Transform parent, string sprite, float size)
    {
        Image image = Picture(name, parent, null, Vector2.zero, new Vector2(size, size));
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Hubris/" + sprite + ".png");
        return image;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 at, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static Image Picture(string name, Transform parent, string sprite, Vector2 at, Vector2 size)
    {
        Image image = Rect(name, parent, at, size).gameObject.AddComponent<Image>();
        if (sprite != null) image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/" + sprite + ".png");
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Words(string name, Transform parent, TMP_FontAsset font, float size, Vector2 at, Vector2 area, Color colour)
    {
        var text = Rect(name, parent, at, area).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = colour;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }
}
