using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>Installs animated, interactable Quran pages using the downloaded Surah Al Yasin textures.</summary>
public static class QuranPageTurnInstaller
{
    const string AssetRoot = "Assets/surah_al_yasin";
    const string RuntimeScriptPath = "Assets/CulturalRoaming/Scripts/QuranPageTurner.cs";
    const string ReportPath = "Library/CulturalRoaming/quran-page-install-report.txt";

    [MenuItem("Cultural Roaming/Install Quran Page Turning")]
    public static void Install()
    {
        var target = Selection.activeGameObject;
        if (target == null || !(target.name.IndexOf("quran", StringComparison.OrdinalIgnoreCase) >= 0 || target.name.IndexOf("redhal", StringComparison.OrdinalIgnoreCase) >= 0))
            target = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(go => go.scene.IsValid() && go.name == "AlQuranRedhal");
        if (target == null || !(target.name.IndexOf("quran", StringComparison.OrdinalIgnoreCase) >= 0 || target.name.IndexOf("redhal", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            WriteReport("Select the Quran root object (for example AIQuranRedhal) in the Hierarchy, then run Cultural Roaming > Install Quran Page Turning.");
            Debug.LogError("Quran page setup stopped: select the Quran root object in the Hierarchy first.");
            return;
        }

        var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { AssetRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p =>
            {
                var name = Path.GetFileNameWithoutExtension(p);
                if (name == "Material_baseColor") return 0;
                var suffix = name.Replace("Material_", string.Empty);
                return int.TryParse(suffix, out var number) ? number : 99;
            })
            .Select(AssetDatabase.LoadAssetAtPath<Texture2D>)
            .Where(t => t != null)
            .ToArray();
        if (textures.Length < 2)
        {
            WriteReport("The Surah Al Yasin textures were not found. Expected six JPEG textures under Assets/surah_al_yasin/textures.");
            Debug.LogError("Quran page setup stopped: page textures are missing.");
            return;
        }

        // Re-running the command rebuilds only the generated page rig, so sizing changes remain easy to verify.
        var oldPages = target.transform.Find("Animated Quran Pages");
        if (oldPages != null) Undo.DestroyObjectImmediate(oldPages.gameObject);
        var existing = target.GetComponent<QuranPageTurner>();
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var renderer = target.GetComponentsInChildren<Renderer>(true)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy)
            .OrderByDescending(r => r.bounds.max.y)
            .FirstOrDefault();
        if (renderer == null)
        {
            WriteReport("No visible renderer was found under " + GetPath(target.transform) + ".");
            Debug.LogError("Quran page setup stopped: no visible model renderer found.");
            return;
        }

        var bounds = renderer.bounds;
        // Build the leaves in the target's local XZ plane. The Quran is normally laid flat on its rehal.
        // Scale from the actual book-sized top renderer, not from the whole stand prefab.
        var parent = target.transform;
        var localTop = parent.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        var scale = parent.lossyScale;
        // The closed cover is one page wide; opening it exposes a full-width leaf on each side of the spine.
        var pageWidth = (bounds.size.x / Mathf.Max(0.001f, Mathf.Abs(scale.x))) * 0.88f;
        var pageHeight = (bounds.size.z / Mathf.Max(0.001f, Mathf.Abs(scale.z))) * 0.88f;
        if (pageWidth < 0.01f || pageHeight < 0.01f)
        {
            WriteReport("Selected renderer is too small or not lying in the expected XZ plane. Renderer=" + GetPath(renderer.transform) + " bounds=" + bounds);
            Debug.LogError("Quran page setup stopped: unexpected book orientation or bounds.");
            return;
        }

        var root = new GameObject("Animated Quran Pages");
        Undo.RegisterCreatedObjectUndo(root, "Install Quran page turning");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localTop + new Vector3(0, 0.002f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 0);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        var pageMats = new Material[textures.Length];
        for (var i = 0; i < textures.Length; i++)
        {
            pageMats[i] = CreatePageMaterial(textures[i], i);
        }

        var pages = new Transform[textures.Length];
        for (var i = 0; i < textures.Length; i++)
        {
            var page = new GameObject("Page " + (i + 1).ToString("00"));
            Undo.RegisterCreatedObjectUndo(page, "Create Quran page");
            page.transform.SetParent(root.transform, false);
            // Hinge is at the center; the leaf extends to the viewer's right.
            page.transform.localPosition = new Vector3(0, -i * 0.00025f, 0);
            var mesh = new Mesh { name = "Quran Page Mesh " + (i + 1) };
            mesh.vertices = new[]
            {
                Vector3.zero, new Vector3(pageWidth, 0, 0), new Vector3(0, 0, pageHeight), new Vector3(pageWidth, 0, pageHeight)
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();
            var filter = page.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var pageRenderer = page.AddComponent<MeshRenderer>();
            pageRenderer.sharedMaterial = pageMats[i];
            pageRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pageRenderer.receiveShadows = false;
            pages[i] = page.transform;
        }

        // Keep the facing (left) page visible while the right-hand leaves turn across the spine.
        var facing = new GameObject("Facing Page");
        Undo.RegisterCreatedObjectUndo(facing, "Create Quran facing page");
        facing.transform.SetParent(root.transform, false);
        facing.transform.localPosition = new Vector3(0, 0.0005f, 0);
        var facingMesh = new Mesh { name = "Quran Facing Page Mesh" };
        facingMesh.vertices = new[]
        {
            new Vector3(-pageWidth, 0, 0), Vector3.zero,
            new Vector3(-pageWidth, 0, pageHeight), new Vector3(0, 0, pageHeight)
        };
        facingMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        facingMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        facingMesh.RecalculateNormals();
        facing.AddComponent<MeshFilter>().sharedMesh = facingMesh;
        var facingRenderer = facing.AddComponent<MeshRenderer>();
        facingRenderer.sharedMaterial = pageMats[pageMats.Length - 1];
        facingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        facingRenderer.receiveShadows = false;

        var controller = Undo.AddComponent<QuranPageTurner>(target);
        controller.Configure(root.transform, pages, pageMats.Length, pageWidth, pageHeight);

        CreateTurnZone(root.transform, controller, "Turn Next", true,
            new Vector3(pageWidth * 0.5f, 0.008f, pageHeight * 0.5f),
            new Vector3(pageWidth, 0.024f, pageHeight));
        CreateTurnZone(root.transform, controller, "Turn Previous", false,
            new Vector3(-pageWidth * 0.25f, 0.008f, pageHeight * 0.5f),
            new Vector3(pageWidth * 0.5f, 0.024f, pageHeight));

        EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(target.scene);
        EditorSceneManager.SaveScene(target.scene);
        WriteReport("Installed on " + GetPath(target.transform) + "\nBook renderer: " + GetPath(renderer.transform) + "\nRenderer bounds: " + bounds + "\nPage dimensions (local): " + pageWidth.ToString("F3") + " x " + pageHeight.ToString("F3") + " m\nPage dimensions (world): " + (pageWidth * Mathf.Abs(scale.x)).ToString("F3") + " x " + (pageHeight * Mathf.Abs(scale.z)).ToString("F3") + " m\nTextures: " + textures.Length + "\nTrigger: XR select on the right page to turn forward and the left page to turn back; mouse click also works in the Editor Game view.");
        Debug.Log("Quran page turning installed. See " + ReportPath);
    }

    static void CreateTurnZone(Transform parent, QuranPageTurner controller, string name, bool next, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create Quran page interaction");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        var collider = go.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = true;
        var interactable = go.AddComponent<XRSimpleInteractable>();
        interactable.colliders.Clear();
        interactable.colliders.Add(collider);
        go.AddComponent<QuranPageTurnButton>().Configure(controller, !next);
    }

    static Material CreatePageMaterial(Texture2D texture, int index)
    {
        var shader = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit")
            : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
        var mat = new Material(shader);
        mat.name = "Quran Page Material " + (index + 1).ToString("00");
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        return mat;
    }

    static string GetPath(Transform t)
    {
        var names = new System.Collections.Generic.List<string>();
        while (t != null) { names.Add(t.name); t = t.parent; }
        names.Reverse();
        return string.Join("/", names);
    }

    static void WriteReport(string message)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, DateTime.Now.ToString("O") + "\n" + message);
    }
}
