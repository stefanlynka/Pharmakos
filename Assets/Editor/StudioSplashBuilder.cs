using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Tools → Studio Splash → Build Area: lays out the Ninefold splash labyrinth under 3DAreas/StudioSplashArea and wires
/// it to its <see cref="StudioSplash"/>. Re-running rebuilds the maze (the "Scene" child) from the numbers below and
/// keeps the camera, the canvas and every inspector value on StudioSplash. The maze is the logo seen from above:
/// a 3 x 3 grid of cells, an entrance under the south-west cell, and two wedge walls (one rising from the south wall,
/// one hanging from the north wall) that turn the corridor into an N through all nine cells.
/// </summary>
public static class StudioSplashBuilder
{
    private const string ContentFolder = "Assets/Resources/Content/StudioSplash";
    private static readonly Vector3 AreaPosition = new Vector3(0f, 2000f, 0f);

    private const float Cell = 3f;              // corridor width = cell size
    private const float Size = Cell * 3f;       // maze is 9 x 9
    private const float WallHeight = 6f;
    private const float OuterThickness = 0.35f;
    private const float WedgeBase = 0.9f;       // the wedge's foot along the outer wall
    private const float WedgeLength = 4.95f;    // how far it reaches into the maze (leaves a 4 m gap at the far wall)
    private const float EntranceFrom = 0.6f;    // gap in the south wall, under the first cell
    private const float EntranceTo = 2.4f;
    private const float ThreadHeight = 0.04f;
    private const float TextureTile = 3f;       // metres per repeat of the stone textures

    // Soft wall edges (see WallMesh)
    private const float CoveRadius = 0.36f;          // concave sweep where the walls meet the floor
    private const float CoveSink = 0.04f;           // ...started this far under the floor, so the two never z-fight
    private const float TopRound = 0.06f;           // radius of the rounded top edges
    private const float OuterCornerRadius = 0.05f;  // outside corners, rounded in plan
    private const float InnerCornerRadius = 0.4f;   // inside corners (wall meets wall), filleted in plan
    private const int CornerSteps = 6;
    private const float EdgeStep = 0.35f;           // column spacing along straight runs
    private const float ContactReach = 1.4f;        // how far from a wall its contact shadow reaches across the floor
    private const float FloorContactStrength = 1.5f;
    private const float ContactMargin = 1.5f;       // the floor's contact overlay covers the maze plus this margin
    private const float WallContactHeight = 3f;     // how high up the walls their contact skin goes

    // Fire pits (see BasinMesh / CoalMesh / FireMesh), in metres from the pit's centre on the floor
    private const float BasinOuter = 0.82f;
    private const float BasinRim = 0.68f;
    private const float BasinHeight = 0.17f;
    private const float CoalRadius = 0.6f;
    private const float CoalEdge = 0.07f;           // the coal bed's height at its rim...
    private const float CoalTop = 0.13f;            // ...and in the middle, where the flames stand

