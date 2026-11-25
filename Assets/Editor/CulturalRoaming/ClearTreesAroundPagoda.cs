using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class ClearTreesAroundPagoda
{
    const string Request = "Library/CulturalRoaming/clear-pagoda-trees.request";
    static ClearTreesAroundPagoda() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var tower = root.transform.Find("Chinese Buddhist Pagoda");
            var terrain = root.GetComponentInChildren<Terrain>();
            var shrine = GameObject.Find("Bell Shrine");
            if (!tower || !terrain) throw new Exception("Pagoda or terrain not found");
            var pagodaBounds = tower.GetComponent<Renderer>().bounds;
            Bounds shrineBounds = new Bounds();
            bool hasShrine = false;
            if (shrine) foreach (var renderer in shrine.GetComponentsInChildren<Renderer>()) {
                if (!hasShrine) { shrineBounds = renderer.bounds; hasShrine = true; }
                else shrineBounds.Encapsulate(renderer.bounds);
            }
            var data = terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data, "Clear trees around pagoda");
            var remaining = new List<TreeInstance>();
            int removed = 0;
            foreach (var tree in data.treeInstances) {
                var p = terrain.transform.position + Vector3.Scale(tree.position, data.size);
                bool nearTower = Mathf.Abs(p.x-pagodaBounds.center.x) < pagodaBounds.extents.x+5f &&
                                 Mathf.Abs(p.z-pagodaBounds.center.z) < pagodaBounds.extents.z+8f;
                bool nearShrine = hasShrine && Mathf.Abs(p.x-shrineBounds.center.x) < shrineBounds.extents.x+4f &&
                                  Mathf.Abs(p.z-shrineBounds.center.z) < shrineBounds.extents.z+4f;
                if (nearTower || nearShrine) removed++; else remaining.Add(tree);
            }
            data.treeInstances = remaining.ToArray();
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveScene(root.scene);
            File.WriteAllText(Request+".result", "OK removed="+removed+" remaining="+remaining.Count);
        } catch(Exception e) { File.WriteAllText(Request+".result",e.ToString()); }
    }
}
