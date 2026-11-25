using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FixMalayFoliageGrounding
{
    static FixMalayFoliageGrounding() { EditorApplication.update += Run; }
    static void Run()
    {
        const string request = "Library/fix-malay-foliage.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Apply(); }
        catch (Exception e) { File.WriteAllText("Library/fix-malay-foliage.txt", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Cultural Roaming/Ground Island Plants")]
    static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Open Cultural Roaming first.");
        var terrain = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Terrain>(true))
            .FirstOrDefault(t => t.name == "Malay Island - Sculptable Terrain");
        if (!terrain || !terrain.terrainData) throw new Exception("Island terrain missing.");
        var terrainPosition = terrain.transform.position;
        var size = terrain.terrainData.size;
        var roots = new[] { terrain.transform.parent.Find("Malay Terrain Vegetation"), terrain.transform.parent.Find("Natural Groundcover - replaces planter beds") };
        var report = new StringBuilder();
        int checkedCount = 0, moved = 0, skipped = 0;
        float maxError = 0;
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ground Island Plants");
        foreach (var root in roots)
        {
            if (!root) continue;
            foreach (Transform plant in root)
            {
                var renderers = plant.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
                var p = plant.position;
                if (renderers.Length == 0 || p.x < terrainPosition.x || p.z < terrainPosition.z || p.x > terrainPosition.x + size.x || p.z > terrainPosition.z + size.z)
                { skipped++; report.AppendLine("SKIPPED: " + plant.name); continue; }
                // Start from the actual mesh bottom, not the ground: floating plants need a negative delta.
                float bottom = renderers.Min(r => r.bounds.min.y);
                float ground = terrain.SampleHeight(p) + terrainPosition.y;
                float delta = ground - bottom;
                if (Mathf.Abs(delta) > .001f)
                {
                    Undo.RecordObject(plant, "Ground Island Plants");
                    plant.position = p + Vector3.up * delta;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(plant);
                    moved++;
                }
                float error = Mathf.Abs(renderers.Min(r => r.bounds.min.y) - ground);
                maxError = Mathf.Max(maxError, error);
                checkedCount++;
                report.AppendLine($"{plant.name}: shift={delta:F4}m; bottom error={error:F6}m; ground={ground:F4}");
            }
        }
        Undo.CollapseUndoOperations(undoGroup);
        if (checkedCount == 0 || maxError > .002f) throw new Exception("Grounding verification failed: " + report);
        if (moved > 0) EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed.");
        report.Insert(0, $"SUCCESS checked={checkedCount}; moved={moved}; skipped={skipped}; max bottom error={maxError:F6}m; terrain unchanged at {terrainPosition}\n");
        File.WriteAllText("Library/fix-malay-foliage.txt", report.ToString());
        Debug.Log(report.ToString());
        SceneView.RepaintAll();
    }
}
