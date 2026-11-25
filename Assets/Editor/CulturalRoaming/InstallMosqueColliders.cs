using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InstallMosqueColliders
{
    const string Request = "Library/CulturalRoaming/install-mosque-colliders.request";
    const string Result = "Library/CulturalRoaming/install-mosque-colliders.txt";

    [InitializeOnLoadMethod]
    static void Initialize() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Open the Cultural Roaming scene first.");
            var mosque = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (!mosque) throw new Exception("Small Mosque - Preview is missing.");

            int solid = 0, doors = 0, skipped = 0;
            foreach (var filter in mosque.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.enabled || !filter.sharedMesh ||
                    filter.name.StartsWith("WGT-", StringComparison.Ordinal))
                {
                    skipped++;
                    continue;
                }

                bool door = filter.GetComponentInParent<Transform>().name == "Plane.002" ||
                            filter.GetComponentInParent<Transform>().name == "Plane.003";
                if (door)
                {
                    var box = filter.GetComponent<BoxCollider>();
                    if (!box) box = Undo.AddComponent<BoxCollider>(filter.gameObject);
                    box.center = filter.sharedMesh.bounds.center;
                    box.size = filter.sharedMesh.bounds.size;
                    box.isTrigger = false;
                    EditorUtility.SetDirty(box);
                    doors++;
                }
                else
                {
                    var mesh = filter.GetComponent<MeshCollider>();
                    if (!mesh) mesh = Undo.AddComponent<MeshCollider>(filter.gameObject);
                    mesh.sharedMesh = filter.sharedMesh;
                    mesh.convex = false;
                    mesh.isTrigger = false;
                    EditorUtility.SetDirty(mesh);
                    solid++;
                }
            }

            if (solid == 0 || doors < 2) throw new Exception($"Unexpected mosque mesh count: solid={solid}, doors={doors}.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result, $"SUCCESS\nBuilding mesh colliders: {solid}\nDoor box colliders: {doors}\nSkipped hidden or empty meshes: {skipped}\n");
        }
        catch (Exception ex)
        {
            File.WriteAllText(Result, ex.ToString());
            Debug.LogException(ex);
        }
    }
}
