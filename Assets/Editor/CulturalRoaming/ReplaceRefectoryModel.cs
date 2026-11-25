using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class ReplaceRefectoryModel {
    const string Request = "Library/CulturalRoaming/replace-refectory.request";
    static ReplaceRefectoryModel() { EditorApplication.update += Run; }
    static void Run() {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var hall = root.transform.Find("Vegetarian Refectory");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/Chinese_Building_Colored.fbx");
            if (!prefab || !hall || !hall.Find("Roof slope")) throw new Exception("Missing FBX or original hall");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hall);
            Undo.RegisterCreatedObjectUndo(model, "Replace refectory");
            var plane = Array.Find(model.GetComponentsInChildren<MeshRenderer>(), r => r.name == "Plane");
            if (plane) plane.enabled = false;
            var renderers = Array.FindAll(model.GetComponentsInChildren<MeshRenderer>(), r => r.enabled);
            Bounds Measure() {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                return bounds;
            }
            var hinges = Array.FindAll(model.GetComponentsInChildren<Transform>(), t => t.name.StartsWith("Door hinge"));
            if (hinges.Length > 0) {
                var forward = Vector3.ProjectOnPlane(hinges[0].position - Measure().center, Vector3.up);
                if (forward.sqrMagnitude > .01f) model.transform.Rotate(Vector3.up, Vector3.SignedAngle(forward,Vector3.right,Vector3.up), Space.World);
            }
            var b = Measure();
            model.transform.position += hall.position - new Vector3(b.center.x,b.min.y,b.center.z);
            for (int i=hall.childCount-1;i>=0;i--) {
                var child=hall.GetChild(i);
                if (child != model.transform && Array.IndexOf(new[]{"Stone foundation","Timber column","Roof slope","Back wall","Side wall"},child.name)>=0) Undo.DestroyObjectImmediate(child.gameObject);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            if(plane) PrefabUtility.RecordPrefabInstancePropertyModifications(plane);
            EditorSceneManager.MarkSceneDirty(hall.gameObject.scene);
            if(!EditorSceneManager.SaveScene(hall.gameObject.scene)) throw new Exception("Scene save failed");
            Selection.activeGameObject=model;
            File.WriteAllText(Request+".result","Saved "+Measure());
        } catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
    }
}
