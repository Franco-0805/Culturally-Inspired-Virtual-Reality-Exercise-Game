#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Shared;
using FYP2.TaiChi;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class TaiChiSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes_dst/TaiChiPractice.unity";
        const string Root = "Assets/FYP2/TaiChi";
        const string Rig = "Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/Prefabs/XR Interaction Setup.prefab";
        const string PlayerAvatar = "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Blue.prefab";

        [MenuItem("Tools/FYP2/Assign Tai Chi Player Avatar")]
        public static void AssignPlayerAvatar()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != ScenePath)
                throw new InvalidOperationException("Open TaiChiPractice in Edit Mode first.");
            var game = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<TaiChiPracticeGame>(true)).FirstOrDefault(g => g);
            if (!game) throw new InvalidOperationException("Tai Chi practice controller is missing.");
            SetPlayerAvatar(game);
            EditorSceneManager.SaveScene(scene);
        }

        static void SetPlayerAvatar(TaiChiPracticeGame game)
        {
            var playerAvatar = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerAvatar);
            if (!playerAvatar) throw new InvalidOperationException("The Tai Chi humanoid prefab is missing.");
            var serializedGame = new SerializedObject(game);
            serializedGame.FindProperty("playerAvatar").objectReferenceValue = playerAvatar;
            serializedGame.ApplyModifiedProperties();
        }
        [MenuItem("Tools/FYP2/Build Tai Chi Practice")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before building Tai Chi.");
            var previous = EditorSceneManager.GetActiveScene();
            if (previous.isDirty) EditorSceneManager.SaveScene(previous);
            if (File.Exists(ScenePath)) throw new InvalidOperationException("TaiChiPractice already exists; edit it in place instead of rebuilding over it.");
            Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Poses");
            Directory.CreateDirectory("Documentation/FYP2/TaiChi"); AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var environment = new GameObject("Tai Chi - lightweight practice courtyard").transform;
            var stone = Material("Pale stone", new Color(.65f, .65f, .56f));
            var timber = Material("Warm timber", new Color(.31f, .16f, .08f));
            var roof = Material("Jade roof", new Color(.08f, .23f, .24f));
            var leaf = Material("Bamboo", new Color(.13f, .3f, .2f));
            var gold = Material("Gold trim", new Color(.76f, .5f, .17f));
            var cloth = Material("Guide robe", new Color(.12f, .35f, .38f));
            var skin = Material("Guide neutral face", new Color(.78f, .69f, .52f));
            var marker = Material("Hand target glass", new Color(.2f, .8f, 1, .3f));
            marker.SetFloat("_Mode", 3); marker.SetInt("_SrcBlend", (int)BlendMode.One); marker.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            marker.SetInt("_ZWrite", 0); marker.EnableKeyword("_ALPHAPREMULTIPLY_ON"); marker.EnableKeyword("_EMISSION"); marker.renderQueue = 3000; EditorUtility.SetDirty(marker);
            Primitive("Practice foundation", PrimitiveType.Cube, environment, new Vector3(0, -.12f, 1), new Vector3(8.6f, .2f, 8.6f), stone, true);
            Primitive("Timber practice circle", PrimitiveType.Cylinder, environment, new Vector3(0, .002f, -1.5f), new Vector3(2.5f, .012f, 2.5f), timber);
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Garden side wall", PrimitiveType.Cube, environment, new Vector3(side * 4.15f, .8f, 1), new Vector3(.2f, 1.6f, 8.4f), stone, true);
                for (int z = 0; z < 4; z++)
                {
                    Vector3 point = new Vector3(side * 3.65f, 0, -1.8f + z * 1.8f);
                    Primitive("Bamboo planter", PrimitiveType.Cube, environment, point + Vector3.up * .2f, new Vector3(.65f, .4f, .8f), roof);
                    for (int n = 0; n < 3; n++)
                    {
                        Primitive("Bamboo stem", PrimitiveType.Cylinder, environment, point + new Vector3((n - 1) * .15f, 1.05f, 0), new Vector3(.04f, .85f, .04f), leaf);
                        var foliage = Primitive("Bamboo leaves", PrimitiveType.Sphere, environment, point + new Vector3((n - 1) * .2f, 1.5f + n * .12f, 0), new Vector3(.7f, .13f, .35f), leaf);
                        foliage.transform.localRotation = Quaternion.Euler(0, n * 60, n % 2 == 0 ? 20 : -20);
                    }
                }
                foreach (float z in new[] { 1.8f, 4.2f }) Primitive("Pavilion post", PrimitiveType.Cylinder, environment, new Vector3(side * 3, 1.5f, z), new Vector3(.22f, 1.5f, .22f), timber, true);
                var plane = Primitive("Sloped roof", PrimitiveType.Cube, environment, new Vector3(0, 3.3f, 3 + side * 1.1f), new Vector3(7.2f, .18f, 2.5f), roof);
                plane.transform.localRotation = Quaternion.Euler(side * 12, 0, 0);
            }
            Primitive("Pavilion ridge", PrimitiveType.Cube, environment, new Vector3(0, 3.55f, 3), new Vector3(7.4f, .13f, .18f), gold);
            Primitive("Rear garden wall", PrimitiveType.Cube, environment, new Vector3(0, 1.1f, 5), new Vector3(8.4f, 2.2f, .2f), stone, true);
            RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .74f, .81f); RenderSettings.ambientEquatorColor = new Color(.46f, .48f, .43f); RenderSettings.ambientGroundColor = new Color(.25f, .25f, .19f);
            var sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint", new Color(.46f, .61f, .67f)); sky.SetFloat("_Exposure", 1.1f);
            AssetDatabase.CreateAsset(sky, Root + "/Materials/Morning sky.mat"); RenderSettings.skybox = sky;
            var sun = new GameObject("Morning sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1, .86f, .66f); sun.intensity = 1; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, -28, 0);
            var setup = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Rig), scene); setup.name = "Tai Chi XR Interaction Setup";
            foreach (var vignette in setup.GetComponentsInChildren<TunnelingVignetteController>(true))
            { vignette.enabled = false; vignette.gameObject.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(vignette); PrefabUtility.RecordPrefabInstancePropertyModifications(vignette.gameObject); }
            var origin = setup.GetComponentInChildren<XROrigin>(); origin.transform.position = new Vector3(0, .04f, -1.5f);
            origin.CameraYOffset = 1.65f; origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;
            origin.CameraFloorOffsetObject.transform.localPosition = Vector3.up * 1.65f;
            origin.Camera.transform.localPosition = Vector3.zero; origin.Camera.fieldOfView = 68; origin.Camera.nearClipPlane = .05f; origin.Camera.farClipPlane = 100;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/FYP2/Shared/Fonts/NotoSansCJKsc SDF.asset");
            var root = new GameObject("Tai Chi session");
            var flow = root.AddComponent<SessionFlow>(); flow.gameId = "tai_chi";
            var store = root.AddComponent<SessionResultStore>(); store.flow = flow;
            var panel = root.AddComponent<SharedSessionPanel>(); panel.flow = flow; panel.resultStore = store; panel.font = font; panel.head = origin.Camera.transform; panel.showCompactStatus = false;
            panel.title = new LocalizedText("Tai Chi Practice", "太极手位练习");
            panel.briefing = new LocalizedText("Three gentle hand-position exercises.\n\nWatch the guide, match the blue and gold targets, and hold both hands still. Keep every movement comfortable.", "三个轻缓的双手位置练习。\n\n观察示范，把双手放进蓝色和金色目标，稳定保持。动作以舒适为准。");
            panel.tutorial = new LocalizedText("1. Watch the guide, then select START HOLD.\n2. Blue is left; gold is right.\n3. Keep both hands inside for two seconds.\n\nUse RECENTER or +/- to adjust your reach.", "1. 观察示范，点击开始保持。\n2. 蓝色对应左手，金色对应右手。\n3. 双手进入目标，保持两秒。\n\n可以重新定位，或用 +/- 调整范围。");
            var game = root.AddComponent<TaiChiPracticeGame>(); game.flow = flow; game.sessionPanel = panel; game.font = font; game.playerRig = origin.transform; game.head = origin.Camera.transform;
            SetPlayerAvatar(game);
            game.leftController = origin.GetComponentsInChildren<ActionBasedController>().First(c => c.name == "Left Controller");
            game.rightController = origin.GetComponentsInChildren<ActionBasedController>().First(c => c.name == "Right Controller");
            game.leftTarget = Target("Left target", "L", marker, font, root.transform); game.rightTarget = Target("Right target", "R", marker, font, root.transform);
            var guide = new GameObject("Mirror guide - hand-position demonstration").transform; guide.position = new Vector3(-1.2f, 0, 1.8f); game.guideRoot = guide;
            Primitive("Torso", PrimitiveType.Capsule, guide, new Vector3(0, 1, 0), new Vector3(.45f, .43f, .28f), cloth);
            Primitive("Head", PrimitiveType.Sphere, guide, new Vector3(0, 1.6f, 0), Vector3.one * .27f, skin);
            Primitive("Sash", PrimitiveType.Cube, guide, new Vector3(0, .92f, -.015f), new Vector3(.48f, .1f, .3f), gold);
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("Guide leg", PrimitiveType.Capsule, guide, new Vector3(side * .14f, .35f, 0), new Vector3(.17f, .35f, .17f), cloth);
                Primitive("Guide shoe", PrimitiveType.Cube, guide, new Vector3(side * .14f, .055f, -.07f), new Vector3(.2f, .11f, .34f), roof);
            }
            game.poses = CreatePoses();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList(); if (!scenes.Any(s => s.path == ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root; SceneView.lastActiveSceneView?.LookAt(new Vector3(0, 1, .5f), Quaternion.Euler(24, 0, 0), 10);
            File.WriteAllText("Documentation/FYP2/TaiChi/setup.txt", "Built " + ScenePath + "\nThree hand-position matches; not full-body posture assessment.\nExisting XR simulator and controller models; movement vignette disabled.\nMain Menu and DragonBoat were not opened or modified.\n");
        }
        static TaiChiPose[] CreatePoses()
        {
            var titles = new[] { new LocalizedText("Hands forward", "双手前举"), new LocalizedText("Hold a ball", "抱球手位"), new LocalizedText("Open the arms", "左右舒展") };
            var instructions = new[] { new LocalizedText("Move both hands forward, with relaxed elbows.", "双手向前，手肘自然放松。"), new LocalizedText("Keep the left hand above the right, as if holding a ball.", "左手在上，右手在下，仿佛轻轻抱球。"), new LocalizedText("Open both arms gently. Keep your shoulders relaxed.", "双臂轻轻展开，肩部保持放松。") };
            var facts = new[] { new LocalizedText("Taijiquan is associated with relaxed, circular movements.", "太极拳的特点包括放松而圆转的动作。"), new LocalizedText("Its practice brings movement together with breath and calm attention.", "太极练习把动作、呼吸与平静专注结合起来。"), new LocalizedText("These are introductory hand-position exercises inspired by Tai Chi, rather than a complete form.", "这里是受太极启发的入门手位练习，并非一整套拳架。") };
            var left = new[] { new Vector3(-.18f, -.3f, .48f), new Vector3(-.1f, -.22f, .4f), new Vector3(-.34f, -.29f, .4f) };
            var right = new[] { new Vector3(.18f, -.3f, .48f), new Vector3(.1f, -.48f, .4f), new Vector3(.34f, -.29f, .4f) };
            return Enumerable.Range(0, 3).Select(i => {
                var pose = ScriptableObject.CreateInstance<TaiChiPose>(); pose.title = titles[i]; pose.instruction = instructions[i]; pose.fact = facts[i]; pose.leftHand = left[i]; pose.rightHand = right[i]; pose.sourceUrl = "https://ich.unesco.org/en/RL/tai-chi-chuan-00424";
                AssetDatabase.CreateAsset(pose, Root + "/Poses/Position " + (i + 1) + ".asset"); return pose;
            }).ToArray();
        }
        static Transform Target(string name, string label, Material material, TMP_FontAsset font, Transform parent)
        {
            var go = Primitive(name, PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * .28f, material);
            var text = new GameObject("Hand label", typeof(TextMeshPro)); text.transform.SetParent(go.transform, false); text.transform.localPosition = new Vector3(0, .6f, 0);
            text.transform.localScale = Vector3.one / .28f;
            var tmp = text.GetComponent<TextMeshPro>(); tmp.font = font; tmp.text = label; tmp.fontSize = 1; tmp.alignment = TextAlignmentOptions.Center; tmp.rectTransform.sizeDelta = new Vector2(.3f, .2f); tmp.color = Color.white;
            return go.transform;
        }
        static Material Material(string name, Color color)
        {
            var material = new Material(Shader.Find("Standard")); material.color = color; material.SetFloat("_Glossiness", .2f); material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, Root + "/Materials/" + name + ".mat"); return material;
        }
        static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool collision = false)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material; if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }
    }
}
#endif
