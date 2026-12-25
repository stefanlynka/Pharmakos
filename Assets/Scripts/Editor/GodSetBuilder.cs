using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Makes Ares's and Apollo's sets (GodSet) on the GodStage prefab: the spear and arrow meshes, where each one stands,
/// the sparks, sun shafts, haze and row fire, and the flecks on the Sick. Running it again replaces both sets, and hand
/// edits to them; materials and everything else on the prefab are kept.
/// </summary>
public static partial class GodSetBuilder
{
    const string Folder = GodStageBuilder.Folder;
    const string Sfx = "Assets/Resources/Audio/SFX/";

    // The camera's axes at the holder: screen-up and toward the viewer, in the stage's space
    const float Ground = 1.4f; // the board's face, in the stage's space
    static readonly Vector3 ScreenUp = new Vector3(0f, 0.94f, -0.34f), ToViewer = new Vector3(0f, -0.59f, -0.81f);

    [MenuItem("Tools/Hubris/Build God Sets (Ares, Apollo)")]
    public static void Build()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GodStageBuilder.PrefabPath);
        try
        {
            foreach (GodSet old in root.GetComponentsInChildren<GodSet>(true))
                if (old.God == "Ares" || old.God == "Apollo") // the others: GodSetBuilder.SeaAndRose.cs
                    Object.DestroyImmediate(old.gameObject);
            BuildAres(root.transform);
            BuildApollo(root.transform);
            foreach (GodSet set in root.GetComponentsInChildren<GodSet>(true))
                foreach (Transform t in set.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 6;
            PrefabUtility.SaveAsPrefabAsset(root, GodStageBuilder.PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        BuildFlecks();
        Debug.Log("God sets built");
    }

    // ------------------------------------------------------------------------------------------- pieces ---
    static Vector2 P(float radius, float y) => new Vector2(radius, y);

    /// <summary>A leaf blade with a raised spine, point down at the origin.</summary>
    static void Blade(GodStageBuilder.Shape shape, float length, float width, float thick)
    {
        float[] ys = { 0f, length * 0.35f, length * 0.62f, length };
        float[] ws = { 0f, width * 0.5f, width * 0.42f, width * 0.1f };
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                Vector3 e0 = new Vector3(side * ws[i], ys[i], 0f), e1 = new Vector3(side * ws[i + 1], ys[i + 1], 0f);
                foreach (float face in new[] { -1f, 1f })
                {
                    Vector3 s0 = new Vector3(0f, ys[i], face * (i == 0 ? 0f : thick)), s1 = new Vector3(0f, ys[i + 1], face * thick);
                    if (side * face > 0f) shape.Face(null, s0, s1, e1, e0);
                    else shape.Face(null, e0, e1, s1, s0);
                }
            }
    }

    static GameObject Spear(Transform parent, string name)
    {
        Material bronze = GodStageBuilder.Stone("GodBronze", null, new Color(0.72f, 0.42f, 0.17f), 0.5f, new Color(0.13f, 0.06f, 0.018f));
        Material wood = GodStageBuilder.Stone("SpearWood", null, new Color(0.26f, 0.13f, 0.07f), 0.25f, new Color(0.02f, 0.008f, 0.003f));
        Material wrap = GodStageBuilder.Stone("SpearWrap", null, new Color(0.3f, 0.05f, 0.03f), 0.1f, Color.black);
        var metal = new GodStageBuilder.Shape();
        Blade(metal, 3.6f, 2f, 0.3f);
        metal.Turned(Vector3.up * 3.3f, new[] { P(0.16f, 0f), P(0.33f, 0.25f), P(0.37f, 0.9f), P(0.45f, 0.95f), P(0.45f, 1.15f), P(0.34f, 1.2f) }, 12, 0, 0f);
        metal.Turned(Vector3.up * 14.6f, new[] { P(0.3f, 0f), P(0.42f, 0.08f), P(0.34f, 0.4f), P(0.03f, 1.8f) }, 12, 0, 0f);
        var shaft = new GodStageBuilder.Shape();
        shaft.Turned(Vector3.up * 3.9f, new[] { P(0.28f, 0f), P(0.31f, 5f), P(0.27f, 10.8f) }, 10, 0, 0f);
        var grip = new GodStageBuilder.Shape();
        for (int i = 0; i < 5; i++)
            grip.Turned(Vector3.up * (8.6f + i * 0.36f), new[] { P(0.31f, 0f), P(0.39f, 0.1f), P(0.39f, 0.24f), P(0.31f, 0.34f) }, 10, 0, 0f);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        GodStageBuilder.Part("Bronze", go.transform, metal.Save("SpearBronze"), bronze);
        GodStageBuilder.Part("Shaft", go.transform, shaft.Save("SpearShaft"), wood);
        GodStageBuilder.Part("Grip", go.transform, grip.Save("SpearGrip"), wrap);
        return go;
    }

    static GameObject Arrow(Transform parent, string name)
    {
        Material gold = GodStageBuilder.Stone("ArrowGold", null, new Color(0.95f, 0.68f, 0.24f), 0.5f, new Color(0.34f, 0.2f, 0.05f));
        Material feather = GodStageBuilder.Stone("ArrowFeather", null, new Color(0.86f, 0.78f, 0.58f), 0.1f, new Color(0.12f, 0.1f, 0.06f));
        var metal = new GodStageBuilder.Shape();
        Blade(metal, 1.6f, 1f, 0.18f);
        metal.Turned(Vector3.up * 1f, new[] { P(0.09f, 0f), P(0.14f, 0.3f), P(0.14f, 7f), P(0.19f, 7.05f), P(0.19f, 7.3f) }, 8, 0, 0f);
        var vanes = new GodStageBuilder.Shape();
        for (int i = 0; i < 3; i++)
        {
            Vector3 o = Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.right;
            Vector3 a = Vector3.up * 5.9f + o * 0.08f, b = Vector3.up * 6.3f + o * 0.78f, c = Vector3.up * 8f + o * 0.85f, d = Vector3.up * 7.75f + o * 0.08f;
            vanes.Face(null, a, b, c, d);
            vanes.Face(null, d, c, b, a);
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        GodStageBuilder.Part("Gold", go.transform, metal.Save("ArrowGold"), gold);
        GodStageBuilder.Part("Feathers", go.transform, vanes.Save("ArrowFeathers"), feather);
        return go;
    }

    /// <summary>Stands a missile at a point. lean: degrees clockwise from straight up, on screen; toward: how far it tips at the viewer.</summary>
    static Transform Stand(GameObject missile, Vector3 point, float lean, float toward, float size = 1f)
    {
        float a = lean * Mathf.Deg2Rad, b = toward * Mathf.Deg2Rad;
        Vector3 up = Mathf.Cos(b) * (Mathf.Sin(a) * Vector3.right + Mathf.Cos(a) * ScreenUp) + Mathf.Sin(b) * ToViewer;
        missile.transform.localPosition = point;
        missile.transform.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-ToViewer, up), up);
        missile.transform.localScale = Vector3.one * size;
        return missile.transform;
    }

    /// <summary>Stands a missile in the ground at (x, y) with its first `buried` units under it.</summary>
    static Transform Plant(GameObject missile, float x, float y, float lean, float toward, float size, float buried)
    {
        Transform t = Stand(missile, new Vector3(x, y, Ground), lean, toward, size);
        t.localPosition -= t.localRotation * Vector3.up * (buried * size);
        return t;
    }

    static AmbientStrokes Layer(Transform parent, string name, string sprites, Material material, Vector3 at, Vector3 area, int count,
        Vector2 opacity, Vector2 scale, float stretch, float angle, float jitter, float paintIn, Vector2 hold, float wipe, Vector3 drift, int order)
    {
        var layer = new GameObject(name).AddComponent<AmbientStrokes>();
        layer.transform.SetParent(parent, false);
        layer.transform.localPosition = at;
        layer.SpriteFolder = "Images/Particles/" + sprites;
        layer.Material = material;
        layer.Opacity = opacity;
        layer.Scale = scale;
        layer.LengthStretch = stretch;
        layer.StrokeAngle = angle;
        layer.AngleJitter = jitter;
        layer.AreaSize = area;
        layer.Count = count;
        layer.PaintIn = paintIn;
        layer.Hold = hold;
        layer.WipeOut = wipe;
        layer.Drift = drift;
        layer.SortingOrder = order;
        return layer;
    }

    static Material Paint(string name, string from, Color colour, Color contour, float contourStrength)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m; // keeps what was tuned in the inspector
        m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/VFX/Materials/" + from + ".mat"));
        m.SetColor("_Color", colour);
        m.SetColor("_ContourColor", contour);
        m.SetFloat("_ContourStrength", contourStrength);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Light Lamp(Transform parent, string name, Vector3 at, Color colour, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = at;
        light.type = LightType.Point;
        light.color = colour;
        light.intensity = intensity;
        light.range = range;
        return light;
    }

    static GodSet NewSet(Transform root, string god, out Transform strike, out Transform planted)
    {
        var set = new GameObject(god + " Set").AddComponent<GodSet>();
        set.transform.SetParent(root, false);
        strike = new GameObject("Strike").transform; strike.SetParent(set.transform, false);
        planted = new GameObject("Planted").transform; planted.SetParent(set.transform, false);
        return set;
    }

    struct Heard { public string File; public float Volume, Low, High; }
    static Heard Clip(string file, float volume, float low, float high) => new Heard { File = file, Volume = volume, Low = low, High = high };

    static void Sounds(SerializedObject so, string field, params Heard[] sounds)
    {
        SerializedProperty array = so.FindProperty(field);
        array.arraySize = sounds.Length;
        for (int i = 0; i < sounds.Length; i++)
        {
            SerializedProperty at = array.GetArrayElementAtIndex(i);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/" + sounds[i].File);
            if (clip == null) Debug.LogWarning("GodSetBuilder: no clip " + sounds[i].File);
            at.FindPropertyRelative("Clip").objectReferenceValue = clip;
            at.FindPropertyRelative("Volume").floatValue = sounds[i].Volume;
            at.FindPropertyRelative("Pitch").vector2Value = new Vector2(sounds[i].Low, sounds[i].High);
        }
    }

    static void SetFlight(SerializedObject so, string field, float distance, float seconds, string streak, float size)
    {
        SerializedProperty flight = so.FindProperty(field);
        flight.FindPropertyRelative("Distance").floatValue = distance;
        flight.FindPropertyRelative("Seconds").floatValue = seconds;
        flight.FindPropertyRelative("Streak").stringValue = streak;
        flight.FindPropertyRelative("StreakSize").floatValue = size;
    }

    // --------------------------------------------------------------------------------------------- Ares ---
    static void BuildAres(Transform root)
    {
        GodSet set = NewSet(root, "Ares", out Transform strikes, out Transform plants);
        // Three through the old enemy, from either side and then straight down the middle
        var strike = new List<Transform>
        {
            Stand(Spear(strikes, "Spear 1"), new Vector3(-2.4f, 1.2f, -0.6f), -48f, 28f, 1.05f),
            Stand(Spear(strikes, "Spear 2"), new Vector3(2.6f, -0.6f, -0.6f), 42f, 28f, 1.05f),
            Stand(Spear(strikes, "Spear 3"), new Vector3(0.2f, 0.4f, -0.6f), 9f, 34f, 1.25f),
        };
        // Round the ground: a thicket either side of his temple, and a few down each margin clear of the cards and altars
        float[,] at =
        {
            // x, y, lean, toward, size
            { -15.2f, 0f, -6f, 6f, 0.95f }, { 15.4f, 3f, 7f, 4f, 1f }, { -18.6f, -3f, 5f, 10f, 0.85f }, { 21f, 4f, -5f, 6f, 0.95f },
            { -23.5f, 0.5f, -9f, 6f, 0.8f }, { -27f, -3.5f, 7f, 9f, 0.75f }, { 31.6f, -19.5f, 5f, 8f, 0.8f }, { -31.6f, -12.5f, -6f, 8f, 0.78f },
            { 33.8f, -22f, -7f, 6f, 0.72f }, { -33f, -26f, 6f, 9f, 0.72f }, { 32.4f, -27f, 9f, 9f, 0.68f }, { -31f, -20.5f, 8f, 5f, 0.66f },
        };
        var planted = new List<Transform>();
        for (int i = 0; i < at.GetLength(0); i++)
            planted.Add(Plant(Spear(plants, "Spear " + (i + 1)), at[i, 0], at[i, 1], at[i, 2], at[i, 3] + 20f, at[i, 4], 2.3f));

        // The shared ember paint has a blue contour, which reads as pink pixels on something this small
        Material ember = Paint("Spark", "BrushStrokeEmber", new Color(3f, 1.6f, 0.7f), new Color(0.09f, 0.012f, 0.004f), 0.75f);
        AmbientStrokes sparks = Layer(set.transform, "Sparks", "FireFlame", ember, new Vector3(0f, -10f, -1.5f), new Vector3(84f, 34f, 1f), 46,
            new Vector2(0.55f, 0.95f), new Vector2(0.35f, 0.85f), 1.3f, 12f, 30f, 0.35f, new Vector2(0.5f, 1.8f), 0.7f, new Vector3(1.1f, 3.4f, -0.8f), -50);
        sparks.Sway = 1.4f;
        sparks.SwayFrequency = 0.4f;

        var fire = new GameObject("Row Fire").transform;
        fire.SetParent(set.transform, false);
        fire.localPosition = new Vector3(0f, -11f, 1f);
        Material flame = Paint("RowFlame", "BrushStrokeEmber", new Color(1.5f, 1.05f, 0.7f), new Color(0.1f, 0.025f, 0.01f), 0.9f);
        AmbientStrokes flames = Layer(fire, "Flames", "FireFlame", flame, new Vector3(0f, 2.1f, -3.6f), new Vector3(40f, 0.7f, 0.2f), 60,
            new Vector2(0.6f, 0.95f), new Vector2(1.9f, 2.9f), 1.25f, 0f, 14f, 0.45f, new Vector2(0.1f, 0.5f), 0.55f, new Vector3(0f, 1.3f, 0f), -40);
        Light glow = Lamp(fire, "Glow", new Vector3(0f, -2f, -7f), new Color(1f, 0.42f, 0.13f), 520f, 34f);
        var smoulder = fire.gameObject.AddComponent<RowSmoulder>();
        var sm = new SerializedObject(smoulder);
        sm.FindProperty("set").objectReferenceValue = set;
        sm.FindProperty("flames").objectReferenceValue = flames;
        sm.FindProperty("glow").objectReferenceValue = glow;
        sm.ApplyModifiedPropertiesWithoutUndo();

        Light burning = Lamp(set.transform, "Burning City", new Vector3(0f, 9f, -5f), new Color(1f, 0.4f, 0.12f), 700f, 46f);

        var so = new SerializedObject(set);
        so.FindProperty("god").stringValue = "Ares";
        GodStageBuilder.Fill(so.FindProperty("layers"), new[] { sparks });
        GodStageBuilder.Fill(so.FindProperty("lights"), new[] { burning });
        GodStageBuilder.Fill(so.FindProperty("strike"), strike.ToArray());
        GodStageBuilder.Fill(so.FindProperty("planted"), planted.ToArray());
        SetFlight(so, "strikeFlight", 60f, 0.2f, "FireEmber", 0.55f);
        so.FindProperty("strikeHush").floatValue = 0.1f;
        so.FindProperty("strikeGap").floatValue = 0.3f;
        so.FindProperty("lastPause").floatValue = 0.35f;
        so.FindProperty("hitShake").floatValue = 1.1f;
        SetFlight(so, "plantFlight", 55f, 0.2f, "FireEmber", 0.22f);
        so.FindProperty("plantGap").floatValue = 0.08f;
        so.FindProperty("plantsHeard").intValue = 5;
        so.FindProperty("hitPaint").stringValue = "Fire";
        so.FindProperty("hitFlash").floatValue = 0.7f;
        Sounds(so, "loosed", Clip("SFX/Whoosh.mp3", 0.6f, 0.75f, 0.8f));
        Sounds(so, "hits", Clip("SFX/Hubris/Bronze.wav", 0.75f, 0.94f, 1.04f), Clip("Instruments/Percussion/BDrumNewhit_v7_rr1_Sum.wav", 0.7f, 0.85f, 0.95f));
        Sounds(so, "lastHit", Clip("SFX/Hubris/Bronze.wav", 1f, 0.8f, 0.8f));
        Sounds(so, "plants", Clip("SFX/Altar/AltarThud.wav", 0.45f, 0.85f, 1.1f));
        Sounds(so, "landing", Clip("SFX/Hubris/Bronze.wav", 0.7f, 0.72f, 0.72f));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------------------------------- Apollo ---
    static void BuildApollo(Transform root)
    {
        GodSet set = NewSet(root, "Apollo", out Transform strikes, out Transform plants);
        var r = new System.Random(11);
        Func<float, float, float> range = (a, b) => a + (float)r.NextDouble() * (b - a);
        // A silence, then the whole volley at once: from the sun, so all at one slant, the last in the heart
        var strike = new List<Transform>();
        Vector2[] marks =
        {
            new Vector2(-3.4f, 2.6f), new Vector2(2.8f, 3.1f), new Vector2(-1.2f, 3.6f), new Vector2(3.6f, 0.4f), new Vector2(-3.8f, -0.8f), new Vector2(1.4f, 1.6f),
            new Vector2(-2f, -2.8f), new Vector2(2.6f, -2.2f), new Vector2(-1.7f, 0.9f), new Vector2(4.1f, -3.2f), new Vector2(0.7f, -3.5f), new Vector2(0f, 0.2f),
        };
        for (int i = 0; i < marks.Length; i++)
            strike.Add(Stand(Arrow(strikes, "Arrow " + (i + 1)), new Vector3(marks[i].x, marks[i].y, -0.7f), -27f + range(-5f, 5f), 24f + range(-6f, 6f), 1.05f));
        Vector2[] ground =
        {
            new Vector2(-14.6f, -4.2f), new Vector2(-16.4f, -2.4f), new Vector2(-19.2f, -4.6f), new Vector2(14.2f, 3.4f), new Vector2(19.6f, 4.4f), new Vector2(22.4f, 3.6f),
            new Vector2(-32.6f, -8f), new Vector2(-34.8f, -10f), new Vector2(-33.4f, -13f), new Vector2(32.8f, -8.4f), new Vector2(34.4f, -11f), new Vector2(33.2f, -14f),
            new Vector2(-31.6f, -21f), new Vector2(-30f, -24.5f), new Vector2(-32.4f, -25.5f), new Vector2(33.4f, -23.4f), new Vector2(35f, -26f), new Vector2(33.6f, -28f),
        };
        var planted = new List<Transform>();
        for (int i = 0; i < ground.Length; i++)
            planted.Add(Plant(Arrow(plants, "Arrow " + (i + 1)), ground[i].x, ground[i].y, -20f + range(-9f, 9f), 30f + range(-10f, 10f), range(0.8f, 1.05f), 1.2f));

        Material shaft = Paint("SunShaft", "BrushStrokeGold", new Color(1.5f, 1.25f, 0.8f), new Color(0.8f, 0.6f, 0.3f), 0f);
        AmbientStrokes shafts = Layer(set.transform, "Sun Shafts", "Gold", shaft, new Vector3(0f, -12f, -12f), new Vector3(84f, 10f, 1f), 9,
            new Vector2(0.08f, 0.17f), new Vector2(8f, 13f), 5.5f, -27f, 2f, 3f, new Vector2(3f, 7f), 3.5f, new Vector3(0.5f, 0f, 0f), -58);
        shafts.Sway = 0f;
        // The Sick's haze without its outline, which at this strength reads as a stain on the ground
        Material sick = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Hubris/BrushStrokeHaze.mat");
        Material haze = Paint("LowHaze", "BrushStrokeFog", sick.GetColor("_Color"), sick.GetColor("_Color") * 0.6f, 0f);
        AmbientStrokes low = Layer(set.transform, "Low Haze", "Ink", haze, new Vector3(0f, -26f, 0f), new Vector3(66f, 9f, 0.5f), 16,
            new Vector2(0.14f, 0.28f), new Vector2(8f, 13f), 0.55f, 90f, 12f, 2.5f, new Vector2(2f, 5f), 3f, new Vector3(0.9f, 0f, 0f), -57);
        Light sun = Lamp(set.transform, "Sun", new Vector3(-24f, 6f, -30f), new Color(1f, 0.88f, 0.6f), 2600f, 90f);

        var so = new SerializedObject(set);
        so.FindProperty("god").stringValue = "Apollo";
        GodStageBuilder.Fill(so.FindProperty("layers"), new[] { shafts, low });
        GodStageBuilder.Fill(so.FindProperty("lights"), new[] { sun });
        GodStageBuilder.Fill(so.FindProperty("strike"), strike.ToArray());
        GodStageBuilder.Fill(so.FindProperty("planted"), planted.ToArray());
        SetFlight(so, "strikeFlight", 60f, 0.22f, "Gold", 0.2f);
        so.FindProperty("strikeHush").floatValue = 0.55f;
        so.FindProperty("strikeGap").floatValue = 0.025f;
        so.FindProperty("lastPause").floatValue = 0.1f;
        so.FindProperty("hitShake").floatValue = 0.35f;
        SetFlight(so, "plantFlight", 55f, 0.2f, "Gold", 0.1f);
        so.FindProperty("plantGap").floatValue = 0.035f;
        so.FindProperty("plantsHeard").intValue = 4;
        so.FindProperty("hitPaint").stringValue = "";
        so.FindProperty("hitFlash").floatValue = 0.35f;
        Sounds(so, "loosed", Clip("SFX/Shop/ThreadPluck_0.wav", 0.9f, 0.6f, 0.6f), Clip("SFX/Shop/ThreadPluck_4.wav", 0.6f, 0.7f, 0.7f));
        Sounds(so, "hits", Clip("SFX/Arrow.wav", 0.3f, 0.85f, 1.1f));
        Sounds(so, "lastHit", Clip("SFX/Arrow.wav", 0.8f, 0.75f, 0.75f));
        Sounds(so, "plants", Clip("SFX/Arrow.wav", 0.3f, 0.85f, 1.1f));
        Sounds(so, "landing", Clip("SFX/Hubris/SourLyre.wav", 0.8f, 1f, 1f));
        so.ApplyModifiedPropertiesWithoutUndo();

        // The one arrow the Far-Shooter and Arrows of Smintheus shoot (Missiles.ShootArrow)
        GameObject one = Arrow(null, "GodArrow");
        foreach (Transform t in one.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
        PrefabUtility.SaveAsPrefabAsset(one, Folder + "/GodArrow.prefab");
        Object.DestroyImmediate(one);
    }

    /// <summary>Dark flecks on a Sick card's face, under its haze.</summary>
    static void BuildFlecks()
    {
        const string path = "Assets/Resources/Hubris/SickHaze.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform old = root.transform.Find("Flecks");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            AmbientStrokes haze = root.transform.Find("Haze").GetComponent<AmbientStrokes>();
            haze.transform.localPosition = new Vector3(0f, -0.9f, 0f); // on the painting, clear of the name
            Material dark = Paint("SickFleck", "BrushStrokeInk", new Color(0.075f, 0.042f, 0.02f), new Color(0.02f, 0.012f, 0.006f), 1f);
            AmbientStrokes flecks = Layer(root.transform, "Flecks", "Ink", dark, haze.transform.localPosition + new Vector3(0f, 0.2f, -0.2f), new Vector3(4.2f, 3.6f, 0.1f), 9,
                new Vector2(0.8f, 1f), new Vector2(1.2f, 2.1f), 1f, 0f, 180f, 0.6f, new Vector2(2.5f, 5f), 1f, Vector3.zero, haze.SortingOrder + haze.Count + 1); // over every stroke of the haze
            flecks.Sway = 0f;
            flecks.SortingLayerName = haze.SortingLayerName;
            flecks.gameObject.layer = haze.gameObject.layer;
            var so = new SerializedObject(root.GetComponent<SickHaze>());
            GodStageBuilder.Fill(so.FindProperty("layers"), new[] { haze, flecks });
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
