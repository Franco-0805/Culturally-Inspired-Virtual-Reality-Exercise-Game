using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class MoveLionsToRefectory {
    const string Request = "Library/CulturalRoaming/move-lions-refectory.request";
    static MoveLionsToRefectory() { EditorApplication.update += Run; }
    static void Run() {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var hall = root.transform.Find("Vegetarian Refectory");
            var group = root.transform.Find("Pagoda Stone Terrace and Steps/Guardian lions");
            if (!hall || !group) throw new Exception("Building or lions missing");
            var renderers = hall.GetComponentsInChildren<MeshRenderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) if (r.enabled) bounds.Encapsulate(r.bounds);
            var courtyard = root.transform.Find("Courtyard").GetComponent<Renderer>().bounds;
            float ground = courtyard.max.y;
            for (int i = 0; i < group.childCount; i++) {
                var lion = group.GetChild(i);
                var r = lion.GetComponentInChildren<Renderer>();
                var b = r.bounds;
                var target = new Vector3(bounds.max.x + .7f, ground, hall.position.z + (i == 0 ? -4.5f : 4.5f));
                Undo.RecordObject(lion, "Move guardian lion");
                lion.position += new Vector3(target.x-b.center.x,target.y-b.min.y,target.z-b.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(lion);
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject=group.gameObject;
            File.WriteAllText(Request+".result", "OK hall="+bounds);
        } catch(Exception e) { File.WriteAllText(Request+".result",e.ToString()); }
    }
}
