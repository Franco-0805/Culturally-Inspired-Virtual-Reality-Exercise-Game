using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class ApplyChineseStonePaths
{
    const string Request = "Library/CulturalRoaming/chinese-stone-paths.request";
    static ApplyChineseStonePaths() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/floor-material/textures/Floortile1Color.png");
            if (!root || !texture) throw new Exception("Chinese area or floor texture missing");
            const string path = "Assets/CulturalRoaming/Chinese/Stone Paths.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            material.mainTexture = texture;
            material.color = Color.white;
            material.SetFloat("_Glossiness", .15f);
            EditorUtility.SetDirty(material);
            var names = new[] { "Courtyard", "Main approach", "Refectory path", "Training path" };
            foreach (var name in names) {
                var item = root.transform.Find(name);
                if (!item) throw new Exception("Missing path: " + name);
                var renderer = item.GetComponent<Renderer>();
                Undo.RecordObject(renderer, "Apply stone paths");
                renderer.sharedMaterial = material;
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                var size = item.lossyScale;
                properties.SetVector("_MainTex_ST", new Vector4(Mathf.Abs(size.x)/2f, Mathf.Abs(size.z)/2f, 0, 0));
                renderer.SetPropertyBlock(properties);
                // Persist the tiling across editor reloads using a per-path material.
                string perPath = "Assets/CulturalRoaming/Chinese/" + name + " Stone.mat";
                var instance = AssetDatabase.LoadAssetAtPath<Material>(perPath);
                if (!instance) { instance = new Material(material); AssetDatabase.CreateAsset(instance, perPath); }
                instance.mainTexture = texture;
                instance.mainTextureScale = new Vector2(Mathf.Abs(size.x)/2f, Mathf.Abs(size.z)/2f);
                EditorUtility.SetDirty(instance);
                renderer.SetPropertyBlock(null);
                renderer.sharedMaterial = instance;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            File.WriteAllText(Request + ".result", "OK: courtyard and three paths");
        } catch (Exception e) { File.WriteAllText(Request + ".result", e.ToString()); }
    }
}
