using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CulturalRoamingHandsSetup
{
    [MenuItem("Tools/Cultural Roaming/Enable Virtual Hands")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
        {
            Debug.LogError("Open Cultural Roaming.unity first.");
            return;
        }

        var module = Object.FindObjectOfType<CulturalRoamingModule>();
        if (!module || !module.origin)
        {
            Debug.LogError("Cultural Roaming XR Origin was not found.");
            return;
        }

        var left = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Hands/1.8.0/HandVisualizer/Models/LeftHand.fbx");
        var right = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Hands/1.8.0/HandVisualizer/Models/RightHand.fbx");
        if (!left || !right)
        {
            Debug.LogError("XR Hands sample meshes are missing.");
            return;
        }

        var visuals = module.origin.GetComponent<ControllerHandVisuals>();
        if (!visuals) visuals = Undo.AddComponent<ControllerHandVisuals>(module.origin.gameObject);
        var serialized = new SerializedObject(visuals);
        serialized.FindProperty("leftHandMesh").objectReferenceValue = left;
        serialized.FindProperty("rightHandMesh").objectReferenceValue = right;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(visuals);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cultural Roaming: controller-following virtual hands enabled; controller input remains active.");
    }
}
