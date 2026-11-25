using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[InitializeOnLoad]
public static class InstallOpenQuran
{
    const string Request = "Library/CulturalRoaming/install-open-quran.request";
    const string Result = "Library/CulturalRoaming/install-open-quran.txt";
    const string ModelPath = "Assets/CulturalRoaming/Imported/InteractiveQuran/OpenQuran.fbx";
    const string MaterialFolder = "Assets/CulturalRoaming/Imported/InteractiveQuran/Materials";
    const int PageCount = 18;
    static InstallOpenQuran() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity") throw new Exception("Wrong scene.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!source) throw new Exception("OpenQuran.fbx has not imported.");
            var target = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "AlQuranRedhal");
            if (!target) throw new Exception("AlQuranRedhal missing.");
            var closed = target.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "pCube1");
            if (!closed) throw new Exception("Original closed Quran cover mesh missing.");
            var oldBounds = Measure(new[] { closed });
            EditorSceneManager.SaveScene(scene, "Library/CulturalRoaming/BeforeOpenQuran.unity", true);
            var oldRig = target.Find("Animated Quran Pages");
            if (oldRig) Undo.DestroyObjectImmediate(oldRig.gameObject);
            var oldController = target.GetComponent<QuranPageTurner>();
            if (oldController) Undo.DestroyObjectImmediate(oldController);
            var oldBook = target.Find("Interactive Open Quran");
            if (oldBook) Undo.DestroyObjectImmediate(oldBook.gameObject);
            foreach (var zone in target.GetComponentsInChildren<Transform>(true)
                .Where(t => t != target && (t.name == "Turn Next" || t.name == "Turn Previous")).ToArray())
                Undo.DestroyObjectImmediate(zone.gameObject);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            Undo.RegisterCreatedObjectUndo(model, "Place interactive open Quran");
            model.name = "Interactive Open Quran";
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length < 10) throw new Exception("Imported book mesh hierarchy is incomplete.");
            Bounds bounds = Measure(renderers);
            float scale = oldBounds.size.x * 1.7f / bounds.size.x;
            model.transform.localScale *= scale;
            Physics.SyncTransforms();
            bounds = Measure(renderers);
            model.transform.position += new Vector3(oldBounds.center.x - bounds.center.x,
                oldBounds.min.y + .02f - bounds.min.y, oldBounds.center.z - bounds.center.z);
            var beforeParentBounds = Measure(renderers);
            model.transform.SetParent(target, true);
            Physics.SyncTransforms();
            bounds = Measure(renderers);

            var cover = MakeMaterial("Quran Cover Gold", new Color(.15f,.15f,.13f),
                "Assets/quran-3d-free/textures/quran-cover-gold-in-dark-background-vector.jpg");
            var leather = MakeMaterial("Dark Green Leather", new Color(.025f,.055f,.045f), null);
            var gold = MakeMaterial("Gold Gilt", new Color(.7f,.48f,.15f), null);
            var paper = MakeMaterial("Warm Ivory Paper", new Color(.92f,.89f,.79f), null);
            var textures = new[] { "Material_baseColor.jpeg", "Material_1_baseColor.jpeg", "Material_2_baseColor.jpeg",
                "Material_3_baseColor.jpeg", "Material_4_baseColor.jpeg", "Material_5_baseColor.jpeg" };
            var pageMats = textures.Select((file, i) => MakeMaterial("Quran Page " + (i+1).ToString("00"), Color.white,
                "Assets/surah_al_yasin/textures/" + file)).ToArray();
            foreach (var renderer in renderers)
            {
                string name = renderer.name;
                if (name.StartsWith("Turning Page "))
                {
                    int number = int.Parse(name.Substring("Turning Page ".Length));
                    renderer.sharedMaterials = new[] { pageMats[(number-1)%pageMats.Length], pageMats[number%pageMats.Length] };
                }
                else if (name == "Facing Left Page") renderer.sharedMaterials = new[] { pageMats[1], paper };
                else if (name.Contains("Cover Inlay")) renderer.sharedMaterial = cover;
                else if (name.Contains("Gold") || name.Contains("Gilt")) renderer.sharedMaterial = gold;
                else if (name.Contains("Page")) renderer.sharedMaterial = paper;
                else renderer.sharedMaterial = leather;
            }
            var leftFace = renderers.First(r => r.name == "Facing Left Page");
            var leftBlock = renderers.First(r => r.name == "Left Page Block");
            float exposedPageY = Measure(new[] { leftBlock }).max.y + .003f;
            leftFace.transform.position += Vector3.up * (exposedPageY - Measure(new[] { leftFace }).max.y);
            closed.enabled = false;
            var importedPages = model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Turning Page "))
                .OrderBy(t => t.name).ToArray();
            if (importedPages.Length != 6) throw new Exception("Expected six imported turning pages, found " + importedPages.Length);
            for (int i = importedPages.Length; i < PageCount; i++)
            {
                var copy = UnityEngine.Object.Instantiate(importedPages[0].gameObject, importedPages[0].parent);
                Undo.RegisterCreatedObjectUndo(copy, "Add more Quran pages");
                copy.name = "Turning Page " + (i + 1).ToString("00");
                copy.GetComponent<MeshRenderer>().sharedMaterials = new[]
                {
                    pageMats[i % pageMats.Length], pageMats[(i + 1) % pageMats.Length]
                };
            }
            var pages = model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Turning Page "))
                .OrderBy(t => t.name).ToArray();
            var rightBlock = renderers.First(r => r.name == "Right Page Block");
            float sheetThickness = Measure(new[] { pages[0].GetComponent<MeshRenderer>() }).size.y;
            float spacing = Mathf.Max(sheetThickness * 1.15f, .00125f);
            float bottomPageY = Measure(new[] { rightBlock }).max.y + .002f + sheetThickness * .5f;
            for (int i = 0; i < pages.Length; i++)
            {
                var position = pages[i].position;
                position.y = bottomPageY + (pages.Length - 1 - i) * spacing;
                pages[i].position = position;
            }
            renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            bounds = Measure(renderers);
            var firstPage = pages[0];
            var firstRenderer = firstPage.GetComponent<MeshRenderer>();
            var startPageBounds = Measure(new[] { firstRenderer });
            var startRotation = firstPage.localRotation;
            firstPage.localRotation = startRotation * Quaternion.Euler(0, 90, 0);
            var midPageBounds = Measure(new[] { firstRenderer });
            firstPage.localRotation = startRotation * Quaternion.Euler(0, 180, 0);
            var endPageBounds = Measure(new[] { firstRenderer });
            firstPage.localRotation = startRotation;
            var controller = Undo.AddComponent<QuranPageTurner>(target.gameObject);
            controller.Configure(model.transform, pages, pages.Length, 0f, 0f);

            float zoneY = bounds.max.y + .025f;
            CreateZone(target, controller, "Turn Next", true,
                new Vector3(bounds.center.x - bounds.extents.x*.5f, zoneY, bounds.center.z),
                new Vector3(bounds.extents.x, .06f, bounds.size.z*.84f));
            CreateZone(target, controller, "Turn Previous", false,
                new Vector3(bounds.center.x + bounds.extents.x*.5f, zoneY, bounds.center.z),
                new Vector3(bounds.extents.x, .06f, bounds.size.z*.84f));
            int zoneCount = target.GetComponentsInChildren<QuranPageTurnButton>(true).Length;
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result, $"SUCCESS\nOriginal cover: {oldBounds}\nBefore parent: {beforeParentBounds}\nOpen book: {bounds}\nScale: {scale:F3}\nTarget scale: {target.lossyScale}\nModel local scale: {model.transform.localScale}\nFirst page pivot: {firstPage.position} local rotation: {startRotation.eulerAngles}\nFirst page at 0: {startPageBounds}\nFirst page at 90: {midPageBounds}\nFirst page at 180: {endPageBounds}\nTurning pages: {pages.Length}\nInteraction zones: {zoneCount}\n");
        }
        catch (Exception ex) { File.WriteAllText(Result, ex.ToString()); Debug.LogException(ex); }
    }

    static Bounds Measure(MeshRenderer[] renderers)
    {
        Bounds bounds = default;
        bool first = true;
        foreach (var renderer in renderers)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            var local = filter.sharedMesh.bounds;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var point = renderer.transform.TransformPoint(local.center +
                    Vector3.Scale(local.extents, new Vector3(x, y, z)));
                if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                else bounds.Encapsulate(point);
            }
        }
        if (first) throw new Exception("No mesh bounds to measure.");
        return bounds;
    }
    static Material MakeMaterial(string name, Color color, string texturePath)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/CulturalRoaming/Imported/InteractiveQuran", "Materials");
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
        mat.color = color;
        mat.mainTexture = texturePath == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texturePath != null && !mat.mainTexture) throw new Exception("Missing texture: " + texturePath);
        EditorUtility.SetDirty(mat);
        return mat;
    }
    static void CreateZone(Transform parent, QuranPageTurner controller, string name, bool next, Vector3 position, Vector3 size)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add Quran page interaction");
        go.transform.position = position;
        go.transform.SetParent(parent, true);
        var collider = go.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x / go.transform.lossyScale.x, size.y / go.transform.lossyScale.y, size.z / go.transform.lossyScale.z);
        // XRRayInteractor ignores trigger colliders by default, so use a thin solid page surface.
        collider.isTrigger = false;
        var interactable = go.AddComponent<XRSimpleInteractable>();
        interactable.colliders.Clear(); interactable.colliders.Add(collider);
        go.AddComponent<QuranPageTurnButton>().Configure(controller, !next);
    }
}
