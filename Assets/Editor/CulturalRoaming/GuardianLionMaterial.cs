using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class GuardianLionMaterial
{
    const string Folder = "Assets/CulturalRoaming/Chinese/GuardianLion/";
    const string Request = "Library/CulturalRoaming/lion-material.request";
    static GuardianLionMaterial() { EditorApplication.update += Apply; }
    static void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        try {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "GuardianLion.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "LionColor.jpeg");
            if (!model || !texture) return;
            var importer = AssetImporter.GetAtPath(Folder + "GuardianLion.fbx") as ModelImporter;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Guardian Lion Stone.mat");
            if (!mat) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, Folder + "Guardian Lion Stone.mat"); }
            mat.mainTexture = texture;
            mat.color = Color.white;
            mat.SetFloat("_Glossiness", .1f);
            EditorUtility.SetDirty(mat);
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var source in renderer.sharedMaterials)
                    if (source && names.Add(source.name)) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), mat);
            if (names.Count == 0) throw new Exception("No material slots found in FBX");
            File.Delete(Request);
            AssetDatabase.SaveAssets();
            importer.SaveAndReimport();
            var loaded = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "GuardianLion.fbx");
            foreach (var renderer in loaded.GetComponentsInChildren<Renderer>(true))
                foreach (var actual in renderer.sharedMaterials)
                    if (!actual || actual.mainTexture != texture) throw new Exception("Material mapping verification failed: " + (actual ? actual.name : "null"));
            File.WriteAllText(Request + ".result", "OK " + string.Join(", ", names));
        } catch(Exception e) { File.Delete(Request); File.WriteAllText(Request + ".result", e.ToString()); }
    }
}
