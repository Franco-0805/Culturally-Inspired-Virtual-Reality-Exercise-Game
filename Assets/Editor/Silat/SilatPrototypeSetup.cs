using System.Linq;
using Silat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;

public static class SilatPrototypeSetup
{
    const string ScenePath = "Assets/Scenes_dst/Silat scene.unity";
    const string PrefabPath = "Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/Prefabs/XR Interaction Setup.prefab";
    static readonly Color Cyan = new Color(.22f, .87f, 1);
    static readonly Color Muted = new Color(.55f, .72f, .8f);

    [MenuItem("Tools/Silat/Set Up Activation In Current Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlaying)
        { Debug.LogError("Open Silat scene in Edit mode before setup."); return; }
        if (Object.FindObjectOfType<SilatActivation>())
        {
            foreach (var graphic in Object.FindObjectsOfType<SilatReticleGraphic>(true))
            {
                if (!graphic.GetComponent<CanvasRenderer>()) Undo.AddComponent<CanvasRenderer>(graphic.gameObject);
                graphic.SetAllDirty();
            }
            var hint = GameObject.Find("Editor Controls");
            if (hint)
            {
                var text = hint.GetComponentInChildren<TMP_Text>();
                Undo.RecordObject(text, "Improve desktop instructions");
                text.fontSize = 25;
                text.text = "Q + mouse: LEFT HAND     /     E + mouse: RIGHT HAND\nRelease to park a hand. Scroll + Q / E: adjust depth.";
                EditorUtility.SetDirty(text);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Silat visuals refreshed; existing configuration preserved."); return;
        }
        GameObject floor = scene.GetRootGameObjects().FirstOrDefault(x => x.name == "floor");
        if (!floor) { Debug.LogError("Silat floor was not found."); return; }
        Renderer[] floorRenderers = floor.GetComponentsInChildren<Renderer>();
        if (floorRenderers.Length == 0) return;
        Bounds bounds = floorRenderers[0].bounds;
        foreach (var r in floorRenderers) bounds.Encapsulate(r.bounds);
        Vector3 spawn = new Vector3(bounds.center.x, bounds.max.y + .015f, bounds.center.z - .8f);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab) { Debug.LogError("XRI Starter Assets prefab missing."); return; }
        var oldCamera = Camera.main;
        if (oldCamera) { Undo.RecordObject(oldCamera.gameObject, "Disable original camera"); oldCamera.gameObject.SetActive(false); }
        GameObject setup = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        setup.name = "Silat XR Interaction Setup";
        Undo.RegisterCreatedObjectUndo(setup, "Add Silat XR setup");
        XROrigin origin = setup.GetComponentInChildren<XROrigin>();
        origin.transform.SetPositionAndRotation(spawn, Quaternion.identity);
        origin.CameraYOffset = 1.65f;
        origin.CameraFloorOffsetObject.transform.localPosition = Vector3.up * 1.65f;
        Camera camera = origin.Camera;
        camera.nearClipPlane = .03f;
        camera.farClipPlane = 150;
        var controllers = origin.GetComponentsInChildren<ActionBasedController>();
        var left = controllers.First(x => x.name.Contains("Left"));
        var right = controllers.First(x => x.name.Contains("Right"));

        GameObject root = new GameObject("Silat Activation Station");
        Undo.RegisterCreatedObjectUndo(root, "Add activation station");
        var station = root.AddComponent<SilatActivation>();
        station.head = camera.transform;
        station.leftController = left;
        station.rightController = right;
        var preview = root.AddComponent<SilatDesktopPreview>();
        preview.activation = station;
        preview.viewCamera = camera;
        preview.rig = origin.transform;

        Vector3 eye = spawn + Vector3.up * 1.65f;
        var panel = WorldCanvas("Floating Start Panel", root.transform, new Vector2(900, 440), .0015f);
        panel.transform.position = eye + new Vector3(0, .22f, 1.7f);
        panel.worldCamera = camera;
        panel.gameObject.AddComponent<GraphicRaycaster>();
        panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        station.panel = panel.transform;
        var background = Box("Glass Backplate", panel.transform, Vector2.zero, new Vector2(900, 440), new Color(.018f, .047f, .074f, .97f));
        background.raycastTarget = true;
        Box("Top Light", panel.transform, new Vector2(0, 219), new Vector2(900, 3), Cyan);
        Box("Bottom Light", panel.transform, new Vector2(0, -219), new Vector2(900, 3), Cyan * .7f);
        Box("Left Accent", panel.transform, new Vector2(-448, 0), new Vector2(3, 440), Cyan);
        Box("Right Accent", panel.transform, new Vector2(448, 0), new Vector2(3, 440), Cyan);
        Label("Eyebrow", panel.transform, "S I L A T   /   TRAINING SYSTEM", new Vector2(0, 174), new Vector2(820, 30), 19, Muted);
        station.title = Label("Title", panel.transform, "SILAT", new Vector2(0, 100), new Vector2(840, 95), 68, Color.white);
        station.instruction = Label("Instruction", panel.transform, "Find your stance. Begin your training.", new Vector2(0, 25), new Vector2(840, 55), 25, new Color(.8f, .91f, .95f));
        station.progressLabel = Label("Progress Label", panel.transform, "READY TO BEGIN", new Vector2(0, -36), new Vector2(800, 35), 19, Cyan);
        Image track = Box("Progress Track", panel.transform, new Vector2(0, -66), new Vector2(720, 9), new Color(.09f, .18f, .23f));
        Image fill = Box("Progress Fill", track.transform, Vector2.zero, Vector2.zero, Cyan);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        station.progressFill = fill;
        var buttonImage = Box("Start Button", panel.transform, new Vector2(0, -137), new Vector2(350, 64), new Color(.08f, .35f, .44f));
        buttonImage.raycastTarget = true;
        station.startButton = buttonImage.gameObject.AddComponent<Button>();
        station.startButton.targetGraphic = buttonImage;
        var colors = station.startButton.colors;
        colors.highlightedColor = new Color(.6f, 1, 1);
        colors.pressedColor = new Color(.3f, .75f, .85f);
        station.startButton.colors = colors;
        station.buttonLabel = Label("Button Label", buttonImage.transform, "START", Vector2.zero, new Vector2(340, 60), 27, Color.white);
        Label("Footer", panel.transform, "POSITION  /  FOCUS  /  CONTROL", new Vector2(0, -195), new Vector2(800, 24), 15, Muted);

        station.leftTarget = Reticle("Left Hand Target", root.transform, "L", Cyan, .21f);
        station.rightTarget = Reticle("Right Hand Target", root.transform, "R", new Color(.65f, .58f, 1), .21f);
        station.leftTarget.transform.position = eye + station.leftOffset;
        station.rightTarget.transform.position = eye + station.rightOffset;
        Reticle("Left Hand Cursor", left.transform, "+", Cyan, .045f);
        Reticle("Right Hand Cursor", right.transform, "+", new Color(.65f, .58f, 1), .045f);

        var hints = WorldCanvas("Editor Controls", root.transform, new Vector2(950, 55), .0012f);
        hints.transform.position = eye + new Vector3(0, -.43f, 1.7f);
        hints.gameObject.tag = "EditorOnly";
        Label("Hint", hints.transform, "DESKTOP PREVIEW   |   Q + mouse: left hand   /   E + mouse: right hand\nRelease to park a hand. Scroll while holding Q / E to adjust depth.", Vector2.zero, new Vector2(950, 65), 18, Color.white);
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Silat setup complete. Floor bounds: {bounds}; player spawn: {spawn}. Saved {scene.path}");
    }

    static Canvas WorldCanvas(string name, Transform parent, Vector2 size, float scale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        go.GetComponent<RectTransform>().sizeDelta = size;
        go.transform.localScale = Vector3.one * scale;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        return canvas;
    }

    static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = size; rt.anchoredPosition = position;
        var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }

    static TMP_Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = size; rt.anchoredPosition = position;
        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        label.text = text; label.fontSize = fontSize; label.color = color;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        return label;
    }

    static SilatReticleGraphic Reticle(string name, Transform parent, string text, Color color, float size)
    {
        var canvas = WorldCanvas(name, parent, new Vector2(200, 200), size / 200);
        var graphic = canvas.gameObject.AddComponent<SilatReticleGraphic>();
        graphic.color = color; graphic.raycastTarget = false;
        Label("Hand Label", canvas.transform, text, Vector2.zero, new Vector2(80, 70), 40, color);
        return graphic;
    }
}
