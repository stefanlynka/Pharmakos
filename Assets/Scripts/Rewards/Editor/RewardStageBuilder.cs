using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the shared reward stage (Docs/StyleGuide.md, "The five layers": Stage) into the card, ritual, trinket and
/// starter-bundle areas: a dark basalt floor stretched over each camera's view (texture from
/// Tools/RewardStage/reward_floor.py), a warm pool of light on the choices and two braziers at the frame's edges.
/// The old marble altar, pottery carpets, floor and lights are kept inactive; Use Old / Use New swap them.
/// Rebuilding only refits the floor and its material: lights and braziers already in the scene keep their edits.
/// </summary>
public static class RewardStageBuilder
{
    const string Folder = "Assets/Materials/Stages/RewardFloor";
    const string MaterialPath = Folder + "/RewardFloor.mat";
    const string StageName = "RewardStage";

    static readonly string[] Areas = { "CardRewardArea", "RitualRewardArea", "StarterBundleArea", "TrinketRewardArea", "TempleArea", "ShopArea" };
    // the market's banded mat (Carpet2) sits on a carved frame (Loom) that would show without it
    static readonly string[] OldParts = { "Altar", "Carpets", "CarpetHolder (1)", "BackgroundFloor", "Lights", "Carpet2", "Loom" };

    // areas with no altar to measure: stage height (the old mat's top) and scale
    static readonly Dictionary<string, Vector2> Fixed = new Dictionary<string, Vector2>
    {
        { "ShopArea", new Vector2(1.78f, 0.039f) },
    };

    // the altar these areas were built around is 147 units across in the big areas; the trinket area is a 1/25.6 copy
    const float ReferenceAltarWidth = 146.9f;

    [MenuItem("Tools/Reward Stage/Build Reward Stage")]
    public static void Build()
    {
        var mat = BuildMaterial();
        foreach (var name in Areas)
        {
            var area = FindArea(name);
            if (area == null)
                continue;
            BuildArea(area, mat);
        }
        UseNew();
    }

    [MenuItem("Tools/Reward Stage/Use New Reward Stage")]
    public static void UseNew() => Use(true);

    [MenuItem("Tools/Reward Stage/Use Old Reward Altars")]
    public static void UseOld() => Use(false);

