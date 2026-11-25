using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class InstallPrayerMatArea
{
    const string Request = "Library/CulturalRoaming/install-prayer-mat.request";
    const string Result = "Library/CulturalRoaming/install-prayer-mat.txt";
    static InstallPrayerMatArea() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Open Cultural Roaming scene first.");
            var mosque = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (!mosque) throw new Exception("Mosque missing.");
            var carpet = mosque.GetComponentsInChildren<Transform>(true)
                .SingleOrDefault(t => t.name == "Persian Malayer Carpet");
            if (!carpet) throw new Exception("Prayer carpet missing or ambiguous.");
            var area = carpet.GetComponent<PrayerMatArea>();
            if (!area) area = Undo.AddComponent<PrayerMatArea>(carpet.gameObject);
            var module = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CulturalRoamingModule>(true)).FirstOrDefault();
            if (!module || !module.origin) throw new Exception("XR player missing.");
            var serialized = new SerializedObject(area);
            serialized.FindProperty("player").objectReferenceValue = module.origin;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result, "SUCCESS\nCarpet: " + carpet.name + "\nXR player: " + module.origin.name + "\n");
        }
        catch (Exception ex) { File.WriteAllText(Result, ex.ToString()); Debug.LogException(ex); }
    }
}
