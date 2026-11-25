using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FixCleanupBinMaterial
{
    [InitializeOnLoadMethod]
    static void Init()
    {
        EditorApplication.delayCall += () =>
        {
            const string request = "Library/CulturalRoaming/fix_bin_material.request";
            if (!File.Exists(request)) return;
            File.Delete(request);
            try
            {
                const string textures = "Assets/CulturalRoaming/Imported/TrashBin/textures/";
                var normalPath = textures + "trash_bin_DefaultMaterial_Normal.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
                const string materialPath = "Assets/CulturalRoaming/Materials/Imported Trash Bin.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (!material)
                {
                    material = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.color = Color.white;
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "trash_bin_DefaultMaterial_BaseColor.png");
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_Glossiness", 0.22f);
                material.SetFloat("_Metallic", 0.05f);
                EditorUtility.SetDirty(material);
                var scene = EditorSceneManager.GetActiveScene();
                var bin = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                    .First(t => t.name == "Rubbish Bin - Imported");
                foreach (var renderer in bin.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                File.WriteAllText("Library/CulturalRoaming/bin_material_status.txt", "SUCCESS: BaseColor and normal map assigned to imported rubbish bin and scene saved.");
                Debug.Log("Fixed rubbish bin material: original dark BaseColor texture and normal map assigned.");
            }
            catch (Exception e)
            {
                File.WriteAllText("Library/CulturalRoaming/bin_material_status.txt", e.ToString());
                Debug.LogException(e);
            }
        };
    }
}
