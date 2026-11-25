using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SilatWarmupSetup
{
    [MenuItem("Tools/Silat/Preview Warm-up In Play Mode")]
    public static void Preview()
    {
        if (!EditorApplication.isPlaying) return;
        var station = Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.handVisuals) return;
        station.ResetSession();
        station.DesktopPreview = true;
        station.SendMessage("OnApplicationFocus", true);
        station.leftController.enableInputTracking = false;
        station.rightController.enableInputTracking = false;
        var yaw = Quaternion.Euler(0, station.head.eulerAngles.y, 0);
        station.leftController.transform.SetPositionAndRotation(station.head.position + yaw * new Vector3(-.25f, -.2f, .55f), yaw);
        station.rightController.transform.SetPositionAndRotation(station.head.position + yaw * new Vector3(.25f, -.2f, .55f), yaw);
        station.startButton.gameObject.SetActive(false);
        station.SendMessage("BeginWarmup");
        // Hold this preview for visual inspection; stopping Play restores saved controls.
        station.coach.Paused = true;
    }
    [MenuItem("Tools/Silat/Set Up Warm-up Hands")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes_dst/Silat scene.unity") return;
        var station = Object.FindObjectOfType<SilatActivation>();
        if (!station) return;
        if (!File.Exists("Library/SilatBeforeWarmup.unity"))
            EditorSceneManager.SaveScene(scene, "Library/SilatBeforeWarmup.unity", true);
        var visuals = station.GetComponent<SilatHandVisuals>();
        if (!visuals) visuals = Undo.AddComponent<SilatHandVisuals>(station.gameObject);
        Undo.RecordObject(station, "Configure warm-up");
        Undo.RecordObject(visuals, "Configure hologram hands");
        station.coach = Object.FindObjectOfType<SilatCoachPlayback>();
        station.handVisuals = visuals;
        station.warmupSpeed = .65f;
        visuals.station = station;
        if (!AssetDatabase.IsValidFolder("Assets/Silat/Hands")) AssetDatabase.CreateFolder("Assets/Silat", "Hands");
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Silat/Hands/HologramHand.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, "Assets/Silat/Hands/HologramHand.mat");
        }
        material.color = new Color(.55f, .55f, .55f, .85f);
        material.SetFloat("_Mode", 3);
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        material.SetFloat("_Glossiness", .3f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(.035f,.035f,.035f));
        material.renderQueue = 3000;
        if (!visuals.leftHand) visuals.leftHand = CreateHand(station.leftController.transform, true, material);
        if (!visuals.rightHand) visuals.rightHand = CreateHand(station.rightController.transform, false, material);
        if (!visuals.leftHand || !visuals.rightHand) { Debug.LogError("XR Hands model assets are missing."); return; }
        visuals.leftControllerMeshes = ControllerMeshes(station.leftController.transform, visuals.leftHand.transform);
        visuals.rightControllerMeshes = ControllerMeshes(station.rightController.transform, visuals.rightHand.transform);
        EditorUtility.SetDirty(material);
        EditorUtility.SetDirty(visuals);
        EditorUtility.SetDirty(station);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = station.gameObject;
        Debug.Log("Silat warm-up configured: 0.65x clip speed, transparent controller-driven hands.");
    }
    static Renderer[] ControllerMeshes(Transform controller, Transform hand)
    {
        return controller.GetComponentsInChildren<Renderer>(true)
            .Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.transform.IsChildOf(hand))
            .ToArray();
    }
    static GameObject CreateHand(Transform controller, bool left, Material material)
    {
        string side = left ? "Left" : "Right";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Samples/XR Hands/1.8.0/HandVisualizer/Models/{side}Hand.fbx");
        if (!source) return null;
        var wrapper = new GameObject(side + " Hologram Hand");
        Undo.RegisterCreatedObjectUndo(wrapper, "Create hologram hand");
        wrapper.transform.SetParent(controller, false);
        var model = Object.Instantiate(source, wrapper.transform, false);
        model.name = side + " Hand Mesh";
        var bones = model.GetComponentsInChildren<Transform>();
        var wrist = bones.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("wrist"));
        var middle = bones.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("middle") && t.name.ToLowerInvariant().Contains("proximal"));
        if (wrist && middle)
        {
            var forward = middle.position - wrist.position;
            model.transform.rotation = Quaternion.FromToRotation(forward, controller.forward) * model.transform.rotation;
            model.transform.position += controller.position - wrist.position;
        }
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
        }
        Debug.Log(side + " hand bones: " + string.Join(", ", bones.Select(t => t.name)));
        foreach (var renderer in model.GetComponentsInChildren<Renderer>()) Debug.Log(side + " hand bounds: " + renderer.bounds);
        wrapper.SetActive(false);
        return wrapper;
    }
}
