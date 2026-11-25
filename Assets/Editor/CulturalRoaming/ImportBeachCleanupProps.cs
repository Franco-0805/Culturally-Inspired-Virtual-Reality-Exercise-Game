using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ImportBeachCleanupProps
{
    const string ScenePath = "Assets/Scenes_dst/Cultural Roaming.unity";
    const string CleanupPath = "Assets/CulturalRoaming/Imported/TrashBin/source/trash bin.fbx";
    const string CansPath = "Assets/CulturalRoaming/Imported/Cans/source/All_Cans.fbx";

    [InitializeOnLoadMethod]
    static void RunRequestedPlacement()
    {
        EditorApplication.delayCall += () =>
        {
            const string request = "Library/CulturalRoaming/place_cleanup_props.request";
            if (!System.IO.File.Exists(request)) return;
            System.IO.File.Delete(request);
            try { Place(); }
            catch (Exception e) { Debug.LogException(e); }
        };
    }

    [MenuItem("Tools/Cultural Roaming/Place Cleanup Props")]
    static void Place()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var area = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "Beach Cleanup Area");
        if (!area) throw new Exception("Beach Cleanup Area was not found in the Cultural Roaming scene.");

        foreach (var old in area.Cast<Transform>().Where(t => t.name == "Rubbish Bin - Imported" || t.name == "Cans - Imported").ToArray())
            Undo.DestroyObjectImmediate(old.gameObject);

        var binAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CleanupPath);
        var cansAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CansPath);
        if (!binAsset || !cansAsset) throw new Exception("Unity could not load one or both imported FBX models.");

        var bin = (GameObject)PrefabUtility.InstantiatePrefab(binAsset, area);
        bin.name = "Rubbish Bin - Imported";
        bin.transform.localPosition = new Vector3(4.4f, 0, -1.2f);
        FitHeight(bin.transform, 0.9f);
        var binBounds = BoundsOf(bin.transform);
        bin.transform.position += Vector3.up * -binBounds.min.y;
        if (!bin.GetComponentInChildren<Collider>())
        {
            var collider = bin.AddComponent<BoxCollider>();
            var localBounds = BoundsOfInLocalSpace(bin.transform);
            collider.center = localBounds.center;
            collider.size = localBounds.size;
        }

        var cans = (GameObject)PrefabUtility.InstantiatePrefab(cansAsset, area);
        cans.name = "Cans - Imported";
        cans.transform.localPosition = new Vector3(2.6f, 0.15f, 2.1f);
        var renderers = cans.GetComponentsInChildren<Renderer>(true);
        var chosen = new[] { "coke", "pepsi", "redbull" }
            .Select(key => renderers.FirstOrDefault(r => r.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0))
            .Where(r => r != null).Distinct().ToArray();
        if (chosen.Length == 0) chosen = renderers.Take(3).ToArray();
        foreach (var renderer in renderers) renderer.enabled = chosen.Contains(renderer);

        // Keep three recognizable cans from the source collection and scatter them near the bins.
        for (int i = 0; i < chosen.Length; i++)
        {
            var renderer = chosen[i];
            var bounds = renderer.bounds;
            var scale = 0.19f / Mathf.Max(bounds.size.y, 0.001f);
            renderer.transform.localScale *= scale;
            renderer.transform.rotation = Quaternion.Euler(0, i * 63f, 90f);
            bounds = renderer.bounds;
            var localTarget = new Vector3(1.0f + i * 0.55f, bounds.extents.y, 1.1f + (i % 2) * 0.5f);
            var worldTarget = area.TransformPoint(localTarget);
            renderer.transform.position += worldTarget - renderer.bounds.center;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (SceneView.lastActiveSceneView)
        {
            var view = SceneView.lastActiveSceneView;
            view.pivot = area.position + new Vector3(1.5f, 0, 1.5f);
            view.rotation = Quaternion.Euler(35, 0, 0);
            view.size = 5f;
            view.Repaint();
        }
        Debug.Log($"Placed the rubbish bin and {chosen.Length} can models in Beach Cleanup Area.");
    }

    static void FitHeight(Transform root, float height)
    {
        var bounds = BoundsOf(root);
        if (bounds.size.y > 0.001f) root.localScale *= height / bounds.size.y;
    }

    static Bounds BoundsOf(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(root.position, Vector3.one * 0.1f);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static Bounds BoundsOfInLocalSpace(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.1f);
        var corners = Corners(renderers[0].bounds);
        var bounds = new Bounds(root.InverseTransformPoint(corners[0]), Vector3.zero);
        foreach (var renderer in renderers)
            foreach (var corner in Corners(renderer.bounds)) bounds.Encapsulate(root.InverseTransformPoint(corner));
        return bounds;
    }

    static Vector3[] Corners(Bounds b) => new[]
    {
        new Vector3(b.min.x,b.min.y,b.min.z), new Vector3(b.min.x,b.min.y,b.max.z),
        new Vector3(b.min.x,b.max.y,b.min.z), new Vector3(b.min.x,b.max.y,b.max.z),
        new Vector3(b.max.x,b.min.y,b.min.z), new Vector3(b.max.x,b.min.y,b.max.z),
        new Vector3(b.max.x,b.max.y,b.min.z), new Vector3(b.max.x,b.max.y,b.max.z)
    };
}
