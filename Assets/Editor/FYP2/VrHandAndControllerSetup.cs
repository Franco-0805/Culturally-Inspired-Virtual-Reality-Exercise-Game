#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using FYP2.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.Editor
{
    public static class VrHandAndControllerSetup
    {
        const string LeftHandFbxPath  = "Assets/Samples/XR Hands/1.8.0/HandVisualizer/Models/LeftHand.fbx";
        const string RightHandFbxPath = "Assets/Samples/XR Hands/1.8.0/HandVisualizer/Models/RightHand.fbx";
        const string QuestLeftFbxPath  = "Assets/FYP2/Shared/Art/Blender/MetaQuest3SController_Left.fbx";
        const string QuestRightFbxPath = "Assets/FYP2/Shared/Art/Blender/MetaQuest3SController_Right.fbx";
        const string WristCuffFbxPath  = "Assets/FYP2/Shared/Art/Blender/VrHandWristCuff.fbx";

        const string PrefabDir   = "Assets/FYP2/Shared/Prefabs";
        const string MaterialDir = "Assets/FYP2/Shared/Materials";
        const string TextureDir  = "Assets/FYP2/Shared/Textures";

        const string LeftHandPrefabPath   = PrefabDir + "/VRHand_Left.prefab";
        const string RightHandPrefabPath  = PrefabDir + "/VRHand_Right.prefab";
        const string QuestLeftPrefabPath  = PrefabDir + "/MetaQuest3S_Left.prefab";
        const string QuestRightPrefabPath = PrefabDir + "/MetaQuest3S_Right.prefab";

        static readonly string[] GameplayHandScenes =
        {
            "Assets/Scenes_dst/TaiChiPractice.unity",
            "Assets/Scenes_dst/DragonBoat.unity",
            "Assets/Scenes_dst/LanternRiddles.unity"
        };

        const string MainMenuScene = "Assets/Scenes_dst/Main Menu Scence.unity";

        [MenuItem("Tools/FYP2/Setup Realistic VR Hands And Quest 3S Controllers")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before running VrHandAndControllerSetup.");

            string startingScene = EditorSceneManager.GetActiveScene().path;
            if (EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            EnsureFolder(PrefabDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(TextureDir);

            AssetDatabase.ImportAsset(QuestLeftFbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(QuestRightFbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(WristCuffFbxPath, ImportAssetOptions.ForceUpdate);

            var skinMat = CreateOrUpdateSkinMaterial();
            var cuffClothMat = LoadOrCreateStandardMaterial(MaterialDir + "/VrCuff_DarkCloth.mat");
            cuffClothMat.color = new Color(0.11f, 0.13f, 0.17f, 1f);
            cuffClothMat.SetFloat("_Metallic", 0f);
            cuffClothMat.SetFloat("_Glossiness", 0.22f);
            EditorUtility.SetDirty(cuffClothMat);

            var cuffGoldMat = LoadOrCreateStandardMaterial(MaterialDir + "/VrCuff_GoldTrim.mat");
            cuffGoldMat.color = new Color(0.76f, 0.60f, 0.30f, 1f);
            cuffGoldMat.SetFloat("_Metallic", 0.78f);
            cuffGoldMat.SetFloat("_Glossiness", 0.68f);
            EditorUtility.SetDirty(cuffGoldMat);

            var leftHandPrefab  = BuildVrHandPrefab(LeftHandFbxPath,  LeftHandPrefabPath,  true,  skinMat, cuffClothMat, cuffGoldMat);
            var rightHandPrefab = BuildVrHandPrefab(RightHandFbxPath, RightHandPrefabPath, false, skinMat, cuffClothMat, cuffGoldMat);

            var questMats = CreateOrUpdateQuestMaterials();
            var questLeftPrefab  = BuildQuest3SPrefab(QuestLeftFbxPath,  QuestLeftPrefabPath,  true,  questMats);
            var questRightPrefab = BuildQuest3SPrefab(QuestRightFbxPath, QuestRightPrefabPath, false, questMats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = new StringBuilder();
            report.AppendLine("VR HAND & META QUEST 3S CONTROLLER SETUP " + DateTime.Now.ToString("s"));

            foreach (string scenePath in GameplayHandScenes)
                WireSceneControllers(scenePath, leftHandPrefab.transform, rightHandPrefab.transform, "Articulated VR Hands", report);

            WireSceneControllers(MainMenuScene, questLeftPrefab.transform, questRightPrefab.transform, "Meta Quest 3S Touch Plus", report);

            if (!string.IsNullOrEmpty(startingScene) && File.Exists(startingScene))
                EditorSceneManager.OpenScene(startingScene);

            string outLog = "Library/FYP2/vr-hands-setup.txt";
            Directory.CreateDirectory(Path.GetDirectoryName(outLog));
            File.WriteAllText(outLog, report.ToString());
            Debug.Log("[FYP2] VrHandAndControllerSetup complete:\n" + report);
        }

        static void WireSceneControllers(string scenePath, Transform leftPrefab, Transform rightPrefab, string label, StringBuilder report)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var controllers = UnityEngine.Object.FindObjectsOfType<ActionBasedController>(true);
            int wired = 0;

            foreach (var c in controllers)
            {
                bool isLeft  = c.name.IndexOf("Left",  StringComparison.OrdinalIgnoreCase) >= 0;
                bool isRight = c.name.IndexOf("Right", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isLeft && !isRight) continue;

                Transform targetPrefab = isLeft ? leftPrefab : rightPrefab;
                c.modelPrefab = targetPrefab;
                c.hideControllerModel = false;
                c.model = null;
                EditorUtility.SetDirty(c);
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                wired++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine($"  [{label}] {scenePath} -> wired {wired} ActionBasedController(s) (Left={leftPrefab.name}, Right={rightPrefab.name})");
        }

        static GameObject BuildVrHandPrefab(string fbxPath, string prefabPath, bool isLeft, Material skinMat, Material cuffClothMat, Material cuffGoldMat)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new FileNotFoundException("Missing XR Hand FBX: " + fbxPath);

            var root = new GameObject(isLeft ? "VRHand_Left" : "VRHand_Right");
            var meshInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            meshInst.name = isLeft ? "LeftHandMesh" : "RightHandMesh";
            meshInst.transform.SetParent(root.transform, false);
            meshInst.transform.localPosition = Vector3.zero;
            meshInst.transform.localRotation = Quaternion.identity;
            meshInst.transform.localScale = Vector3.one * 0.93f;

            // Pre-align hand mesh in prefab so Edit Mode preview matches runtime cleanly
            string prefix = isLeft ? "L_" : "R_";
            var bones = meshInst.GetComponentsInChildren<Transform>(true);
            Transform FindBone(string s) => bones.FirstOrDefault(t => t.name == prefix + s);
            var wrist = FindBone("Wrist");
            var palm  = FindBone("Palm");
            var idxP  = FindBone("IndexProximal");
            var midP  = FindBone("MiddleProximal");
            var litP  = FindBone("LittleProximal");
            if (wrist && idxP && midP && litP)
            {
                Vector3 fwd = (midP.position - wrist.position).normalized;
                Vector3 up  = Vector3.ProjectOnPlane(idxP.position - litP.position, fwd).normalized;
                if (fwd.sqrMagnitude > 0.001f && up.sqrMagnitude > 0.001f)
                {
                    Quaternion cur = Quaternion.LookRotation(fwd, up);
                    Quaternion target = Quaternion.Euler(0f, 0f, isLeft ? -22f : 22f);
                    meshInst.transform.rotation = target * Quaternion.Inverse(cur) * meshInst.transform.rotation;
                }
                Vector3 anchor = palm ? Vector3.Lerp(palm.position, midP.position, 0.25f) : Vector3.Lerp(wrist.position, midP.position, 0.58f);
                meshInst.transform.position += new Vector3(0f, -0.012f, 0.016f) - anchor;
            }

            foreach (var r in meshInst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = skinMat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer smr)
                    smr.updateWhenOffscreen = true;
            }

            // Attach sleek tapered dark-cloth + subtle gold-trim wrist cuff covering the wrist cut-off cleanly
            var cuffFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WristCuffFbxPath);
            if (cuffFbx && wrist && idxP && midP && litP)
            {
                var cuffInst = (GameObject)PrefabUtility.InstantiatePrefab(cuffFbx);
                cuffInst.name = "VrHandWristCuff";
                cuffInst.transform.SetParent(meshInst.transform, true);
                Vector3 fwd = (midP.position - wrist.position).normalized;
                Vector3 up  = Vector3.ProjectOnPlane(idxP.position - litP.position, fwd).normalized;
                cuffInst.transform.rotation = Quaternion.LookRotation(fwd, up);
                // Center slightly inward along palm thickness to hug the anatomical wrist opening cleanly
                Vector3 palmNormal = Vector3.Cross(idxP.position - wrist.position, litP.position - wrist.position).normalized;
                cuffInst.transform.position = wrist.position - fwd * 0.002f + palmNormal * (isLeft ? -0.002f : 0.002f);
                cuffInst.transform.localScale = Vector3.one * 0.96f;
                foreach (var cr in cuffInst.GetComponentsInChildren<Renderer>(true))
                {
                    cr.sharedMaterial = cr.name.Contains("Trim") ? cuffGoldMat : cuffClothMat;
                    cr.shadowCastingMode = ShadowCastingMode.On;
                    cr.receiveShadows = true;
                }
            }

            var anim = root.AddComponent<ArticulatedVrHandVisuals>();
            anim.IsLeftHand = isLeft;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        struct QuestMaterials
        {
            public Material white, faceplate, buttons, thumbstick, triggers, accent, strap;
        }

        static GameObject BuildQuest3SPrefab(string fbxPath, string prefabPath, bool isLeft, QuestMaterials mats)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (!fbx) throw new FileNotFoundException("Missing Quest 3S FBX: " + fbxPath);

            var root = new GameObject(isLeft ? "MetaQuest3S_Left" : "MetaQuest3S_Right");
            var meshInst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            meshInst.name = isLeft ? "MetaQuest3S_Left_Model" : "MetaQuest3S_Right_Model";
            meshInst.transform.SetParent(root.transform, false);
            meshInst.transform.localPosition = Vector3.zero;
            meshInst.transform.localRotation = Quaternion.identity;
            meshInst.transform.localScale = Vector3.one;

            bool foundHomeButton = false;
            foreach (var r in meshInst.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n == "Button_Home")
                {
                    foundHomeButton = true;
                    r.sharedMaterial = mats.buttons;
                }
                else if (n.Contains("Shell")) r.sharedMaterial = mats.white;
                else if (n.Contains("Faceplate")) r.sharedMaterial = mats.faceplate;
                else if (n.Contains("Buttons")) r.sharedMaterial = mats.buttons;
                else if (n.Contains("Thumbstick")) r.sharedMaterial = mats.thumbstick;
                else if (n.Contains("Triggers")) r.sharedMaterial = mats.triggers;
                else if (n.Contains("Accents")) r.sharedMaterial = mats.accent;
                else if (n.Contains("Lanyard")) r.sharedMaterial = mats.strap;
                else r.sharedMaterial = mats.white;

                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            if (!foundHomeButton)
                Debug.LogWarning("[FYP2] MetaQuest3S FBX is missing dedicated Button_Home child renderer: " + fbxPath);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static Material CreateOrUpdateSkinMaterial()
        {
            string normalPath = TextureDir + "/VrHandSkinNormal.png";
            GenerateSkinMicroNormal(normalPath);
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            string matPath = MaterialDir + "/RealisticVrHandSkin.mat";
            var mat = LoadOrCreateStandardMaterial(matPath);
            mat.color = new Color(0.84f, 0.65f, 0.53f, 1f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Glossiness", 0.34f);
            if (normalTex)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 0.18f);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void GenerateSkinMicroNormal(string assetPath)
        {
            const int size = 256;
            float[,] h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    // Seamless periodic multi-octave skin pore & gentle knuckle grain
                    float n1 = Mathf.Sin(u * Mathf.PI * 16f) * Mathf.Cos(v * Mathf.PI * 16f) * 0.25f;
                    float n2 = Mathf.PerlinNoise(u * 28f + 3.1f, v * 28f + 7.4f) * 0.50f;
                    float n3 = Mathf.PerlinNoise(u * 64f + 11.7f, v * 64f + 2.3f) * 0.25f;
                    h[x, y] = n1 + n2 + n3;
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (h[xp, y] - h[xm, y]) * 1.6f;
                    float dy = (h[x, yp] - h[x, ym]) * 1.6f;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        static QuestMaterials CreateOrUpdateQuestMaterials()
        {
            Material Make(string name, Color col, float smoothness, float metallic)
            {
                var m = LoadOrCreateStandardMaterial(MaterialDir + "/" + name + ".mat");
                m.color = col;
                m.SetFloat("_Glossiness", smoothness);
                m.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(m);
                return m;
            }

            return new QuestMaterials
            {
                white      = Make("Quest3S_MatteWhite",     new Color(0.92f, 0.93f, 0.94f, 1f), 0.56f, 0.00f),
                faceplate  = Make("Quest3S_BlackFaceplate", new Color(0.09f, 0.10f, 0.12f, 1f), 0.72f, 0.05f),
                buttons    = Make("Quest3S_Buttons",        new Color(0.15f, 0.16f, 0.19f, 1f), 0.84f, 0.08f),
                thumbstick = Make("Quest3S_Thumbstick",     new Color(0.13f, 0.14f, 0.16f, 1f), 0.36f, 0.00f),
                triggers   = Make("Quest3S_Triggers",       new Color(0.24f, 0.25f, 0.28f, 1f), 0.60f, 0.08f),
                accent     = Make("Quest3S_AccentRim",      new Color(0.68f, 0.71f, 0.75f, 1f), 0.78f, 0.80f),
                strap      = Make("Quest3S_WristStrap",     new Color(0.74f, 0.75f, 0.78f, 1f), 0.16f, 0.00f),
            };
        }

        static Material LoadOrCreateStandardMaterial(string path)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
