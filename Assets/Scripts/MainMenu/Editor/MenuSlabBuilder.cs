using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the main-menu altar slab (the first altar, parent of the ritual altars): mesh, materials and the
/// MainMenuArea/AltarSlab scene object. Tools → Main Menu → Build Altar Slab.
///
/// Area-local space: the top face is XY at z = TopZ, -Z is up out of the stone, Y runs away from the camera.
/// The slab is a mensa (rounded top edge, straight sides) over a cavetto moulding that steps in to the block below.
/// Submesh 0 = the top face, its rounded edge and the card groove, UV'd once across the top for the AltarSlabTop
/// textures from Tools/MainMenu/altar_slab.py (same layout numbers below; change both together).
/// Submesh 1 = the sides and mouldings, UV'd in world units (along the side, down the profile) for the tiling
/// AltarSlabSide textures.
/// The groove's size, depth and place come from the scene's AltarGroove, so the cut always fits the card seating.
/// </summary>
public static class MenuSlabBuilder
{
    const string Folder = "Assets/Resources/Content/MainMenu/AltarSlab";
    const string MeshPath = Folder + "/AltarSlab.asset";
    const string TopMaterialPath = Folder + "/AltarSlabTop.mat";
    const string SideMaterialPath = Folder + "/AltarSlabSide.mat";

    // ---- layout, shared with altar_slab.py
    const float X0 = -31f, X1 = 31f, Y0 = -18.5f, Y1 = 17f;
    const float TopZ = -1.44f;

    // ---- shape
    const float EdgeRadius = 0.3f;      // rounded arris of the top
    const float MensaThickness = 2.0f;  // straight side of the top slab
    const float BlockDepth = 30f;       // how far the block runs down (into darkness)
    const float RimChamfer = 0.1f;      // the groove's broken edge
    const float SideTile = 5f;          // world units per repeat of the side texture
    const int ArcSteps = 5;

