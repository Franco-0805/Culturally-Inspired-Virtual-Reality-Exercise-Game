using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class PagodaRaisedTerrain
{
    const string Request = "Library/CulturalRoaming/pagoda-raised-terrain.request";
    static PagodaRaisedTerrain() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var baseGroup = root.transform.Find("Pagoda fitted stone base");
            var foundation = root.transform.Find("Chinese Buddhist Pagoda").GetComponent<Renderer>().bounds; foundation.center = new Vector3(foundation.center.x, foundation.min.y - 0.5f, foundation.center.z); foundation.size = new Vector3(foundation.size.x, 1f, foundation.size.z);
            var terrain = root.GetComponentInChildren<Terrain>();
            var data = terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data, "Raise pagoda terrain");
            int n = data.heightmapResolution;
            var heights = data.GetHeights(0, 0, n, n);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) {
                float worldX = terrain.transform.position.x + x * data.size.x / (n - 1);
                float worldZ = terrain.transform.position.z + z * data.size.z / (n - 1);
                float dx = Mathf.Abs(worldX - foundation.center.x);
                float dz = Mathf.Abs(worldZ - foundation.center.z);
                float outside = Mathf.Max(dx - foundation.extents.x, dz - foundation.extents.z);
                float blend = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 5, outside));
                heights[z,x] = Mathf.Lerp(heights[z,x], (foundation.max.y - terrain.transform.position.y) / data.size.y, blend);
            }
            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
            if (baseGroup) Undo.DestroyObjectImmediate(baseGroup.gameObject);
            EditorSceneManager.MarkSceneDirty(root.scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(root.scene);
            File.WriteAllText(Request + ".result", "OK plateau height=" + foundation.max.y);
        } catch (Exception e) { File.WriteAllText(Request + ".result", e.ToString()); }
    }
}
