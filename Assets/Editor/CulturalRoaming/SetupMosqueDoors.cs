using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupMosqueDoors
{
    const string Request = "Library/CulturalRoaming/setup-mosque-doors.request";
    const string Result = "Library/CulturalRoaming/setup-mosque-doors.txt";
    const string RepairRequest = "Library/CulturalRoaming/repair-mosque-doors.request";
    const string RepairResult = "Library/CulturalRoaming/repair-mosque-doors.txt";

    [InitializeOnLoadMethod]
    static void Initialize() { EditorApplication.delayCall += Run; EditorApplication.delayCall += Repair; }

    static void Repair()
    {
        if (!File.Exists(RepairRequest)) return;
        File.Delete(RepairRequest);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Cultural Roaming scene is not active.");
            var all = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            var doorRoot = all.FirstOrDefault(t => t.name == "Small Mosque - Preview");
            var behavior = doorRoot ? doorRoot.GetComponent<MosqueAutoDoor>() : null;
            var module = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CulturalRoaming.CulturalRoamingModule>(true)).FirstOrDefault();
            if (!behavior || !module || !module.origin || !module.origin.Camera)
                throw new Exception("Door behavior or Cultural Roaming XR camera is missing.");
            Undo.RecordObject(behavior, "Connect mosque doors to XR camera");
            behavior.ConfigurePlayer(module.origin.Camera);
            EditorUtility.SetDirty(behavior);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(RepairResult,
                "SUCCESS\nXR camera: " + module.origin.Camera.name +
                "\nCamera tag: " + module.origin.Camera.tag +
                "\nOpen: 4m\nClose: 5m\n");
        }
        catch (Exception ex)
        {
            File.WriteAllText(RepairResult, ex.ToString());
            Debug.LogException(ex);
        }
    }

    static void Run()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Cultural Roaming scene is not active.");
            var root = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (!root) throw new Exception("Small Mosque - Preview is missing.");
            if (root.GetComponent<MosqueAutoDoor>())
                throw new Exception("Mosque doors are already configured.");

            var first = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Plane.002");
            var second = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Plane.003");
            if (!first || !second) throw new Exception("Plane.002 or Plane.003 was not found.");
            var firstRenderer = first.GetComponent<Renderer>();
            var secondRenderer = second.GetComponent<Renderer>();
            if (!firstRenderer || !secondRenderer) throw new Exception("One of the door meshes has no renderer.");
            var a = firstRenderer.bounds;
            var b = secondRenderer.bounds;
            if (Mathf.Abs(a.center.x - b.center.x) > .2f || Mathf.Abs(a.center.y - b.center.y) > .2f)
                throw new Exception("The meshes do not appear to be paired door panels.");

            var firstPivot = MakePivot(first, "Mosque Door Hinge A", new Vector3(a.center.x, a.min.y, a.min.z));
            var secondPivot = MakePivot(second, "Mosque Door Hinge B", new Vector3(b.center.x, b.min.y, b.max.z));
            var behavior = Undo.AddComponent<MosqueAutoDoor>(root.gameObject);
            behavior.Configure(firstPivot, secondPivot);
            EditorUtility.SetDirty(behavior);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result,
                "SUCCESS\nFirst door: " + a + "\nSecond door: " + b +
                "\nFirst hinge: " + firstPivot.position.ToString("F2") +
                "\nSecond hinge: " + secondPivot.position.ToString("F2") + "\n");
        }
        catch (Exception ex)
        {
            File.WriteAllText(Result, ex.ToString());
            Debug.LogException(ex);
        }
    }

    static Transform MakePivot(Transform door, string name, Vector3 worldPosition)
    {
        var parent = door.parent;
        var pivot = new GameObject(name).transform;
        Undo.RegisterCreatedObjectUndo(pivot.gameObject, "Add mosque door hinge");
        pivot.SetParent(parent, true);
        pivot.position = worldPosition;
        pivot.rotation = Quaternion.identity;
        pivot.localScale = Vector3.one;
        Undo.SetTransformParent(door, pivot, "Attach mosque door to hinge");
        return pivot;
    }
}
