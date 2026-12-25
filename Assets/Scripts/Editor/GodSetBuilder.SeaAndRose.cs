using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Poseidon's and Aphrodite's sets and looks on the GodStage prefab. Building them replaces only these two sets; a look
// that's already there is kept as tuned.
public static partial class GodSetBuilder
{
    [MenuItem("Tools/Hubris/Build God Sets (Poseidon, Aphrodite)")]
    public static void BuildSeaAndRose()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GodStageBuilder.PrefabPath);
        try
        {
            foreach (GodSet old in root.GetComponentsInChildren<GodSet>(true))
                if (old.God == "Poseidon" || old.God == "Aphrodite")
                    Object.DestroyImmediate(old.gameObject);
            GodSet[] made = { BuildPoseidon(root.transform), BuildAphrodite(root.transform) };
            foreach (GodSet set in made)
                foreach (Transform t in set.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 6;

            var stage = new SerializedObject(root.GetComponent<GodStage>());
            AddLook(stage, "Poseidon", new Color(0.42f, 0.95f, 0.88f), new Color(0.075f, 0.17f, 0.18f), new Color(0.006f, 0.018f, 0.022f), 0.6f,
                0.95f, 0.65f, 1f, new Vector2(7f, 14f), "Assets/Resources/Audio/SFX/Thunder.wav", 0.18f, new Vector2(0.38f, 0.46f));
            AddLook(stage, "Aphrodite", new Color(1f, 0.6f, 0.6f), new Color(0.46f, 0.15f, 0.2f), new Color(0.06f, 0.014f, 0.018f), 1f,
                0.95f, 0.65f, 0.7f, Vector2.zero, null, 0f, Vector2.one);
            stage.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, GodStageBuilder.PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Poseidon's and Aphrodite's sets built");
    }

    static void AddLook(SerializedObject stage, string god, Color light, Color clouds, Color edge, float softness,
        float boardLight, float tint, float storm, Vector2 flashGap, string sound, float volume, Vector2 pitch)
    {
        SerializedProperty looks = stage.FindProperty("looks");
        for (int i = 0; i < looks.arraySize; i++)
            if (looks.GetArrayElementAtIndex(i).FindPropertyRelative("God").stringValue == god) return;
        looks.arraySize++;
        SerializedProperty look = looks.GetArrayElementAtIndex(looks.arraySize - 1);
        look.FindPropertyRelative("God").stringValue = god;
        look.FindPropertyRelative("Light").colorValue = light;
        look.FindPropertyRelative("Clouds").colorValue = clouds;
        look.FindPropertyRelative("CloudEdge").colorValue = edge;
        look.FindPropertyRelative("CloudSoftness").floatValue = softness;
        SerializedProperty fight = look.FindPropertyRelative("Fight");
        fight.FindPropertyRelative("Light").floatValue = boardLight;
        fight.FindPropertyRelative("Tint").floatValue = tint;
        fight.FindPropertyRelative("Storm").floatValue = storm;
        fight.FindPropertyRelative("GodLight").floatValue = 1f;
        fight.FindPropertyRelative("FlashGap").vector2Value = flashGap;
        look.FindPropertyRelative("FarSound").objectReferenceValue = sound != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(sound) : null;
        look.FindPropertyRelative("FarVolume").floatValue = volume;
        look.FindPropertyRelative("FarPitch").vector2Value = pitch;
        look.FindPropertyRelative("Flashes").boolValue = flashGap.y > 0f;
    }

    // ----------------------------------------------------------------------------------------- Poseidon ---
    static GameObject Trident(Transform parent, string name)
    {
        Material bronze = GodStageBuilder.Stone("GodBronze", null, new Color(0.72f, 0.42f, 0.17f), 0.5f, new Color(0.13f, 0.06f, 0.018f));
        Material wood = GodStageBuilder.Stone("SpearWood", null, new Color(0.26f, 0.13f, 0.07f), 0.25f, new Color(0.02f, 0.008f, 0.003f));
        var prong = new GodStageBuilder.Shape();
        Blade(prong, 1.7f, 0.72f, 0.2f);
        prong.Turned(Vector3.up * 1.5f, new[] { P(0.12f, 0f), P(0.17f, 3.2f) }, 8, 0, 0f);
        Mesh prongMesh = prong.Save("TridentProng");
        var bar = new GodStageBuilder.Shape();
        bar.Turned(Vector3.down * 1.25f, new[] { P(0.03f, -0.12f), P(0.21f, 0f), P(0.21f, 2.5f), P(0.03f, 2.62f) }, 10, 0, 0f);
        var collar = new GodStageBuilder.Shape();
        collar.Turned(Vector3.up * 3.3f, new[] { P(0.2f, 0f), P(0.44f, 0.12f), P(0.44f, 0.5f), P(0.33f, 0.75f), P(0.33f, 1.3f) }, 12, 0, 0f);
        collar.Turned(Vector3.up * 15.2f, new[] { P(0.3f, 0f), P(0.42f, 0.08f), P(0.34f, 0.4f), P(0.05f, 0.9f) }, 12, 0, 0f);
        var shaft = new GodStageBuilder.Shape();
        shaft.Turned(Vector3.up * 4.4f, new[] { P(0.27f, 0f), P(0.3f, 5f), P(0.26f, 10.8f) }, 10, 0, 0f);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        for (int i = -1; i <= 1; i++)
            GodStageBuilder.Part("Prong " + (i + 2), go.transform, prongMesh, bronze).transform.localPosition = new Vector3(i * 1.12f, i == 0 ? -0.9f : 0.2f, 0f);
        Transform cross = GodStageBuilder.Part("Bar", go.transform, bar.Save("TridentBar"), bronze).transform;
        cross.localPosition = Vector3.up * 4.8f;
        cross.localRotation = Quaternion.Euler(0f, 0f, 90f);
        GodStageBuilder.Part("Collar", go.transform, collar.Save("TridentCollar"), bronze);
        GodStageBuilder.Part("Shaft", go.transform, shaft.Save("TridentShaft"), wood);
        return go;
    }

    static GodSet BuildPoseidon(Transform root)
    {
        GodSet set = NewSet(root, "Poseidon", out Transform strikes, out Transform plants);
        // One, straight down through the old enemy
        var strike = new List<Transform> { Stand(Trident(strikes, "Trident"), new Vector3(0.1f, -0.6f, -0.6f), 5f, 32f, 1.4f) };
        float[,] at =
        {
            // x, y, lean, toward, size
            { -15.4f, 0.5f, -7f, 8f, 0.95f }, { 15.8f, 3f, 6f, 6f, 0.95f }, { -21.5f, -2f, 8f, 9f, 0.78f },
            { 22f, 3.5f, -7f, 7f, 0.8f }, { -32.6f, -13f, -8f, 8f, 0.7f }, { 33f, -21f, 7f, 8f, 0.7f },
        };
        var planted = new List<Transform>();
        for (int i = 0; i < at.GetLength(0); i++)
            planted.Add(Plant(Trident(plants, "Trident " + (i + 1)), at[i, 0], at[i, 1], at[i, 2], at[i, 3] + 20f, at[i, 4], -0.6f));

        Material spray = Paint("Spray", "BrushStrokeFoam", new Color(0.62f, 0.86f, 0.84f), new Color(0.05f, 0.16f, 0.17f), 0.4f);
        AmbientStrokes flying = Layer(set.transform, "Spray", "Foam", spray, new Vector3(0f, -10f, -1.5f), new Vector3(84f, 34f, 1f), 30,
            new Vector2(0.25f, 0.55f), new Vector2(0.4f, 1.1f), 2f, 74f, 12f, 0.3f, new Vector2(0.4f, 1.2f), 0.7f, new Vector3(7f, 1.6f, 0f), -50);
        flying.Sway = 0.8f;

        Material sea = Paint("TideWater", "BrushStrokeSea", new Color(0.03f, 0.2f, 0.19f), new Color(0.012f, 0.06f, 0.06f), 0.25f);
        AmbientStrokes water = Layer(set.transform, "Water", "Sea", sea, new Vector3(0f, -15f, Ground - 0.05f), new Vector3(84f, 40f, 0f), 130,
            new Vector2(0.35f, 0.6f), new Vector2(9f, 15f), 1.5f, 90f, 7f, 2f, new Vector2(3f, 6f), 2.5f, new Vector3(1.6f, 0.4f, 0f), -400);
        water.Sway = 0.9f;
        water.LieFlat = true;
        Material white = Paint("TideFoam", "BrushStrokeFoam", new Color(0.4f, 0.62f, 0.58f), new Color(0.03f, 0.14f, 0.14f), 0.4f);
        AmbientStrokes foam = Layer(set.transform, "White Water", "Foam", white, new Vector3(0f, -15f, Ground - 0.08f), new Vector3(78f, 38f, 0f), 26,
            new Vector2(0.22f, 0.45f), new Vector2(2.4f, 5f), 2.4f, 90f, 7f, 0.9f, new Vector2(0.8f, 2f), 1.4f, new Vector3(2.4f, 0.5f, 0f), -250);
        foam.Sway = 1f;
        foam.LieFlat = true;
        var tide = new SerializedObject(set.gameObject.AddComponent<TideWater>());
        tide.FindProperty("set").objectReferenceValue = set;
        tide.FindProperty("water").objectReferenceValue = water;
        tide.FindProperty("foam").objectReferenceValue = foam;
        tide.ApplyModifiedPropertiesWithoutUndo();
        Light deep = Lamp(set.transform, "Sea Light", new Vector3(0f, 8f, -8f), new Color(0.3f, 0.85f, 0.8f), 700f, 50f);

        var so = new SerializedObject(set);
        so.FindProperty("god").stringValue = "Poseidon";
        GodStageBuilder.Fill(so.FindProperty("layers"), new[] { flying });
        GodStageBuilder.Fill(so.FindProperty("lights"), new[] { deep });
        GodStageBuilder.Fill(so.FindProperty("strike"), strike.ToArray());
        GodStageBuilder.Fill(so.FindProperty("planted"), planted.ToArray());
        SetFlight(so, "strikeFlight", 65f, 0.24f, "Foam", 0.6f);
        so.FindProperty("strikeHush").floatValue = 0.7f;
        so.FindProperty("lastPause").floatValue = 0f;
        SetFlight(so, "plantFlight", 55f, 0.22f, "Foam", 0.25f);
        so.FindProperty("plantGap").floatValue = 0.1f;
        so.FindProperty("plantsHeard").intValue = 3;
        so.FindProperty("hitPaint").stringValue = "Foam";
        Sounds(so, "loosed", Clip("SFX/Whoosh.mp3", 0.75f, 0.5f, 0.55f));
        Sounds(so, "lastHit", Clip("SFX/Hubris/Bronze.wav", 1f, 0.62f, 0.62f), Clip("SFX/Thunder.wav", 0.5f, 0.5f, 0.5f));
        Sounds(so, "plants", Clip("SFX/Altar/AltarThud.wav", 0.45f, 0.75f, 0.95f));
        Sounds(so, "landing", Clip("SFX/Hubris/Bronze.wav", 0.7f, 0.55f, 0.55f));
        so.ApplyModifiedPropertiesWithoutUndo();
        return set;
    }

    // ---------------------------------------------------------------------------------------- Aphrodite ---
    static GodSet BuildAphrodite(Transform root)
    {
        GodSet set = NewSet(root, "Aphrodite", out Transform strikes, out _);
        // Eros needs only the one
        var strike = new List<Transform> { Stand(Arrow(strikes, "Arrow of Eros"), new Vector3(0.1f, 0.1f, -0.7f), -16f, 26f, 1.45f) };

        Material petal = Paint("RosePetal", "BrushStrokeRose", new Color(1.15f, 0.3f, 0.36f), new Color(0.12f, 0.015f, 0.025f), 0.7f);
        AmbientStrokes petals = Layer(set.transform, "Petals", "Rose", petal, new Vector3(0f, -10f, -1.5f), new Vector3(84f, 36f, 1f), 38,
            new Vector2(0.75f, 1f), new Vector2(1.1f, 2f), 1f, 40f, 180f, 0.6f, new Vector2(2.5f, 5f), 1f, new Vector3(1f, -1.7f, 0f), -50);
        petals.Sway = 1.8f;
        petals.SwayFrequency = 0.3f;
        Material blush = Paint("RoseHaze", "BrushStrokeFog", new Color(0.6f, 0.2f, 0.22f), new Color(0.3f, 0.08f, 0.1f), 0f);
        AmbientStrokes haze = Layer(set.transform, "Rose Haze", "Ink", blush, new Vector3(0f, -4f, 0f), new Vector3(70f, 9f, 0.5f), 12,
            new Vector2(0.1f, 0.22f), new Vector2(8f, 13f), 0.55f, 90f, 12f, 2.5f, new Vector2(2f, 5f), 3f, new Vector3(0.6f, 0f, 0f), -57);
        Light dusk = Lamp(set.transform, "Rose Light", new Vector3(0f, 7f, -9f), new Color(1f, 0.5f, 0.5f), 260f, 50f);

        var so = new SerializedObject(set);
        so.FindProperty("god").stringValue = "Aphrodite";
        GodStageBuilder.Fill(so.FindProperty("layers"), new[] { petals, haze });
        GodStageBuilder.Fill(so.FindProperty("lights"), new[] { dusk });
        GodStageBuilder.Fill(so.FindProperty("strike"), strike.ToArray());
        GodStageBuilder.Fill(so.FindProperty("planted"), new Transform[0]);
        SetFlight(so, "strikeFlight", 60f, 0.26f, "Rose", 0.35f);
        so.FindProperty("strikeHush").floatValue = 1f;
        so.FindProperty("lastPause").floatValue = 0f;
        so.FindProperty("hitPaint").stringValue = "Rose";
        Sounds(so, "loosed", Clip("SFX/Shop/ThreadPluck_4.wav", 0.9f, 0.85f, 0.85f));
        Sounds(so, "lastHit", Clip("SFX/Arrow.wav", 0.8f, 0.9f, 0.9f));
        Sounds(so, "landing", Clip("SFX/HeartstringStrum.wav", 0.8f, 0.9f, 0.9f));
        so.ApplyModifiedPropertiesWithoutUndo();
        return set;
    }
}
