#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.Lantern;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Editor
{
    public static class LanternArtSetup
    {
        const string Root = "Assets/FYP2/LanternGarden/Art";
        const string SharedArt = "Assets/FYP2/TaiChi/Art";
        const string Group = "Lantern Garden - festival art";
        [Serializable] class MaterialData { public MaterialRecord[] materials; }
        [Serializable] class MaterialRecord { public string name, baseMap, normalMap, packedAlbedo, packedMetallic; public float[] color; }
        static Material cedar, stone, tile, brass, brick, lantern;
        [MenuItem("Tools/FYP2/Apply Lantern Festival Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before replacing lantern art.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != LanternSceneBuilder.ScenePath) throw new InvalidOperationException("Open LanternRiddles first.");
            var game = UnityEngine.Object.FindObjectOfType<LanternGardenGame>();
            if (!game) throw new InvalidOperationException("The existing lantern game is required.");
            EditorSceneManager.SaveScene(scene);
            LanternTextureImportRules.FixExisting();
            Directory.CreateDirectory(Root + "/Materials"); AssetDatabase.Refresh();
            var previous = GameObject.Find(Group); if (previous) Undo.DestroyObjectImmediate(previous);
            var prototype = GameObject.Find("Lantern Garden - authored environment"); if (prototype) prototype.SetActive(false);
            var art = new GameObject(Group).transform;
            var surfaces = Root + "/Surfaces/";
            cedar = Pbr("Weathered cedar", surfaces + "wood_planks_diff_1k.png", surfaces + "wood_planks_nor_gl_1k.png", new Color(.50f, .28f, .20f), .26f);
            stone = Pbr("Carved stone", SharedArt + "/Ground/slate_floor_02_diff_1k.png", SharedArt + "/Ground/slate_floor_02_nor_gl_1k.png", new Color(.58f, .65f, .69f), .28f);
            tile = Pbr("Charcoal roof tile", surfaces + "brick_wall_08_diff_1k.png", surfaces + "brick_wall_08_nor_gl_1k.png", new Color(.14f, .19f, .22f), .3f);
            brass = Pbr("Aged lantern brass", "", "", new Color(.56f, .37f, .13f), .55f); brass.SetFloat("_Metallic", .7f);
            brick = Pbr("Grey courtyard brick", surfaces + "brick_wall_08_diff_1k.png", surfaces + "brick_wall_08_nor_gl_1k.png", new Color(.68f, .72f, .75f), .15f);
            var floorMat = Pbr("Courtyard paving", SharedArt + "/Ground/slate_floor_02_diff_1k.png", SharedArt + "/Ground/slate_floor_02_nor_gl_1k.png", new Color(.78f, .84f, .87f), .32f);
            floorMat.mainTextureScale = new Vector2(10, 13);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name = "PBR stone courtyard"; ground.transform.SetParent(art, false);
            ground.transform.localPosition = new Vector3(0, -.105f, 1.5f); ground.transform.localScale = new Vector3(18, .2f, 27); ground.GetComponent<Renderer>().sharedMaterial = floorMat;
            var paths = new GameObject("Bevelled walking route").transform; paths.SetParent(art, false);
            for (int i = 0; i < 17; i++)
            {
                var slab = Prop("PavingSlab", "Central paving " + i, paths, new Vector3(i % 2 == 0 ? -.035f : .035f, 0, -7 + i), .05f);
                // Scale the wrapper in world axes, keeping FBX axis conversion intact.
                var scale = new GameObject("Wide paving slab").transform; scale.SetParent(paths, false); scale.position = slab.transform.position;
                slab.transform.SetParent(scale, true); scale.localScale = new Vector3(1.75f, 1, 1);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i <= 5; i++) Prop("PavingSlab", "Side paving", paths, new Vector3(side * i, .002f, 1.3f), .05f, 90);
            }
            for (int i = 0; i < 6; i++) Prop("WallModule", "Rear garden wall", art, new Vector3(-7.5f + i * 3, 0, 13), 2.66f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int n = 0; n < 2; n++) Prop("WallModule", "Entrance garden wall", art, new Vector3(side * (4.5f + n * 3), 0, -8.85f), 2.66f);
                Barrier("Side boundary", art, new Vector3(side * 8.65f, 1.15f, 1.5f), new Vector3(.25f, 2.3f, 25));
            }
            Barrier("Rear boundary", art, new Vector3(0, 1.15f, 13), new Vector3(17.5f, 2.3f, .25f));
            Prop("GardenGate", "Festival entrance gate", art, new Vector3(0, 0, -8.85f), 4.36f);
            var pavilion = Spawn(SharedArt + "/Pavilion/ChinesePavilion.fbx", "Festival pavilion", art);
            foreach (var renderer in pavilion.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(SharedArt + "/Materials/Pavilion " + m.name.Split('.')[0] + ".mat") ?? m).ToArray();
            Place(pavilion, new Vector3(0, 0, 10.25f), 5.8f, 0);
            var houseMaterials = ImportedMaterials(Root + "/House");
            foreach (int side in new[] { -1, 1 })
            {
                var house = Spawn(Root + "/House/ChineseHouse.fbx", "Traditional courtyard house " + side, art);
                Assign(house, houseMaterials); Place(house, new Vector3(side * 11.3f, -.05f, 2.7f), 4.6f, side == -1 ? -90 : 90);
                var houseBounds = Bounds(house);
                float nearEdge = side == -1 ? houseBounds.max.x : houseBounds.min.x;
                house.transform.position += Vector3.right * (side * 7.95f - nearEdge);
                PrefabUtility.RecordPrefabInstancePropertyModifications(house.transform);
                houseBounds = Bounds(house);
                // The house facade now forms the boundary; no wall masks its front.
                WallRun(art, side * 8.65f, -8.85f, houseBounds.min.z + .18f);
                WallRun(art, side * 8.65f, houseBounds.max.z - .18f, 13);
                Point("House eaves warm light", art, new Vector3(side * 7.65f, 2.4f, 2.7f), 1.4f, 6);
            }
            for (int i = 0; i < 8; i++)
            {
                int side = i % 2 == 0 ? -1 : 1; float z = -4.7f + (i / 2) * 4.4f;
                var plant = Spawn(SharedArt + "/Bamboo/PottedBamboo.fbx", "Festival potted bamboo " + i, art);
                foreach (var renderer in plant.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(SharedArt + "/Materials/Bamboo " + m.name + ".mat") ?? m).ToArray();
                Place(plant, new Vector3(side * 7.35f, 0, z), 1.9f + (i % 3) * .12f, i * 47);
            }
            for (int i = 0; i < 4; i++)
            {
                var rock = Spawn(SharedArt + "/Rocks/MossRocks.fbx", "Garden moss stone " + i, art);
                var renderers = rock.GetComponentsInChildren<Renderer>();
                for (int n = 0; n < renderers.Length; n++) { renderers[n].gameObject.SetActive(n == i % renderers.Length); renderers[n].sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SharedArt + "/Materials/Moss stone.mat"); }
                Place(rock, new Vector3(i % 2 == 0 ? -6.8f : 6.8f, 0, i < 2 ? 5.2f : -5.9f), .7f + (i % 2) * .22f, i * 61);
            }
            var lanternMaterials = ImportedMaterials(Root + "/Lantern"); lantern = lanternMaterials.Values.First();
            lantern.EnableKeyword("_EMISSION"); lantern.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Lantern/Textures/Lantern-silk-emission.png")); lantern.SetColor("_EmissionColor", new Color(.45f, .16f, .04f));
            lantern.SetFloat("_Mode", 1); lantern.SetFloat("_Cutoff", .35f); lantern.EnableKeyword("_ALPHATEST_ON"); lantern.SetOverrideTag("RenderType", "TransparentCutout"); lantern.renderQueue = 2450;
            // Keep all three gameplay station roots and their question anchors intact.
            foreach (var station in game.stations)
            {
                foreach (Transform child in station.transform)
                    if (child.name != "Question anchor" && child.name != "Lantern number" && child.name != "Lantern light") child.gameObject.SetActive(false);
                var oldArt = station.transform.Find("Festival station art"); if (oldArt) UnityEngine.Object.DestroyImmediate(oldArt.gameObject);
                var stationArt = new GameObject("Festival station art").transform; stationArt.SetParent(station.transform, false);
                Prop("HangingStand", "Carved timber lantern stand", stationArt, station.transform.position, 3.37f);
                var visual = HangingLantern(stationArt, station.transform.position + new Vector3(0, 3.22f, -.56f), 1.18f, station.stationNumber, true);
                station.lanternSurfaces = visual.GetComponentsInChildren<Renderer>();
                station.unlitTint = Color.white; station.litTint = Color.white;
                station.unlitEmission = new Color(2.2f, .72f, .12f); station.litEmission = new Color(3.6f, 1.5f, .35f);
                station.unlitLightIntensity = 2.7f; station.litLightIntensity = 3.6f; station.unlitLightRange = 6; station.litLightRange = 6.5f;
                station.glow.color = new Color(1, .61f, .31f); station.glow.shadows = LightShadows.None; station.glow.renderMode = LightRenderMode.ForcePixel;
                station.glow.intensity = station.unlitLightIntensity; station.glow.range = station.unlitLightRange;
                var collision = stationArt.gameObject.AddComponent<BoxCollider>(); collision.center = new Vector3(0, 1.73f, .16f); collision.size = new Vector3(.22f, 3.12f, .22f);
                CreateMarker(station, game);
                EditorUtility.SetDirty(station);
            }
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? -3.05f : 4.6f;
                var cord = new GameObject("Draped festival cord", typeof(LineRenderer)).GetComponent<LineRenderer>(); cord.transform.SetParent(art, false);
                cord.sharedMaterial = cedar; cord.widthMultiplier = .018f; cord.positionCount = 33; cord.numCornerVertices = 2;
                for (int n = 0; n < 33; n++) { float x = -8 + n * .5f; cord.SetPosition(n, new Vector3(x, 4.05f + .43f * Mathf.Pow(x / 8, 2), z)); }
                for (int i = 0; i < 9; i++)
                {
                    float x = -6.8f + i * 1.7f; float y = 4.05f + .43f * Mathf.Pow(x / 8, 2);
                    HangingLantern(art, new Vector3(x, y, z), .61f + (i % 2) * .06f, row * 9 + i, false);
                    if (i % 3 == 1) Point("Festival canopy glow", art, new Vector3(x, y - .28f, z), .65f, 4.8f);
                }
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++) Point("Low path illumination", art, new Vector3(side * 2.25f, .45f, -6 + i * 3.2f), .38f, 2.4f);
            Point("Entry warm pool", art, new Vector3(0, 3.2f, -6.4f), 1.8f, 9);
            Point("Pavilion warm pool", art, new Vector3(0, 3.5f, 8.8f), 1.5f, 8);
            var style = game.GetComponent<LanternFestivalPresentation>(); if (!style) style = game.gameObject.AddComponent<LanternFestivalPresentation>(); style.game = game;
            Lighting();
            foreach (var renderer in art.GetComponentsInChildren<Renderer>()) { renderer.receiveShadows = true; renderer.gameObject.isStatic = !(renderer is LineRenderer) && !renderer.GetComponentInParent<FestivalLanternMotion>(); }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Documentation/FYP2/LanternGarden/art-setup.txt", "Festival art applied " + DateTime.Now.ToString("s") + "\nFree textured lantern: Scarit Editz, BlenderKit Royalty Free.\nChinese house: Free poly, CC0; 104401 triangles after simplification.\nShared pavilion, bamboo, rocks and slate reused from Tai Chi.\nGrey brick, wood and moonlit sky: Poly Haven CC0.\nOriginal environment and station prototypes disabled and preserved.\nStation roots, proximity range, nine riddles, round transitions and XR interaction retained.\nLantern-only translucent panels: 87% dark fill, gold outlines, rounded buttons.\n");
        }
        static Dictionary<string, Material> ImportedMaterials(string folder)
        {
            var data = JsonUtility.FromJson<MaterialData>(File.ReadAllText(folder + "/material-data.json")); var result = new Dictionary<string, Material>();
            foreach (var r in data.materials)
            {
                if (!string.IsNullOrEmpty(r.packedMetallic))
                {
                    var packedImporter = AssetImporter.GetAtPath(folder + "/Textures/" + r.packedMetallic) as TextureImporter;
                    if (packedImporter && packedImporter.sRGBTexture) { packedImporter.sRGBTexture = false; packedImporter.SaveAndReimport(); }
                }
                var material = Pbr(Path.GetFileName(folder) + " " + r.name, folder + "/Textures/" + (string.IsNullOrEmpty(r.packedAlbedo) ? r.baseMap : r.packedAlbedo), folder + "/Textures/" + r.normalMap, Color.white, .3f);
                if (!string.IsNullOrEmpty(r.packedMetallic)) { material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Textures/" + r.packedMetallic)); material.SetFloat("_GlossMapScale", .7f); material.EnableKeyword("_METALLICGLOSSMAP"); }
                result[Key(r.name)] = material;
            }
            return result;
        }
        static string Key(string name) => name.Replace(" (Instance)", "").Replace('.', '_');
        static void Assign(GameObject go, Dictionary<string, Material> materials)
        {
            foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => materials.TryGetValue(Key(m.name), out var target) ? target : m).ToArray();
        }
        static GameObject Prop(string asset, string name, Transform parent, Vector3 ground, float height, float yaw = 0)
        {
            var go = Spawn(Root + "/Props/" + asset + ".fbx", name, parent);
            Assign(go, new Dictionary<string, Material> { { "Cedar", cedar }, { "Stone", stone }, { "RoofTile", tile }, { "Brass", brass }, { "Brick", brick } });
            Place(go, ground, height, yaw); return go;
        }
        static GameObject HangingLantern(Transform parent, Vector3 hook, float height, float phase, bool interactive)
        {
            var pivot = new GameObject(interactive ? "Detailed riddle lantern" : "Decorative silk lantern").transform; pivot.SetParent(parent, true); pivot.position = hook;
            var go = Spawn(Root + "/Lantern/" + (interactive ? "FestivalLantern.fbx" : "FestivalLanternDistant.fbx"), "Silk, brass ribs and tassel", pivot);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = lantern;
            Place(go, hook - Vector3.up * height, height, phase * 29);
            var motion = pivot.gameObject.AddComponent<FestivalLanternMotion>(); motion.phase = phase * 1.9f; motion.angle = interactive ? .65f : 1.2f;
            return go;
        }
        static void Lighting()
        {
            LanternSkySetup.Configure();
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.42f, .48f, .58f); RenderSettings.ambientEquatorColor = new Color(.34f, .36f, .40f); RenderSettings.ambientGroundColor = new Color(.21f, .17f, .13f);
            RenderSettings.reflectionIntensity = .3f; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(.025f, .045f, .075f); RenderSettings.fogDensity = .008f;
            var moon = GameObject.Find("Moonlight")?.GetComponent<Light>(); if (moon) { moon.intensity = 1; moon.color = new Color(.69f, .81f, 1); moon.shadows = LightShadows.Soft; }
            var fill = GameObject.Find("Warm courtyard fill")?.GetComponent<Light>(); if (fill) { fill.intensity = 1.8f; fill.range = 20; fill.color = new Color(1, .73f, .48f); }
            DynamicGI.UpdateEnvironment();
        }
        static void Point(string name, Transform parent, Vector3 position, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(parent, false); light.transform.position = position;
            light.type = LightType.Point; light.color = new Color(1, .56f, .25f); light.intensity = intensity; light.range = range; light.shadows = LightShadows.None;
        }
        static void Barrier(string name, Transform parent, Vector3 center, Vector3 size)
        {
            var collider = new GameObject(name).AddComponent<BoxCollider>(); collider.transform.SetParent(parent, false); collider.center = center; collider.size = size;
        }
        static void WallRun(Transform parent, float x, float start, float end)
        {
            int pieces = Mathf.Max(1, Mathf.CeilToInt((end - start) / 3)); float length = (end - start) / pieces;
            for (int i = 0; i < pieces; i++)
            {
                var position = new Vector3(x, 0, start + length * (i + .5f));
                var wall = Prop("WallModule", "House-connected garden wall", parent, position, 2.66f, 90);
                float width = Bounds(wall).size.z;
                var wrapper = new GameObject("Fitted wall section").transform; wrapper.SetParent(parent, false); wrapper.position = position;
                wall.transform.SetParent(wrapper, true); wrapper.localScale = new Vector3(1, 1, (length + .035f) / width);
                PrefabUtility.RecordPrefabInstancePropertyModifications(wall.transform);
            }
        }
        static void CreateMarker(LanternStation station, LanternGardenGame game)
        {
            var old = station.transform.Find("Lantern number"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var board = new GameObject("Lantern number").transform; board.SetParent(station.transform, false);
            var backing = GameObject.CreatePrimitive(PrimitiveType.Cube); backing.name = "Player-facing wooden sign"; backing.transform.SetParent(board, false);
            backing.transform.localScale = new Vector3(1.12f, .46f, .05f); backing.GetComponent<Renderer>().sharedMaterial = cedar;
            UnityEngine.Object.DestroyImmediate(backing.GetComponent<Collider>());
            var canvasObject = new GameObject("Riddle wayfinding sign", typeof(RectTransform), typeof(Canvas)); canvasObject.transform.SetParent(board, false);
            canvasObject.transform.localPosition = new Vector3(0, 0, -.032f); canvasObject.transform.localScale = Vector3.one * .002f;
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = game.head.GetComponent<Camera>();
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(520, 200);
            GardenUI.Box("Sign face", canvas.transform, Vector2.zero, new Vector2(520, 200), new Color(.035f, .05f, .045f, .97f));
            foreach (int side in new[] { -1, 1 })
            {
                GardenUI.Box("Sign vertical edge", canvas.transform, new Vector2(side * 257, 0), new Vector2(2, 194), GardenUI.Gold);
                GardenUI.Box("Sign horizontal edge", canvas.transform, new Vector2(0, side * 97), new Vector2(514, 2), GardenUI.Gold);
            }
            var marker = station.GetComponent<LanternStationMarker>(); if (!marker) marker = station.gameObject.AddComponent<LanternStationMarker>();
            marker.station = station; marker.head = game.head; marker.board = board;
            marker.numberText = GardenUI.Text("Riddle number", canvas.transform, "", new Vector2(-151, 0), new Vector2(165, 184), 120, game.font, GardenUI.Gold);
            marker.titleText = GardenUI.Text("Destination title", canvas.transform, "", new Vector2(82, 43), new Vector2(280, 70), 44, game.font, GardenUI.Gold);
            marker.actionText = GardenUI.Text("Approach instruction", canvas.transform, "", new Vector2(82, -46), new Vector2(280, 66), 29, game.font, GardenUI.Paper);
            marker.Refresh(); marker.Place(); EditorUtility.SetDirty(marker);
        }
        static GameObject Spawn(string path, string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!asset) throw new InvalidOperationException("Missing model " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = name; go.transform.SetParent(parent, false); return go;
        }
        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) throw new InvalidOperationException("No mesh in " + go.name);
            var bounds = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds); return bounds;
        }
        static void Place(GameObject go, Vector3 ground, float height, float yaw)
        {
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation; go.transform.localScale *= height / Mathf.Max(.001f, Bounds(go).size.y);
            var bounds = Bounds(go); go.transform.position += ground - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var component in go.GetComponentsInChildren<Transform>(true)) { PrefabUtility.RecordPrefabInstancePropertyModifications(component); PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject); }
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        static Material Pbr(string name, string albedo, string normal, Color tint, float gloss)
        {
            string path = Root + "/Materials/" + name + ".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            material.color = tint; material.SetFloat("_Metallic", 0); material.SetFloat("_Glossiness", gloss); material.enableInstancing = true;
            if (!string.IsNullOrEmpty(albedo)) { material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo); if (!material.mainTexture) throw new InvalidOperationException("Missing texture " + albedo); }
            if (!string.IsNullOrEmpty(normal))
            {
                var importer = AssetImporter.GetAtPath(normal) as TextureImporter;
                if (importer && importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal)); material.SetFloat("_BumpScale", .65f); material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material); return material;
        }
    }
}
#endif