    static void Use(bool stage)
    {
        foreach (var name in Areas)
        {
            var area = FindArea(name);
            if (area == null)
                continue;
            var s = area.Find(StageName);
            if (s != null)
                s.gameObject.SetActive(stage);
            foreach (var part in OldParts)
            {
                var p = area.Find(part);
                if (p != null)
                    p.gameObject.SetActive(!stage);
            }
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static Transform FindArea(string name)
    {
        var go = GameObject.Find("3DAreas/" + name);
        if (go == null)
            Debug.LogWarning("RewardStageBuilder: no 3DAreas/" + name);
        return go != null ? go.transform : null;
    }

    // ------------------------------------------------------------------ area ---
    static void BuildArea(Transform area, Material mat)
    {
        var stage = area.Find(StageName);
        if (stage == null)
        {
            var altar = area.Find("Altar");
            float height, unit;
            if (Fixed.TryGetValue(area.name, out Vector2 f))
            {
                height = f.x;
                unit = f.y;
            }
            else if (altar == null || !Measure(area, altar, out height, out unit))
            {
                Debug.LogWarning("RewardStageBuilder: can't measure the altar in " + area.name + " (Use Old, then rebuild)");
                return;
            }
            stage = new GameObject(StageName).transform;
            stage.SetParent(area, false);
            stage.localPosition = new Vector3(0, height, 0);
            Undo.RegisterCreatedObjectUndo(stage.gameObject, "Build Reward Stage");
            BuildLights(area, stage, unit);
        }
        BuildFloor(area, stage, stage.localPosition.y, mat);
    }

    static bool Measure(Transform area, Transform altar, out float top, out float unit)
    {
        top = 0;
        unit = 1;
        var rs = altar.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0 || !altar.gameObject.activeInHierarchy)
            return false;
        var b = rs[0].bounds;
        foreach (var r in rs)
            b.Encapsulate(r.bounds);
        top = area.InverseTransformPoint(b.max).y;
        var min = area.InverseTransformPoint(b.min);
        var max = area.InverseTransformPoint(b.max);
        unit = (max.x - min.x) / ReferenceAltarWidth;
        return true;
    }

    /// <summary>The camera's view of the plane at <paramref name="height"/> (area-local x/z), at 16:9.</summary>
    static Vector2[] Footprint(Transform area, float height)
    {
        var cam = area.GetComponentInChildren<Camera>(true);
        var plane = new Plane(area.up, area.TransformPoint(new Vector3(0, height, 0)));
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * 16f / 9f;
        var pts = new Vector2[4];
        var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        for (int i = 0; i < 4; i++)
        {
            var t = cam.transform;
            var dir = t.forward + t.right * (corners[i].x * tanH) + t.up * (corners[i].y * tanV);
            var ray = new Ray(t.position, dir.normalized);
            plane.Raycast(ray, out float d);
            var p = area.InverseTransformPoint(ray.GetPoint(d));
            pts[i] = new Vector2(p.x, p.z);
        }
        return pts;     // near-left, near-right, far-right, far-left
    }

    static void BuildFloor(Transform area, Transform stage, float height, Material mat)
    {
        var f = Footprint(area, height);
        float width = (f[2].x - f[3].x) * 1.1f;
        float near = f[0].y, far = f[2].y;
        float depth = (far - near) * 1.1f;
        // the canvas is 2:1; keep the texture's proportions by widening whichever side is short
        width = Mathf.Max(width, depth * 2f);
        depth = width / 2f;
        float centreZ = (near + far) * 0.5f;

        var floor = stage.Find("Floor");
        if (floor == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Floor";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            floor = go.transform;
            floor.SetParent(stage, false);
            Undo.RegisterCreatedObjectUndo(go, "Build Reward Stage");
        }
        floor.localRotation = Quaternion.Euler(90, 0, 0);
        floor.localPosition = new Vector3(0, -0.02f * width / 100f, centreZ);
        floor.localScale = new Vector3(width, depth, 1);
        var r = floor.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
    }

    // ---------------------------------------------------------------- lights ---
    static readonly Color Fire = new Color(1f, 0.80f, 0.64f);
    const float PoolIntensity = 2000f;        // the ritual and starter areas' own item spots add light: 1800 there
    const float BrazierIntensity = 140f;      // a warm edge only; 900 floods the frame

    static void BuildLights(Transform area, Transform stage, float unit)
    {
        var f = Footprint(area, stage.localPosition.y);
        float near = f[0].y, far = f[2].y;
        // the choices sit a little past the frame's middle; the pool centres there
        float poolZ = Mathf.Lerp(near, far, 0.5f);

        // a soft spot from above and in front: a pool on the choices, the floor sinking into black beyond it
        var pool = new GameObject("PoolLight").AddComponent<Light>();
        pool.transform.SetParent(stage, false);
        pool.type = LightType.Spot;
        pool.color = Fire;
        pool.range = 120f * unit;
        pool.spotAngle = 88f;
        pool.innerSpotAngle = 30f;
        pool.intensity = PoolIntensity * unit * unit;
        pool.shadows = LightShadows.Soft;
        // nearly overhead: a light far in front puts the hot spot on the floor under it, short of the choices
        pool.transform.localPosition = new Vector3(0, 46f * unit, poolZ - 6f * unit);
        pool.transform.LookAt(area.TransformPoint(new Vector3(0, stage.localPosition.y, poolZ)));

        var braziers = new GameObject("Braziers").transform;
        braziers.SetParent(stage, false);
        var source = area.Find("Lights/LeftTorch");
        if (source == null)
            return;
        float z = Mathf.Lerp(near, far, 0.62f);
        float halfWidth = Mathf.Lerp(f[1].x, f[2].x, 0.62f);
        for (int side = -1; side <= 1; side += 2)
        {
            var b = Object.Instantiate(source.gameObject, braziers).transform;
            b.name = side < 0 ? "LeftBrazier" : "RightBrazier";
            b.gameObject.SetActive(true);
            // the source sits under Lights (scale 16 in the big areas); keep its world size
            b.localScale = source.lossyScale;
            b.localRotation = Quaternion.identity;
            // just out of frame: only their flickering light reaches the floor (as on the main menu)
            b.position = area.TransformPoint(new Vector3(side * halfWidth * 1.3f, stage.localPosition.y, z));
            foreach (var l in b.GetComponentsInChildren<Light>(true))
            {
                l.color = Fire;
                l.range = 60f * unit;
                l.intensity = BrazierIntensity * unit * unit;
                // the torch's flicker starts from its own base intensity, not the light's: set both
                var flicker = l.GetComponent<TorchFlickerLight>();
                if (flicker != null)
                {
                    var so = new SerializedObject(flicker);
                    so.FindProperty("useCustomBaseIntensity").boolValue = true;
                    so.FindProperty("customBaseIntensity").floatValue = l.intensity;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }

    // -------------------------------------------------------------- material ---
    static Material BuildMaterial()
    {
        AssetDatabase.Refresh();
        var albedo = Import(Folder + "/RewardFloor_Albedo.jpg", TextureImporterType.Default, true);
        var normal = Import(Folder + "/RewardFloor_Normal.jpg", TextureImporterType.NormalMap, false);
        var mask = Import(Folder + "/RewardFloor_Mask.png", TextureImporterType.Default, false);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Smoothness", 1f);            // scales the mask's alpha (0.18-0.26)
            mat.SetFloat("_BumpScale", 1f);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        mat.SetTexture("_BaseMap", albedo);
        mat.SetTexture("_BumpMap", normal);
        mat.SetTexture("_MetallicGlossMap", mask);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetFloat("_EnvironmentReflections", 0f);
        mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.SetFloat("_SpecularHighlights", 1f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static Texture2D Import(string path, TextureImporterType type, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            Debug.LogError("RewardStageBuilder: missing " + path + " (run python Tools/RewardStage/reward_floor.py)");
            return null;
        }
        bool changed = imp.textureType != type || imp.sRGBTexture != srgb || imp.maxTextureSize != 4096;
        imp.textureType = type;
        imp.sRGBTexture = srgb;
        imp.maxTextureSize = 4096;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.wrapMode = TextureWrapMode.Clamp;
        if (changed)
            imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
