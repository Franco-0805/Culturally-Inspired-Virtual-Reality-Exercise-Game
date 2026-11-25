using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class GuardMosqueDoorWall
{
    const string Request = "Library/CulturalRoaming/guard-mosque-door-wall.request";
    const string Result = "Library/CulturalRoaming/guard-mosque-door-wall.txt";
    static GuardMosqueDoorWall() { EditorApplication.update += Run; }

    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Open the Cultural Roaming scene.");
            var mosque = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (!mosque) throw new Exception("Mosque missing.");
            var first = mosque.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Plane.002");
            var second = mosque.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Plane.003");
            var wall = mosque.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Cube.001");
            if (!first || !second || !wall) throw new Exception("Door panels or adjoining wall missing.");

            var doorMin = Mathf.Min(first.bounds.min.z, second.bounds.min.z);
            var doorMax = Mathf.Max(first.bounds.max.z, second.bounds.max.z);
            var wallMin = wall.bounds.min.z;
            var wallMax = wall.bounds.max.z;
            if (wallMin >= doorMin - .25f || wallMax <= doorMax + .25f)
                throw new Exception("Wall and door bounds do not form the expected opening.");
            var old = mosque.Find("Mosque Door Wall Guards");
            if (old) Undo.DestroyObjectImmediate(old.gameObject);
            var parent = new GameObject("Mosque Door Wall Guards").transform;
            Undo.RegisterCreatedObjectUndo(parent.gameObject, "Guard mosque door wall");
            parent.SetParent(mosque, false);
            parent.localPosition = Vector3.zero;
            parent.localRotation = Quaternion.identity;
            parent.localScale = Vector3.one;

            float x = (first.bounds.center.x + second.bounds.center.x) * .5f;
            float y = (first.bounds.center.y + second.bounds.center.y) * .5f;
            float height = Mathf.Max(first.bounds.size.y, second.bounds.size.y) + .05f;
            Create(parent, "Wall beside door A", x, y, wallMin, doorMin - .07f, height);
            Create(parent, "Wall beside door B", x, y, doorMax + .07f, wallMax, height);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result, $"SUCCESS\nDoor opening Z: {doorMin:F3} to {doorMax:F3}\nWall guard Z: {wallMin:F3} to {wallMax:F3}\nTwo solid guard colliders installed.\n");
        }
        catch (Exception ex) { File.WriteAllText(Result, ex.ToString()); Debug.LogException(ex); }
    }

    static void Create(Transform parent, string name, float x, float y, float minZ, float maxZ, float height)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add mosque wall collider");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, (minZ + maxZ) * .5f);
        go.transform.rotation = Quaternion.identity;
        var collider = go.AddComponent<BoxCollider>();
        var scale = go.transform.lossyScale;
        collider.size = new Vector3(1.1f / scale.x, height / scale.y, (maxZ - minZ) / scale.z);
        collider.isTrigger = false;
    }
}