    [MenuItem("Tools/Main Menu/Build Altar Slab")]
    public static void Build()
    {
        var area = GameObject.Find("3DAreas/MainMenuArea");
        if (area == null)
        {
            Debug.LogError("MenuSlabBuilder: 3DAreas/MainMenuArea not found in the open scene.");
            return;
        }

        // Groove from the scene's AltarGroove: rim at the top face, floor at Depth, floor sized for the seated card.
        var groove = area.GetComponentInChildren<AltarGroove>(true);
        Vector2 grooveCentre = new Vector2(0f, 1.04f);
        Vector2 rim = new Vector2(6.76f, 9.77f);
        float depth = 1.12f;
        Vector2 floor = new Vector2(5.96f, 8.8f);
        if (groove != null)
        {
            Vector3 local = area.transform.InverseTransformPoint(groove.transform.position);
            grooveCentre = new Vector2(local.x, local.y);
            if (Mathf.Abs(local.z - TopZ) > 0.01f)
                Debug.LogWarning("MenuSlabBuilder: the Groove sits at z " + local.z + ", the slab's top at " + TopZ + ".");
            rim = groove.Size;
            depth = groove.Depth;
            // the seated card (5.4 x 7.59 at CardScale) with a little play round it
            Vector2 card = new Vector2(5.4f, 7.59f) * groove.CardScale;
            floor = new Vector2(Mathf.Min(rim.x - 0.2f, card.x + 0.3f), Mathf.Min(rim.y - 0.2f, card.y + 0.8f));
        }

        var top = new Part();
        var sides = new Part();

        BuildTop(top, grooveCentre, rim, depth, floor);
        BuildProfile(top, sides);

        System.IO.Directory.CreateDirectory(Folder);
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "AltarSlab";
        var vertices = new List<Vector3>(top.Vertices);
        vertices.AddRange(sides.Vertices);
        var normals = new List<Vector3>(top.Normals);
        normals.AddRange(sides.Normals);
        var uvs = new List<Vector2>(top.Uvs);
        uvs.AddRange(sides.Uvs);
        mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(top.Triangles, 0);
        var sideTriangles = new List<int>(sides.Triangles.Count);
        foreach (int index in sides.Triangles) sideTriangles.Add(index + top.Vertices.Count);
        mesh.SetTriangles(sideTriangles, 1);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
        EditorUtility.SetDirty(mesh);

        SetUpTextures();
        Material topMat = MakeMaterial(TopMaterialPath, "AltarSlabTop", 1f);
        Material sideMat = MakeMaterial(SideMaterialPath, "AltarSlabSide", 1f);
        AssetDatabase.SaveAssets();

        // Scene object: created once (inactive, beside the current slab); later builds only refresh its mesh/materials.
        Transform slab = area.transform.Find("AltarSlab");
        if (slab == null)
        {
            var go = new GameObject("AltarSlab", typeof(MeshFilter), typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(go, "Build Altar Slab");
            go.transform.SetParent(area.transform, false);
            go.layer = area.layer;
            go.SetActive(false);
            slab = go.transform;
        }
        slab.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = slab.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = new[] { topMat, sideMat };
        EditorUtility.SetDirty(slab.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(area.scene);
        Debug.Log("Built " + MeshPath + " (" + vertices.Count + " vertices); groove " + rim + " deep " + depth + " floor " + floor);
    }

    // ------------------------------------------------------------------ top face and groove

    static void BuildTop(Part top, Vector2 gc, Vector2 rim, float depth, Vector2 floor)
    {
        float tx0 = X0 + EdgeRadius, tx1 = X1 - EdgeRadius, ty0 = Y0 + EdgeRadius, ty1 = Y1 - EdgeRadius;
        Rect r = new Rect(gc.x - rim.x / 2f, gc.y - rim.y / 2f, rim.x, rim.y);
        Vector3 up = Vector3.back;

        // flat top minus the groove's rim: four strips
        Quad(top, P(tx0, ty0, 0f), P(tx1, ty0, 0f), P(tx1, r.yMin, 0f), P(tx0, r.yMin, 0f), up, PlanarUV);
        Quad(top, P(tx0, r.yMax, 0f), P(tx1, r.yMax, 0f), P(tx1, ty1, 0f), P(tx0, ty1, 0f), up, PlanarUV);
        Quad(top, P(tx0, r.yMin, 0f), P(r.xMin, r.yMin, 0f), P(r.xMin, r.yMax, 0f), P(tx0, r.yMax, 0f), up, PlanarUV);
        Quad(top, P(r.xMax, r.yMin, 0f), P(tx1, r.yMin, 0f), P(tx1, r.yMax, 0f), P(r.xMax, r.yMax, 0f), up, PlanarUV);

        // groove: a broken edge (chamfer), sloped walls, the floor
        Rect cham = Inset(r, RimChamfer);
        Rect fl = new Rect(gc.x - floor.x / 2f, gc.y - floor.y / 2f, floor.x, floor.y);
        Vector3[] ringRim = Ring(r, 0f);
        Vector3[] ringCham = Ring(cham, RimChamfer);
        Vector3[] ringFloor = Ring(fl, depth);
        Vector3 centre = new Vector3(gc.x, gc.y, depth);
        for (int i = 0; i < 4; i++)
        {
            int n = (i + 1) % 4;
            Vector3 inward = (centre - (ringRim[i] + ringRim[n]) * 0.5f);
            inward.z = 0f;
            // faces of the cut look up and in, toward the groove's middle
            Quad(top, ringRim[i], ringRim[n], ringCham[n], ringCham[i], (inward.normalized + up).normalized, PlanarUV, true);
            Quad(top, ringCham[i], ringCham[n], ringFloor[n], ringFloor[i], (inward.normalized + up * 0.4f).normalized, PlanarUV, true);
        }
        Quad(top, ringFloor[0], ringFloor[1], ringFloor[2], ringFloor[3], up, PlanarUV);
    }

    // ------------------------------------------------------------------ edge, sides and mouldings

    struct ProfilePoint
    {
        public float Inset, Depth;
        public ProfilePoint(float inset, float depth) { Inset = inset; Depth = depth; }
    }

    /// <summary>The slab's section from the top face's edge downward, as smooth runs (hard edges between runs).
    /// Inset is measured inward from the top's outer rectangle; depth downward from the top face.</summary>
    static List<List<ProfilePoint>> Profile()
    {
        var runs = new List<List<ProfilePoint>>();

        // rounded arris + the mensa's straight side (one smooth run)
        var edge = new List<ProfilePoint>();
        for (int i = 0; i <= ArcSteps; i++)
        {
            float a = i / (float)ArcSteps * Mathf.PI * 0.5f;
            edge.Add(new ProfilePoint(EdgeRadius - EdgeRadius * Mathf.Sin(a), EdgeRadius - EdgeRadius * Mathf.Cos(a)));
        }
        edge.Add(new ProfilePoint(0f, MensaThickness));
        runs.Add(edge);

        // soffit: a short step in under the mensa
        runs.Add(new List<ProfilePoint> { new ProfilePoint(0f, MensaThickness), new ProfilePoint(0.18f, MensaThickness) });

        // cavetto: a concave quarter sweeping in and down
        var cavetto = new List<ProfilePoint>();
        const float cIn0 = 0.18f, cIn1 = 1.25f, cD0 = MensaThickness, cD1 = MensaThickness + 1.25f;
        for (int i = 0; i <= 8; i++)
        {
            float a = i / 8f * Mathf.PI * 0.5f;
            cavetto.Add(new ProfilePoint(cIn0 + (cIn1 - cIn0) * Mathf.Sin(a), cD1 - (cD1 - cD0) * Mathf.Cos(a)));
        }
        runs.Add(cavetto);

        // fillet, then a step in to the block's face
        runs.Add(new List<ProfilePoint> { new ProfilePoint(cIn1, cD1), new ProfilePoint(cIn1, cD1 + 0.22f) });
        runs.Add(new List<ProfilePoint> { new ProfilePoint(cIn1, cD1 + 0.22f), new ProfilePoint(1.6f, cD1 + 0.22f) });
        runs.Add(new List<ProfilePoint> { new ProfilePoint(1.6f, cD1 + 0.22f), new ProfilePoint(1.6f, BlockDepth) });
        return runs;
    }

    static void BuildProfile(Part top, Part sides)
    {
        var runs = Profile();
        // sides: 0 front (y = Y0, outward -Y), 1 right (+X), 2 back (+Y), 3 left (-X); corners counter-clockwise from front-left
        Vector2[] outward = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
        float profileLength = 0f;
        for (int run = 0; run < runs.Count; run++)
        {
            var pts = runs[run];
            // arris stays on the top texture (planar); everything below goes to the tiling side texture
            bool onTop = run == 0;
            var lengths = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++)
                lengths[i] = lengths[i - 1] + Vector2.Distance(new Vector2(pts[i].Inset, pts[i].Depth), new Vector2(pts[i - 1].Inset, pts[i - 1].Depth));

            for (int s = 0; s < 4; s++)
            {
                Vector2 o = outward[s];
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    ProfilePoint a = pts[i], b = pts[i + 1];
                    // the arris's last segment (side of the mensa) goes on the side texture
                    bool segOnTop = onTop && i < ArcSteps;
                    Part part = segOnTop ? top : sides;

                    Vector3[] ringA = Corners(a.Inset, a.Depth);
                    Vector3[] ringB = Corners(b.Inset, b.Depth);
                    int c0 = s, c1 = (s + 1) % 4;
                    Vector3 na = ProfileNormal(pts, i, o);
                    Vector3 nb = ProfileNormal(pts, i + 1, o);
                    float va = (profileLength + lengths[i]) / SideTile, vb = (profileLength + lengths[i + 1]) / SideTile;
                    Vector2 uvA0, uvA1, uvB0, uvB1;
                    if (segOnTop)
                    {
                        uvA0 = PlanarUV(ringA[c0]); uvA1 = PlanarUV(ringA[c1]); uvB0 = PlanarUV(ringB[c0]); uvB1 = PlanarUV(ringB[c1]);
                    }
                    else
                    {
                        // along-side coordinate measured from a common origin so neighbouring rings line up
                        float alongA0 = Along(ringA[c0], s), alongA1 = Along(ringA[c1], s);
                        float alongB0 = Along(ringB[c0], s), alongB1 = Along(ringB[c1], s);
                        uvA0 = new Vector2(alongA0 / SideTile, va); uvA1 = new Vector2(alongA1 / SideTile, va);
                        uvB0 = new Vector2(alongB0 / SideTile, vb); uvB1 = new Vector2(alongB1 / SideTile, vb);
                    }
                    int start = part.Vertices.Count;
                    part.Add(ringA[c0], na, uvA0);
                    part.Add(ringA[c1], na, uvA1);
                    part.Add(ringB[c1], nb, uvB1);
                    part.Add(ringB[c0], nb, uvB0);
                    part.AddQuadTriangles(start, (na + nb).normalized);
                }
            }
            profileLength += lengths[pts.Count - 1];
        }
    }

