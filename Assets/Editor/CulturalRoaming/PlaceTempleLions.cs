using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class PlaceTempleLions
{
    const string Request = "Library/CulturalRoaming/place-temple-lions.request";
    static PlaceTempleLions() { EditorApplication.update += Place; }
    static void Place()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var terrace = root.transform.Find("Pagoda Stone Terrace and Steps");
            var step = terrace.Find("Approach step 1");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/GuardianLion/GuardianLion.fbx");
            if (!step || !prefab) throw new Exception("Temple steps or lion model not found");
            if (terrace.Find("Guardian lions")) throw new Exception("Guardian lions already exist");
            var group = new GameObject("Guardian lions");
            group.transform.SetParent(terrace, false);
            Undo.RegisterCreatedObjectUndo(group, "Place guardian lions");
            var ground = step.position.y - step.lossyScale.y / 2;
            foreach (int side in new[] { -1, 1 }) {
                var lion = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                lion.name = side < 0 ? "Guardian lion left" : "Guardian lion right";
                var renderers = lion.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) throw new Exception("Lion has no renderer");
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                lion.transform.localScale *= 2f / bounds.size.y;
                // Recalculate after updating transforms.
                Physics.SyncTransforms();
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Vector3 destination = step.position + new Vector3(side * 4f, 0, -.8f);
                destination.y = ground;
                lion.transform.position += new Vector3(destination.x - bounds.center.x, destination.y - bounds.min.y, destination.z - bounds.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(lion.transform);
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject = group;
            File.WriteAllText(Request + ".result", "OK");
        } catch (Exception e) { File.WriteAllText(Request + ".result", e.ToString()); Debug.LogException(e); }
    }
}
