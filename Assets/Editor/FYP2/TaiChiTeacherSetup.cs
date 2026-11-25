#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Shared;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FYP2.Editor
{
    public static class TaiChiTeacherSetup
    {
        const string Root = "Assets/FYP2/TaiChi/Art/Teacher";
        const string Name = "Tai Chi teacher - Village head";
        [MenuItem("Tools/FYP2/Apply Village Head Tai Chi Teacher")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before replacing the teacher.");
            var game = UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if (!game || game.gameObject.scene.path != TaiChiSceneBuilder.ScenePath) throw new InvalidOperationException("Keep TaiChiPractice open.");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/VillageHeadRigged.fbx");
            if (!asset) throw new InvalidOperationException("Import the Village head FBX first.");
            EditorSceneManager.SaveScene(game.gameObject.scene);
            var previous = GameObject.Find(Name);
            if (game.guideRoot && game.guideRoot.gameObject != previous) game.guideRoot.gameObject.SetActive(false);
            if (previous) Undo.DestroyObjectImmediate(previous);
            var wrapper = new GameObject(Name).transform;
            wrapper.position = new Vector3(-1.2f, 0, 1.8f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.transform.SetParent(wrapper, false);
            model.name = "Hipuff - Village head (CC BY 4.0)";
            Transform Bone(string name) => model.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
            // Face the player. Preserve the importer's axis conversion, then rotate about world up.
            if (Bone("Head").position.z > Bone("Hips").position.z)
                model.transform.rotation = Quaternion.AngleAxis(180, Vector3.up) * model.transform.rotation;
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("The teacher must contain a skinned mesh.");
            Bounds Bounds() { var value = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) value.Encapsulate(renderer.bounds); return value; }
            model.transform.localScale *= 1.78f / Bounds().size.y;
            var bounds = Bounds();
            model.transform.position += wrapper.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            string normalPath = Root + "/Textures/03_-_Default_normal.png";
            var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normalImporter && normalImporter.textureType != TextureImporterType.NormalMap) { normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.SaveAndReimport(); }
            string materialPath = Root + "/Village head.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, materialPath); }
            material.color = Color.white; material.SetFloat("_Metallic", 0); material.SetFloat("_Glossiness", .24f);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/03_-_Default_baseColor.png");
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath)); material.SetFloat("_BumpScale", .65f); material.EnableKeyword("_NORMALMAP");
            material.enableInstancing = true; EditorUtility.SetDirty(material);
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = material; renderer.updateWhenOffscreen = true;
                // All three exercises remain inside this local bounding box.
                var local = renderer.localBounds; local.Expand(1.5f); renderer.localBounds = local;
            }
            var rig = wrapper.gameObject.AddComponent<TaiChiGuideRig>();
            bool lIsViewerLeft = Bone("UpperArm_L").position.x < Bone("UpperArm_R").position.x;
            string left = lIsViewerLeft ? "L" : "R", right = lIsViewerLeft ? "R" : "L";
            rig.viewLeftUpperArm = Bone("UpperArm_" + left); rig.viewLeftForearm = Bone("Forearm_" + left); rig.viewLeftHand = Bone("Hand_" + left);
            rig.viewRightUpperArm = Bone("UpperArm_" + right); rig.viewRightForearm = Bone("Forearm_" + right); rig.viewRightHand = Bone("Hand_" + right);
            rig.referenceHeight = 1.55f; rig.demonstrationScale = 1;
            Undo.RecordObject(game, "Use Village head teacher"); game.guideRoot = wrapper;
            game.sessionPanel.briefing = new LocalizedText(
                "Three gentle hand-position exercises.\nWatch the guide, match both targets, and hold still.\nKeep every movement comfortable.\n\nTeacher: Village head by Hipuff (CC BY 4.0), rig adapted.",
                "三个轻缓的双手位置练习。\n观察示范，让双手进入目标并稳定保持。\n动作以舒适为准。\n\n人物：Hipuff 的 Village head（CC BY 4.0），已改编骨骼。");
            foreach (var component in model.GetComponentsInChildren<Transform>(true)) { PrefabUtility.RecordPrefabInstancePropertyModifications(component); PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject); }
            foreach (var renderer in renderers) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene);
            File.WriteAllText("Documentation/FYP2/TaiChi/teacher-setup.txt", "Village head by Hipuff, CC BY 4.0.\n7,582 triangles, added 19-bone rig with automatic weights; no unweighted vertices.\nTeacher faces the player and demonstrates mirrored hand positions using runtime two-bone IK.\nOriginal primitive teacher is disabled and preserved.\nViewer left bone: " + left + "\nHead: " + Bone("Head").position + "\nHips: " + Bone("Hips").position + "\nLeft shoulder: " + rig.viewLeftUpperArm.position + "\nRight shoulder: " + rig.viewRightUpperArm.position + "\n");
        }
    }
}
#endif
