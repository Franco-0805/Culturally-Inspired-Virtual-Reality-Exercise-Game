using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PreviewSmallMosque
{
    const string Request = "Library/CulturalRoaming/preview-small-mosque.request";
    const string Result = "Library/CulturalRoaming/preview-small-mosque.txt";
    const string InspectRequest = "Library/CulturalRoaming/inspect-small-mosque.request";
    const string InspectResult = "Library/CulturalRoaming/inspect-small-mosque.txt";
    const string TextureRequest = "Library/CulturalRoaming/texture-small-mosque.request";
    const string TextureResult = "Library/CulturalRoaming/texture-small-mosque.txt";
    const string MaterialsFolder = "Assets/CulturalRoaming/Imported/SmallMosque/Materials";
    const string TexturesFolder = "Assets/CulturalRoaming/Imported/SmallMosque/textures/";
    const string Model = "Assets/CulturalRoaming/Imported/SmallMosque/source/Small Mosque.blend";

    [InitializeOnLoadMethod]
    static void Initialize()
    {
        EditorApplication.delayCall += Run;
        EditorApplication.delayCall += Inspect;
        EditorApplication.delayCall += ApplyTextures;
    }

    static void ApplyTextures()
    {
        if (!File.Exists(TextureRequest)) return;
        File.Delete(TextureRequest);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Cultural Roaming scene is not active.");
            var root = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (root == null) throw new Exception("Small Mosque - Preview is missing.");

            var green = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesFolder + "millenium-hijau-bintik-01h-gigapixel-cgi-4x.jpeg");
            var plaster = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesFolder + "BW.jpg");
            var floor = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesFolder + "depositphotos_506971730-stock-illustration-distress-grunge-t.png");
            var dome = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesFolder + "HD-wallpaper-islamic-gold-ornament-texture-islamic-pattern-b.jpeg");
            if (green == null || plaster == null || floor == null || dome == null)
                throw new Exception("One or more supplied textures have not imported.");
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/CulturalRoaming/Imported/SmallMosque", "Materials");

            var cream = MakeMaterial("Warm plaster", new Color(.85f, .82f, .74f), null, .04f);
            var trim = MakeMaterial("Warm stone trim", new Color(.77f, .70f, .58f), null, .06f);
            var wall = MakeMaterial("Textured plaster", new Color(.90f, .85f, .76f), plaster, .02f);
            var carpet = MakeMaterial("Green prayer carpet", Color.white, green, .02f);
            var floorMat = MakeMaterial("Pale stone floor", new Color(.83f, .81f, .76f), floor, .02f);
            var domeMat = MakeMaterial("Gold patterned dome", Color.white, dome, .10f);
            var gold = MakeMaterial("Gold details", new Color(.75f, .48f, .10f), null, .22f);
            var door = MakeMaterial("Timber door", new Color(.47f, .21f, .11f), null, .08f);
            var whiteDoor = MakeMaterial("Ivory door panels", new Color(.83f, .79f, .70f), null, .04f);
            var frame = MakeMaterial("Dark timber frame", new Color(.31f, .23f, .19f), null, .08f);
            var glass = MakeMaterial("Blue tinted glass", new Color(.27f, .40f, .46f), null, .36f);
            var spire = MakeMaterial("Dark spire", new Color(.12f, .12f, .12f), null, .15f);
            var facade = MakeMaterial("Copper facade insets", new Color(.78f, .54f, .32f), dome, .06f);

            var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var sourceRenderers = sourceModel.GetComponentsInChildren<Renderer>(true)
                .GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First());

            int assigned = 0, helpersHidden = 0;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("WGT-", StringComparison.Ordinal))
                {
                    renderer.enabled = false;
                    helpersHidden++;
                    continue;
                }
                var source = sourceRenderers.TryGetValue(renderer.name, out var sourceRenderer)
                    ? sourceRenderer.sharedMaterials : renderer.sharedMaterials;
                var replacement = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    var name = source[i] == null ? "" : source[i].name;
                    if (renderer.name == "Sphere") replacement[i] = domeMat;
                    else if (renderer.name == "Sphere.001") replacement[i] = spire;
                    else if (name == "karpet") replacement[i] = carpet;
                    else if (name == "tembok") replacement[i] = wall;
                    else if (name == "lantai") replacement[i] = floorMat;
                    else if (name == "gold") replacement[i] = gold;
                    else if (name == "pintu") replacement[i] = door;
                    else if (name == "pintu putih") replacement[i] = whiteDoor;
                    else if (name == "kusen") replacement[i] = frame;
                    else if (name == "kaca") replacement[i] = glass;
                    else if (name == "ambalan" &&
                             (renderer.name == "Plane.019" || renderer.name == "Plane.031" ||
                              renderer.name == "Plane.042" || renderer.name == "Plane.048")) replacement[i] = facade;
                    else if (name == "ambalan") replacement[i] = trim;
                    else replacement[i] = cream;
                    assigned++;
                }
                renderer.sharedMaterials = replacement;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root.gameObject;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.Repaint();
            }
            File.WriteAllText(TextureResult,
                "SUCCESS\nMaterial slots assigned: " + assigned + "\nHelper meshes hidden: " + helpersHidden +
                "\nTextures: green carpet, plaster, pale floor, gold dome\n");
        }
        catch (Exception ex)
        {
            File.WriteAllText(TextureResult, ex.ToString());
            Debug.LogException(ex);
        }
    }

    static Material MakeMaterial(string name, Color color, Texture texture, float smoothness)
    {
        var path = MaterialsFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Standard");
        if (shader == null) throw new Exception("Standard shader is unavailable.");
        if (material == null)
        {
            material = new Material(shader);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
        }
        else material.shader = shader;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Inspect()
    {
        if (!File.Exists(InspectRequest)) return;
        File.Delete(InspectRequest);
        var scene = EditorSceneManager.GetActiveScene();
        var root = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "Small Mosque - Preview");
        if (root == null) { File.WriteAllText(InspectResult, "Preview missing"); return; }
        var lines = root.GetComponentsInChildren<Renderer>(true).SelectMany(renderer =>
            renderer.sharedMaterials.Select(material => renderer.name + " | " +
                "center=" + renderer.bounds.center.ToString("F2") + " size=" + renderer.bounds.size.ToString("F2") + " | " +
                (material == null ? "<null>" : material.name + " | " + material.shader.name +
                " | " + (material.HasProperty("_Color") ? material.color.ToString() : "no color") +
                " | " + (material.mainTexture == null ? "no texture" : material.mainTexture.name))));
        File.WriteAllLines(InspectResult, lines);
    }

    static void Run()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes_dst/Cultural Roaming.unity")
                throw new Exception("Open Cultural Roaming.unity before placing the preview.");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (model == null) throw new Exception("Unity has not imported Small Mosque.blend.");
            var all = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            var area = all.First(t => t.name == "Malay Area");
            if (all.Any(t => t.name == "Small Mosque - Preview"))
                throw new Exception("Preview already exists; refusing to make a duplicate.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            if (instance == null) throw new Exception("Could not instantiate Small Mosque model.");
            Undo.RegisterCreatedObjectUndo(instance, "Preview Small Mosque");
            instance.name = "Small Mosque - Preview";
            Undo.SetTransformParent(instance.transform, area, "Place Small Mosque in Malay Area");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            foreach (var camera in instance.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;

            var renderers = instance.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            if (renderers.Length == 0) throw new Exception("Imported model has no visible renderers.");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            var footprint = Mathf.Max(bounds.size.x, bounds.size.z);
            var scale = Mathf.Clamp(8f / Mathf.Max(footprint, 0.001f), 0.001f, 100f);
            instance.transform.localScale = Vector3.one * scale;
            Physics.SyncTransforms();
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);

            var targetCenter = new Vector3(248f, bounds.extents.y + 0.08f, 14f);
            instance.transform.position += targetCenter - bounds.center;
            Physics.SyncTransforms();
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);

            Selection.activeGameObject = instance;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
                SceneView.lastActiveSceneView.Repaint();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Result,
                "SUCCESS\n" +
                "Bounds: " + bounds + "\n" +
                "Scale: " + scale.ToString("F5") + "\n" +
                "Visible renderers: " + renderers.Length + "\n" +
                "Materials: " + string.Join(", ", renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct()) + "\n");
        }
        catch (Exception ex)
        {
            File.WriteAllText(Result, ex.ToString());
            Debug.LogException(ex);
        }
    }
}
