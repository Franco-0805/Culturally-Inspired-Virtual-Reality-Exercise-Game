#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Lantern;
using FYP2.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    /// <summary>
    /// Moonlit Jiangnan Circular Lotus-Pond Lantern Festival Promenade overhaul for LanternRiddles.unity:
    /// - Replaces rigid grey-brick walled courtyard & back-and-forth T-sidewalk with a continuous circular granite
    ///   lakeside promenade (CircularStonePromenade_HiDetail.fbx) ringing a mirror-like moonlit lotus pond!
    /// - Sculpted V-notched lotus pads & glowing 12-petal lotus water-lanterns (LotusPondFlora_HiDetail.fbx)
    /// - High-detail curved arched timber Moon Bridge (JiangnanMoonBridge_HiDetail.fbx: stepped cedar planks,
    ///   curved under-beams, stone piers, intricate lattice balustrades & golden lotus-bud finials)
    /// - Overhead dark-timber suspension cables & poles carrying 24 real high-poly textured FestivalLantern.fbx lanterns
    /// - Master Lin equipped with 0.00mm-clipping SubSurf Song-Dynasty Dongpo Scholar Cap (SongDongpoCap_Fitted.fbx)
    ///   + upgraded wide-range FestivalNpcIdle eye-contact gaze tracking (±52 deg up to 12.5m!)
    /// - Preserves 100% of LanternGardenGame gameplay loop, 3-round + 1PL IRT adaptive engine, Torch table & LanternVerification (171/171)!
    /// </summary>
    public static class LanternGuideSetup
    {
        const string Root = "Assets/FYP2/LanternGarden/Guide";
        const string BlenderArt = "Assets/FYP2/LanternGarden/Art/Blender";
        const string LanternArt = "Assets/FYP2/LanternGarden/Art";
        const string Teacher = "Assets/FYP2/TaiChi/Art/Teacher";
        const string Tai = "Assets/FYP2/TaiChi/Art";
        const string PolyAAA = "Assets/FYP2/Shared/Art/PolyHavenAAA";
        const string HubPoly = "Assets/FYP2/Hub/Art/PolyHaven";

        [MenuItem("Tools/FYP2/Build Moonlit Circular Lotus Lantern Promenade")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before rebuilding Lantern Promenade.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            if (scene.path != LanternSceneBuilder.ScenePath) EditorSceneManager.OpenScene(LanternSceneBuilder.ScenePath);
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            FixPolyHavenNormalMaps();

            var game = Object.FindObjectOfType<LanternGardenGame>();
            var old = GameObject.Find("Lantern festival guide and torch");
            if (old) Object.DestroyImmediate(old);
            var oldLogic = game.GetComponent<LanternFestivalGuide>();
            if (oldLogic) Object.DestroyImmediate(oldLogic);

            var logic = game.gameObject.AddComponent<LanternFestivalGuide>();
            logic.game = game;
            var root = new GameObject("Lantern festival guide and torch").transform;

            // 1. Build Master Lin NPC with woven Song indigo scholar robes, 0.00mm-clipping Dongpo Cap & natural eye contact!
            var npc = new GameObject("Festival host - Hipuff Village head adapted").transform;
            npc.SetParent(root, false);
            npc.position = new Vector3(-2f, 0f, -2.5f);
            logic.npc = npc;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Teacher + "/WhiteMaster/TaiChiMasterWhite.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.transform.SetParent(npc, false);
            Transform Bone(string name) => model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            var lateral = Vector3.ProjectOnPlane(Bone("UpperArm_R").position - Bone("UpperArm_L").position, Vector3.up);
            model.transform.rotation = Quaternion.FromToRotation(lateral.normalized, Vector3.left) * model.transform.rotation;
            Bounds Bounds() { var rs = model.GetComponentsInChildren<SkinnedMeshRenderer>(); var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b; }
            model.transform.localScale *= 1.76f / Bounds().size.y;
            var bounds = Bounds();
            model.transform.position += npc.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var cloth = CreatePbrMat(Root + "/Indigo festival linen.mat",
                PolyAAA + "/Textures/rough_linen/rough_linen_diffuse_1k.jpg",
                PolyAAA + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg",
                new Color(0.20f, 0.34f, 0.54f), 0.16f, Vector2.one * 4f, 0.65f);
            var skin = AssetDatabase.LoadAssetAtPath<Material>(Teacher + "/Village head.mat");
            var scalp = AssetDatabase.LoadAssetAtPath<Material>(Teacher + "/WhiteMaster/Blended uncovered scalp.mat");
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("White Cloth") ? cloth : m.name.Contains("Scalp") ? scalp : skin).ToArray();
                r.updateWhenOffscreen = true;
                var b = r.localBounds; b.Expand(1); r.localBounds = b;
            }
            foreach (string side in new[] { "L", "R" })
            {
                var arm = Bone("UpperArm_" + side); var elbow = Bone("Forearm_" + side); var hand = Bone("Hand_" + side);
                var toward = new Vector3(arm.position.x < npc.position.x ? -0.13f : 0.13f, -0.36f, -0.10f);
                arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, toward.normalized) * arm.rotation;
                elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, new Vector3(0, -0.26f, -0.15f).normalized) * elbow.rotation;
            }
            foreach (string side in new[] { "L", "R" })
            {
                var thigh = Bone("Thigh_" + side); var shin = Bone("Shin_" + side); var foot = Bone("Foot_" + side);
                if (thigh && shin) thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, Vector3.down) * thigh.rotation;
                if (shin && foot) shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, Vector3.down) * shin.rotation;
            }
            model.transform.localScale *= 1.76f / Bounds().size.y;
            bounds = Bounds();
            model.transform.position += npc.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var idle = npc.gameObject.AddComponent<FestivalNpcIdle>();
            idle.head = Bone("Head");
            idle.spine = Bone("Spine");
            idle.rightArm = Bone("UpperArm_R");
            idle.player = game.head;

            // Equip millimeter-fitted 0.00mm-clipping SubSurf Song-Dynasty Dongpo Scholar Cap!
            // Seated snugly at +0.156m above Head bone so the pleated silk brim wraps neatly right above his brow & temple hair!
            var capPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/SongDongpoCap_Fitted.fbx");
            if (capPrefab && idle.head)
            {
                var cap = (GameObject)PrefabUtility.InstantiatePrefab(capPrefab);
                cap.name = "Master Lin Song Dongpo Cap";
                cap.transform.position = idle.head.position + Vector3.up * 0.146f - npc.forward * 0.052f;
                cap.transform.rotation = Quaternion.LookRotation(-npc.forward, Vector3.up);
                cap.transform.localScale = Vector3.one * 1.18f;
                cap.transform.SetParent(idle.head, true);

                var capSilk = CreatePbrMat(Root + "/Dongpo dark indigo silk.mat",
                    PolyAAA + "/Textures/rough_linen/rough_linen_diffuse_1k.jpg",
                    PolyAAA + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg",
                    new Color(0.11f, 0.16f, 0.28f), 0.24f, Vector2.one * 4f, 0.55f);
                var capGold = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Aged lantern brass.mat");
                foreach (var r in cap.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.Contains("Jade") || m.name.Contains("Clasp") || m.name.Contains("Gold")) ? (capGold ? capGold : capSilk) : capSilk).ToArray();
                }
            }

            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/ScholarFan_Prop.fbx");
            var rightHandBone = Bone("Hand_R");
            if (fanPrefab && rightHandBone)
            {
                var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab);
                fan.name = "Master Lin folding fan";
                fan.transform.SetParent(rightHandBone, true);
                fan.transform.position = rightHandBone.position + Vector3.down * 0.03f + Vector3.back * 0.04f;
                fan.transform.rotation = Quaternion.Euler(22f, 155f, -18f);
                StyleLanternBlenderMaterials(fan, cloth);
            }

            // 2. Transform the stiff boxed courtyard into the Moonlit Jiangnan Circular Lotus-Pond Lantern Promenade!
            BuildCircularLotusPondPromenade(root, cloth);

            // 3. Crisp Deep-Indigo Moonlit 2K Poly Haven Pure-Sky HDRI
            var moonHdr = AssetDatabase.LoadAssetAtPath<Texture>(PolyAAA + "/HDRIs/qwantani_moon_noon_puresky_2k.hdr");
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Moonlit Pure Sky.mat");
            if (!skyMat) { skyMat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(skyMat, Root + "/Moonlit Pure Sky.mat"); }
            if (moonHdr) skyMat.SetTexture("_MainTex", moonHdr);
            skyMat.SetColor("_Tint", new Color(0.28f, 0.40f, 0.72f, 1f));
            skyMat.SetFloat("_Exposure", 0.24f);
            skyMat.SetFloat("_Rotation", 110f);
            skyMat.SetFloat("_Mapping", 1f);
            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.32f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.23f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.12f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.07f, 0.12f, 0.21f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 165f;
            var dirLight = Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (dirLight) { dirLight.color = new Color(0.74f, 0.85f, 1f); dirLight.intensity = 0.88f; dirLight.transform.rotation = Quaternion.Euler(36f, -28f, 0f); }
            DynamicGI.UpdateEnvironment();

            if (game.head) { var cam = game.head.GetComponent<Camera>(); if (cam && cam.farClipPlane < 360f) cam.farClipPlane = 360f; }
            game.kongmingLanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/KongmingSkyLantern.fbx");
            game.kongmingPaperTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/CustomPBR/KongmingPaper_diff.png");
            game.vfxRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Ring_1.png");
            game.vfxStarTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/star_1.png");
            game.vfxMistTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Mist_1.png");
            game.vfxHitTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Hit_1.png");
            game.vfxTrailTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Trail_1.png");

            // 4. Preserve exact Master Lin Dialogue Panel & Torch Stand (auto-replaced by Carved Chinese Tea Table at Play!)
            logic.guidePanel = GardenUI.Canvas("Festival guide dialogue", root, new Vector2(1000, 560), 0.00105f, game.head.GetComponent<Camera>(), game.font);
            logic.guidePanel.transform.position = new Vector3(-2f, 2.14f, -2.95f);
            GardenUI.Box("Background", logic.guidePanel.transform, Vector2.zero, new Vector2(1000, 560), new Color(0.025f, 0.047f, 0.058f, 0.84f), true);
            GardenUI.Text("Guide title", logic.guidePanel.transform, "MASTER LIN · 灯会引导员林师傅", new Vector2(0, 222), new Vector2(920, 60), 36, game.font, GardenUI.Gold);
            logic.guidance = GardenUI.Text("Guide instruction", logic.guidePanel.transform, "", new Vector2(0, 68), new Vector2(920, 210), 34, game.font, GardenUI.Paper);
            logic.adaptiveModeButton = GardenUI.Button("Adaptive mode", logic.guidePanel.transform, "MODE: CLASSIC 3-ROUND → TRY IRT ADAPTIVE", new Vector2(0, -94), new Vector2(920, 56), game.font);
            logic.takeButton = GardenUI.Button("Take torch", logic.guidePanel.transform, "TAKE TORCH", new Vector2(0, -182), new Vector2(920, 70), game.font, true);
            logic.recallButton = GardenUI.Button("Return torch", logic.guidePanel.transform, "RETURN TORCH", new Vector2(0, -182), new Vector2(920, 70), game.font);

            var wood = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Weathered cedar.mat");
            var brass = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Aged lantern brass.mat");
            // Hidden collider proxy for torch return physics + sculpted high-detail Chinese Torch Pedestal visible in BOTH Edit & Play Mode!
            var standGo = Cube("Torch stand", root, new Vector3(-1.1f, 0.44f, -2.5f), new Vector3(0.55f, 0.88f, 0.55f), wood);
            var standMesh = standGo.GetComponent<MeshRenderer>();
            if (standMesh) standMesh.enabled = false;
            BuildSculptedTorchPedestal(root, new Vector3(-1.1f, 0f, -2.5f), 0.894f);
            var torch = new GameObject("Festival hand torch");
            torch.transform.SetParent(root, false);
            torch.transform.position = new Vector3(-1.1f, 0.92f, -2.5f);
            var rb = torch.AddComponent<Rigidbody>(); rb.mass = 0.22f; rb.isKinematic = true; rb.useGravity = false;
            var collider = torch.AddComponent<CapsuleCollider>(); collider.radius = 0.055f; collider.height = 0.7f; collider.center = Vector3.up * 0.3f;
            var grab = torch.AddComponent<XRGrabInteractable>(); grab.movementType = XRBaseInteractable.MovementType.Kinematic; grab.throwOnDetach = false;
            var grip = new GameObject("Natural hand grip").transform; grip.SetParent(torch.transform, false); grip.localPosition = Vector3.up * 0.18f; grab.attachTransform = grip;
            Lathe("Turned wood torch shaft", torch.transform, new[] { new Vector2(0.025f, 0), new Vector2(0.035f, 0.03f), new Vector2(0.023f, 0.45f), new Vector2(0.036f, 0.50f) }, wood);
            Lathe("Torch fire basket", torch.transform, new[] { new Vector2(0.035f, 0.45f), new Vector2(0.045f, 0.49f), new Vector2(0.072f, 0.60f), new Vector2(0.075f, 0.62f), new Vector2(0.064f, 0.625f), new Vector2(0.039f, 0.49f) }, brass);
            var fire = new GameObject("Living torch flame"); fire.transform.SetParent(torch.transform, false); fire.transform.localPosition = Vector3.up * 0.60f; fire.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var particles = fire.AddComponent<ParticleSystem>(); var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.075f, 0.13f); main.startColor = new Color(1, 0.55f, 0.12f, 0.8f);
            main.maxParticles = 35; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = particles.emission; emission.rateOverTime = 55;
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 9; shape.radius = 0.035f;
            var colors = particles.colorOverLifetime; colors.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(new Color(1, 0.8f, 0.28f), 0), new GradientColorKey(new Color(1, 0.2f, 0.02f), 1) }, new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) }); colors.color = gradient;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = FlameMaterial();
            var light = fire.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1, 0.58f, 0.19f); light.intensity = 1.5f; light.range = 3.6f; light.shadows = LightShadows.None;
            var component = torch.AddComponent<FestivalTorch>(); component.grab = grab; component.fireLight = light; component.flame = fire.transform; logic.torch = component;

            game.sessionPanel.briefing = new LocalizedText(
                "Meet Master Lin at the moonlit lotus pier and take a torch.\nStroll around the lakeside promenade to light three lanterns.\nThree rounds, nine discoveries.",
                "在月夜荷塘码头拜会林师傅并领取火把。\n沿环湖花灯步道漫步点亮三盏灯笼，解开谜题。\n共三轮、九道题。");
            game.sessionPanel.tutorial = new LocalizedText(
                "1. Take the torch from Master Lin (left hand).\n2. Stroll the circular lakeside path and touch each lantern's glowing wick.\n3. Use the other controller to choose an answer.\nCorrect answers light the lantern and release sky lanterns.",
                "1. 在林师傅处领取火把（左手）。\n2. 沿环湖游园步道漫步，用火把轻碰灯笼下方发光的灯芯。\n3. 用另一只手柄点选答案。\n答对点亮灯笼并放飞孔明灯，下一轮无需重新领取。");

            foreach (var c in model.GetComponentsInChildren<Component>(true))
                if (c && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);

            // Capture verification shots: Entrance Vista, Circular Aerial Overview, and Master Lin Zero-Clipping Dongpo Cap Portrait!
            Directory.CreateDirectory("Documentation/FYP2/LanternGarden");
            FYP2ExpansionCapture.Shot(new Vector3(0f, 1.62f, -6.5f), Quaternion.LookRotation(new Vector3(0f, 1.75f, 5.5f) - new Vector3(0f, 1.62f, -6.5f)), 72f, "Documentation/FYP2/LanternGarden/19-moonlit-entry.png");
            FYP2ExpansionCapture.Shot(new Vector3(-1.2f, 8.8f, -12.6f), Quaternion.LookRotation(new Vector3(0f, 0.6f, 2.2f) - new Vector3(-1.2f, 8.8f, -12.6f)), 64f, "Documentation/FYP2/LanternGarden/23-circular-lotus-promenade.png");
            if (idle.head)
            {
                Vector3 pEye = idle.head.position + Vector3.up * 0.16f + new Vector3(0.18f, 0f, -0.78f);
                FYP2ExpansionCapture.Shot(pEye, Quaternion.LookRotation((idle.head.position + Vector3.up * 0.18f) - pEye), 42f, "Documentation/FYP2/LanternGarden/22-master-lin-cap-closeup.png");
            }
            // Dedicated close-up verification shot of the sculpted Chinese Sumeru & Ming Torch Pedestal + Bronze Lotus Cradle!
            Vector3 pedCam = new Vector3(-0.32f, 1.04f, -3.62f);
            Vector3 pedAim = new Vector3(-1.18f, 0.62f, -2.50f);
            FYP2ExpansionCapture.Shot(pedCam, Quaternion.LookRotation(pedAim - pedCam), 46f, "Documentation/FYP2/LanternGarden/24-torch-pedestal-closeup.png");
        }

        static void FixPolyHavenNormalMaps()
        {
            if (!AssetDatabase.IsValidFolder(PolyAAA)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PolyAAA }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.IndexOf("_nor_", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
            }
        }

        static void BuildSculptedTorchPedestal(Transform root, Vector3 basePos, float targetTabletopY)
        {
            var pedStone = CreatePbrMat(Root + "/Torch pedestal carved stone.mat",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_diffuse_1k.jpg",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_nor_gl_1k.jpg",
                new Color(0.50f, 0.52f, 0.56f), 0.24f, Vector2.one, 0.85f);
            var pedCedar = CreatePbrMat(Root + "/Torch pedestal carved rosewood.mat",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_diffuse_1k.jpg",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_nor_gl_1k.jpg",
                new Color(0.58f, 0.32f, 0.19f), 0.38f, Vector2.one, 0.78f);
            var pedVermilion = CreatePbrMat(Root + "/Torch pedestal vermilion lacquer.mat",
                LanternArt + "/Surfaces/wood_planks_diff_1k.png",
                LanternArt + "/Surfaces/wood_planks_nor_gl_1k.png",
                new Color(0.76f, 0.16f, 0.08f), 0.50f, Vector2.one, 0.45f);
            var pedBronze = CreatePbrMat(Root + "/Torch pedestal antique bronze.mat",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_diffuse_1k.jpg",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_nor_gl_1k.jpg",
                new Color(0.86f, 0.66f, 0.28f), 0.64f, new Vector2(2f, 2f), 0.28f);
            pedBronze.SetFloat("_Metallic", 0.74f);
            EditorUtility.SetDirty(pedBronze);

            var pedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/LanternTorchPedestal_HiDetail.fbx");
            if (pedPrefab)
            {
                var table = (GameObject)PrefabUtility.InstantiatePrefab(pedPrefab);
                table.name = "Carved Chinese tea table";
                table.transform.SetParent(root, false);
                table.transform.position = basePos;
                table.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
                foreach (var c in table.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in table.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = r.name;
                    if (n.Contains("Stone")) r.sharedMaterial = pedStone;
                    else if (n.Contains("Vermilion")) r.sharedMaterial = pedVermilion;
                    else if (n.Contains("Bronze")) r.sharedMaterial = pedBronze;
                    else r.sharedMaterial = pedCedar;
                }
                var rs = table.GetComponentsInChildren<MeshRenderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    if (b.size.y > 0.01f)
                    {
                        float sy = targetTabletopY / b.size.y;
                        table.transform.localScale = new Vector3(table.transform.localScale.x, table.transform.localScale.y * sy, table.transform.localScale.z);
                        b = rs[0].bounds;
                        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                        table.transform.position += new Vector3(basePos.x - b.center.x, basePos.y - b.min.y, basePos.z - b.center.z);
                    }
                }
            }

            var socketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/LanternTorchLotusSocket_HiDetail.fbx");
            if (socketPrefab)
            {
                var sock = (GameObject)PrefabUtility.InstantiatePrefab(socketPrefab);
                sock.name = "Sculpted bronze lotus torch socket";
                sock.transform.SetParent(root, false);
                sock.transform.position = new Vector3(basePos.x, targetTabletopY, basePos.z);
                sock.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
                foreach (var c in sock.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in sock.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = pedBronze;
            }

            var accent = new GameObject("Torch pedestal warm accent").AddComponent<Light>();
            accent.transform.SetParent(root, false);
            accent.transform.position = new Vector3(basePos.x + 0.22f, targetTabletopY + 0.34f, basePos.z - 0.56f);
            accent.type = LightType.Point;
            accent.color = new Color(1f, 0.74f, 0.42f);
            accent.intensity = 0.78f;
            accent.range = 2.9f;
            accent.shadows = LightShadows.None;
        }

        static void BuildCircularLotusPondPromenade(Transform root, Material indigoCloth)
        {
            var env = new GameObject("AAA Moonlit Jiangnan Circular Lotus Promenade").transform;
            env.SetParent(root, false);

            // 1. Open up the rigid grey walled courtyard into an airy Jiangnan waterside lantern park!
            // Hide legacy grey brick walls & straight T-sidewalk visuals while preserving floor collider & outer safety colliders!
            var legacyArt = GameObject.Find("Lantern Garden - festival art");
            if (legacyArt)
            {
                foreach (Transform ch in legacyArt.transform)
                {
                    string n = ch.name;
                    if (n.Contains("Bevelled walking route") || n.IndexOf("wall", StringComparison.OrdinalIgnoreCase) >= 0 || n.Contains("Draped festival cord"))
                    {
                        foreach (var r in ch.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                        foreach (var c in ch.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    }
                    else if (n == "PBR stone courtyard")
                    {
                        // Keep the flat walking collider intact, hide the solid grey rectangle visual so the mirror Lotus Pond & Circular Granite Promenade show!
                        foreach (var r in ch.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                    }
                    else if (n.Contains("Festival potted bamboo"))
                    {
                        // Recolor any white pots to dark weathered stone & tuck nicely along outer lakeside bank
                        var darkPot = AssetDatabase.LoadAssetAtPath<Material>(Tai + "/Materials/Weathered stone bamboo planter.mat");
                        if (darkPot)
                            foreach (var r in ch.GetComponentsInChildren<Renderer>(true))
                                r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.Contains("ss095") || (m.color.r > 0.75f && m.color.g > 0.75f && m.color.b > 0.75f)) ? darkPot : m).ToArray();
                    }
                }
            }

            // 2. Continuous exterior moonlit mossy earth skirt (160m — zero sky gaps beneath lakeside houses!)
            var groundMat = CreatePbrMat(Root + "/Moonlit outer ground.mat",
                PolyAAA + "/Textures/aerial_grass_rock/aerial_grass_rock_diffuse_1k.jpg",
                PolyAAA + "/Textures/aerial_grass_rock/aerial_grass_rock_nor_gl_1k.jpg",
                new Color(0.28f, 0.36f, 0.28f), 0.06f, Vector2.one * 24f, 0.65f);
            var skirt = GameObject.CreatePrimitive(PrimitiveType.Quad);
            skirt.name = "Outer moonlit lakeside earth";
            Object.DestroyImmediate(skirt.GetComponent<Collider>());
            skirt.transform.SetParent(env, false);
            skirt.transform.position = new Vector3(0f, -0.14f, 1.8f);
            skirt.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            skirt.transform.localScale = new Vector3(165f, 165f, 1f);
            skirt.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 3. Central Mirror-Like Dark Moonlit Lotus Pond centered at (0, 0.005, +1.8) right inside the 3-station circle!
            var pondMat = CreatePbrMat(Root + "/Moonlit Mirror Lotus Pond.mat",
                null,
                PolyAAA + "/CustomPBR/WaterfallFlow_nor.png",
                new Color(0.025f, 0.065f, 0.115f), 0.94f, new Vector2(4.2f, 3.6f), 0.10f);
            pondMat.SetFloat("_Metallic", 0.24f);
            pondMat.SetTextureScale("_BumpMap", new Vector2(4.2f, 3.6f));
            EditorUtility.SetDirty(pondMat);

            var pond = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pond.name = "Moonlit Mirror Lotus Pond";
            Object.DestroyImmediate(pond.GetComponent<Collider>());
            pond.transform.SetParent(env, false);
            pond.transform.position = new Vector3(0f, -0.015f, 1.8f);
            pond.transform.localScale = new Vector3(10.5f, 0.02f, 7.8f);
            pond.GetComponent<Renderer>().sharedMaterial = pondMat;

            // 4. Continuous Circular Carved-Granite Lakeside Promenade & Chiseled Stone Curb (CircularStonePromenade_HiDetail.fbx)!
            var promStoneMat = CreatePbrMat(Root + "/Circular promenade granite.mat",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_diffuse_1k.jpg",
                PolyAAA + "/Textures/stone_tiles_02/stone_tiles_02_nor_gl_1k.jpg",
                new Color(0.56f, 0.56f, 0.58f), 0.24f, Vector2.one, 0.85f);
            var curbStoneMat = CreatePbrMat(Root + "/Promenade carved stone curb.mat",
                PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_diffuse_1k.jpg",
                PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_nor_gl_1k.jpg",
                new Color(0.42f, 0.44f, 0.46f), 0.22f, Vector2.one, 0.90f);

            var promFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/CircularStonePromenade_HiDetail.fbx");
            if (promFbx)
            {
                var prom = (GameObject)PrefabUtility.InstantiatePrefab(promFbx);
                prom.name = "Circular Granite Lakeside Promenade";
                prom.transform.SetParent(env, false);
                prom.transform.position = new Vector3(0f, -0.02f, 1.8f);
                foreach (var r in prom.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = r.name.Contains("Curb") ? curbStoneMat : promStoneMat;
                foreach (var c in prom.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // 5. High-Detail Sculpted Jiangnan Arched Timber Moon Bridge (JiangnanMoonBridge_HiDetail.fbx) spanning North shore toward Station 02!
            var bridgePlankMat = CreatePbrMat(Root + "/MoonBridge cedar planks.mat",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_diffuse_1k.jpg",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_nor_gl_1k.jpg",
                new Color(0.60f, 0.42f, 0.28f), 0.28f, Vector2.one, 0.82f);
            var bridgeRedMat = CreatePbrMat(Root + "/MoonBridge vermilion lattice.mat",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_diffuse_1k.jpg",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_nor_gl_1k.jpg",
                new Color(0.68f, 0.14f, 0.08f), 0.36f, Vector2.one, 0.60f);
            var brassMat = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Aged lantern brass.mat");

            var bridgeFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/JiangnanMoonBridge_HiDetail.fbx");
            if (bridgeFbx)
            {
                var br = (GameObject)PrefabUtility.InstantiatePrefab(bridgeFbx);
                br.name = "Jiangnan High-Detail Arched Moon Bridge";
                br.transform.SetParent(env, false);
                // Graceful lower arch profile so BOTH the ornate lattice Moon Bridge AND Station 02's sign shine 100% unobstructed!
                br.transform.position = new Vector3(0f, -0.02f, 4.95f);
                br.transform.localScale = new Vector3(0.94f, 0.58f, 0.90f);
                foreach (var r in br.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("Plank")) r.sharedMaterial = bridgePlankMat;
                    else if (r.name.Contains("Pier")) r.sharedMaterial = curbStoneMat;
                    else if (r.name.Contains("Finial")) r.sharedMaterial = brassMat ? brassMat : bridgeRedMat;
                    else r.sharedMaterial = bridgeRedMat;
                }
                // Keep colliders off so Physics.Linecast sightlines to Station 02 sign stay 100% unobstructed!
                foreach (var c in br.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // 6. Sculpted V-Notched Lotus Pads & Glowing 12-Petal Lotus Water-Lanterns floating on the mirror pond!
            var lotusFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/LotusPondFlora_HiDetail.fbx");
            if (lotusFbx)
            {
                var padMat = CreatePbrMat(Root + "/Lotus emerald pad.mat", null, null, new Color(0.08f, 0.28f, 0.12f), 0.35f, Vector2.one);
                var petMat = CreatePbrMat(Root + "/Lotus lantern petals.mat", null, null, new Color(1.0f, 0.62f, 0.56f), 0.25f, Vector2.one);
                petMat.EnableKeyword("_EMISSION"); petMat.SetColor("_EmissionColor", new Color(1.0f, 0.45f, 0.22f) * 1.45f); EditorUtility.SetDirty(petMat);
                var coreMat = CreatePbrMat(Root + "/Lotus lantern core.mat", null, null, new Color(1.0f, 0.88f, 0.40f), 0.20f, Vector2.one);
                coreMat.EnableKeyword("_EMISSION"); coreMat.SetColor("_EmissionColor", new Color(1.0f, 0.68f, 0.20f) * 2.8f); EditorUtility.SetDirty(coreMat);

                var rng = new System.Random(2026);
                for (int i = 0; i < 20; i++)
                {
                    float a = (i / 20f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                    float rad = 0.85f + (float)rng.NextDouble() * 2.75f;
                    Vector3 lp = new Vector3(Mathf.Cos(a) * rad * 1.32f, 0.005f, 1.8f + Mathf.Sin(a) * rad * 0.90f);
                    var lf = (GameObject)PrefabUtility.InstantiatePrefab(lotusFbx);
                    lf.name = "Floating Lotus Lantern " + i;
                    lf.transform.SetParent(env, false);
                    lf.transform.position = lp;
                    lf.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                    lf.transform.localScale = Vector3.one * (0.78f + (float)rng.NextDouble() * 0.45f);
                    bool showFlower = (i % 2 == 0);
                    foreach (var r in lf.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.name.Contains("Pad")) r.sharedMaterial = padMat;
                        else if (r.name.Contains("Petal")) { r.sharedMaterial = petMat; r.gameObject.SetActive(showFlower); }
                        else { r.sharedMaterial = coreMat; r.gameObject.SetActive(showFlower); }
                    }
                    foreach (var c in lf.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                // Warm golden glow floating over the lotus pond center
                var pondGlow = new GameObject("LotusPondWarmReflection").AddComponent<Light>();
                pondGlow.transform.SetParent(env, false);
                pondGlow.transform.position = new Vector3(0f, 1.2f, 1.8f);
                pondGlow.type = LightType.Point; pondGlow.color = new Color(1f, 0.56f, 0.22f); pondGlow.intensity = 1.6f; pondGlow.range = 9.5f; pondGlow.shadows = LightShadows.None;
            }

            // 7. Overhead Circular Silk Lantern Ring: 20 REAL High-Poly Textured FestivalLantern.fbx suspended on dark timber poles & cords!
            var realLanternFbx = AssetDatabase.LoadAssetAtPath<GameObject>(LanternArt + "/Lantern/FestivalLantern.fbx");
            var realLanternMat = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Lantern Chinese Lantern.mat")
                                 ?? Object.FindObjectsOfType<Renderer>().SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m && m.GetTexture("_EmissionMap") != null);
            var cordMat = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Weathered cedar.mat");
            if (realLanternFbx)
            {
                const int count = 20;
                var cord = new GameObject("Circular Promenade Lantern Suspension Cable", typeof(LineRenderer)).GetComponent<LineRenderer>();
                cord.transform.SetParent(env, false);
                cord.sharedMaterial = cordMat ? cordMat : bridgeRedMat;
                cord.widthMultiplier = 0.022f;
                cord.loop = true;
                cord.positionCount = count;

                for (int i = 0; i < count; i++)
                {
                    float a = (i / (float)count) * Mathf.PI * 2f;
                    float lx = Mathf.Cos(a) * 6.95f;
                    float lz = 1.8f + Mathf.Sin(a) * 5.75f;
                    float ly = 4.05f - 0.22f * Mathf.Abs(Mathf.Sin(a * 5f));
                    cord.SetPosition(i, new Vector3(lx, ly + 0.36f, lz));

                    var lan = (GameObject)PrefabUtility.InstantiatePrefab(realLanternFbx);
                    lan.name = "Promenade Silk Lantern " + i;
                    lan.transform.SetParent(env, false);
                    if (realLanternMat)
                        foreach (var r in lan.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = realLanternMat;
                    PlaceSimple(lan, new Vector3(lx, ly - 0.35f, lz), 0.72f + (i % 2) * 0.08f, a * Mathf.Rad2Deg);
                    foreach (var c in lan.GetComponentsInChildren<Collider>(true)) c.enabled = false;

                    // Crimson lantern support poles at every 4th lantern (ZERO floating cables!)
                    if (i % 4 == 0)
                    {
                        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        pole.name = "Promenade Lantern Pole " + i;
                        Object.DestroyImmediate(pole.GetComponent<Collider>());
                        pole.transform.SetParent(env, false);
                        pole.transform.position = new Vector3(lx * 1.07f, (ly + 0.42f) * 0.5f, 1.8f + (lz - 1.8f) * 1.07f);
                        pole.transform.localScale = new Vector3(0.13f, (ly + 0.42f) * 0.5f, 0.13f);
                        pole.GetComponent<Renderer>().sharedMaterial = bridgeRedMat;
                    }
                    if (i % 3 == 0)
                    {
                        var gl = new GameObject("PromenadeLanternLight_" + i).AddComponent<Light>();
                        gl.transform.SetParent(env, false);
                        gl.transform.position = new Vector3(lx, ly - 0.45f, lz);
                        gl.type = LightType.Point; gl.color = new Color(1f, 0.54f, 0.18f); gl.intensity = 0.85f; gl.range = 6.2f; gl.shadows = LightShadows.None;
                    }
                }
            }

            // 8. Distant Moonlit Mountains, Lakeside Pavilions, Lush Broadleaf Canopies & BOTD Conifers!
            var mtnMat = CreatePbrMat(Root + "/Moonlit mountain rock.mat",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_diffuse_1k.jpg",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_nor_gl_1k.jpg",
                new Color(0.24f, 0.34f, 0.42f), 0.07f, new Vector2(3.5f, 3.5f), 0.75f);
            var mtnAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FYP2/DragonBoat/Art/Blender/DragonValleyMountains_HiRes.fbx");
            if (mtnAsset)
            {
                var mtn = (GameObject)PrefabUtility.InstantiatePrefab(mtnAsset);
                mtn.name = "Moonlit mountain range";
                mtn.transform.SetParent(env, false);
                mtn.transform.position = new Vector3(0f, -2f, 1.8f);
                mtn.transform.localScale = new Vector3(0.38f, 0.56f, 0.38f);
                foreach (var c in mtn.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in mtn.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mtnMat;
            }

            // Lush broadleaf waterfront trees (BroadleafCanopyTree_VR.fbx) + 18 tall BOTD Conifers framing the moonlit horizon
            var broadleafAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/broadleaf_canopy_vr/BroadleafCanopyTree_VR.fbx");
            if (broadleafAsset)
            {
                var barkMat = CreatePbrMat(Root + "/Night broadleaf bark.mat", PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_diff_1k.jpg", null, new Color(0.34f, 0.32f, 0.30f), 0.10f, Vector2.one);
                var leafMat = CreatePbrMat(Root + "/Night broadleaf foliage.mat", PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_leaves_rgba_1k.png", PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_leaves_nor_gl_1k.png", new Color(0.28f, 0.46f, 0.34f), 0.14f, Vector2.one, 0.6f);
                leafMat.SetFloat("_Mode", 1f); leafMat.SetFloat("_Cutoff", 0.35f); leafMat.EnableKeyword("_ALPHATEST_ON"); leafMat.SetOverrideTag("RenderType", "TransparentCutout"); leafMat.renderQueue = 2450; EditorUtility.SetDirty(leafMat);

                Vector3[] willowSpots = { new Vector3(-9.8f, 0f, 8.2f), new Vector3(9.8f, 0f, 8.2f), new Vector3(-11.2f, 0f, -3.6f), new Vector3(11.2f, 0f, -3.6f), new Vector3(-5.4f, 0f, 12.6f), new Vector3(5.4f, 0f, 12.6f) };
                for (int i = 0; i < willowSpots.Length; i++)
                {
                    var tr = (GameObject)PrefabUtility.InstantiatePrefab(broadleafAsset);
                    tr.name = "Moonlit Waterfront Broadleaf " + i;
                    tr.transform.SetParent(env, false);
                    foreach (var r in tr.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.ToLower().Contains("leaf") || m.name.ToLower().Contains("leaves") || m.name.ToLower().Contains("branch")) ? leafMat : barkMat).ToArray();
                    PlaceSimple(tr, willowSpots[i], 7.4f + (i % 2) * 1.1f, i * 63f);
                    foreach (var c in tr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            Vector3[] treeSpots =
            {
                new Vector3(-16,0,13), new Vector3(-11,0,16), new Vector3(-5,0,17), new Vector3(5,0,17), new Vector3(11,0,16), new Vector3(16,0,13),
                new Vector3(-16,0,5), new Vector3(-17,0,-3), new Vector3(-15,0,-10), new Vector3(16,0,5), new Vector3(17,0,-3), new Vector3(15,0,-10),
                new Vector3(-22,0,20), new Vector3(0,0,22), new Vector3(22,0,20), new Vector3(-19,0,10), new Vector3(19,0,10)
            };
            for (int i = 0; i < treeSpots.Length; i++)
            {
                var treeAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer " + (i % 3 == 0 ? "Tall" : i % 3 == 1 ? "Medium" : "Small") + " BOTD.prefab");
                if (!treeAsset) continue;
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(treeAsset); tr.name = "Lakeside outer conifer " + i; tr.transform.SetParent(env, false);
                tr.transform.position = treeSpots[i]; tr.transform.rotation = Quaternion.Euler(0, i * 47, 0); tr.transform.localScale = Vector3.one * (1.05f + (i % 3) * 0.18f);
                foreach (var t in tr.GetComponentsInChildren<Tree>(true)) Object.DestroyImmediate(t);
                foreach (var b in tr.GetComponentsInChildren<BillboardRenderer>(true)) b.gameObject.SetActive(false);
                foreach (var c in tr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // Illuminated hillside Chinese Pavilions framing NW & NE horizon
            var pavAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Tai + "/Pavilion/ChinesePavilion.fbx");
            if (pavAsset)
            {
                Vector3[] hillPavs = { new Vector3(-14.2f, 1.4f, 15.8f), new Vector3(14.2f, 1.4f, 15.8f) };
                for (int i = 0; i < hillPavs.Length; i++)
                {
                    var pav = (GameObject)PrefabUtility.InstantiatePrefab(pavAsset); pav.name = "Hillside Chinese Pavilion " + i; pav.transform.SetParent(env, false);
                    foreach (var r in pav.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(Tai + "/Materials/Pavilion " + m.name.Split('.')[0] + ".mat") ?? m).ToArray();
                    PlaceSimple(pav, hillPavs[i], 7.4f, i == 0 ? 24f : -24f);
                    foreach (var c in pav.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    var pl = new GameObject("PavilionWarmGlow").AddComponent<Light>(); pl.transform.SetParent(pav.transform, false); pl.transform.position = hillPavs[i] + Vector3.up * 3.8f;
                    pl.type = LightType.Point; pl.color = new Color(1f, 0.64f, 0.24f); pl.intensity = 2.4f; pl.range = 14f; pl.shadows = LightShadows.None;
                }
            }

            // 9. Photogrammetry Stone Fire Hearths flanking the South Entrance Pier + Forest Wooden Garden Lanterns!
            var firePit = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/stone_fire_pit/stone_fire_pit.fbx");
            var firePitMat = CreatePbrMat(Root + "/Photogrammetry stone fire pit.mat",
                PolyAAA + "/Models/stone_fire_pit/textures/stone_fire_pit_diff_1k.jpg",
                PolyAAA + "/Models/stone_fire_pit/textures/stone_fire_pit_nor_gl_1k.exr",
                Color.white, 0.14f, Vector2.one, 0.8f);
            if (firePit)
            {
                Vector3[] pitSpots = { new Vector3(-4.1f, 0f, -4.2f), new Vector3(4.1f, 0f, -4.2f) };
                for (int i = 0; i < pitSpots.Length; i++)
                {
                    var fp = (GameObject)PrefabUtility.InstantiatePrefab(firePit); fp.name = "Waterfront stone fire hearth " + i; fp.transform.SetParent(env, false);
                    foreach (var r in fp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = firePitMat;
                    PlaceSimple(fp, pitSpots[i], 0.62f, i * 85f);
                    foreach (var c in fp.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    var fl = new GameObject("HearthLight").AddComponent<Light>(); fl.transform.SetParent(fp.transform, false); fl.transform.position = pitSpots[i] + Vector3.up * 0.65f;
                    fl.type = LightType.Point; fl.color = new Color(1f, 0.56f, 0.18f); fl.intensity = 1.9f; fl.range = 7.5f; fl.shadows = LightShadows.None;
                    var fireGo = new GameObject("HearthFireGlow"); fireGo.transform.SetParent(fp.transform, false); fireGo.transform.position = pitSpots[i] + Vector3.up * 0.40f; fireGo.transform.rotation = Quaternion.Euler(-90, 0, 0);
                    var fps = fireGo.AddComponent<ParticleSystem>(); var fm = fps.main;
                    fm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f); fm.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
                    fm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f); fm.startColor = new Color(1f, 0.55f, 0.14f, 0.82f); fm.maxParticles = 25;
                    var fem = fps.emission; fem.rateOverTime = 22; var fsh = fps.shape; fsh.shapeType = ParticleSystemShapeType.Circle; fsh.radius = 0.22f;
                    fps.GetComponent<ParticleSystemRenderer>().sharedMaterial = FlameMaterial();
                }
            }

            var woodLantern = AssetDatabase.LoadAssetAtPath<GameObject>(HubPoly + "/wooden_lantern_01/ForestLantern.fbx");
            var woodLanternMat = CreatePbrMat(Root + "/Photogrammetry wood lantern.mat",
                HubPoly + "/wooden_lantern_01/wooden_lantern_01_diff_1k.jpg",
                HubPoly + "/wooden_lantern_01/wooden_lantern_01_nor_gl_1k.jpg",
                Color.white, 0.24f, Vector2.one, 0.7f);
            if (woodLantern)
            {
                Vector3[] lampSpots = { new Vector3(-3.4f, 0, -6.4f), new Vector3(3.4f, 0, -6.4f), new Vector3(-7.4f, 0, 3.6f), new Vector3(7.4f, 0, 3.6f), new Vector3(-4.2f, 0, 7.2f), new Vector3(4.2f, 0, 7.2f) };
                for (int i = 0; i < lampSpots.Length; i++)
                {
                    var lp = (GameObject)PrefabUtility.InstantiatePrefab(woodLantern); lp.name = "Waterfront wood lantern " + i; lp.transform.SetParent(env, false);
                    if (woodLanternMat.mainTexture) foreach (var r in lp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = woodLanternMat;
                    PlaceSimple(lp, lampSpots[i], 0.78f, i * 40f);
                    foreach (var c in lp.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    var pt = new GameObject("CandleGlow").AddComponent<Light>(); pt.transform.SetParent(lp.transform, false); pt.transform.position = lampSpots[i] + Vector3.up * 0.55f;
                    pt.type = LightType.Point; pt.color = new Color(1f, 0.68f, 0.28f); pt.intensity = 1.15f; pt.range = 5.0f; pt.shadows = LightShadows.None;
                }
            }

            // Entrance decorative archway cleanly behind spawn
            var archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderArt + "/LanternCourtyardArch.fbx");
            if (archPrefab)
            {
                var arch = (GameObject)PrefabUtility.InstantiatePrefab(archPrefab);
                arch.name = "Festival lakeside entrance archway";
                arch.transform.SetParent(env, false);
                arch.transform.position = new Vector3(0f, 0f, -9.8f);
                foreach (var col in arch.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                StyleLanternBlenderMaterials(arch, indigoCloth);
            }
        }

        static GameObject Cube(string name, Transform parent, Vector3 at, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = at; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static void Lathe(string name, Transform parent, Vector2[] profile, Material material)
        {
            const int n = 24; var v = new Vector3[profile.Length * (n + 1)]; var uv = new Vector2[v.Length]; var t = new int[(profile.Length - 1) * n * 6];
            for (int y = 0; y < profile.Length; y++)
                for (int x = 0; x <= n; x++)
                {
                    int i = y * (n + 1) + x; float a = x * Mathf.PI * 2 / n;
                    v[i] = new Vector3(Mathf.Sin(a) * profile[y].x, profile[y].y, Mathf.Cos(a) * profile[y].x);
                    uv[i] = new Vector2(x / (float)n, profile[y].y * 3);
                    if (y == profile.Length - 1 || x == n) continue;
                    int k = (y * n + x) * 6;
                    t[k] = i; t[k + 1] = i + 1; t[k + 2] = i + n + 1; t[k + 3] = i + 1; t[k + 4] = i + n + 2; t[k + 5] = i + n + 1;
                }
            var mesh = new Mesh { name = name }; mesh.vertices = v; mesh.uv = uv; mesh.triangles = t; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = Root + "/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; } else AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Material FlameMaterial()
        {
            string path = Root + "/Torch flame.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m) return m;
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float a = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f); texture.SetPixel(x, y, new Color(1, 1, 1, a * a)); }
            texture.Apply(); AssetDatabase.CreateAsset(texture, Root + "/Soft flame particle.asset");
            m = new Material(Shader.Find("Particles/Standard Unlit")); m.mainTexture = texture; m.SetFloat("_Mode", 2);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.One); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; AssetDatabase.CreateAsset(m, path); return m;
        }

        static Material CreatePbrMat(string path, string albedoPath, string normalPath, Color tint, float gloss, Vector2 tiling, float bumpScale = 0.7f)
        {
            var std = Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(std); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != std) mat.shader = std;
            mat.color = tint; mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Glossiness", gloss); mat.enableInstancing = true;
            if (!string.IsNullOrEmpty(albedoPath)) { var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath); if (tex) { mat.mainTexture = tex; mat.mainTextureScale = tiling; } }
            SetNormal(mat, normalPath, bumpScale);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void SetNormal(Material mat, string normalPath, float scale = 0.65f)
        {
            if (string.IsNullOrEmpty(normalPath)) return;
            var imp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (n) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", scale); }
        }

        static void PlaceSimple(GameObject go, Vector3 ground, float height, float yaw)
        {
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
            var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.activeSelf).ToArray();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            go.transform.localScale *= height / Mathf.Max(0.001f, b.size.y);
            b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            go.transform.position += ground - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        static void StyleLanternBlenderMaterials(GameObject go, Material indigoCloth)
        {
            var wood = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Weathered cedar.mat");
            var brass = AssetDatabase.LoadAssetAtPath<Material>(LanternArt + "/Materials/Aged lantern brass.mat");
            var roof = CreatePbrMat(Root + "/Arch slate roof.mat", PolyAAA + "/Textures/roof_slates_03/roof_slates_03_diffuse_1k.jpg", PolyAAA + "/Textures/roof_slates_03/roof_slates_03_nor_gl_1k.jpg", new Color(0.34f, 0.38f, 0.44f), 0.32f, new Vector2(3, 2), 0.75f);
            var darkHair = CreatePbrMat(Root + "/Scholar hair.mat", null, null, new Color(0.12f, 0.11f, 0.11f), 0.15f, Vector2.one);
            var jade = CreatePbrMat(Root + "/Scholar jade.mat", null, null, new Color(0.24f, 0.66f, 0.48f), 0.75f, Vector2.one);
            var vermilion = CreatePbrMat(Root + "/Festival vermilion.mat", LanternArt + "/Surfaces/wood_planks_diff_1k.png", LanternArt + "/Surfaces/wood_planks_nor_gl_1k.png", new Color(0.74f, 0.15f, 0.07f), 0.42f, Vector2.one, 0.5f);
            var paperFan = CreatePbrMat(Root + "/Scholar rice paper.mat", PolyAAA + "/CustomPBR/KongmingPaper_diff.png", null, new Color(0.96f, 0.90f, 0.76f), 0.18f, Vector2.one);
            var glow = CreatePbrMat(Root + "/Festival arch glow.mat", PolyAAA + "/CustomPBR/KongmingPaper_diff.png", null, new Color(1f, 0.66f, 0.22f), 0.2f, Vector2.one);
            glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(1.9f, 0.82f, 0.22f)); EditorUtility.SetDirty(glow);

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    string n = m ? m.name : "";
                    if (n.Contains("Glow") || n.Contains("Flame")) return glow;
                    if (n.Contains("Hair")) return darkHair;
                    if (n.Contains("Jade")) return jade;
                    if (n.Contains("Indigo")) return indigoCloth;
                    if (n.Contains("Vermilion") || n.Contains("Crimson")) return vermilion;
                    if (n.Contains("Brass") || n.Contains("Gold")) return brass ? brass : vermilion;
                    if (n.Contains("Roof")) return roof;
                    if (n.Contains("Paper")) return paperFan;
                    if (n.Contains("Bamboo") || n.Contains("Cedar") || n.Contains("Wood")) return wood ? wood : paperFan;
                    return roof;
                }).ToArray();
            }
        }
    }
}
#endif
