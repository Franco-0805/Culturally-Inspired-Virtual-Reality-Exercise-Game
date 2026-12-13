using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class CulturalRoamingSimulatorSetup
{
    const string SimulatorPrefab = "Assets/Samples/XR Interaction Toolkit/2.6.5/XR Device Simulator/XR Device Simulator.prefab";
    const string MenuPath = "Tools/Cultural Roaming/Enable XR Device Simulator";

    [MenuItem(MenuPath)]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
        {
            Debug.LogError("Open Cultural Roaming.unity first.");
            return;
        }

        var module = Object.FindObjectOfType<CulturalRoamingModule>();
        if (!module || !module.origin || !module.origin.Camera)
        {
            Debug.LogError("Cultural Roaming XR Origin was not found.");
            return;
        }

        // The scene had been saved with Malay active and the Hub disabled, which starts the camera
        // inside the Malay environment instead of at the track-selection area.
        module.hubArea.SetActive(true);
        module.malayArea.SetActive(false);
        module.origin.transform.SetPositionAndRotation(module.hubSpawn.position, module.hubSpawn.rotation);

        var existing = GameObject.Find("XR Device Simulator (Editor Only)");
        if (existing)
        {
            MarkEditorOnly(existing);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("XR Device Simulator is installed; Hub startup and player spawn have been reset.");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab);
        if (!prefab)
        {
            Debug.LogError("XR Device Simulator sample prefab was not found.");
            return;
        }

        var simulator = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(simulator, "Enable XR Device Simulator");
        simulator.name = "XR Device Simulator (Editor Only)";
        MarkEditorOnly(simulator);

        // The simulator UI and XR input state need the active scene camera.
        var component = simulator.GetComponent("XRDeviceSimulator");
        if (component)
        {
            var serialized = new SerializedObject(component);
            var camera = serialized.FindProperty("m_CameraTransform");
            if (camera != null) camera.objectReferenceValue = module.origin.Camera.transform;
            serialized.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("XR Device Simulator enabled for Editor Play mode only. Use WASD/mouse and the on-screen simulator controls.");
    }

    static void MarkEditorOnly(GameObject simulator)
    {
        // Unity strips tagged roots and their children from player builds.
        simulator.tag = "EditorOnly";
        PrefabUtility.RecordPrefabInstancePropertyModifications(simulator);
    }
}
