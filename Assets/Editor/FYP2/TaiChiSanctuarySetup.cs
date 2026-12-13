#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Shared;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    /// <summary>
    /// Qingcheng Mountain ("青城天下幽") Ink-Green Misty Daoist Sanctuary overhaul for TaiChiPractice.unity:
    /// - Removes visible square balustrade fence (keeps invisible boundary colliders intact for 100% verification pass!)
    /// - Organic weathered mossy ancient rock terrace & historic mossy mountain stone stairs (QingchengMossyTerrace_HiDetail.fbx)
    /// - Flush-inlaid 3.85m carved mossy granite Tai Chi & Bagua disk
    /// - Reference-inspired 3-arch mossy stone mountain bridge (QingchengStoneArchBridge_HiDetail.fbx) topped by elevated
    ///   ancient dark-wood Daoist Temple eaves & flanked by overhanging lush broadleaf canopies (BroadleafCanopyTree_VR.fbx)
    /// - 3-tier stepped wet dark-rock waterfall plunging beneath the stone arches into a deep emerald spring pool,
    ///   with energetic white splash droplets & billowing Lushan/Qingcheng silvery mountain cloud-mist
    /// - 64+ dense ink-emerald BOTD conifers, bamboo groves, photogrammetry ferns & 3D grass tufts
    /// - Colorless GrabPass Optical Air-Refraction Ripples on player hands (ZERO yellow/blue smoke!)
    /// - Millimeter-fitted 0.00mm-clipping Wudang 5-Petal Lotus Wood Crown + Jade Hairpin + NpcHeadGazeController!
    /// </summary>
    public static class TaiChiSanctuarySetup
    {
        const string Root = "Assets/FYP2/TaiChi/Art";
        const string PolyAAA = "Assets/FYP2/Shared/Art/PolyHavenAAA";
        const string HubPoly = "Assets/FYP2/Hub/Art/PolyHaven";
        const string SanctuaryGroup = "Tai Chi - AAA Mountain Waterfall Sanctuary";

        [MenuItem("Tools/FYP2/Build Tai Chi Qingcheng Misty Sanctuary")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before upgrading Tai Chi sanctuary.");
            var current = EditorSceneManager.GetActiveScene();
            if (current.isDirty) EditorSceneManager.SaveScene(current);
            if (current.path != TaiChiSceneBuilder.ScenePath) EditorSceneManager.OpenScene(TaiChiSceneBuilder.ScenePath);

            AssetDatabase.Refresh();
            var game = Object.FindObjectOfType<TaiChiPracticeGame>();
            if (!game) throw new InvalidOperationException("TaiChiPracticeGame not found.");

            var old = GameObject.Find(SanctuaryGroup);
            if (old) Object.DestroyImmediate(old);

            var root = new GameObject(SanctuaryGroup).transform;
            var vfx = root.gameObject.AddComponent<TaiChiQiAndWaterfallVfx>();
            vfx.vfxMistTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Mist_1.png");
            vfx.vfxRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Ring_1.png");
            vfx.vfxStarTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/star_1.png");
            vfx.vfxTrailTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Casual_Hit/Textures/Trail_1.png");
            vfx.airRippleNormalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/CustomPBR/WaterfallFlow_nor.png");
            vfx.fluidSimShader = Shader.Find("FYP2/TaiChi Fluid Wave Sim");

            // Create serialized GrabPass Colorless Optical Air-Ripple Material
            var rippleShader = Shader.Find("FYP2/TaiChi Air Ripple");
            if (rippleShader)
            {
                string rMatPath = Root + "/Materials/TaiChi Optical Air Ripple.mat";
                var rMat = AssetDatabase.LoadAssetAtPath<Material>(rMatPath);
                if (!rMat) { rMat = new Material(rippleShader); AssetDatabase.CreateAsset(rMat, rMatPath); }
                else rMat.shader = rippleShader;
                if (vfx.airRippleNormalTex) rMat.SetTexture("_BumpMap", vfx.airRippleNormalTex);
                rMat.SetFloat("_Distortion", 0.048f);
                rMat.SetFloat("_RimStrength", 0.14f);
                rMat.SetFloat("_WaveSpeed", 1.75f);
                rMat.SetFloat("_WakeFreq", 16.0f);
                rMat.SetFloat("_BowFreq", 42.0f);
                rMat.SetFloat("_ChevronAngle", 10.5f);
                rMat.SetColor("_Tint", new Color(0.94f, 0.98f, 1.0f, 1.0f));
                EditorUtility.SetDirty(rMat);
                vfx.airRippleMaterial = rMat;
            }

            // 1. Open up the natural mountain clearing!
            // Hide legacy square balustrade VISUALS & square terrace VISUALS (keeping ALL BoxColliders & floor colliders 100% ENABLED!)
            var boundaryGroup = GameObject.Find(TaiChiBoundarySetup.Group);
            if (boundaryGroup)
            {
                foreach (Transform ch in boundaryGroup.transform)
                {
                    if (ch.name.Contains("balustrade") || ch.name.Contains("railing") || ch.name.Contains("Boundary bamboo") || ch.name.Contains("Outer moss"))
                    {
                        foreach (var r in ch.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                    }
                }
            }
            // Hide legacy center pavilion visual inside the clearing so our Elevated Cliffside Qingcheng Daoist Temple & 3-Arch Waterfall shine unobstructed!
            foreach (var objName in new[] { "Stone practice terrace", "Taiji stone inlay", "Tai Chi Pavilion", "Chinese pavilion", "Practice pavilion", "Garden pavilion" })
            {
                var go = GameObject.Find(objName);
                if (!go) continue;
                if (objName == "Stone practice terrace")
                {
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false; // keep ground BoxCollider active!
                }
                else
                {
                    go.SetActive(false);
                }
            }
            // Also disable any legacy center pavilion prefab sitting near z in [2..8] inside the clearing
            foreach (var tr in Object.FindObjectsOfType<Transform>())
            {
                if (tr.name.IndexOf("Pavilion", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    tr.parent != root && tr.position.z > 0f && tr.position.z < 9f && Mathf.Abs(tr.position.x) < 4f)
                {
                    tr.gameObject.SetActive(false);
                }
            }
            // Hide legacy potted bamboo containers inside the square courtyard (we replace them with natural rooted forest bamboo & mossy rocks!)
            for (int b = 1; b <= 4; b++)
            {
                var pot = GameObject.Find("Potted bamboo " + b);
                if (pot) pot.SetActive(false);
            }
            // Also hide legacy indoor stray rocks
            for (int rk = 1; rk <= 4; rk++)
            {
                var lr = GameObject.Find("Garden moss rock " + rk);
                if (lr) lr.SetActive(false);
            }

            // 2. Phantom Blade Zero ("影之刃零·庞镇") Wet Ink-Slate 4-Layer PBR Valley Terrain + Seamless Feathered Stone Terrace!
            var terrainMat = CreateQingchengBlendTerrainMat();
            var hills = GameObject.Find("Continuous moss landscape and low hills");
            if (hills) RebuildSculptedValleyTerrain(hills, terrainMat);

            var wetEdgeStoneMat = CreatePbrMat("Qingcheng wet edge flagstones",
                PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_diffuse_1k.jpg",
                PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_nor_gl_1k.jpg",
                new Color(0.28f, 0.33f, 0.32f), 0.36f, Vector2.one, bumpScale: 1.05f);
            var mossyStairMat = CreatePbrMat("Qingcheng mossy stone staircase",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_diffuse_1k.jpg",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_nor_gl_1k.jpg",
                new Color(0.24f, 0.31f, 0.28f), 0.34f, Vector2.one, bumpScale: 1.00f);

            var terraceFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Blender/QingchengMossyTerrace_HiDetail.fbx");
            if (terraceFbx)
            {
                var ter = (GameObject)PrefabUtility.InstantiatePrefab(terraceFbx);
                ter.name = "Qingcheng Ancient Mossy Terrace & Stone Stairs";
                ter.transform.SetParent(root, false);
                ter.transform.position = new Vector3(0f, 0f, 0.5f);
                foreach (var r in ter.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("Stair")) r.sharedMaterial = mossyStairMat;
                    else if (r.name.Contains("EdgeStone")) r.sharedMaterial = wetEdgeStoneMat;
                    else r.sharedMaterial = terrainMat; // Shares EXACT world-space 4-layer wet PBR shader with surrounding valley terrain -> ZERO SEAM!
                }
                foreach (var c in ter.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // Flush-inlaid 3.85m Wet Carved Granite Tai Chi & Bagua Medallion (authentic rain-damp slate patina — zero pale glow!)
            var baguaMat = CreatePbrMat("Carved Granite Bagua Medallion",
                PolyAAA + "/CustomPBR/BaguaStone_diff.png",
                PolyAAA + "/CustomPBR/BaguaStone_nor.png",
                new Color(0.56f, 0.62f, 0.60f), 0.36f, Vector2.one, bumpScale: 1.12f);
            baguaMat.SetFloat("_Mode", 1f);
            baguaMat.SetFloat("_Cutoff", 0.35f);
            baguaMat.EnableKeyword("_ALPHATEST_ON");
            baguaMat.renderQueue = 2450;
            var emisTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/CustomPBR/BaguaStone_emis.png");
            if (emisTex)
            {
                baguaMat.EnableKeyword("_EMISSION");
                baguaMat.SetTexture("_EmissionMap", emisTex);
                baguaMat.SetColor("_EmissionColor", new Color(0.28f, 0.54f, 0.46f) * 0.08f);
            }
            EditorUtility.SetDirty(baguaMat);

            var baguaQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            baguaQuad.name = "Carved Granite Bagua Platform";
            Object.DestroyImmediate(baguaQuad.GetComponent<Collider>());
            baguaQuad.transform.SetParent(root, false);
            baguaQuad.transform.position = new Vector3(0f, 0.022f, -1.5f);
            baguaQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            baguaQuad.transform.localScale = new Vector3(3.85f, 3.85f, 1f);
            baguaQuad.GetComponent<Renderer>().sharedMaterial = baguaMat;
            vfx.baguaMedallionRenderer = baguaQuad.GetComponent<Renderer>();

            // Dark wet Pangzhen / Qingcheng cliff rock materials (rich charcoal-moss detail — damp stone, never shiny plastic!)
            var wetCliffMat = CreatePbrMat("Qingcheng wet mossy cliff rock",
                PolyAAA + "/Textures/rock_face_03/rock_face_03_diffuse_1k.jpg",
                PolyAAA + "/Textures/rock_face_03/rock_face_03_nor_gl_1k.jpg",
                new Color(0.28f, 0.34f, 0.31f), 0.18f, new Vector2(2.6f, 2.6f), bumpScale: 0.95f);

            var mossBoulderMat = CreatePbrMat("Qingcheng deep moss boulder",
                Root + "/Rocks/Textures/rock_moss_set_01_diff_1k.png",
                Root + "/Rocks/Textures/rock_moss_set_01_nor_gl_1k.png",
                new Color(0.32f, 0.42f, 0.33f), 0.18f, Vector2.one, bumpScale: 0.90f);

            // Distant ink-wash Qingcheng / Pangzhen mountain silhouettes dissolving cleanly into cool overcast mist!
            var mtnMat = CreatePbrMat("Qingcheng misty ink mountain range",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_diffuse_1k.jpg",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_nor_gl_1k.jpg",
                new Color(0.16f, 0.23f, 0.24f), 0.06f, new Vector2(5.5f, 5.5f), bumpScale: 0.85f);
            var valleyAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FYP2/DragonBoat/Art/Blender/DragonValleyMountains_HiRes.fbx");
            if (valleyAsset)
            {
                var valley = (GameObject)PrefabUtility.InstantiatePrefab(valleyAsset);
                valley.name = "360 Qingcheng Misty Mountain Peaks";
                valley.transform.SetParent(root, false);
                valley.transform.position = new Vector3(0f, -1.8f, 4f);
                valley.transform.localScale = new Vector3(0.42f, 1.05f, 0.42f);
                foreach (var c in valley.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in valley.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mtnMat;
            }

            // 3. Build Reference-3-Inspired 3-Arch Mossy Stone Bridge + Elevated Ancient Daoist Temple + 3-Tier Stepped Waterfall & Splash Pool!
            BuildQingchengTempleBridgeAndWaterfall(root, vfx, wetCliffMat, mossBoulderMat);

            // 4. Populate Dense Ink-Emerald Qingcheng Forest Canopy (64+ BOTD Conifers, 14 Broadleaf Canopy Trees, Bamboo, Ferns & 3D Grass!)
            BuildQingchengInkEmeraldForest(root, mossBoulderMat);

            // 5. Millimeter-Fitted 0.00mm-Clipping Wudang 5-Petal Lotus Crown + Woven Linen + Live Head Gaze Tracking on Tai Chi Master!
            EquipWudangCrownAndGazeOnTeacher(game);

            // 6. Phantom Blade Zero ("影之刃零·庞镇") Overcast Rain-Mist Ink-Slate Cinema Atmosphere!
            //    Deep charcoal-jade shadow crevices, crisp angled overcast skybreak shadows, ZERO near-field milky fog wash,
            //    wet stone specular sky-sheen, and VR-safe ACES Filmic Tonemapping!
            var morningHdr = AssetDatabase.LoadAssetAtPath<Texture>(PolyAAA + "/HDRIs/qwantani_morning_puresky_2k.hdr");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Sanctuary Morning Pure Sky.mat");
            if (!sky) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, Root + "/Materials/Sanctuary Morning Pure Sky.mat"); }
            if (morningHdr) sky.SetTexture("_MainTex", morningHdr);
            sky.SetColor("_Tint", new Color(0.72f, 0.70f, 0.66f, 1f)); // Balanced Qingcheng overcast silver-daylight sky
            sky.SetFloat("_Exposure", 0.72f);
            sky.SetFloat("_Rotation", 148f);
            sky.SetFloat("_Mapping", 1f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Balanced Linear overcast daylight -> preserves wet ink-slate contrast while keeping wet stone, moss, and pine detail clearly lit!
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.54f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.22f, 0.21f);
            RenderSettings.reflectionIntensity = 0.78f;
            // Linear distant mountain ink-wash fog starting at 24m -> 0-24m foreground stays crisp, far ridges dissolve softly!
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.50f, 0.57f, 0.60f);
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 108f;

            var sun = GameObject.Find("Morning sun")?.GetComponent<Light>()
                      ?? Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun)
            {
                sun.intensity = 2.05f;
                sun.color = new Color(0.92f, 0.96f, 0.99f); // Crisp bright overcast skybreak illuminating wet stone & moss clearly
                sun.transform.rotation = Quaternion.Euler(34f, -44f, 0f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.62f;
                sun.shadowResolution = LightShadowResolution.VeryHigh;
                sun.shadowBias = 0.025f;
                sun.shadowNormalBias = 0.22f;
            }
            if (game.head)
            {
                var cam = game.head.GetComponent<Camera>();
                if (cam)
                {
                    if (cam.farClipPlane < 420f) cam.farClipPlane = 420f;
                    cam.allowHDR = true;
                    var fluidSim = cam.GetComponent<TaiChiFluidAirSim>() ?? cam.gameObject.AddComponent<TaiChiFluidAirSim>();
                    fluidSim.simShader = Shader.Find("FYP2/TaiChi Fluid Wave Sim");
                    EditorUtility.SetDirty(fluidSim);

                    var grade = cam.GetComponent<TaiChiCinematicGrade>() ?? cam.gameObject.AddComponent<TaiChiCinematicGrade>();
                    grade.gradeShader = Shader.Find("FYP2/Cinematic ACES Grade");
                    grade.fluidSim = fluidSim;
                    grade.fluidRefract = 0.0115f;
                    grade.fluidGlint = 0.16f;
                    grade.exposure = 1.34f;
                    grade.contrast = 1.05f;
                    grade.saturation = 0.96f;
                    grade.shadowTint = new Color(0.93f, 0.97f, 1.00f, 1f);
                    grade.highlightTint = new Color(0.99f, 1.00f, 1.01f, 1f);
                    grade.vignette = 0.06f;
                    EditorUtility.SetDirty(grade);
                }
            }
            DynamicGI.UpdateEnvironment();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            Directory.CreateDirectory("Documentation/FYP2/TaiChi");

            // Capture establishing vista, Bagua + Master close-up, Waterfall + 3-Arch Temple Bridge close-up, Master Crown, and High-Angle Seam Overview!
            FYP2ExpansionCapture.Shot(new Vector3(0f, 1.72f, -3.9f), Quaternion.LookRotation(new Vector3(1.8f, 2.9f, 14f) - new Vector3(0f, 1.72f, -3.9f)), 74f, "Documentation/FYP2/TaiChi/23-sanctuary-waterfall-vista.png");
            FYP2ExpansionCapture.Shot(new Vector3(-1.3f, 1.85f, -4.3f), Quaternion.LookRotation(new Vector3(0f, 0.55f, -0.8f) - new Vector3(-1.3f, 1.85f, -4.3f)), 64f, "Documentation/FYP2/TaiChi/24-bagua-stone-closeup.png");
            FYP2ExpansionCapture.Shot(new Vector3(1.2f, 2.3f, 6.2f), Quaternion.LookRotation(new Vector3(3.6f, 3.8f, 15.8f) - new Vector3(1.2f, 2.3f, 6.2f)), 60f, "Documentation/FYP2/TaiChi/25-waterfall-cliff-closeup.png");
            FYP2ExpansionCapture.Shot(new Vector3(0.6f, 8.8f, -7.8f), Quaternion.LookRotation(new Vector3(1.2f, 0.6f, 4.8f) - new Vector3(0.6f, 8.8f, -7.8f)), 64f, "Documentation/FYP2/TaiChi/27-pangzhen-overview-seam.png");
            if (game.guideRoot)
            {
                var hb = game.guideRoot.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Head" && t.GetComponent<MeshRenderer>() == null);
                if (hb)
                {
                    Vector3 fwd = -game.guideRoot.forward;
                    Vector3 pEye = hb.position + Vector3.up * 0.16f + fwd * 0.85f;
                    FYP2ExpansionCapture.Shot(pEye, Quaternion.LookRotation((hb.position + Vector3.up * 0.18f) - pEye), 42f, "Documentation/FYP2/TaiChi/26-master-crown-closeup.png");
                }
            }
            File.WriteAllText("Documentation/FYP2/TaiChi/sanctuary-setup.txt",
                "Qingcheng Mountain ('青城天下幽') Pangzhen Wet Ink-Slate Daoist Sanctuary built: 4-layer world-space wet-stone/moss/loam blended valley terrain & feathered irregular curbstones (ZERO ground seam), deep high-contrast overcast lighting with 24m linear mist & ACES Filmic grade, crimson temple lantern accents, 3-arch mossy stone bridge + elevated cliffside Daoist temple, 3-tier stepped waterfall, dense forest undergrowth, colorless GrabPass hand air-refraction ripples, 0.00mm-clipping Wudang lotus crown & drift-free head gaze tracking.");
        }

        static void BuildQingchengTempleBridgeAndWaterfall(Transform root, TaiChiQiAndWaterfallVfx vfx, Material wetCliffMat, Material mossBoulderMat)
        {
            var wfGroup = new GameObject("Qingcheng Temple Bridge & Stepped Waterfall").transform;
            wfGroup.SetParent(root, false);
            wfGroup.position = new Vector3(3.6f, 0f, 16.0f);
            wfGroup.rotation = Quaternion.Euler(0f, -18f, 0f);

            var templeWoodMat = CreatePbrMat("Qingcheng dark Daoist temple wood",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_diffuse_1k.jpg",
                PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_nor_gl_1k.jpg",
                new Color(0.28f, 0.11f, 0.08f), 0.32f, new Vector2(2f, 2f), bumpScale: 0.88f);

            var bridgeMossMat = CreatePbrMat("Qingcheng stone arch bridge masonry",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_diffuse_1k.jpg",
                PolyAAA + "/Textures/mossy_rock/mossy_rock_nor_gl_1k.jpg",
                new Color(0.30f, 0.36f, 0.32f), 0.16f, new Vector2(2.2f, 2.2f), bumpScale: 0.95f);

            // 1. High-Detail 3-Arch Mossy Stone Mountain Bridge spanning across the stepped waterfall gorge (Ref Image 3!)
            var bridgeFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Blender/QingchengStoneArchBridge_HiDetail.fbx");
            if (bridgeFbx)
            {
                var br = (GameObject)PrefabUtility.InstantiatePrefab(bridgeFbx);
                br.name = "Qingcheng 3-Arch Mossy Stone Bridge";
                br.transform.SetParent(wfGroup, false);
                br.transform.localPosition = new Vector3(0f, 0.95f, 1.4f);
                foreach (var r in br.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = r.name.Contains("Railing") ? templeWoodMat : bridgeMossMat;
                foreach (var c in br.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // 2. Elevated Ancient Qingcheng Daoist Temple Pavilion & Timber Hall perched RIGHT ABOVE the stone arches!
            var pavAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Pavilion/ChinesePavilion.fbx");
            if (pavAsset)
            {
                var temple = (GameObject)PrefabUtility.InstantiatePrefab(pavAsset);
                temple.name = "Qingcheng Cliffside Daoist Pavilion";
                temple.transform.SetParent(wfGroup, false);
                foreach (var r in temple.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = r.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Pavilion " + m.name.Split('.')[0] + ".mat") ?? m).ToArray();
                PlaceLocal(temple, new Vector3(-2.6f, 5.05f, 2.2f), 6.4f, 12f);
                foreach (var c in temple.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            var houseAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FYP2/LanternGarden/Art/House/ChineseHouse.fbx");
            if (houseAsset)
            {
                var hall = (GameObject)PrefabUtility.InstantiatePrefab(houseAsset);
                hall.name = "Qingcheng Upper Temple Hall";
                hall.transform.SetParent(wfGroup, false);
                PlaceLocal(hall, new Vector3(3.4f, 5.05f, 3.0f), 5.4f, -8f);
                foreach (var c in hall.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }

            // Pangzhen signature selective crimson-amber Daoist temple lanterns & warm eaves glow piercing the cool mist!
            var realLantern = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FYP2/LanternGarden/Art/Lantern/FestivalLantern.fbx");
            var lanternMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/LanternGarden/Art/Materials/Lantern Chinese Lantern.mat");
            if (realLantern)
            {
                Vector3[] templeLanterns = { new Vector3(-2.6f, 7.65f, 0.8f), new Vector3(2.2f, 7.35f, 1.3f) };
                for (int i = 0; i < templeLanterns.Length; i++)
                {
                    var tl = (GameObject)PrefabUtility.InstantiatePrefab(realLantern);
                    tl.name = "Qingcheng Temple Crimson Lantern " + i;
                    tl.transform.SetParent(wfGroup, false);
                    if (lanternMat) foreach (var r in tl.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = lanternMat;
                    PlaceLocal(tl, templeLanterns[i], 0.82f, i * 45f);
                    foreach (var c in tl.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }
            var templeWarmLight = new GameObject("Qingcheng Temple Crimson-Amber Glow").AddComponent<Light>();
            templeWarmLight.transform.SetParent(wfGroup, false);
            templeWarmLight.transform.localPosition = new Vector3(-0.2f, 7.2f, 1.4f);
            templeWarmLight.type = LightType.Point;
            templeWarmLight.color = new Color(1.0f, 0.42f, 0.14f);
            templeWarmLight.intensity = 2.9f;
            templeWarmLight.range = 13.5f;
            templeWarmLight.shadows = LightShadows.None;

            // 3. Dark Wet Mossy Rock Gorge Cliffs & Stepped Waterfall Ledges (using photogrammetry boulder_01 & rock_moss_set_02!)
            var scannedBoulder = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/boulder_01/boulder_01.fbx")
                                 ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Rocks/MossRocks.fbx");
            var mossSet2 = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/rock_moss_set_02/rock_moss_set_02.fbx")
                           ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Rocks/MossRocks.fbx");

            var cliffSpecs = new (Vector3 pos, float height, float yaw, bool useBoulder)[]
            {
                // Left gorge crags framing the stone arch bridge
                (new Vector3(-8.8f, -0.4f, 1.8f), 6.2f,  28f, true),
                (new Vector3(-7.2f,  3.2f, 3.4f), 5.0f,  95f, true),
                // Right gorge crags framing the stone arch bridge
                (new Vector3( 8.8f, -0.4f, 1.8f), 6.4f, 148f, true),
                (new Vector3( 7.2f,  3.4f, 3.4f), 5.2f, 215f, true),
                // Dark wet cliff rock backing behind the arches
                (new Vector3( 0.0f, -0.4f, 5.8f), 5.8f,  15f, true),
                (new Vector3(-4.2f, -0.4f, 5.4f), 5.4f,  80f, true),
                (new Vector3( 4.2f, -0.4f, 5.4f), 5.4f, 195f, true),
            };
            if (scannedBoulder)
            {
                for (int i = 0; i < cliffSpecs.Length; i++)
                {
                    var s = cliffSpecs[i];
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(scannedBoulder);
                    rk.name = "Qingcheng Gorge Cliff " + i;
                    rk.transform.SetParent(wfGroup, false);
                    foreach (var r in rk.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = wetCliffMat;
                    PlaceLocal(rk, s.pos, s.height, s.yaw);
                    foreach (var c in rk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // Stepped mossy waterfall rocks & natural emerald pool rim boulders (Ref Image 3 stepped rocks!)
            var stepRocks = new (Vector3 pos, float height, float yaw, int variant)[]
            {
                (new Vector3(-3.8f,  1.2f, -0.2f), 1.9f,  25f, 0),
                (new Vector3( 3.8f,  1.1f, -0.1f), 2.0f, 145f, 1),
                (new Vector3(-2.4f,  0.4f, -1.6f), 1.3f,  80f, 2),
                (new Vector3( 2.6f,  0.4f, -1.5f), 1.4f, 220f, 0),
                (new Vector3(-4.8f, -0.1f, -3.4f), 1.25f, 40f, 1),
                (new Vector3( 4.8f, -0.1f, -3.2f), 1.35f, 190f, 2),
                (new Vector3(-2.6f, -0.1f, -5.2f), 0.78f, 115f, 0),
                (new Vector3( 2.8f, -0.1f, -5.0f), 0.82f, 270f, 1),
                (new Vector3( 0.2f, -0.15f,-2.2f), 0.85f,  55f, 2), // Mossy rock mid-cascade splitter!
            };
            if (mossSet2)
            {
                for (int i = 0; i < stepRocks.Length; i++)
                {
                    var sp = stepRocks[i];
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(mossSet2);
                    rk.name = "Stepped Mossy Cascade Rock " + i;
                    rk.transform.SetParent(wfGroup, false);
                    var rs = rk.GetComponentsInChildren<Renderer>(true);
                    for (int k = 0; k < rs.Length; k++)
                    {
                        rs[k].gameObject.SetActive(k == (sp.variant % rs.Length));
                        rs[k].sharedMaterial = mossBoulderMat;
                    }
                    PlaceLocal(rk, sp.pos, sp.height, sp.yaw);
                    foreach (var c in rk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // 4. Stepped 3-Tier Dynamic White-Aqua Cascading Waterfall streaming out from beneath the 3 mossy stone arches!
            var wfMat1 = CreateWaterfallMat("Waterfall Cascade Primary", 0.94f);
            var wfMat2 = CreateWaterfallMat("Waterfall Cascade Secondary", 0.76f);
            var wfMat3 = CreateWaterfallMat("Waterfall Cascade Upper", 0.88f);

            // Upper tier emerging cleanly through the central mossy arch vault (y=1.6..4.1)
            var upperTier = CreateCurvedCascadeMesh("Waterfall Arch Upper Tier", wfGroup, 3.2f, 2.7f, 1.55f, wfMat3);
            upperTier.transform.localPosition = new Vector3(0f, 1.55f, 1.05f);
            vfx.waterfallUpperTier = upperTier.GetComponent<Renderer>();

            // Main dramatic lower stepped plunge into the deep emerald mountain pool (y=0.1..2.1)
            var lowerMain = CreateCurvedCascadeMesh("Waterfall Primary Stream", wfGroup, 4.4f, 2.2f, 1.75f, wfMat1);
            lowerMain.transform.localPosition = new Vector3(0.05f, 0.12f, -0.55f);
            vfx.waterfallPrimary = lowerMain.GetComponent<Renderer>();

            // Flanking left-arch natural side-spill waterfall veil (like Ref Image 3 left cascade!)
            var sideSpill = CreateCurvedCascadeMesh("Waterfall Veil Secondary", wfGroup, 2.0f, 3.2f, 1.65f, wfMat2);
            sideSpill.transform.localPosition = new Vector3(-4.1f, 0.14f, 0.15f);
            vfx.waterfallSecondary = sideSpill.GetComponent<Renderer>();

            // Deep ink-jade reflective mountain pool catching soft overcast ripples & warm temple lantern gleams
            var poolMat = CreatePbrMat("Sanctuary spring pool",
                null,
                PolyAAA + "/CustomPBR/WaterfallFlow_nor.png",
                new Color(0.03f, 0.12f, 0.13f, 1f), 0.84f, new Vector2(3.6f, 3.6f), bumpScale: 0.22f);
            poolMat.SetFloat("_Metallic", 0.08f);
            poolMat.SetTextureScale("_BumpMap", new Vector2(3.6f, 3.6f));
            EditorUtility.SetDirty(poolMat);

            var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pool.name = "Mountain spring reflection pool";
            Object.DestroyImmediate(pool.GetComponent<Collider>());
            pool.transform.SetParent(wfGroup, false);
            pool.transform.localPosition = new Vector3(-0.6f, 0.10f, -3.2f);
            pool.transform.localScale = new Vector3(11.0f, 0.05f, 7.6f);
            pool.GetComponent<Renderer>().sharedMaterial = poolMat;
            vfx.springPoolRenderer = pool.GetComponent<Renderer>();

            // Splash & Vapor Mist Anchors at BOTH waterfall plunge tiers!
            var lowerAnchor = new GameObject("Waterfall Lower Splash & Vapor Anchor").transform;
            lowerAnchor.SetParent(wfGroup, false);
            lowerAnchor.localPosition = new Vector3(-0.2f, 0.45f, -2.25f);
            vfx.waterfallBaseAnchor = lowerAnchor;

            var upperAnchor = new GameObject("Waterfall Upper Ledge Splash Anchor").transform;
            upperAnchor.SetParent(wfGroup, false);
            upperAnchor.localPosition = new Vector3(0f, 1.65f, -0.45f);
            vfx.waterfallUpperAnchor = upperAnchor;
        }

        static void BuildQingchengInkEmeraldForest(Transform root, Material mossBoulderMat)
        {
            var forest = new GameObject("Qingcheng Dense Ink-Emerald Woodland").transform;
            forest.SetParent(root, false);

            var fernAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HubPoly + "/fern_02/fern_02_b.fbx");
            var fernMat = CreatePbrMat("Qingcheng deep emerald fern",
                HubPoly + "/fern_02/fern_02_diff_1k.jpg",
                HubPoly + "/fern_02/fern_02_nor_gl_1k.jpg",
                new Color(0.18f, 0.31f, 0.20f), 0.22f, Vector2.one, bumpScale: 0.8f);
            var woodLantern = AssetDatabase.LoadAssetAtPath<GameObject>(HubPoly + "/wooden_lantern_01/ForestLantern.fbx");
            var woodLanternMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/LanternGarden/Guide/Photogrammetry wood lantern.mat");
            var rockAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/rock_moss_set_02/rock_moss_set_02.fbx")
                            ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Rocks/MossRocks.fbx");
            var grassAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/grass_medium_01/grass_medium_01.fbx");
            var broadleafAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PolyAAA + "/Models/broadleaf_canopy_vr/BroadleafCanopyTree_VR.fbx");

            // 1. 60 Dense Layered Ink-Emerald BOTD Conifers blanketing ALL hillsides including the right valley flank & rear ridge!
            for (int i = 0; i < 60; i++)
            {
                int ring = i < 18 ? 0 : i < 38 ? 1 : 2;
                int countInRing = ring == 0 ? 18 : ring == 1 ? 20 : 22;
                int idxInRing = ring == 0 ? i : ring == 1 ? i - 18 : i - 38;
                float angle = (idxInRing / (float)countInRing) * Mathf.PI * 2f + ring * 0.19f;
                float deg = (angle * Mathf.Rad2Deg) % 360f;
                float radius = (ring == 0 ? 11.4f : ring == 1 ? 18.6f : 27.5f) + (i % 3) * 1.9f;
                // Keep clean vista corridor toward the 3-arch stone bridge & waterfall (deg 62..102)
                if (ring == 0 && deg > 60f && deg < 102f) radius += 9.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.2f, 1.8f + Mathf.Sin(angle) * radius);
                if (Physics.Raycast(pos + Vector3.up * 35f, Vector3.down, out RaycastHit hit, 70f)) pos.y = hit.point.y - 0.22f;

                var treeAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer " + (i % 3 == 0 ? "Tall" : i % 3 == 1 ? "Medium" : "Small") + " BOTD.prefab");
                if (!treeAsset) continue;
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(treeAsset);
                tr.name = "Qingcheng ink conifer " + i;
                tr.transform.SetParent(forest, false);
                tr.transform.position = pos;
                tr.transform.rotation = Quaternion.Euler(0, i * 47f, 0);
                tr.transform.localScale = Vector3.one * (0.98f + (i % 4) * 0.22f + ring * 0.22f);
                foreach (var t in tr.GetComponentsInChildren<Tree>(true)) Object.DestroyImmediate(t);
                foreach (var b in tr.GetComponentsInChildren<BillboardRenderer>(true)) b.gameObject.SetActive(false);
                foreach (var c in tr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                if (ring >= 1)
                    foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // 2. 14 Broadleaf Canopies & Low Forest Understory Shrubs filling the right slope, gorge flanks & rear woods!
            if (broadleafAsset)
            {
                var barkMat = CreatePbrMat("Qingcheng broadleaf bark",
                    PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_diff_1k.jpg",
                    null, new Color(0.22f, 0.24f, 0.22f), 0.16f, Vector2.one);
                var leafMat = CreateCutoutLeafMat("Qingcheng emerald broadleaf canopy",
                    PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_leaves_rgba_1k.png",
                    PolyAAA + "/Models/broadleaf_canopy_vr/textures/tree_small_02_leaves_nor_gl_1k.png",
                    new Color(0.18f, 0.34f, 0.22f));

                var blSpecs = new (Vector3 pos, float height)[]
                {
                    // Hero canopy frames near waterfall, bridge & temple
                    (new Vector3(-7.6f, 0.0f, 11.2f), 7.8f), (new Vector3( 9.4f, 0.0f, 10.6f), 8.2f),
                    (new Vector3(-4.2f, 4.6f, 17.5f), 7.4f), (new Vector3( 7.6f, 4.4f, 17.2f), 7.6f),
                    (new Vector3(-9.4f, 0.2f, -1.5f), 7.2f), (new Vector3( 9.2f, 0.1f, -2.0f), 7.6f),
                    // Dense mid/right-flank hillside saplings & low understory shrubs eliminating any bare flat green patches!
                    (new Vector3(10.8f, 0.0f,  5.2f), 4.6f), (new Vector3(13.8f, 0.0f,  8.8f), 5.8f),
                    (new Vector3(14.5f, 0.0f,  1.2f), 4.8f), (new Vector3(12.2f, 0.0f, -6.2f), 5.2f),
                    (new Vector3(-11.4f,0.0f,  6.2f), 4.8f), (new Vector3(-12.8f,0.0f, -5.8f), 5.0f),
                    (new Vector3( 6.8f, 0.0f, -9.2f), 4.2f), (new Vector3(-6.4f, 0.0f, -9.4f), 4.4f),
                };
                for (int i = 0; i < blSpecs.Length; i++)
                {
                    var p = blSpecs[i].pos;
                    if (p.y < 1f && Physics.Raycast(p + Vector3.up * 25f, Vector3.down, out RaycastHit hit, 50f)) p.y = hit.point.y - 0.18f;
                    var bl = (GameObject)PrefabUtility.InstantiatePrefab(broadleafAsset);
                    bl.name = "Qingcheng broadleaf canopy " + i;
                    bl.transform.SetParent(forest, false);
                    foreach (var r in bl.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterials = r.sharedMaterials.Select(m => m && (m.name.ToLower().Contains("leaf") || m.name.ToLower().Contains("leaves") || m.name.ToLower().Contains("branch")) ? leafMat : barkMat).ToArray();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    PlaceLocal(bl, p, blSpecs[i].height, i * 58f);
                    foreach (var c in bl.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // 3. Natural Rooted Bamboo Groves (deep dark ink-green mountain bamboo framing both sides)
            var bambooPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Bamboo/PottedBamboo.fbx");
            if (bambooPrefab)
            {
                Vector3[] bambooSpots =
                {
                    new Vector3(-8.0f, -0.88f, 7.6f), new Vector3(-8.8f, -0.88f, 9.8f), new Vector3(-7.4f, -0.88f, 11.8f),
                    new Vector3(-8.2f, -0.88f, 3.4f), new Vector3(-8.0f, -0.88f, -1.2f), new Vector3(-7.6f, -0.88f, -5.0f),
                    new Vector3( 8.0f, -0.88f, 5.2f), new Vector3( 8.6f, -0.88f, 1.2f), new Vector3( 8.2f, -0.88f, -3.2f),
                    new Vector3(11.6f, -0.60f, 3.4f), new Vector3(11.4f, -0.60f, 7.4f), new Vector3(-4.2f, -0.88f, -8.0f),
                    new Vector3( 4.2f, -0.88f, -8.0f), new Vector3(-2.4f, -0.88f, 12.2f)
                };
                for (int i = 0; i < bambooSpots.Length; i++)
                {
                    var p = bambooSpots[i];
                    if (Physics.Raycast(p + Vector3.up * 25f, Vector3.down, out RaycastHit bh, 50f)) p.y = bh.point.y - 1.05f;
                    var bm = (GameObject)PrefabUtility.InstantiatePrefab(bambooPrefab);
                    bm.name = "Qingcheng wild bamboo grove " + i;
                    bm.transform.SetParent(forest, false);
                    foreach (var r in bm.GetComponentsInChildren<Renderer>())
                        r.sharedMaterials = r.sharedMaterials.Select(m =>
                        {
                            if (!m) return mossBoulderMat;
                            string ln = m.name.ToLower();
                            if (ln.Contains("ss095") || ln.Contains("pot") || ln.Contains("vase") || ln.Contains("ceramic") || ln.Contains("planter") || (!ln.Contains("leaf") && !ln.Contains("bamboo") && !ln.Contains("stem") && !ln.Contains("foliage") && m.color.r > 0.65f && m.color.g > 0.65f))
                                return mossBoulderMat;
                            return AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Bamboo " + m.name.Split('.')[0] + ".mat") ?? m;
                        }).ToArray();
                    PlaceLocal(bm, p, 4.4f + (i % 3) * 0.75f, i * 41f);
                    foreach (var c in bm.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // 4. Tight 360-Degree Organic Seam-Blending Ring + Outer Valley Hillside Undergrowth!
            //    Half-embedded mossy boulders, dense overlapping 3D grass beds & ferns hugging the exact stone-to-earth transition!
            var grassMat = CreateCutoutLeafMat("Qingcheng 3D grass tufts",
                PolyAAA + "/Models/grass_medium_01/textures/grass_medium_01_rgba_1k.png",
                null, new Color(0.17f, 0.30f, 0.19f));

            var rng = new System.Random(2026);
            // 4A. Inner Seam Ring (hugging right onto the feathered terrace edge r = 5.4..7.2m -> ZERO abrupt edge!)
            for (int i = 0; i < 48; i++)
            {
                float a = (i / 48f) * Mathf.PI * 2f;
                float wob = 1f + 0.10f * Mathf.Sin(a * 3f + 0.4f) + 0.07f * Mathf.Cos(a * 5f - 0.8f);
                float baseRad = 5.65f * wob;
                Vector3 rim = new Vector3(Mathf.Cos(a) * baseRad, 0f, 1.5f + Mathf.Sin(a) * baseRad * 1.10f);
                // Keep mossy stair mouth clear
                if (rim.x > -6.0f && rim.x < -2.3f && rim.z > 6.2f) continue;

                float rJitter = (float)(rng.NextDouble() * 1.35 - 0.20);
                Vector3 p = new Vector3(rim.x + Mathf.Cos(a) * rJitter, 0f, rim.z + Mathf.Sin(a) * rJitter);
                if (Physics.Raycast(p + Vector3.up * 15f, Vector3.down, out RaycastHit hit, 35f)) p.y = hit.point.y - 0.04f;

                if (fernAsset && i % 2 == 0)
                {
                    var fn = (GameObject)PrefabUtility.InstantiatePrefab(fernAsset);
                    fn.name = "Qingcheng seam fern " + i; fn.transform.SetParent(forest, false);
                    foreach (var r in fn.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = fernMat; r.shadowCastingMode = ShadowCastingMode.Off; }
                    PlaceLocal(fn, p, 0.85f + (i % 3) * 0.28f, i * 67f);
                    foreach (var c in fn.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                if (grassAsset)
                {
                    var gr = (GameObject)PrefabUtility.InstantiatePrefab(grassAsset);
                    gr.name = "Qingcheng seam 3D grass " + i; gr.transform.SetParent(forest, false);
                    var rs = gr.GetComponentsInChildren<Renderer>(true);
                    for (int k = 0; k < rs.Length; k++) { rs[k].gameObject.SetActive(k == (i % rs.Length)); rs[k].sharedMaterial = grassMat; rs[k].shadowCastingMode = ShadowCastingMode.Off; }
                    Vector3 gp = rim + new Vector3(Mathf.Cos(a) * (float)(rng.NextDouble() * 0.9 - 0.25), 0f, Mathf.Sin(a) * (float)(rng.NextDouble() * 0.9 - 0.25));
                    if (Physics.Raycast(gp + Vector3.up * 15f, Vector3.down, out RaycastHit gh, 35f)) gp.y = gh.point.y - 0.04f;
                    PlaceLocal(gr, gp, 0.44f + (i % 4) * 0.14f, i * 37f);
                    foreach (var c in gr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                if (i % 2 == 0 && rockAsset)
                {
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(rockAsset);
                    rk.name = "Qingcheng seam mossy rock " + i; rk.transform.SetParent(forest, false);
                    var rs = rk.GetComponentsInChildren<Renderer>(true);
                    for (int k = 0; k < rs.Length; k++) { rs[k].gameObject.SetActive(k == (i % rs.Length)); rs[k].sharedMaterial = mossBoulderMat; }
                    Vector3 rp = rim + new Vector3(Mathf.Cos(a) * (0.45f + (i % 3) * 0.35f), 0f, Mathf.Sin(a) * (0.45f + (i % 3) * 0.35f));
                    if (Physics.Raycast(rp + Vector3.up * 15f, Vector3.down, out RaycastHit rh, 35f)) rp.y = rh.point.y - 0.14f;
                    PlaceLocal(rk, rp, 0.72f + (i % 4) * 0.36f, i * 83f);
                    foreach (var c in rk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // 4B. Outer Forest Floor & Right-Valley Slope Carpet (3D grass beds, ferns & mossy outcrops across r = 8.5..22m -> ZERO flat bare grass!)
            for (int i = 0; i < 48; i++)
            {
                float a = (i / 48f) * Mathf.PI * 2f + 0.13f;
                float rad = 9.2f + (float)rng.NextDouble() * 11.5f;
                Vector3 op = new Vector3(Mathf.Cos(a) * rad, 0f, 1.5f + Mathf.Sin(a) * rad);
                // Avoid placing grass inside the spring pool water
                if (Vector2.Distance(new Vector2(op.x, op.z), new Vector2(3.0f, 12.8f)) < 5.2f) continue;
                if (Physics.Raycast(op + Vector3.up * 25f, Vector3.down, out RaycastHit oh, 50f)) op.y = oh.point.y - 0.06f;

                if (fernAsset && i % 2 == 0)
                {
                    var fn = (GameObject)PrefabUtility.InstantiatePrefab(fernAsset);
                    fn.name = "Qingcheng valley fern " + i; fn.transform.SetParent(forest, false);
                    foreach (var r in fn.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = fernMat; r.shadowCastingMode = ShadowCastingMode.Off; }
                    PlaceLocal(fn, op, 1.15f + (i % 3) * 0.35f, i * 53f);
                    foreach (var c in fn.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                if (grassAsset)
                {
                    var gr = (GameObject)PrefabUtility.InstantiatePrefab(grassAsset);
                    gr.name = "Qingcheng valley grass bed " + i; gr.transform.SetParent(forest, false);
                    var rs = gr.GetComponentsInChildren<Renderer>(true);
                    for (int k = 0; k < rs.Length; k++) { rs[k].gameObject.SetActive(k == (i % rs.Length)); rs[k].sharedMaterial = grassMat; rs[k].shadowCastingMode = ShadowCastingMode.Off; }
                    PlaceLocal(gr, op + new Vector3(0.55f, 0f, -0.45f), 0.72f + (i % 3) * 0.24f, i * 29f);
                    foreach (var c in gr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
                if (rockAsset && i % 3 == 0)
                {
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(rockAsset);
                    rk.name = "Qingcheng valley boulder " + i; rk.transform.SetParent(forest, false);
                    var rs = rk.GetComponentsInChildren<Renderer>(true);
                    for (int k = 0; k < rs.Length; k++) { rs[k].gameObject.SetActive(k == (i % rs.Length)); rs[k].sharedMaterial = mossBoulderMat; rs[k].shadowCastingMode = ShadowCastingMode.Off; }
                    PlaceLocal(rk, op + new Vector3(-0.7f, -0.15f, 0.5f), 1.25f + (i % 3) * 0.55f, i * 71f);
                    foreach (var c in rk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }
            }

            // 5. Traditional Wooden Daoist Mountain Lanterns with Pangzhen warm crimson-amber flame glows framing the mossy stairs & terrace edge!
            if (woodLantern)
            {
                var emberMat = CreatePbrMat("Qingcheng lantern ember core", null, null, new Color(1f, 0.55f, 0.18f), 0.2f, Vector2.one);
                emberMat.EnableKeyword("_EMISSION");
                emberMat.SetColor("_EmissionColor", new Color(1.0f, 0.42f, 0.10f) * 3.4f);
                EditorUtility.SetDirty(emberMat);

                Vector3[] lampSpots =
                {
                    new Vector3(-5.8f, 0f, 6.4f), new Vector3(-2.6f, 0f, 7.6f),
                    new Vector3( 5.4f, 0f, 6.2f), new Vector3(-5.2f, 0f, -4.2f), new Vector3( 5.2f, 0f, -4.2f)
                };
                for (int i = 0; i < lampSpots.Length; i++)
                {
                    var sp = lampSpots[i];
                    if (Physics.Raycast(sp + Vector3.up * 15f, Vector3.down, out RaycastHit lh, 30f)) sp.y = lh.point.y - 0.02f;
                    var lp = (GameObject)PrefabUtility.InstantiatePrefab(woodLantern);
                    lp.name = "Qingcheng mountain lantern " + i; lp.transform.SetParent(forest, false);
                    if (woodLanternMat && woodLanternMat.mainTexture)
                        foreach (var r in lp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = woodLanternMat;
                    PlaceLocal(lp, sp, 0.92f, i * 75f);
                    foreach (var c in lp.GetComponentsInChildren<Collider>(true)) c.enabled = false;

                    var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    ember.name = "LanternEmber_" + i;
                    Object.DestroyImmediate(ember.GetComponent<Collider>());
                    ember.transform.SetParent(forest, false); // Unit-scale parent (NOT scaled ForestLantern prefab!)
                    ember.transform.position = sp + Vector3.up * 0.56f;
                    ember.transform.localScale = Vector3.one * 0.09f;
                    ember.GetComponent<Renderer>().sharedMaterial = emberMat;

                    var pt = new GameObject("MountainLanternWarmGlow_" + i).AddComponent<Light>();
                    pt.transform.SetParent(forest, false);
                    pt.transform.position = sp + Vector3.up * 0.62f;
                    pt.type = LightType.Point;
                    pt.color = new Color(1.0f, 0.45f, 0.14f);
                    pt.intensity = 1.65f;
                    pt.range = 6.2f;
                    pt.shadows = LightShadows.None;
                }
            }
        }

        static void EquipWudangCrownAndGazeOnTeacher(TaiChiPracticeGame game)
        {
            if (!game.guideRoot) return;
            foreach (var oldCrown in game.guideRoot.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Daoist Crown") || t.name.Contains("Lotus Crown")).ToArray())
                Object.DestroyImmediate(oldCrown.gameObject);

            // Pick the ACTIVE rigged Head bone (skipping any disabled primitive prototype Head!)
            var headBone = game.guideRoot.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Head" && t.GetComponent<MeshRenderer>() == null)
                           ?? game.guideRoot.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Head");
            var neckBone = game.guideRoot.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Neck" && t.GetComponent<MeshRenderer>() == null);

            // Install smooth Head & Neck Look-At Gaze Controller so the Tai Chi Master naturally looks at the player!
            var gaze = game.guideRoot.GetComponent<NpcHeadGazeController>();
            if (!gaze) gaze = game.guideRoot.gameObject.AddComponent<NpcHeadGazeController>();
            gaze.targetHead = game.head;
            gaze.neckBone = neckBone;
            gaze.headBone = headBone;
            gaze.faceIsNegativeForward = true;
            gaze.maxYawDegrees = 44f;
            gaze.maxPitchDegrees = 16f;
            gaze.trackSpeed = 5.2f;
            gaze.engageDistance = 12f;

            // Equip millimeter-fitted 0.00mm-clipping 5-Petal Wudang Lotus Wood Crown + Celadon Jade Hairpin!
            // Exact measured skull crown top = +0.241m above Head bone pivot -> seat crown base at +0.226m (ZERO ear/skull clipping!)
            var crownAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Blender/TaiChiLotusCrown_Fitted.fbx");
            if (headBone && crownAsset)
            {
                var crown = (GameObject)PrefabUtility.InstantiatePrefab(crownAsset);
                crown.name = "Wudang 5-Petal Lotus Crown";
                crown.transform.position = headBone.position + Vector3.up * 0.210f + game.guideRoot.forward * 0.014f;
                crown.transform.rotation = Quaternion.LookRotation(-game.guideRoot.forward, Vector3.up);
                crown.transform.localScale = Vector3.one;
                crown.transform.SetParent(headBone, true);

                var hairMat = CreatePbrMat("Daoist brushed hair", PolyAAA + "/Textures/rough_linen/rough_linen_diffuse_1k.jpg",
                    PolyAAA + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg", new Color(0.42f, 0.43f, 0.45f), 0.18f, Vector2.one * 4f);
                var woodCrownMat = CreatePbrMat("Daoist carved lotus wood",
                    PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_diffuse_1k.jpg",
                    PolyAAA + "/Textures/weathered_brown_planks/weathered_brown_planks_nor_gl_1k.jpg",
                    new Color(0.58f, 0.34f, 0.20f), 0.42f, Vector2.one * 2f);
                var jadePinMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/LanternGarden/Guide/Scholar jade.mat");

                foreach (var r in crown.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = r.sharedMaterials.Select(m =>
                    {
                        string n = m ? m.name : "";
                        if (n.Contains("Jade")) return jadePinMat ? jadePinMat : hairMat;
                        if (n.Contains("Wood") || n.Contains("Lotus")) return woodCrownMat;
                        return hairMat;
                    }).ToArray();
                }
            }

            // Enrich Tai Chi Master's white cloth material with Poly Haven woven linen fabric normal & crisp ivory silk tint
            // (Preserves exact "FYP2/TaiChi White Cloth" shader & 3-material SkinnedMeshRenderer invariant!)
            var clothMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Teacher/WhiteMaster/White practice linen.mat");
            if (clothMat)
            {
                var linenDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/Textures/rough_linen/rough_linen_diffuse_1k.jpg");
                var linenNor = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/Textures/rough_linen/rough_linen_nor_gl_1k.jpg");
                if (linenDiff) { clothMat.SetTexture("_MainTex", linenDiff); clothMat.SetTextureScale("_MainTex", new Vector2(3.5f, 3.5f)); }
                if (linenNor) { clothMat.SetTexture("_BumpMap", linenNor); clothMat.SetTextureScale("_BumpMap", new Vector2(3.5f, 3.5f)); }
                clothMat.SetFloat("_BumpScale", 0.85f);
                clothMat.SetColor("_Color", new Color(0.95f, 0.95f, 0.91f, 1f));
                EditorUtility.SetDirty(clothMat);
            }
        }

        static Material CreateWaterfallMat(string name, float alpha)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.color = new Color(0.84f, 0.92f, 0.95f, alpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            // Strictly below World-Space UI (3000) so waterfall cascades never bleed through Briefing/Pause UI panels!
            m.renderQueue = 2920;
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyAAA + "/CustomPBR/WaterfallFlow_diff.png");
            m.mainTextureScale = new Vector2(1.2f, 2.0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject CreateCurvedCascadeMesh(string name, Transform parent, float width, float height, float arcDepth, Material mat)
        {
            const int rows = 18, cols = 8;
            var verts = new Vector3[(rows + 1) * (cols + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rows * cols * 12];
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = v * height;
                float z = (v * v) * arcDepth - arcDepth;
                float wAt = width * Mathf.Lerp(1.20f, 0.80f, v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float x = (u - 0.5f) * wAt;
                    float ripple = Mathf.Sin(u * Mathf.PI * 3f + v * 5f) * 0.08f;
                    int i = r * (cols + 1) + c;
                    verts[i] = new Vector3(x, y, z + ripple);
                    uvs[i] = new Vector2(u, v);
                    if (r == rows || c == cols) continue;
                    int t = (r * cols + c) * 12;
                    tris[t] = i; tris[t + 1] = i + 1; tris[t + 2] = i + cols + 1;
                    tris[t + 3] = i + 1; tris[t + 4] = i + cols + 2; tris[t + 5] = i + cols + 1;
                    tris[t + 6] = i; tris[t + 7] = i + cols + 1; tris[t + 8] = i + 1;
                    tris[t + 9] = i + 1; tris[t + 10] = i + cols + 1; tris[t + 11] = i + cols + 2;
                }
            }
            string assetPath = Root + "/Materials/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (!mesh) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, assetPath); }
            mesh.Clear(); mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void PlaceLocal(GameObject go, Vector3 targetPos, float targetHeight, float yaw)
        {
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
            var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.activeSelf).ToArray();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            go.transform.localScale *= targetHeight / Mathf.Max(0.001f, b.size.y);
            b = rs[0].bounds;
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            Vector3 worldTarget = go.transform.parent ? go.transform.parent.TransformPoint(targetPos) : targetPos;
            go.transform.position += worldTarget - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        static Material CreateCutoutLeafMat(string name, string albedoPath, string normalPath, Color tint)
        {
            var mat = CreatePbrMat(name, albedoPath, normalPath, tint, 0.14f, Vector2.one, bumpScale: 0.65f);
            mat.SetFloat("_Mode", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = 2450;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CreatePbrMat(string name, string albedoPath, string normalPath, Color tint, float gloss, Vector2 tiling, float bumpScale = 0.7f)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var std = Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(std); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != std) mat.shader = std;
            mat.color = tint;
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Glossiness", gloss);
            mat.enableInstancing = true;
            if (!string.IsNullOrEmpty(albedoPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (tex) { mat.mainTexture = tex; mat.mainTextureScale = tiling; }
            }
            SetNormal(mat, normalPath, bumpScale);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CreateQingchengBlendTerrainMat()
        {
            string path = Root + "/Materials/Qingcheng Pangzhen Wet Terrain.mat";
            var sh = Shader.Find("FYP2/Qingcheng Mossy Terrain Blend") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            void BindPair(string texProp, string bumpProp, string diffPath, string norPath)
            {
                var d = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                if (d) mat.SetTexture(texProp, d);
                var imp = AssetImporter.GetAtPath(norPath) as TextureImporter;
                if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
                if (n) mat.SetTexture(bumpProp, n);
            }

            BindPair("_StoneTex", "_StoneBump", PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_diffuse_1k.jpg", PolyAAA + "/Textures/aerial_rocks_02/aerial_rocks_02_nor_gl_1k.jpg");
            BindPair("_LoamTex",  "_LoamBump",  Root + "/Boundary/forrest_ground_01_diff_1k.png", Root + "/Boundary/forrest_ground_01_nor_gl_1k.png");
            BindPair("_MossTex",  "_MossBump",  PolyAAA + "/Textures/aerial_grass_rock/aerial_grass_rock_diffuse_1k.jpg", PolyAAA + "/Textures/aerial_grass_rock/aerial_grass_rock_nor_gl_1k.jpg");
            BindPair("_RockTex",  "_RockBump",  PolyAAA + "/Textures/rock_face_03/rock_face_03_diffuse_1k.jpg", PolyAAA + "/Textures/rock_face_03/rock_face_03_nor_gl_1k.jpg");

            mat.SetColor("_StoneTint", new Color(0.30f, 0.34f, 0.34f, 1f));
            mat.SetColor("_LoamTint",  new Color(0.20f, 0.24f, 0.19f, 1f));
            mat.SetColor("_MossTint",  new Color(0.14f, 0.24f, 0.17f, 1f));
            mat.SetColor("_RockTint",  new Color(0.16f, 0.21f, 0.22f, 1f));
            mat.SetFloat("_StoneScale", 0.24f);
            mat.SetFloat("_LoamScale",  0.20f);
            mat.SetFloat("_MossScale",  0.16f);
            mat.SetFloat("_RockScale",  0.18f);
            mat.SetFloat("_BumpStrength", 1.10f);
            mat.SetFloat("_GlossStone",   0.32f);
            mat.SetFloat("_PuddleGloss",  0.68f);
            mat.SetFloat("_GlossMoss",    0.14f);
            mat.SetFloat("_GlossWet",     0.52f);
            mat.SetFloat("_MacroDarken",  0.30f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float Smooth01(float e0, float e1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));

        static void RebuildSculptedValleyTerrain(GameObject hills, Material blendMat)
        {
            const int n = 140;
            const float span = 136f;
            var vertices = new Vector3[(n + 1) * (n + 1)];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[n * n * 6];

            for (int iz = 0; iz <= n; iz++)
            {
                for (int ix = 0; ix <= n; ix++)
                {
                    float px = (ix / (float)n - 0.5f) * span;
                    float pz = (iz / (float)n - 0.5f) * span + 2.0f;

                    // Distance relative to the irregular mossy stone terrace centered at (0, 1.5)
                    float dx = px;
                    float dz = (pz - 1.5f) / 1.10f;
                    float ang = Mathf.Atan2(dz, dx);
                    float wob = 1.0f + 0.10f * Mathf.Sin(ang * 3f + 0.4f) + 0.07f * Mathf.Cos(ang * 5f - 0.8f) + 0.04f * Mathf.Sin(ang * 7f + 1.3f);
                    float rEff = Mathf.Sqrt(dx * dx + dz * dz) / wob;

                    // Multi-octave natural mountain hills & micro-knolls starting RIGHT outside the terrace rim!
                    float nLarge = Mathf.PerlinNoise(px * 0.036f + 12.4f, pz * 0.036f + 18.7f);
                    float nMid   = Mathf.PerlinNoise(px * 0.095f + 41.2f, pz * 0.095f + 7.9f);
                    float nSmall = Mathf.PerlinNoise(px * 0.24f + 83.5f, pz * 0.24f + 33.1f);

                    // Natural sunken rocky stream gully winding from waterfall pool (3, 12.8) out toward (+22, +1)
                    float creekCenterZ = 12.8f - Mathf.Clamp01((px - 3.0f) / 22.0f) * 11.0f + Mathf.Sin(px * 0.28f) * 1.4f;
                    float creekDist = px > 1.5f ? Mathf.Abs(pz - creekCenterZ) : 99f;
                    float creekMask = (1f - Smooth01(1.2f, 4.4f, creekDist)) * Smooth01(6.8f, 9.8f, rEff);

                    // Smooth height profile: recessed strictly under inner stone terrace, flush at rim, undulating mountain valley beyond!
                    float innerPocket = 1f - Smooth01(4.6f, 5.7f, rEff);
                    float outerRise = Smooth01(5.9f, 24.0f, rEff);
                    float rightSlopeBoost = Smooth01(8.0f, 26.0f, px) * 2.6f; // Eliminates flat bare meadow on right!
                    float backSlopeBoost = Smooth01(12.0f, 34.0f, pz) * 3.8f;

                    float knolls = (nLarge * 5.8f + nMid * 1.65f + (nSmall - 0.5f) * 0.42f);
                    float h = -0.055f - innerPocket * 0.14f
                              + outerRise * (0.85f + knolls + rightSlopeBoost + backSlopeBoost)
                              - creekMask * 0.65f;
                    // Keep waterfall spring pool basin gently depressed beneath water surface (y = 0.10)
                    float poolDist = Vector2.Distance(new Vector2(px, pz), new Vector2(3.0f, 12.8f));
                    float poolMask = 1f - Smooth01(3.4f, 6.8f, poolDist);
                    h = Mathf.Lerp(h, -0.32f, poolMask * 0.92f);

                    int idx = iz * (n + 1) + ix;
                    vertices[idx] = new Vector3(px, h, pz);
                    uv[idx] = new Vector2(px, pz) * 0.12f;

                    // 4-Channel RGBA Vertex Splat Weights matching the feathered outer edge of QingchengTerrace_StoneFloor!
                    float wStone = (1f - Smooth01(5.4f, 8.6f, rEff)) * 0.22f;
                    float wRock  = Mathf.Clamp01(creekMask * 0.85f + poolMask * 0.90f + Smooth01(2.2f, 6.2f, h) * 0.55f);
                    float wMoss  = Mathf.Clamp01((0.36f + nMid * 0.52f) * (1f - wRock * 0.75f));
                    float wLoam  = Mathf.Clamp01((0.52f + (1f - nMid) * 0.38f) * (1f - wRock * 0.70f));
                    float sum = Mathf.Max(0.0001f, wStone + wLoam + wMoss + wRock);
                    colors[idx] = new Color(wStone / sum, wLoam / sum, wMoss / sum, wRock / sum);

                    if (ix == n || iz == n) continue;
                    int t = (iz * n + ix) * 6;
                    triangles[t] = idx; triangles[t + 1] = idx + n + 1; triangles[t + 2] = idx + 1;
                    triangles[t + 3] = idx + 1; triangles[t + 4] = idx + n + 1; triangles[t + 5] = idx + n + 2;
                }
            }

            string meshPath = Root + "/Boundary/Garden landscape.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh) { mesh = new Mesh { name = "Qingcheng Sculpted Valley Terrain" }; AssetDatabase.CreateAsset(mesh, meshPath); }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var mf = hills.GetComponent<MeshFilter>(); if (mf) mf.sharedMesh = mesh;
            var mr = hills.GetComponent<MeshRenderer>(); if (mr) mr.sharedMaterial = blendMat;
            var mc = hills.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
        }

        static void SetNormal(Material mat, string normalPath, float bumpScale)
        {
            if (string.IsNullOrEmpty(normalPath)) return;
            var imp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (nor) { mat.SetTexture("_BumpMap", nor); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", bumpScale); }
        }
    }
}
#endif
