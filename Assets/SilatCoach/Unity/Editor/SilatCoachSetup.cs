// Optional Unity Editor helper. Intended for Unity 2022 LTS / Unity 6, Built-in or URP.
// Select SilatCoach_Realistic.fbx in the Project window, then use the Tools menu.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public static class SilatCoachSetup
{
    [MenuItem("Tools/Silat Coach/Create prefab from selected FBX")]
    public static void Create()
    {
        CreateAtPath(AssetDatabase.GetAssetPath(Selection.activeObject));
    }

    public static void CreateAtPath(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null || !Path.GetFileName(path).StartsWith("SilatCoach_Realistic"))
            throw new InvalidOperationException("Select SilatCoach_Realistic.fbx in the Project window first.");
        string root = Path.GetDirectoryName(path).Replace('\\', '/');
        var pipeline = GraphicsSettings.currentRenderPipeline;
        bool urp = pipeline != null && pipeline.GetType().Name.Contains("Universal");
        if (pipeline != null && !urp)
            throw new InvalidOperationException("This helper supports Built-in and URP. For HDRP, use the manual material table in README_中文.md.");
        Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        if (shader == null) throw new InvalidOperationException("The active render pipeline's Lit shader was not found.");

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.globalScale = 1f;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
        var clips = importer.defaultClipAnimations;
        if (clips.Length > 0)
        {
            clips[0].name = "Silat_Ready_Idle";
            clips[0].loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Unity could not validate the Humanoid Avatar automatically. Open Rig > Configure, use the bone map in README_中文.md, Apply, then run this menu again.");

        string folder = AssetDatabase.GenerateUniqueAssetPath(root + "/Generated");
        AssetDatabase.CreateFolder(root, Path.GetFileName(folder));
        var materials = new Dictionary<string, Material>();
        materials["Coach_Skin_Mat"] = Make("Coach_Skin_Mat", "Coach_Skin_BaseColor.png", "Coach_Skin_Normal.png", .42f, 0f, Color.white);
        materials["Coach_Cloth_Mat"] = Make("Coach_Cloth_Mat", "SilatCoach_BaseColor.png", "Coach_Fabric_Normal.png", .27f, 0f, Color.white);
        materials["Coach_Songket_Mat"] = Make("Coach_Songket_Mat", "SilatCoach_BaseColor.png", "Coach_Fabric_Normal.png", .54f, 0f, Color.white);
        materials["Coach_Metal_Mat"] = Make("Coach_Metal_Mat", "SilatCoach_BaseColor.png", null, .68f, .72f, Color.white);
        materials["Coach_Embroidery_Mat"] = Make("Coach_Embroidery_Mat", "SilatCoach_BaseColor.png", null, .35f, .15f, Color.white);
        materials["Coach_Eyes_Mat"] = Make("Coach_Eyes_Mat", "brown_eye.png", null, .82f, 0f, Color.white);
        materials["Coach_Hair_Mat"] = Make("Coach_Hair_Mat", null, null, .32f, 0f, new Color(.16f, .12f, .10f));
        materials["Coach_GreyHair_Mat"] = Make("Coach_GreyHair_Mat", null, null, .32f, 0f, new Color(.52f, .53f, .51f));

        var instance = UnityEngine.Object.Instantiate(model);
        instance.name = "SilatCoach";
        try
        {
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                    m != null && materials.TryGetValue(m.name, out var replacement) ? replacement : m).ToArray();
            var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            animator.avatar = avatar;
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip != null)
            {
                var controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/SilatCoach.controller");
                controller.AddMotion(clip);
                animator.runtimeAnimatorController = controller;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, folder + "/SilatCoach.prefab");
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("Silat coach prefab created. Check Avatar, fingers and motion visually in your project.");
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }

        Material Make(string name, string diffuse, string normal, float smoothness, float metallic, Color color)
        {
            var m = new Material(shader) { name = name };
            m.SetColor(urp ? "_BaseColor" : "_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat(urp ? "_Smoothness" : "_Glossiness", smoothness);
            if (diffuse != null)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/" + diffuse);
                if (tex == null) throw new FileNotFoundException("Missing texture: " + diffuse);
                m.SetTexture(urp ? "_BaseMap" : "_MainTex", tex);
            }
            if (normal != null)
            {
                string texturePath = root + "/Textures/" + normal;
                var ti = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                if (ti == null) throw new FileNotFoundException("Missing normal texture: " + normal);
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
                ti.SaveAndReimport();
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
                m.SetFloat("_BumpScale", .6f);
                m.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(m, folder + "/" + name + ".mat");
            return m;
        }
    }
}
#endif
