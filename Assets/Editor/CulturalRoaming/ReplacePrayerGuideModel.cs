using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReplacePrayerGuideModel
{
    const string ModelPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/source/Tunku Abdul Rahman Baju Muskat Berjalan.fbx";
    const string TexturePath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/textures/texture_0.png";
    const string MaterialPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/Tunku Guide.mat";
    const string ReportPath = "Library/CulturalRoaming/tunku-guide.txt";

    [MenuItem("Cultural Roaming/Replace Prayer Guide With Tunku")]
    public static void Run()
    {
        GameObject instance = null;
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Cultural Roaming.unity")) throw new Exception("Open the Cultural Roaming scene first.");
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
            var guide = module && module.malayArea ? module.malayArea.GetComponentInChildren<PrayerGuideNpc>(true) : null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (!guide || !model || !texture) throw new Exception("Guide, Tunku model or texture missing.");
            var existing = guide.transform.Find("Tunku Model");
            if (existing) throw new Exception("The guide already has a Tunku model. Use Setup Tunku Walking to update its animation.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
            if (!instance) throw new Exception("Could not instantiate model.");
            instance.name = "Tunku Model";
            instance.transform.SetParent(guide.transform, false);
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new Exception("Model has no renderer.");
            foreach (var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
            }
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < 0.0001f) throw new Exception("Model bounds are invalid.");
            instance.transform.localScale *= 1.75f / bounds.size.y;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            instance.transform.position += guide.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var old = guide.transform.Find("Baju Pembesar Model");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            guide.gameObject.name = "Prayer Guide NPC - Tunku";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, "Tunku guide installed.\nRenderers: " + renderers.Length + "\nSkinned renderers: " + instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length + "\nAnimators: " + instance.GetComponentsInChildren<Animator>(true).Length + "\nAnimation clips: " + AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Count() + "\nBounds: " + bounds + "\n");
            Debug.Log("Tunku prayer guide installed and scene saved.");
        }
        catch (Exception e)
        {
            if (instance) UnityEngine.Object.DestroyImmediate(instance);
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, e.ToString());
            Debug.LogException(e);
        }
    }
}
