using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public static class InstallPrayerGuideNpc
{
    const string ModelPath = "Assets/baju-pembesar/source/Design_the_regal_atti_0426185612_texture.fbx";
    const string TexturePath = "Assets/baju-pembesar/textures/texture_0.png";
    const string MaterialPath = "Assets/baju-pembesar/Materials/Prayer Guide Baju Pembesar.mat";
    const string ReportPath = "Library/CulturalRoaming/prayer-guide-install.txt";

    [MenuItem("Cultural Roaming/Install Prayer Guide NPC")]
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.path.EndsWith("Cultural Roaming.unity"))
                throw new Exception("Open the Cultural Roaming scene first.");
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
            if (!module || !module.malayArea) throw new Exception("Malay Area was not found.");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (!model || !texture) throw new Exception("Baju Pembesar FBX or texture was not imported.");
            if (!AssetDatabase.IsValidFolder("Assets/baju-pembesar/Materials"))
                AssetDatabase.CreateFolder("Assets/baju-pembesar", "Materials");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.mainTexture = texture;
            material.color = Color.white;
            EditorUtility.SetDirty(material);

            var existing = module.malayArea.GetComponentsInChildren<PrayerGuideNpc>(true).FirstOrDefault();
            if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var root = new GameObject("Prayer Guide NPC - Baju Pembesar");
            root.transform.SetParent(module.malayArea.transform, true);
            root.transform.position = new Vector3(269.5f, .32f, 11.5f);
            root.transform.rotation = Quaternion.Euler(0, 285, 0);
            var instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
            if (!instance) throw new Exception("Could not instantiate FBX.");
            instance.name = "Baju Pembesar Model";
            instance.transform.SetParent(root.transform, false);
            instance.transform.localPosition = Vector3.up;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
            }
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = Vector3.up;
            collider.height = 2f;
            collider.radius = .35f;
            root.AddComponent<XRSimpleInteractable>();
            root.AddComponent<PrayerGuideNpc>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, "Installed " + root.name + " in " + scene.path + "\n" +
                "Position " + root.transform.position + "\n" +
                "Texture " + TexturePath + "\n" +
                "Mesh renderers " + instance.GetComponentsInChildren<Renderer>(true).Length + "\n");
            Debug.Log("Prayer guide NPC installed and scene saved.");
        }
        catch (Exception ex)
        {
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, ex.ToString());
            Debug.LogException(ex);
        }
    }
}