    [MenuItem("Tools/Studio Splash/Build Area")]
    public static void Build()
    {
        GameObject areas = GameObject.Find("3DAreas");
        if (areas == null)
        {
            Debug.LogError("Studio splash: no 3DAreas object in the open scene");
            return;
        }

        Transform rootT = areas.transform.Find("StudioSplashArea");
        GameObject root = rootT != null ? rootT.gameObject : new GameObject("StudioSplashArea");
        if (rootT == null)
        {
            Undo.RegisterCreatedObjectUndo(root, "Build studio splash");
            root.transform.SetParent(areas.transform, false);
            root.transform.position = AreaPosition;
        }
        StudioSplash splash = root.GetComponent<StudioSplash>();
        if (splash == null)
            splash = root.AddComponent<StudioSplash>();

        if (!AssetDatabase.IsValidFolder(ContentFolder))
            AssetDatabase.CreateFolder("Assets/Resources/Content", "StudioSplash");

        Material stone = LitMaterial("SplashStone", new Color(0.78f, 0.72f, 0.62f), 0.12f,
            "Assets/Resources/Content/AltarStyles/Default/Stone_Albedo.png",
            "Assets/Resources/Content/AltarStyles/Default/Stone_Normal.png");
        Material floor = LitMaterial("SplashFloor", new Color(0.42f, 0.38f, 0.35f), 0.08f,
            "Assets/Stylized Terrain Textures/Textures/Dark_tile_1/Dark_tile_1_Albedo.png",
            "Assets/Stylized Terrain Textures/Textures/Dark_tile_1/Dark_tile_1_Normal.png");
        // Fire: the brazier's painted flame and coals, copied once into the splash's own materials (so they can be
        // tuned here without touching the temple braziers) and left alone after that
        Material coalMat = CopiedMaterial("SplashCoals", "Assets/Resources/VFX/Materials/BrazierCoals.mat",
            m => m.SetFloat("_Radius", CoalRadius));
        Material fireMat = CopiedMaterial("SplashFire", "Assets/Resources/VFX/Materials/PaintedFlame.mat", m =>
        {
            // Calmer than the brazier's: these tongues are taller, and big sway curls their tips into hooks
            m.SetFloat("_Sway", 0.22f);
            m.SetFloat("_Wobble", 0.4f);
        });
        Mesh basinMesh = BasinMesh();
        Mesh coalMesh = CoalMesh();
        Mesh fireMesh = FireMesh();
        Material threadMat = UnlitMaterial("SplashThread", new Color(1.7f, 1.2f, 0.45f));

        // ---- Rebuild the maze
        Transform old = root.transform.Find("Scene");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        GameObject scene = new GameObject("Scene");
        scene.transform.SetParent(root.transform, false);

        Transform maze = Child(scene.transform, "Maze");
        Box(maze, "Floor", new Vector3(Size / 2f, -0.05f, Size / 2f), new Vector3(60f, 0.1f, 60f), floor);
        // Every wall, wedges included, is one extruded outline: corners rounded in plan (outside corners a little,
        // inside corners where walls meet walls more), a concave sweep down into the floor and a rounded top edge,
        // so no join is a hard 90-degree crease. Contact shadows are baked into two multiply overlays: one on the
        // floor around the walls and one up the walls' feet, darker in the inside corners.
        Outline outline = new Outline(WallOutline());
        Renderer walls = MeshPart(maze, "Walls", WallMesh(outline), stone, Vector3.zero, Quaternion.identity);
        walls.shadowCastingMode = ShadowCastingMode.On;
        Material contactFloor = MultiplyMaterial("SplashContactFloor", FloorContactTexture(outline));
        Material contactWall = MultiplyMaterial("SplashContactWall", WallContactTexture());
        Renderer floorShade = MeshPart(maze, "FloorContact", FloorContactMesh(), contactFloor, Vector3.zero, Quaternion.identity);
        Renderer wallShade = MeshPart(maze, "WallContact", WallContactMesh(outline), contactWall, Vector3.zero, Quaternion.identity);
        foreach (Renderer r in new[] { floorShade, wallShade })
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ---- Fire pits at the cell centres, in the order the corridor reaches them (up, down, up)
        Transform flamesT = Child(scene.transform, "Flames");
        Vector2Int[] order =
        {
            new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2),
            new Vector2Int(1, 2), new Vector2Int(1, 1), new Vector2Int(1, 0),
            new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(2, 2),
        };
        SplashFlame[] flames = new SplashFlame[order.Length];
        for (int i = 0; i < order.Length; i++)
        {
            Vector3 centre = CellCentre(order[i]);
            Transform f = Child(flamesT, "Flame" + (i + 1));
            f.localPosition = centre;
            MeshPart(f, "Basin", basinMesh, stone, Vector3.zero, Quaternion.identity);
            Renderer coals = MeshPart(f, "Coals", coalMesh, coalMat, Vector3.zero, Quaternion.identity);
            coals.shadowCastingMode = ShadowCastingMode.Off;
            Renderer fire = MeshPart(f, "Fire", fireMesh, fireMat, new Vector3(0f, CoalTop, 0f), Quaternion.identity);
            fire.shadowCastingMode = ShadowCastingMode.Off;
            fire.receiveShadows = false;
            fire.enabled = false;

            GameObject lightGo = new GameObject("Light");
            lightGo.transform.SetParent(f, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6.5f;
            light.color = new Color(1f, 0.62f, 0.32f);
            light.intensity = 0f;
            light.shadows = LightShadows.None;

            SplashFlame flame = f.gameObject.AddComponent<SplashFlame>();
            SerializedObject so = new SerializedObject(flame);
            so.FindProperty("flameLight").objectReferenceValue = light;
            so.FindProperty("coals").objectReferenceValue = coals;
            so.FindProperty("fire").objectReferenceValue = fire;
            so.ApplyModifiedPropertiesWithoutUndo();
            flames[i] = flame;
        }

        // ---- The thread's route: in at the entrance, then through every cell centre
        Vector3[] path =
        {
            new Vector3(Cell * 0.5f, ThreadHeight, 0f),
            CellCentre(new Vector2Int(0, 2), ThreadHeight),
            CellCentre(new Vector2Int(1, 2), ThreadHeight),
            CellCentre(new Vector2Int(1, 0), ThreadHeight),
            CellCentre(new Vector2Int(2, 0), ThreadHeight),
            CellCentre(new Vector2Int(2, 2), ThreadHeight),
        };
        GameObject threadGo = new GameObject("Thread");
        threadGo.transform.SetParent(scene.transform, false);
        threadGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // ribbon lies flat on the floor
        LineRenderer line = threadGo.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.TransformZ;
        line.widthMultiplier = 0.14f;
        line.numCornerVertices = 3;
        line.numCapVertices = 3;
        line.sharedMaterial = threadMat;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 0;

        // ---- Overhead light: fades up as the camera rises, so the wall tops read as the logo's strokes
        GameObject overGo = new GameObject("OverheadLight");
        overGo.transform.SetParent(scene.transform, false);
        overGo.transform.localPosition = new Vector3(Size / 2f, 30f, Size / 2f);
        overGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Light over = overGo.AddComponent<Light>();
        over.type = LightType.Spot;
        over.spotAngle = 32f;
        over.innerSpotAngle = 18f;
        over.range = 60f;
        over.color = new Color(1f, 0.88f, 0.72f);
        over.intensity = 0f;
        over.shadows = LightShadows.Soft;

        scene.SetActive(false);

        // ---- Camera and canvas (kept across rebuilds)
        Camera cam = FindOrCreateCamera(root.transform);
        GameObject canvasGo = FindOrCreateCanvas(root.transform, out CanvasGroup cover, out CanvasGroup word);

        SerializedObject s = new SerializedObject(splash);
        s.FindProperty("splashCamera").objectReferenceValue = cam;
        s.FindProperty("sceneRoot").objectReferenceValue = scene;
        SerializedProperty flamesProp = s.FindProperty("flames");
        flamesProp.arraySize = flames.Length;
        for (int i = 0; i < flames.Length; i++)
            flamesProp.GetArrayElementAtIndex(i).objectReferenceValue = flames[i];
        s.FindProperty("thread").objectReferenceValue = line;
        SerializedProperty pathProp = s.FindProperty("threadPath");
        pathProp.arraySize = path.Length;
        for (int i = 0; i < path.Length; i++)
            pathProp.GetArrayElementAtIndex(i).vector3Value = path[i];
        s.FindProperty("overheadLight").objectReferenceValue = over;
        s.FindProperty("canvasRoot").objectReferenceValue = canvasGo;
        s.FindProperty("cover").objectReferenceValue = cover;
        s.FindProperty("wordmark").objectReferenceValue = word;
        // Sound: harp notes in D minor, one per pit in lighting order (up D F A, down G E C, up F A D), each the
        // nearest harp sample played up or down to the note; the fire catching under each; a soft gong as it settles.
        // Only filled in when empty, so clips picked in the inspector survive a rebuild.
        if (s.FindProperty("pitNotes").arraySize == 0)
        {
            const string harp = "Assets/Resources/Audio/Instruments/Strings/Harp/KSHarp_";
            string[] samples = { "D4", "F4", "A4", "F4", "F4", "D4", "F4", "A4", "C5" };
            float[] semitones = { 0f, 0f, 0f, 2f, -1f, -2f, 0f, 0f, 2f };
            SerializedProperty notes = s.FindProperty("pitNotes");
            SerializedProperty pitches = s.FindProperty("pitNotePitch");
            notes.arraySize = samples.Length;
            pitches.arraySize = samples.Length;
            for (int i = 0; i < samples.Length; i++)
            {
                notes.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<AudioClip>(harp + samples[i] + "_mf.wav");
                pitches.GetArrayElementAtIndex(i).floatValue = Mathf.Pow(2f, semitones[i] / 12f);
            }
            s.FindProperty("igniteClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/SFX/Cues/Flame.wav");
            s.FindProperty("settleClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Resources/Audio/Instruments/VSCO 1 Percussion/varMetal/Gong/gong_hit_pp.wav");
        }
        s.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Studio splash: built under 3DAreas/StudioSplashArea");
    }

