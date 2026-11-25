using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ImproveWelcomeArea
{
    [InitializeOnLoadMethod]
    static void InstallWhenRequested()
    {
        EditorApplication.delayCall += () =>
        {
            var request = "Library/CulturalRoaming/install-mema.request";
            if (!System.IO.File.Exists(request)) return;
            if (EditorApplication.isPlaying) return;
            System.IO.File.Delete(request);
            InstallMema();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        };
    }
    [MenuItem("Tools/Cultural Roaming/Install Mema Welcome")]
    public static void InstallMema()
    {
        var module = Object.FindObjectOfType<CulturalRoamingModule>(true);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/mema.fbx");
        if (EditorApplication.isPlaying || !module || !module.hubArea || !prefab) return;
        var hub = module.hubArea.transform;
        var old = hub.Find("Welcome Pavilion");
        if (!old || hub.Find("Mema Welcome Pavilion")) return;
        foreach (Transform child in old)
        {
            if (child.name == "Floor") continue;
            Undo.RecordObject(child.gameObject, "Replace welcome pavilion");
            child.gameObject.SetActive(false);
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Install welcome building");
        instance.name = "Mema Welcome Pavilion";
        instance.transform.SetParent(hub, false);
        instance.transform.localPosition = new Vector3(0, 0.03f, 2);
        instance.transform.localScale = Vector3.one * 5f;
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(collider);
        var environment = hub.Find("Welcome Environment");
        var deck = environment ? environment.Find("Wooden welcome deck") : null;
        if (deck) { Undo.RecordObject(deck.gameObject, "Hide old deck"); deck.gameObject.SetActive(false); }
        EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        Selection.activeGameObject = instance;
    }
    [MenuItem("Tools/Cultural Roaming/Inspect Mema Model")]
    public static void InspectMema()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/mema.fbx");
        if (!prefab) { Debug.LogError("mema.fbx not found"); return; }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { Object.DestroyImmediate(instance); return; }
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        var report = "Bounds: " + bounds + "\n";
        foreach (var renderer in renderers)
            report += renderer.name + " | " + renderer.bounds + " | " + string.Join(", ", System.Array.ConvertAll(renderer.sharedMaterials, m => m ? m.name : "MISSING")) + "\n";
        System.IO.File.WriteAllText("/tmp/mema-inspect.txt", report);
        var camera = new GameObject("Model preview camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.42f, .48f, .5f);
        camera.transform.position = bounds.center + new Vector3(-1, .7f, -1).normalized * Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 1.5f;
        camera.transform.LookAt(bounds.center);
        camera.farClipPlane = Mathf.Max(bounds.size.magnitude * 5, 100);
        var rt = new RenderTexture(1200, 900, 24); camera.targetTexture = rt; camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = rt;
        var texture = new Texture2D(1200, 900, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 1200, 900), 0, 0); texture.Apply();
        System.IO.File.WriteAllBytes("/tmp/mema-preview.png", texture.EncodeToPNG());
        RenderTexture.active = previous; camera.targetTexture = null;
        Object.DestroyImmediate(texture); Object.DestroyImmediate(rt); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(instance);
    }
    [MenuItem("Tools/Cultural Roaming/Replace Welcome Environment")]
    public static void ReplaceEnvironment()
    {
        var module = Object.FindObjectOfType<CulturalRoamingModule>(true);
        if (EditorApplication.isPlaying || !module || !module.hubArea || !module.malayArea) return;
        var hub = module.hubArea.transform;
        var environment = hub.Find("Welcome Environment");
        var sourceOcean = module.malayArea.transform.Find("Island Ocean - NVJOB");
        if (!environment || !sourceOcean) { Debug.LogError("Welcome environment or Malay ocean not found."); return; }
        var oldSea = environment.Find("Sea horizon");
        if (oldSea) Undo.DestroyObjectImmediate(oldSea.gameObject);
        if (!environment.Find("Welcome Ocean"))
        {
            var ocean = Object.Instantiate(sourceOcean.gameObject, environment);
            Undo.RegisterCreatedObjectUndo(ocean, "Create welcome ocean");
            ocean.name = "Welcome Ocean";
            ocean.transform.localPosition = new Vector3(0, -1.6f, 7);
            ocean.transform.localRotation = Quaternion.identity;
            ocean.SetActive(true);
        }
        EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        Debug.Log("Welcome ocean replaced with the existing Malay animated water.");
    }

    [MenuItem("Tools/Cultural Roaming/Improve Welcome Area")]
    public static void Improve()
    {
        var module = Object.FindObjectOfType<CulturalRoamingModule>(true);
        if (EditorApplication.isPlaying || !module || !module.hubArea) return;
        var hub = module.hubArea.transform;
        if (hub.Find("Welcome Environment")) return;
        var environment = new GameObject("Welcome Environment").transform;
        Undo.RegisterCreatedObjectUndo(environment.gameObject, "Improve welcome area");
        environment.SetParent(hub, false);
        var timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/PH modular_wooden_pier_planks.mat");
        var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/Sea.mat");
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/Teak.mat");
        var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/Brass.mat");
        Box(environment, "Wooden welcome deck", new Vector3(0, 0.015f, 2), new Vector3(11.5f, 0.035f, 10.5f), timber);
        Box(environment, "Sea horizon", new Vector3(0, -0.65f, 15), new Vector3(420, 0.1f, 420), water);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(environment, "Deck border", new Vector3(side * 5.65f, 0.08f, 2), new Vector3(0.18f, 0.12f, 10.5f), wood);
            for (int i = 0; i < 4; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeSingleBendedTwoSided.prefab");
                if (!prefab) continue;
                var palm = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                palm.name = "Welcome coastal palm";
                palm.transform.SetParent(environment, false);
                var renderers = palm.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                palm.transform.localScale *= (6f + i % 2) / Mathf.Max(bounds.size.y, 0.1f);
                palm.transform.localPosition = new Vector3(side * (12 + i % 2 * 3), 0, -8 + i * 7);
                palm.transform.localRotation = Quaternion.Euler(0, i * 79 + side * 32, 0);
                foreach (var collider in palm.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            }
        }
        foreach (var button in hub.GetComponentsInChildren<Button>(true))
        {
            if (!button.name.Equals("Button")) continue;
            var canvas = button.GetComponentInParent<Canvas>();
            if (!canvas || (canvas.name != "Malay Selection" && canvas.name != "Chinese Coming Soon")) continue;
            var image = button.GetComponent<Image>();
            if (image) image.color = canvas.name == "Malay Selection" ? new Color(0.04f, 0.18f, 0.17f, 0.96f) : new Color(0.13f, 0.16f, 0.16f, 0.94f);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label) { label.fontSize = 36; label.color = new Color(1f, 0.92f, 0.77f); }
            var trim = new GameObject("Gold accent", typeof(RectTransform), typeof(Image));
            trim.transform.SetParent(button.transform, false);
            var rect = trim.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1); rect.sizeDelta = new Vector2(0, 8);
            var accent = trim.GetComponent<Image>(); accent.color = new Color(0.83f, 0.64f, 0.32f); accent.raycastTarget = false;
        }
        EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        Debug.Log("Welcome area updated. Save the scene to keep the changes.");
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        if (material) item.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(item.GetComponent<Collider>());
    }
}
