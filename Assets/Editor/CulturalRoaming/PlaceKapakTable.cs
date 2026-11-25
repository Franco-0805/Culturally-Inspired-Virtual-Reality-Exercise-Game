using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlaceKapakTable
{
    [InitializeOnLoadMethod]
    static void Init() { EditorApplication.delayCall += Run; }
    static Bounds Measure(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) throw new Exception("Table has no renderers.");
        var b = rs[0].bounds;
        foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }
    static void Run()
    {
        const string request = "Library/CulturalRoaming/place-kapak-table.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Wrong active scene.");
            var area = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "Traditional Throwing Area");
            if (area.Find("Kapak Kecil Table")) throw new Exception("Table already exists.");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/external resource/table/source/meja.fbx");
            if (!asset) throw new Exception("Table model not found.");
            var table = (GameObject)PrefabUtility.InstantiatePrefab(asset, area);
            Undo.RegisterCreatedObjectUndo(table, "Place Kapak Kecil table");
            table.name = "Kapak Kecil Table";
            table.transform.localPosition = new Vector3(0, 0, -4.5f);
            table.transform.localRotation = Quaternion.identity;
            var b = Measure(table);
            if (b.size.y <= 0.001f) throw new Exception("Invalid table height.");
            table.transform.localScale *= 0.8f / b.size.y;
            b = Measure(table);
            if (b.size.z > b.size.x) table.transform.localRotation = Quaternion.Euler(0,90,0);
            b = Measure(table);
            var desired = area.TransformPoint(new Vector3(0,0.025f,-4.5f));
            table.transform.position += new Vector3(desired.x-b.center.x, desired.y-b.min.y, desired.z-b.center.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(table.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(table);
            Selection.activeGameObject = table;
            var view = SceneView.lastActiveSceneView;
            if (view) view.LookAt(area.TransformPoint(new Vector3(0,1,-1)), Quaternion.Euler(22,0,0), 12f);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed.");
            File.WriteAllText("Library/CulturalRoaming/place-kapak-table.txt", "SUCCESS\nPosition: " + table.transform.position + "\nBounds: " + Measure(table) + "\nMaterials: " + string.Join(",", table.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Select(m=>m?m.name:"MISSING")));
        }
        catch(Exception e) { File.WriteAllText("Library/CulturalRoaming/place-kapak-table.txt",e.ToString()); Debug.LogException(e); }
    }
}
