using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

public static class SetupBackButton
{
    [MenuItem("Tools/Wau Flying/Setup Back Button On FloatingDecorCore")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes_dst/Wau Flying Scence.unity");

        var core = GameObject.Find("FloatingDecorCore");
        if (core == null)
        {
            Debug.LogError("FloatingDecorCore not found in Wau Flying Scence.");
            return;
        }

        var interactable = core.GetComponent<XRSimpleInteractable>();
        if (interactable == null)
        {
            interactable = core.AddComponent<XRSimpleInteractable>();
            Debug.Log("Added XRSimpleInteractable to FloatingDecorCore.");
        }

        var back = core.GetComponent<ReturnToMainMenuButton>();
        if (back == null)
        {
            back = core.AddComponent<ReturnToMainMenuButton>();
            Debug.Log("Added ReturnToMainMenuButton to FloatingDecorCore.");
        }
        back.mainMenuSceneName = "Main Menu Scence";

        EditorUtility.SetDirty(core);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Back button setup complete and scene saved.");
    }
}
