#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

public class AddScenesToBuild
{
    public static void Execute()
    {
        // 获取当前 Build Settings 中的场景
        List<EditorBuildSettingsScene> editorBuildSettingsScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        
        // 我们需要添加的场景路径
        string[] scenesToAdd = new string[]
        {
            "Assets/Scenes_dst/Main Menu Scence.unity",
            "Assets/Scenes_dst/Wau Flying Scence.unity",
            "Assets/Scenes_dst/DragonBoat.unity"
        };

        bool changed = editorBuildSettingsScenes.RemoveAll(s => s.path == "Assets/Scenes_dst/Dragon Boat Scenes.unity" && !File.Exists(s.path)) > 0;

        foreach (string scenePath in scenesToAdd)
        {
            if (!File.Exists(scenePath)) continue;
            bool exists = false;
            foreach (var scene in editorBuildSettingsScenes)
            {
                if (scene.path == scenePath)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                editorBuildSettingsScenes.Add(new EditorBuildSettingsScene(scenePath, true));
                changed = true;
                Debug.Log($"Added {scenePath} to Build Settings.");
            }
        }

        if (changed)
        {
            EditorBuildSettings.scenes = editorBuildSettingsScenes.ToArray();
            Debug.Log("Build Settings updated successfully.");
        }
        else
        {
            Debug.Log("Scenes are already in Build Settings.");
        }
    }
}

#endif