    static float Along(Vector3 p, int side)
    {
        switch (side)
        {
            case 0: return p.x;
            case 1: return p.y;
            case 2: return -p.x;
            default: return -p.y;
        }
    }

    /// <summary>Outward normal at a profile point: from the run's tangent, (out, up) = (dDepth, -dInset) rotated.</summary>
    static Vector3 ProfileNormal(List<ProfilePoint> pts, int i, Vector2 outward)
    {
        int a = Mathf.Max(0, i - 1), b = Mathf.Min(pts.Count - 1, i + 1);
        float dIn = pts[b].Inset - pts[a].Inset;
        float dDepth = pts[b].Depth - pts[a].Depth;
        Vector2 n2 = new Vector2(dDepth, -dIn).normalized;     // (outwardness, upness)
        Vector3 n = new Vector3(outward.x, outward.y, 0f) * n2.x + Vector3.back * n2.y;
        return n.normalized;
    }

    static Vector3[] Corners(float inset, float depth)
    {
        return new[]
        {
            P(X0 + inset, Y0 + inset, depth), P(X1 - inset, Y0 + inset, depth),
            P(X1 - inset, Y1 - inset, depth), P(X0 + inset, Y1 - inset, depth),
        };
    }

    // ------------------------------------------------------------------ helpers