    private static Vector3 CellCentre(Vector2Int cell, float y = 0f)
    {
        return new Vector3((cell.x + 0.5f) * Cell, y, (cell.y + 0.5f) * Cell);
    }

    private static Camera FindOrCreateCamera(Transform root)
    {
        Transform existing = root.Find("SplashCamera");
        if (existing != null)
            return existing.GetComponent<Camera>();

        GameObject go = new GameObject("SplashCamera");
        go.transform.SetParent(root, false);
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.depth = 50f;
        cam.enabled = false;
        UniversalAdditionalCameraData data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderType = CameraRenderType.Base;
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    private static GameObject FindOrCreateCanvas(Transform root, out CanvasGroup cover, out CanvasGroup word)
    {
        Transform existing = root.Find("SplashCanvas");
        if (existing != null)
        {
            cover = existing.Find("Cover").GetComponent<CanvasGroup>();
            word = existing.Find("Wordmark").GetComponent<CanvasGroup>();
            return existing.gameObject;
        }

        GameObject go = new GameObject("SplashCanvas", typeof(RectTransform));
        go.transform.SetParent(root, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // above the game's canvases (the Compendium is 90); InputGuard's blocker is higher
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        GameObject wordGo = new GameObject("Wordmark", typeof(RectTransform));
        wordGo.transform.SetParent(go.transform, false);
        RectTransform wr = wordGo.GetComponent<RectTransform>();
        wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.5f);
        wr.sizeDelta = new Vector2(1200f, 160f);
        wr.anchoredPosition = new Vector2(0f, -360f);
        TextMeshProUGUI text = wordGo.AddComponent<TextMeshProUGUI>();
        text.text = "Ninefold";
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Cinzel/Cinzel SDF.asset");
        text.fontSize = 72f;
        text.characterSpacing = 18f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.91f, 0.863f, 0.761f); // Bone #E8DCC2
        text.raycastTarget = false;
        word = wordGo.AddComponent<CanvasGroup>();
        word.alpha = 0f;

        GameObject coverGo = new GameObject("Cover", typeof(RectTransform));
        coverGo.transform.SetParent(go.transform, false);
        RectTransform cr = coverGo.GetComponent<RectTransform>();
        cr.anchorMin = Vector2.zero;
        cr.anchorMax = Vector2.one;
        cr.offsetMin = cr.offsetMax = Vector2.zero;
        Image image = coverGo.AddComponent<Image>();
        image.color = Color.black;
        cover = coverGo.AddComponent<CanvasGroup>();
        cover.alpha = 1f;

        go.SetActive(false);
        return go;
    }

