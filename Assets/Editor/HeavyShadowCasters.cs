using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tools > Performance: the full-detail Meshy models (portrait frames ~1.95M triangles, resource holders ~1.29M,
/// braziers ~0.58M...) were all casting shadows, and every shadowed point light draws its casters six times. In a
/// full-board fight that was 42.8M triangles a frame; with these meshes not casting shadows it was 9.2M, and the
/// picture barely changed (mean pixel difference 1.1/255, mostly faint shadow under the portrait frames).
/// "Report" lists the scene's renderers that would change. "Apply" turns Cast Shadows off on every renderer whose
/// mesh has at least <see cref="MinTriangles"/> triangles: inside each prefab under Assets (only renderers the prefab
/// owns itself or through a model instance, so nested prefabs are edited once, in the prefab that owns them), then on
/// scene-owned objects. Prefabs are saved; the scene is marked dirty but not saved.
/// Undo: set Cast Shadows back to On on the listed renderers (or revert the commit). A cheaper option that keeps the
/// shadows: a decimated Shadows Only copy (Tools/Blender/meshy_decimate.py) next to each heavy renderer.
/// </summary>
public static class HeavyShadowCasters
{
    const int MinTriangles = 200000;

    [MenuItem("Tools/Performance/Report Heavy Shadow Casters")]
    static void Report()
    {
        StringBuilder log = new StringBuilder();
        long total = 0;
        int count = 0;
        foreach (Renderer renderer in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (!renderer.gameObject.scene.IsValid() || !IsHeavyCaster(renderer, out int triangles)) continue;
            count++;
            total += triangles;
            log.AppendLine($"{triangles,10:N0}  {PathOf(renderer.transform)}  owner: {OwnerOf(renderer)}");
        }
        Debug.Log($"Heavy shadow casters in the open scene: {count} renderers, {total:N0} triangles per shadow pass.\n{log}");
    }

    [MenuItem("Tools/Performance/Stop Heavy Meshes Casting Shadows")]
    static void Apply()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Heavy shadow casters: leave play mode first.");
            return;
        }

        StringBuilder log = new StringBuilder();
        int changed = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/ai.meshy") || path.StartsWith("Assets/MeshyImports") || path.StartsWith("Assets/Hovl Studio") || path.StartsWith("Assets/Vefects"))
                continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!OwnedHere(renderer) || !IsHeavyCaster(renderer, out int triangles)) continue;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                dirty = true;
                changed++;
                log.AppendLine($"{triangles,10:N0}  {path} : {PathOf(renderer.transform)}");
            }
            if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        bool sceneChanged = false;
        foreach (Renderer renderer in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (!renderer.gameObject.scene.IsValid() || !OwnedHere(renderer) || !IsHeavyCaster(renderer, out int triangles)) continue;
            Undo.RecordObject(renderer, "Stop heavy mesh casting shadows");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            EditorUtility.SetDirty(renderer);
            EditorSceneManager.MarkSceneDirty(renderer.gameObject.scene);
            sceneChanged = true;
            changed++;
            log.AppendLine($"{triangles,10:N0}  scene : {PathOf(renderer.transform)}");
        }

        Debug.Log($"Heavy shadow casters: turned shadows off on {changed} renderers." +
                  (sceneChanged ? " The scene is marked dirty; check it and save." : "") + "\n" + log);
    }

    static bool IsHeavyCaster(Renderer renderer, out int triangles)
    {
        triangles = 0;
        if (renderer.shadowCastingMode == ShadowCastingMode.Off) return false;
        MeshFilter filter = renderer.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : (renderer as SkinnedMeshRenderer)?.sharedMesh;
        if (mesh == null) return false;
        for (int i = 0; i < mesh.subMeshCount; i++)
            triangles += (int)(mesh.GetIndexCount(i) / 3);
        return triangles >= MinTriangles;
    }

    // True when this object belongs to the prefab or scene being edited, not to a nested prefab (a model instance
    // counts as owned: model assets can't be edited, so their renderers are overridden where they're placed).
    static bool OwnedHere(Renderer renderer)
    {
        GameObject nearest = PrefabUtility.GetNearestPrefabInstanceRoot(renderer.gameObject);
        if (nearest == null) return true;
        if (PrefabUtility.GetPrefabAssetType(nearest) != PrefabAssetType.Model) return false;
        // A model instance is owned here only if it isn't itself inside a nested prefab.
        Transform parent = nearest.transform.parent;
        return parent == null || PrefabUtility.GetNearestPrefabInstanceRoot(parent.gameObject) == null;
    }

    static string OwnerOf(Renderer renderer)
    {
        GameObject nearest = PrefabUtility.GetNearestPrefabInstanceRoot(renderer.gameObject);
        if (nearest == null) return "scene";
        if (PrefabUtility.GetPrefabAssetType(nearest) == PrefabAssetType.Model)
        {
            GameObject outer = nearest.transform.parent != null ? PrefabUtility.GetNearestPrefabInstanceRoot(nearest.transform.parent.gameObject) : null;
            return outer != null ? AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(outer)) : "scene (model instance)";
        }
        return AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(nearest));
    }

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent)
            path = p.name + "/" + path;
        return path;
    }
}
