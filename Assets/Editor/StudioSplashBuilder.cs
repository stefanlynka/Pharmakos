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
        Material pit = LitMaterial("SplashPit", new Color(0.03f, 0.025f, 0.022f), 0.05f);
        Material coreMat = LitMaterial("SplashFlameCore", new Color(0.12f, 0.06f, 0.03f), 0.3f);
        coreMat.EnableKeyword("_EMISSION");
        coreMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        coreMat.SetColor("_EmissionColor", Color.black);
        Material threadMat = UnlitMaterial("SplashThread", new Color(1.7f, 1.2f, 0.45f));
        Mesh wedge = WedgeMesh();

        // ---- Rebuild the maze
        Transform old = root.transform.Find("Scene");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        GameObject scene = new GameObject("Scene");
        scene.transform.SetParent(root.transform, false);

        Transform maze = Child(scene.transform, "Maze");
        Box(maze, "Floor", new Vector3(Size / 2f, -0.05f, Size / 2f), new Vector3(60f, 0.1f, 60f), floor);
        float t = OuterThickness, h = WallHeight;
        Box(maze, "WallWest", new Vector3(-t / 2f, h / 2f, Size / 2f), new Vector3(t, h, Size + 2f * t), stone);
        Box(maze, "WallEast", new Vector3(Size + t / 2f, h / 2f, Size / 2f), new Vector3(t, h, Size + 2f * t), stone);
        Box(maze, "WallNorth", new Vector3(Size / 2f, h / 2f, Size + t / 2f), new Vector3(Size, h, t), stone);
        Box(maze, "WallSouthWest", new Vector3(EntranceFrom / 2f, h / 2f, -t / 2f), new Vector3(EntranceFrom, h, t), stone);
        Box(maze, "WallSouthEast", new Vector3((EntranceTo + Size) / 2f, h / 2f, -t / 2f),
            new Vector3(Size - EntranceTo, h, t), stone);
        MeshPart(maze, "WedgeSouth", wedge, stone, new Vector3(Cell, 0f, 0f), Quaternion.identity);
        MeshPart(maze, "WedgeNorth", wedge, stone, new Vector3(Cell * 2f, 0f, Size), Quaternion.Euler(0f, 180f, 0f));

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
            Primitive(f, "Pit", PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(1.3f, 0.03f, 1.3f), pit);
            Renderer core = Primitive(f, "Core", PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.9f, 0.22f, 0.9f), coreMat);
            core.shadowCastingMode = ShadowCastingMode.Off;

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
            so.FindProperty("core").objectReferenceValue = core;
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

    private static void MeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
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

    /// <summary>A triangular prism: foot (0,0)-(WedgeBase,0) on the outer wall, tip at (0, WedgeLength), flat-shaded.</summary>
    private static Mesh WedgeMesh()
    {
        string path = ContentFolder + "/WedgeWall.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create = mesh == null;
        if (create)
            mesh = new Mesh { name = "WedgeWall" };
        mesh.Clear();

        float w = WedgeBase, l = WedgeLength, h = WallHeight;
        Vector3 b0 = new Vector3(0f, 0f, 0f), b1 = new Vector3(0f, 0f, l), b2 = new Vector3(w, 0f, 0f);
        Vector3 t0 = new Vector3(0f, h, 0f), t1 = new Vector3(0f, h, l), t2 = new Vector3(w, h, 0f);
        Vector3 longNormal = new Vector3(l, 0f, w).normalized;
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();

        // Top (a triangle): planar UVs from x/z.
        verts.AddRange(new[] { t0, t1, t2 });
        foreach (Vector3 v in new[] { t0, t1, t2 })
            uvs.Add(new Vector2(v.x, v.z) / TextureTile);
        Vector3 topCross = Vector3.Cross(t1 - t0, t2 - t0);
        tris.AddRange(topCross.y >= 0f ? new[] { 0, 1, 2 } : new[] { 0, 2, 1 });

        // Sides: horizontal distance along the face, height up.
        void Side(Vector3 p0, Vector3 p1, Vector3 n)
        {
            int start = verts.Count;
            float len = Vector3.Distance(p0, p1);
            verts.AddRange(new[] { p0, p0 + Vector3.up * h, p1 + Vector3.up * h, p1 });
            uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(0f, h), new Vector2(len, h), new Vector2(len, 0f) }
                .Select(u => u / TextureTile));
            AddQuad(tris, verts, start, n);
        }
        Side(b0, b1, Vector3.left);
        Side(b0, b2, Vector3.back);
        Side(b2, b1, longNormal);

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        if (create)
            AssetDatabase.CreateAsset(mesh, path);
        else
            EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return mesh;
    }
}