    private static Transform Child(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    /// <summary>A box whose UVs are its position in maze space divided by <see cref="TextureTile"/>, so stone tiles
    /// at the same size on every wall and lines up across neighbours instead of stretching per face.</summary>
    private static void Box(Transform parent, string name, Vector3 centre, Vector3 size, Material mat)
    {
        Vector3 hs = size / 2f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (Vector3 n in normals)
        {
            // Two axes spanning the face.
            Vector3 a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : (Mathf.Abs(n.x) > 0.5f ? Vector3.forward : Vector3.right);
            Vector3 b = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 c = Vector3.Scale(n, hs);
            Vector3 ea = Vector3.Scale(a, hs), eb = Vector3.Scale(b, hs);
            Vector3[] q = { c - ea - eb, c - ea + eb, c + ea + eb, c + ea - eb };
            int start = verts.Count;
            foreach (Vector3 v in q)
            {
                verts.Add(v);
                Vector3 m = v + centre; // maze space
                uvs.Add(new Vector2(Vector3.Dot(m, a), Vector3.Dot(m, b)) / TextureTile);
            }
            AddQuad(tris, verts, start, n);
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    /// <summary>Two triangles over verts[start..start+3] (a loop), wound to face <paramref name="normal"/>.</summary>
    private static void AddQuad(System.Collections.Generic.List<int> tris, System.Collections.Generic.List<Vector3> verts,
        int start, Vector3 normal)
    {
        Vector3 cross = Vector3.Cross(verts[start + 1] - verts[start], verts[start + 2] - verts[start]);
        if (Vector3.Dot(cross, normal) >= 0f)
            tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        else
            tris.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
    }

    private static Renderer Primitive(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        return r;
    }

    private static Renderer MeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return r;
    }

    private static Material LitMaterial(string name, Color color, float smoothness, string albedo = null, string normal = null)
    {
        Material m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        if (albedo != null)
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
        if (normal != null)
        {
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            m.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material UnlitMaterial(string name, Color color)
    {
        Material m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material LoadOrCreate(string name, string shader)
    {
        string path = ContentFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Fire pits

    /// <summary>A low round stone basin: a soft foot on the floor, a rounded rim, its inside dropping under the coals.
    /// Lathed from a profile of (radius, height).</summary>
    private static Mesh BasinMesh()
    {
        Vector2[] profile =
        {
            new Vector2(BasinOuter + 0.06f, -0.02f), new Vector2(BasinOuter, 0.03f), new Vector2(BasinOuter - 0.04f, 0.1f),
            new Vector2(BasinRim + 0.05f, BasinHeight - 0.01f), new Vector2(BasinRim, BasinHeight),
            new Vector2(BasinRim - 0.05f, BasinHeight - 0.02f), new Vector2(CoalRadius - 0.01f, CoalEdge + 0.02f),
            new Vector2(CoalRadius - 0.04f, 0.02f),
        };
        const int segments = 48;
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        for (int s = 0; s <= segments; s++)
        {
            float a = s * Mathf.PI * 2f / segments;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            foreach (Vector2 p in profile)
            {
                Vector3 v = dir * p.x + Vector3.up * p.y;
                verts.Add(v);
                uvs.Add(new Vector2(a * p.x, p.y + p.x) / 0.6f);
            }
        }
        int rows = profile.Length;
        for (int s = 0; s < segments; s++)
        for (int r = 0; r + 1 < rows; r++)
        {
            int a0 = s * rows + r, a1 = a0 + 1, b0 = a0 + rows, b1 = b0 + 1;
            // Faces outward/up: the lathe runs counter-clockwise seen from above
            tris.AddRange(new[] { a0, a1, b1, a0, b1, b0 });
        }
        Mesh mesh = SavedMesh("SplashBasin");
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        FixFacing(mesh, Vector3.up);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A low lumpy dome of coals filling the basin (the BrazierCoals shader reads its object-space x/z).</summary>
    private static Mesh CoalMesh()
    {
        const int rings = 10, segments = 40;
        var verts = new System.Collections.Generic.List<Vector3> { new Vector3(0f, CoalTop, 0f) };
        var tris = new System.Collections.Generic.List<int>();
        for (int ring = 1; ring <= rings; ring++)
        {
            float r = CoalRadius * ring / rings;
            float k = r / CoalRadius;
            for (int s = 0; s < segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                float lump = ring < rings ? (Mathf.PerlinNoise(Mathf.Cos(a) * r * 9f + 3.1f, Mathf.Sin(a) * r * 9f + 7.7f) - 0.5f) * 0.04f : 0f;
                verts.Add(new Vector3(Mathf.Cos(a) * r, CoalEdge + (CoalTop - CoalEdge) * (1f - k * k) + lump, Mathf.Sin(a) * r));
            }
        }
        for (int s = 0; s < segments; s++)
            tris.AddRange(new[] { 0, 1 + (s + 1) % segments, 1 + s });
        for (int ring = 1; ring < rings; ring++)
        {
            int inner = 1 + (ring - 1) * segments, outer = 1 + ring * segments;
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                tris.AddRange(new[] { inner + s, inner + next, outer + next, inner + s, outer + next, outer + s });
            }
        }
        Mesh mesh = SavedMesh("SplashCoals");
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        FixFacing(mesh, Vector3.up);
        mesh.RecalculateBounds();
        return mesh;
    }

    // Flame tongues: x, z on the coals, height, width (metres), heat. Back to front, as the brazier's
    private static readonly float[,] Tongues =
    {
        { -0.05f,  0.16f, 0.76f, 0.66f, 0.85f },
        {  0.20f,  0.08f, 0.54f, 0.54f, 0.75f },
        { -0.21f,  0.06f, 0.58f, 0.54f, 0.75f },
        {  0.00f,  0.00f, 1.00f, 0.76f, 1.0f },
        {  0.14f, -0.08f, 0.64f, 0.56f, 0.85f },
        { -0.13f, -0.09f, 0.60f, 0.56f, 0.85f },
        {  0.03f, -0.18f, 0.42f, 0.50f, 0.7f },
    };

    /// <summary>Flame tongues for Pharmakos/PaintedFlame: each a quad stored at its pivot (the shader turns it to face
    /// the camera); uv1 is the corner offset, colour r a seed and g its heat. Pivots are relative to the coals' top.</summary>
    private static Mesh FireMesh()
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
            Vector3 pivot = new Vector3(x, -0.06f - (x * x + z * z) * 0.3f, z); // sunk into the coals
            Color data = new Color((i * 0.618f) % 1f, heat, 0f, 1f);
            for (int c = 0; c < 4; c++)
            {
                int v = i * 4 + c;
                float u = c % 2, up = c / 2;
                vertices[v] = pivot;
                uvs[v] = new Vector2(u, up);
                corners[v] = new Vector2((u - 0.5f) * width, up * height);
                colors[v] = data;
            }
            int t = i * 6, b = i * 4;
            triangles[t] = b; triangles[t + 1] = b + 2; triangles[t + 2] = b + 1;
            triangles[t + 3] = b + 1; triangles[t + 4] = b + 2; triangles[t + 5] = b + 3;
        }
        Mesh mesh = SavedMesh("SplashFire");
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.uv2 = corners;
        mesh.colors = colors;
        mesh.triangles = triangles;
        // The quads turn to face the camera in the shader, so the bounds must hold them whichever way they turn
        mesh.bounds = new Bounds(new Vector3(0f, 0.7f, 0f), new Vector3(3f, 3f, 3f));
        return mesh;
    }

    /// <summary>Flips every triangle whose normal points away from <paramref name="up"/> on average with its
    /// vertices' (cheap insurance for the lathed and domed meshes), then recomputes normals.</summary>
    private static void FixFacing(Mesh mesh, Vector3 up)
    {
        Vector3[] v = mesh.vertices;
        int[] t = mesh.triangles;
        int flipped = 0;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            Vector3 centre = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
            Vector3 outward = new Vector3(centre.x, 0f, centre.z).normalized * 0.3f + up;
            if (Vector3.Dot(face, outward) < 0f)
            {
                (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                flipped++;
            }
        }
        if (flipped > 0)
        {
            mesh.triangles = t;
            mesh.RecalculateNormals();
        }
    }

    /// <summary>A copy of <paramref name="source"/> in the splash's content folder, made the first time only, so later
    /// builds keep whatever was tuned on it in the inspector.</summary>
    private static Material CopiedMaterial(string name, string source, System.Action<Material> firstSetup)
    {
        string path = ContentFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(AssetDatabase.LoadAssetAtPath<Material>(source));
        firstSetup?.Invoke(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Walls: one outline, extruded with soft edges

    /// <summary>The footprint of every wall as one polygon in maze space (x, z): the outer square with the entrance
    /// gap, and the two wedges grown out of the south and north walls. Wound counter-clockwise (solid on the left).</summary>
    private static Vector2[] WallOutline()
    {
        float t = OuterThickness, s = Size;
        return new[]
        {
            new Vector2(EntranceFrom, -t), new Vector2(EntranceFrom, 0f), new Vector2(0f, 0f), new Vector2(0f, s),
            new Vector2(Cell * 2f - WedgeBase, s), new Vector2(Cell * 2f, s - WedgeLength), new Vector2(Cell * 2f, s),
            new Vector2(s, s), new Vector2(s, 0f), new Vector2(Cell + WedgeBase, 0f), new Vector2(Cell, WedgeLength),
            new Vector2(Cell, 0f), new Vector2(EntranceTo, 0f), new Vector2(EntranceTo, -t),
            new Vector2(s + t, -t), new Vector2(s + t, s + t), new Vector2(-t, s + t), new Vector2(-t, -t),
        };
    }

    /// <summary>
    /// The wall outline with its corners rounded, offset in or out by any distance. Each corner keeps a fixed arc
    /// centre, so offsetting only grows or shrinks its radius: outside corners get rounder as the outline grows (the
    /// floor sweep wraps round them) and inside corners rounder as it shrinks. A radius that would go below zero stays
    /// a sharp mitred corner. Every offset ring has the same number of points in the same order, so rings stitch
    /// straight into strips.
    /// </summary>
    private sealed class Outline
    {
        public readonly Vector2[] P;
        readonly Vector2[] n1, n2, miter;
        readonly float[] sign, radius;
        readonly int[] subdiv;

        public Outline(Vector2[] points)
        {
            float area = 0f;
            for (int i = 0; i < points.Length; i++)
                area += Cross(points[i], points[(i + 1) % points.Length]);
            P = area >= 0f ? points : points.Reverse().ToArray();

            int n = P.Length;
            n1 = new Vector2[n]; n2 = new Vector2[n]; miter = new Vector2[n];
            sign = new float[n]; radius = new float[n]; subdiv = new int[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = P[(i + n - 1) % n], v = P[i], next = P[(i + 1) % n];
                Vector2 e1 = v - prev, e2 = next - v;
                n1[i] = new Vector2(e1.y, -e1.x).normalized;
                n2[i] = new Vector2(e2.y, -e2.x).normalized;
                float dot = Vector2.Dot(n1[i], n2[i]);
                miter[i] = (n1[i] + n2[i]) / (1f + dot);
                bool convex = Cross(e1, e2) > 0f;
                sign[i] = convex ? 1f : -1f;
                float tanHalf = Mathf.Tan(Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)) * 0.5f);
                float maxTangent = Mathf.Min(0.5f, 0.45f * Mathf.Min(e1.magnitude, e2.magnitude));
                float wanted = convex ? OuterCornerRadius : InnerCornerRadius;
                radius[i] = tanHalf < 1e-4f ? 0f : Mathf.Min(wanted, maxTangent / tanHalf);
            }
            // Long straight runs get extra columns, so the contact shading up the walls has points to vary along
            for (int i = 0; i < n; i++)
            {
                float length = Vector2.Distance(ArcPoint(i, 0f, 1f), ArcPoint((i + 1) % n, 0f, 0f));
                subdiv[i] = Mathf.Max(0, Mathf.CeilToInt(length / EdgeStep) - 1);
            }
        }

        Vector2 ArcPoint(int i, float offset, float along, out Vector2 normal)
        {
            float rho = Mathf.Max(0f, radius[i] + sign[i] * offset);
            Vector2 centre = P[i] + (offset - sign[i] * rho) * miter[i];
            normal = Rotate(n1[i], n2[i], along);
            return centre + sign[i] * rho * normal;
        }

        Vector2 ArcPoint(int i, float offset, float along) => ArcPoint(i, offset, along, out _);

        /// <summary>The outline offset outward by <paramref name="offset"/> (negative = inward), with outward normals.
        /// <paramref name="straightRuns"/> adds the extra columns along straight edges.</summary>
        public void Ring(float offset, bool straightRuns, System.Collections.Generic.List<Vector2> points,
            System.Collections.Generic.List<Vector2> normals)
        {
            points.Clear();
            normals.Clear();
            int n = P.Length;
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j <= CornerSteps; j++)
                {
                    points.Add(ArcPoint(i, offset, j / (float)CornerSteps, out Vector2 normal));
                    normals.Add(normal);
                }
                if (!straightRuns)
                    continue;
                Vector2 from = points[points.Count - 1];
                Vector2 to = ArcPoint((i + 1) % n, offset, 0f);
                for (int k = 1; k <= subdiv[i]; k++)
                {
                    points.Add(Vector2.Lerp(from, to, k / (subdiv[i] + 1f)));
                    normals.Add(n2[i]);
                }
            }
        }

        public bool Contains(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = P.Length - 1; i < P.Length; j = i++)
            {
                if ((P[i].y > p.y) != (P[j].y > p.y)
                    && p.x < (P[j].x - P[i].x) * (p.y - P[i].y) / (P[j].y - P[i].y) + P[i].x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>How hemmed in a point on the floor is by walls close to it: rays cast all round, each counting
        /// (1 - hit distance / reach)^2. About 0.5 against a straight wall, 0.75 in an inside corner, 0 in the open.</summary>
        public float Occlusion(Vector2 p)
        {
            const int rays = 40;
            float total = 0f;
            for (int r = 0; r < rays; r++)
            {
                float a = (r + 0.5f) * Mathf.PI * 2f / rays;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float hit = ContactReach;
                for (int i = 0; i < P.Length; i++)
                {
                    Vector2 s0 = P[i], e = P[(i + 1) % P.Length] - s0;
                    float denom = Cross(d, e);
                    if (Mathf.Abs(denom) < 1e-7f)
                        continue;
                    Vector2 w = s0 - p;
                    float tRay = Cross(w, e) / denom;
                    float tSeg = Cross(w, d) / denom;
                    if (tRay >= 0f && tSeg >= 0f && tSeg <= 1f && tRay < hit)
                        hit = tRay;
                }
                float k = 1f - hit / ContactReach;
                total += k * k;
            }
            return total / rays;
        }
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    /// <summary>Unit vector <paramref name="a"/> turned toward unit vector <paramref name="b"/> by the fraction t.</summary>
    private static Vector2 Rotate(Vector2 a, Vector2 b, float t)
    {
        float angle = Mathf.Atan2(Cross(a, b), Vector2.Dot(a, b)) * t;
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        return new Vector2(a.x * c - a.y * s, a.x * s + a.y * c);
    }

    /// <summary>The wall's cross-section from the floor up: offset from the wall face (out = +), height, and the
    /// surface normal as (outward, up).</summary>
    private static System.Collections.Generic.List<Vector4> WallProfile()
    {
        var profile = new System.Collections.Generic.List<Vector4>();
        // Concave sweep into the floor: a quarter circle, started a little under the floor so the two cross cleanly
        for (int i = 0; i <= 6; i++)
        {
            float a = i / 6f * Mathf.PI * 0.5f;
            profile.Add(new Vector4(CoveRadius * (1f - Mathf.Sin(a)), CoveRadius * (1f - Mathf.Cos(a)) - CoveSink,
                Mathf.Sin(a), Mathf.Cos(a)));
        }
        // Rounded top edge, its last ring the outline of the top face
        for (int i = 0; i <= 4; i++)
        {
            float a = i / 4f * Mathf.PI * 0.5f;
            profile.Add(new Vector4(-TopRound + TopRound * Mathf.Cos(a), WallHeight - TopRound + TopRound * Mathf.Sin(a),
                Mathf.Cos(a), Mathf.Sin(a)));
        }
        return profile;
    }

    private static Mesh WallMesh(Outline outline)
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        var ring = new System.Collections.Generic.List<Vector2>();
        var ringNormals = new System.Collections.Generic.List<Vector2>();

        // Sides: strips between consecutive profile rings. u runs along the wall face (metres), v up it.
        var profile = WallProfile();
        outline.Ring(0f, true, ring, ringNormals);
        float[] along = RunningLength(ring);
        int columns = ring.Count + 1; // the first column repeated at the end, for the texture seam
        for (int r = 0; r < profile.Count; r++)
        {
            Vector4 p = profile[r];
            outline.Ring(p.x, true, ring, ringNormals);
            for (int c = 0; c < columns; c++)
            {
                int k = c % ring.Count;
                verts.Add(new Vector3(ring[k].x, p.y, ring[k].y));
                norms.Add((new Vector3(ringNormals[k].x, 0f, ringNormals[k].y) * p.z + Vector3.up * p.w).normalized);
                uvs.Add(new Vector2(along[c], p.y) / TextureTile);
            }
        }
        for (int r = 0; r + 1 < profile.Count; r++)
            Strip(tris, verts, norms, r * columns, (r + 1) * columns, columns);

        // Top face: the last ring without its extra straight-run columns, tidied and ear-clipped
        Vector4 top = profile[profile.Count - 1];
        outline.Ring(top.x, false, ring, ringNormals);
        var cap = Simplify(ring);
        int start = verts.Count;
        foreach (Vector2 q in cap)
        {
            verts.Add(new Vector3(q.x, top.y, q.y));
            norms.Add(Vector3.up);
            uvs.Add(q / TextureTile);
        }
        foreach (int[] tri in EarClip(cap))
            Tri(tris, verts, start + tri[0], start + tri[1], start + tri[2], Vector3.up);

        Mesh mesh = SavedMesh("MazeWalls");
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A thin skin over the walls' feet (the floor sweep and the bottom few metres), a hair off the
    /// surface, sampling a lookup of contact shadow: v is height, u how far into an inside corner the column is.</summary>
    private static Mesh WallContactMesh(Outline outline)
    {
        const float lift = 0.008f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        var ring = new System.Collections.Generic.List<Vector2>();
        var ringNormals = new System.Collections.Generic.List<Vector2>();

        var profile = WallProfile().Take(7).ToList();
        foreach (float y in new[] { 0.6f, 1.2f, 2f, WallContactHeight })
            profile.Add(new Vector4(0f, y, 1f, 0f));

        outline.Ring(0f, true, ring, ringNormals);
        var corner = new float[ring.Count];
        for (int k = 0; k < ring.Count; k++)
        {
            float occlusion = outline.Occlusion(ring[k] + ringNormals[k] * 0.03f);
            corner[k] = Mathf.Clamp01((occlusion - 0.5f) / 0.25f);
        }
        int columns = ring.Count;
        for (int r = 0; r < profile.Count; r++)
        {
            Vector4 p = profile[r];
            outline.Ring(p.x + lift * p.z, true, ring, ringNormals);
            for (int k = 0; k < columns; k++)
            {
                Vector3 n = (new Vector3(ringNormals[k].x, 0f, ringNormals[k].y) * p.z + Vector3.up * p.w).normalized;
                verts.Add(new Vector3(ring[k].x, p.y + lift * p.w, ring[k].y));
                norms.Add(n);
                uvs.Add(new Vector2(corner[k], Mathf.Max(0f, p.y) / WallContactHeight));
            }
        }
        for (int r = 0; r + 1 < profile.Count; r++)
            Strip(tris, verts, norms, r * columns, (r + 1) * columns, columns, wrap: true);

        Mesh mesh = SavedMesh("MazeWallContact");
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh FloorContactMesh()
    {
        float lo = -ContactMargin, hi = Size + ContactMargin, y = 0.01f;
        Mesh mesh = SavedMesh("MazeFloorContact");
        mesh.SetVertices(new[] { new Vector3(lo, y, lo), new Vector3(lo, y, hi), new Vector3(hi, y, hi), new Vector3(hi, y, lo) });
        mesh.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Contact shadow on the floor around the walls, baked from <see cref="Outline.Occlusion"/>: white in
    /// the open, darker against a wall, darkest in inside corners. Stored linear (the overlay multiplies by it).</summary>
    private static Texture2D FloorContactTexture(Outline outline)
    {
        const int res = 384;
        float lo = -ContactMargin, span = Size + 2f * ContactMargin;
        var pixels = new Color[res * res];
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            Vector2 p = new Vector2(lo + (x + 0.5f) / res * span, lo + (y + 0.5f) / res * span);
            float value = outline.Contains(p) ? 1f : Mathf.Clamp(1f - FloorContactStrength * outline.Occlusion(p), 0.08f, 1f);
            pixels[y * res + x] = new Color(value, value, value, 1f);
        }
        return SavedTexture("SplashContactFloor", res, res, pixels);
    }

    /// <summary>Lookup for the walls' contact skin: v = height up the wall (0 at the floor, 1 at
    /// <see cref="WallContactHeight"/>), u = how far into an inside corner. A band of shadow along the foot of every
    /// wall, and a taller, softer one up inside corners.</summary>
    private static Texture2D WallContactTexture()
    {
        const int res = 64;
        var pixels = new Color[res * res];
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            float u = x / (res - 1f), v = y / (res - 1f);
            float height = v * WallContactHeight;
            float foot = Mathf.Pow(Mathf.Clamp01(1f - height / 1.3f), 2f) * 0.65f;
            float corner = u * Mathf.Pow(1f - v, 1.2f) * 0.55f;
            float value = Mathf.Clamp(1f - foot - corner, 0.15f, 1f);
            pixels[y * res + x] = new Color(value, value, value, 1f);
        }
        return SavedTexture("SplashContactWall", res, res, pixels);
    }

    private static float[] RunningLength(System.Collections.Generic.List<Vector2> ring)
    {
        var along = new float[ring.Count + 1];
        for (int k = 1; k <= ring.Count; k++)
            along[k] = along[k - 1] + Vector2.Distance(ring[k - 1], ring[k % ring.Count]);
        return along;
    }

    /// <summary>Quads between two rows of <paramref name="columns"/> vertices, each triangle wound to face the
    /// way its vertex normals point (collapsed corners make some triangles empty; they're harmless).</summary>
    private static void Strip(System.Collections.Generic.List<int> tris, System.Collections.Generic.List<Vector3> verts,
        System.Collections.Generic.List<Vector3> norms, int rowA, int rowB, int columns, bool wrap = false)
    {
        int count = wrap ? columns : columns - 1;
        for (int c = 0; c < count; c++)
        {
            int c1 = (c + 1) % columns;
            int a0 = rowA + c, a1 = rowA + c1, b0 = rowB + c, b1 = rowB + c1;
            Vector3 facing = norms[a0] + norms[a1] + norms[b0] + norms[b1];
            Tri(tris, verts, a0, a1, b1, facing);
            Tri(tris, verts, a0, b1, b0, facing);
        }
    }

    private static void Tri(System.Collections.Generic.List<int> tris, System.Collections.Generic.List<Vector3> verts,
        int a, int b, int c, Vector3 facing)
    {
        Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
        if (Vector3.Dot(n, facing) >= 0f)
            tris.AddRange(new[] { a, b, c });
        else
            tris.AddRange(new[] { a, c, b });
    }

    /// <summary>Drops repeated points (collapsed corners) and points on a straight line, for the top face.</summary>
    private static System.Collections.Generic.List<Vector2> Simplify(System.Collections.Generic.List<Vector2> ring)
    {
        var points = new System.Collections.Generic.List<Vector2>();
        foreach (Vector2 p in ring)
            if (points.Count == 0 || (p - points[points.Count - 1]).sqrMagnitude > 1e-8f)
                points.Add(p);
        if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude <= 1e-8f)
            points.RemoveAt(points.Count - 1);
        bool removed = true;
        while (removed && points.Count > 3)
        {
            removed = false;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[(i + points.Count - 1) % points.Count], b = points[i], c = points[(i + 1) % points.Count];
                if (Mathf.Abs(Cross(b - a, c - b)) < 1e-6f && Vector2.Dot(b - a, c - b) > 0f)
                {
                    points.RemoveAt(i);
                    removed = true;
                    break;
                }
            }
        }
        return points;
    }

    /// <summary>Ear-clipping triangulation of a simple counter-clockwise polygon.</summary>
    private static System.Collections.Generic.List<int[]> EarClip(System.Collections.Generic.List<Vector2> poly)
    {
        var index = Enumerable.Range(0, poly.Count).ToList();
        var result = new System.Collections.Generic.List<int[]>();
        int guard = poly.Count * poly.Count;
        while (index.Count > 3 && guard-- > 0)
        {
            bool clipped = false;
            for (int i = 0; i < index.Count && !clipped; i++)
            {
                int a = index[(i + index.Count - 1) % index.Count], b = index[i], c = index[(i + 1) % index.Count];
                Vector2 pa = poly[a], pb = poly[b], pc = poly[c];
                if (Cross(pb - pa, pc - pb) <= 1e-9f)
                    continue;
                bool blocked = false;
                foreach (int m in index)
                {
                    if (m == a || m == b || m == c)
                        continue;
                    Vector2 q = poly[m];
                    if (Cross(pb - pa, q - pa) >= 0f && Cross(pc - pb, q - pb) >= 0f && Cross(pa - pc, q - pc) >= 0f)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked)
                    continue;
                result.Add(new[] { a, b, c });
                index.RemoveAt(i);
                clipped = true;
            }
            if (!clipped)
            {
                Debug.LogWarning("Studio splash: the wall top didn't triangulate cleanly");
                break;
            }
        }
        if (index.Count == 3)
            result.Add(index.ToArray());
        return result;
    }

    /// <summary>A mesh asset in the content folder, emptied for refilling (created the first time), so the scene
    /// references an asset rather than carrying the mesh itself.</summary>
    private static Mesh SavedMesh(string name)
    {
        string path = ContentFolder + "/" + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Texture2D SavedTexture(string name, int width, int height, Color[] pixels)
    {
        string path = ContentFolder + "/" + name + ".png";
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        tex.SetPixels(pixels);
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>URP Unlit in Multiply blend: draws as a darkening overlay (white = no change).</summary>
    private static Material MultiplyMaterial(string name, Texture2D texture)
    {
        Material m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", texture);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 3f);
        BaseShaderGUI.SetupMaterialBlendMode(m);
        EditorUtility.SetDirty(m);
        return m;
    }
}