    class Part
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public void Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            Vertices.Add(p);
            Normals.Add(n);
            Uvs.Add(uv);
        }

        /// <summary>Two triangles over the last four vertices, wound to face <paramref name="facing"/>.</summary>
        public void AddQuadTriangles(int start, Vector3 facing)
        {
            Vector3 a = Vertices[start], b = Vertices[start + 1], c = Vertices[start + 2];
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
            if (!flip) Triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            else Triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
        }
    }

    static Vector3 P(float x, float y, float depth) => new Vector3(x, y, TopZ + depth);

    static Rect Inset(Rect r, float d) => Rect.MinMaxRect(r.xMin + d, r.yMin + d, r.xMax - d, r.yMax - d);

    static Vector3[] Ring(Rect r, float depth) => new[]
    {
        P(r.xMin, r.yMin, depth), P(r.xMax, r.yMin, depth), P(r.xMax, r.yMax, depth), P(r.xMin, r.yMax, depth),
    };

    static Vector2 PlanarUV(Vector3 p) => new Vector2((p.x - X0) / (X1 - X0), (p.y - Y0) / (Y1 - Y0));

    /// <summary>A flat quad. Facing = the side it should face; with computeNormal its normal is the true face normal
    /// (turned toward facing), otherwise facing itself.</summary>
    static void Quad(Part part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, System.Func<Vector3, Vector2> uv,
        bool computeNormal = false)
    {
        Vector3 n = facing;
        if (computeNormal)
        {
            n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, facing) < 0f) n = -n;
        }
        int start = part.Vertices.Count;
        part.Add(a, n, uv(a));
        part.Add(b, n, uv(b));
        part.Add(c, n, uv(c));
        part.Add(d, n, uv(d));
        part.AddQuadTriangles(start, n);
    }

    // ------------------------------------------------------------------ textures and materials

    static void SetUpTextures()
    {
        Import(Folder + "/AltarSlabTop_Albedo.png", false, true, 4096);
        Import(Folder + "/AltarSlabTop_Normal.png", true, false, 4096);
        Import(Folder + "/AltarSlabTop_Mask.png", false, false, 4096);
        Import(Folder + "/AltarSlabSide_Albedo.png", false, true, 1024);
        Import(Folder + "/AltarSlabSide_Normal.png", true, false, 1024);
        Import(Folder + "/AltarSlabSide_Mask.png", false, false, 1024);
    }

    static void Import(string path, bool normal, bool srgb, int maxSize)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("MenuSlabBuilder: missing " + path + " (run python Tools/MainMenu/altar_slab.py)");
            return;
        }
        bool changed = false;
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (importer.textureType != type) { importer.textureType = type; changed = true; }
        if (importer.sRGBTexture != srgb && !normal) { importer.sRGBTexture = srgb; changed = true; }
        if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
        if (importer.anisoLevel != 8) { importer.anisoLevel = 8; changed = true; }
        if (changed) importer.SaveAndReimport();
    }

    static Material MakeMaterial(string path, string prefix, float smoothness)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
            // defaults set once; after that the material's inspector values are the developer's
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetFloat("_EnvironmentReflections", 0f);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + prefix + "_Albedo.png"));
        mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + prefix + "_Normal.png"));
        mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + prefix + "_Mask.png"));
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        if (mat.GetFloat("_EnvironmentReflections") == 0f) mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
