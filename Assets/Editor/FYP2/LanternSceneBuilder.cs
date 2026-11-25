#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.Lantern;
using FYP2.Shared;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class LanternSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes_dst/LanternRiddles.unity";
        const string Root = "Assets/FYP2/LanternGarden";
        const string RigPath = "Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/Prefabs/XR Interaction Setup.prefab";
        static Material stone, pathStone, plaster, roof, wood, gold, paper, red, green, water;
        static Transform garden;

        [MenuItem("Tools/FYP2/Build Lantern Garden")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before building the lantern scene.");
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene first; the lantern builder will not discard unsaved work.");
            if (File.Exists(ScenePath) && !File.Exists("Documentation/FYP2/BeforeLantern-20261018/LanternRiddles.unity"))
            {
                Directory.CreateDirectory("Documentation/FYP2/BeforeLantern-20261018");
                File.Copy(ScenePath, "Documentation/FYP2/BeforeLantern-20261018/LanternRiddles.unity");
            }
            Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Meshes");
            Directory.CreateDirectory(Root + "/Riddles"); Directory.CreateDirectory("Documentation/FYP2/LanternGarden");
            AssetDatabase.Refresh();
            var font = CreateFont(); CreateMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            garden = new GameObject("Lantern Garden - authored environment").transform;
            Lighting(); Courtyard();
            var setupAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (!setupAsset) throw new InvalidOperationException("The project's XRI Starter Assets setup prefab is missing.");
            var setup = (GameObject)PrefabUtility.InstantiatePrefab(setupAsset, scene); setup.name = "Lantern XR Interaction Setup";
            foreach (var vignette in setup.GetComponentsInChildren<TunnelingVignetteController>(true))
            {
                vignette.enabled = false; vignette.gameObject.SetActive(false);
            }
            var origin = setup.GetComponentInChildren<XROrigin>();
            origin.transform.position = new Vector3(0, .04f, -6.8f);
            origin.CameraYOffset = 1.65f;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            var camera = origin.Camera; camera.tag = "MainCamera"; camera.allowHDR = true;
            camera.nearClipPlane = .05f; camera.farClipPlane = 150; camera.fieldOfView = 68;
            if (camera.transform.parent) camera.transform.parent.localPosition = Vector3.zero;
            camera.transform.localPosition = Vector3.up * 1.65f;
            camera.transform.localRotation = Quaternion.identity;
            var eventSystem = Object.FindObjectOfType<EventSystem>();
            if (!eventSystem) eventSystem = new GameObject("Lantern EventSystem", typeof(EventSystem), typeof(XRUIInputModule)).GetComponent<EventSystem>();
            var uiInput = eventSystem.GetComponent<XRUIInputModule>();
            if (uiInput) { uiInput.enableMouseInput = true; uiInput.enableXRInput = true; }
            var root = new GameObject("Lantern session");
            var flow = root.AddComponent<SessionFlow>();
            var store = root.AddComponent<SessionResultStore>(); store.flow = flow;
            var panel = root.AddComponent<SharedSessionPanel>(); panel.flow = flow; panel.resultStore = store; panel.head = camera.transform; panel.font = font;
            panel.title = new LocalizedText("Lantern Garden", "灯谜庭院");
            panel.briefing = new LocalizedText("Explore this courtyard and light three lanterns.\n\nSolve each riddle to discover a cultural fact.", "探索这座小院，点亮三盏灯笼。\n\n解开谜题，认识一条文化小知识。");
            panel.tutorial = new LocalizedText("1. Move toward a numbered lantern.\n2. Point at an answer and press the trigger.\n3. Read the fact, then find the next lantern.\n\nWrong answers can be retried. MENU pauses.", "1. 走近带编号的灯笼。\n2. 用手柄指向答案，按扳机选择。\n3. 阅读知识，再寻找下一盏灯。\n\n答错可重试，点击菜单可暂停。");
            var game = root.AddComponent<LanternGardenGame>(); game.flow = flow; game.sessionPanel = panel; game.head = camera.transform;
            game.playerRig = origin.transform; game.font = font;
            var preview = root.AddComponent<LanternDesktopPreview>(); preview.game = game; preview.viewCamera = camera; preview.enableKeyboardFallback = false;
            game.stations = new[] {
                Station(game, new Vector3(-5, 0, 1.8f), 1, Riddle(0)),
                Station(game, new Vector3(0, 0, 7), 2, Riddle(1)),
                Station(game, new Vector3(5, 0, 1.8f), 3, Riddle(2))
            };
            Sign("Garden title", garden, new Vector3(0, 3.5f, -7.5f), "LANTERN GARDEN", "灯谜庭院", font, 2.8f, 6);
            EditorSceneManager.SaveScene(scene, ScenePath);
            LanternRoundSetup.Upgrade();
            ConfigureBuildScenes();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Selection.activeGameObject = GameObject.Find("Lantern session");
            SceneView.lastActiveSceneView?.LookAt(new Vector3(0, 1, 2), Quaternion.Euler(28, 0, 0), 19);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Documentation/FYP2/LanternGarden/setup.txt", "Built " + ScenePath + "\nXR setup: " + RigPath + "\nThree bilingual riddle assets; local results and optional signed-in Firestore sync.\nMain menu integration is deferred; this builder does not open the main menu.\nDragonBoat scene and scripts were not modified.\n");
            Debug.Log("Lantern Garden built and registered in Build Settings. Main menu integration is deferred.");
        }

        static TMP_FontAsset CreateFont()
        {
            const string target = "Assets/FYP2/Shared/Fonts/NotoSansCJKsc SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target); if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/FYP2/Shared/Fonts/NotoSansCJKsc-Regular.otf");
            if (!source) throw new InvalidOperationException("The open-source bilingual font has not imported yet.");
            var font = TMP_FontAsset.CreateFontAsset(source, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = "NotoSansCJKsc SDF"; font.isMultiAtlasTexturesEnabled = true;
            AssetDatabase.CreateAsset(font, target);
            foreach (var texture in font.atlasTextures) if (texture) AssetDatabase.AddObjectToAsset(texture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:,.!?-%'\n灯谜庭院中文语言切换菜单返回主开始暂停继续游戏查看玩法重来一盏点亮答题正确率探索用时得分保存本机账号云端同步准备欢迎手柄扳机选择目标反馈三道小知识月亮太阳蜡烛扇子时钟池塘节日庆祝家人团聚马西亚社区文化光火夜晚", out string missing);
            EditorUtility.SetDirty(font); AssetDatabase.SaveAssets(); return font;
        }
        static Material Mat(string name, Color color, float smoothness = .15f, Color? emission = null)
        {
            string target = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(target);
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, target); }
            material.color = color; material.SetFloat("_Glossiness", smoothness); material.enableInstancing = true;
            if (emission.HasValue) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", emission.Value); }
            EditorUtility.SetDirty(material); return material;
        }
        static void CreateMaterials()
        {
            stone = Mat("Courtyard slate", new Color(.21f, .25f, .29f));
            pathStone = Mat("Path limestone", new Color(.52f, .50f, .43f));
            plaster = Mat("Warm plaster", new Color(.76f, .70f, .56f));
            roof = Mat("Midnight roof tiles", new Color(.055f, .11f, .15f), .25f);
            wood = Mat("Red cedar", new Color(.27f, .075f, .045f));
            gold = Mat("Aged brass", new Color(.68f, .42f, .12f), .5f);
            red = Mat("Lantern silk", new Color(.7f, .12f, .035f), .15f, new Color(.23f, .045f, .008f));
            paper = Mat("Festival glow", new Color(1, .55f, .18f), .05f, new Color(2.4f, 1f, .25f));
            green = Mat("Bamboo leaves", new Color(.055f, .18f, .12f));
            water = Mat("Still water", new Color(.025f, .14f, .19f), .9f);
        }
        static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool collision = false)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true; return go;
        }
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collision = false) =>
            Primitive(name, PrimitiveType.Cube, parent, position, scale, material, collision);
        static void Beam(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material material)
        {
            var go = Box(name, parent, (a + b) / 2, new Vector3(thickness, thickness, Vector3.Distance(a, b)), material);
            go.transform.localRotation = Quaternion.LookRotation(b - a);
        }
        static void Lighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.20f, .27f, .39f); RenderSettings.ambientEquatorColor = new Color(.14f, .18f, .23f);
            RenderSettings.ambientGroundColor = new Color(.09f, .07f, .055f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.055f, .095f, .15f); RenderSettings.fogDensity = .012f;
            var skyShader = Shader.Find("FYP2/LanternNightSky");
            if (skyShader)
            {
                const string skyPath = Root + "/Materials/Lantern night sky.mat";
                var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (!sky) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, skyPath); }
                RenderSettings.skybox = sky;
            }
            var moon = new GameObject("Moonlight").AddComponent<Light>(); moon.type = LightType.Directional;
            moon.color = new Color(.58f, .72f, 1); moon.intensity = .7f;
            moon.transform.rotation = Quaternion.Euler(48, -35, 0); moon.shadows = LightShadows.Soft;
            Primitive("Moon", PrimitiveType.Sphere, garden, new Vector3(19, 28, 46), Vector3.one * 3.2f, paper);
            var fill = new GameObject("Warm courtyard fill").AddComponent<Light>(); fill.type = LightType.Point;
            fill.transform.position = new Vector3(0, 4, 1); fill.color = new Color(1, .65f, .31f); fill.intensity = 2; fill.range = 15; fill.shadows = LightShadows.None;
        }
        static void Courtyard()
        {
            Box("Courtyard foundation", garden, new Vector3(0, -.16f, 0), new Vector3(18, .3f, 21), stone, true);
            var path = new GameObject("Stone paths").transform; path.SetParent(garden);
            for (int z = 0; z < 15; z++)
                Box("Central stepping stone " + z, path, new Vector3((z % 2) * .09f - .045f, .015f, -7 + z), new Vector3(1.7f, .05f, .86f), pathStone);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i <= 5; i++)
                    Box("Side stepping stone", path, new Vector3(side * i, .014f, 1.3f), new Vector3(.86f, .05f, 1.6f), pathStone);
                Wall(new Vector3(side * 8.5f, 0, .3f), new Vector3(.28f, 2.7f, 19.4f));
                for (int z = -5; z <= 8; z += 4) Bamboo(new Vector3(side * 7.3f, 0, z), 23 + z + side);
                Box("Wooden garden bench", garden, new Vector3(side * 6.7f, .47f, -3), new Vector3(.65f, .16f, 2.2f), wood, true);
                for (int z = 0; z < 2; z++) Box("Bench foot", garden, new Vector3(side * 6.7f, .24f, -3.7f + z * 1.4f), new Vector3(.48f, .45f, .22f), stone, true);
                Wall(new Vector3(side * 5.9f, 0, -9.2f), new Vector3(5.2f, 2.7f, .28f));
            }
            Wall(new Vector3(0, 0, 10), new Vector3(17, 2.7f, .28f));
            Pavilion(new Vector3(0, 0, 7.4f), new Vector2(6.1f, 4), 3.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Entry post", garden, new Vector3(side * 2.8f, 1.8f, -8), new Vector3(.32f, 3.6f, .32f), wood, true);
                Box("Entry post footing", garden, new Vector3(side * 2.8f, .22f, -8), new Vector3(.65f, .44f, .65f), stone, true);
            }
            Box("Entry lintel", garden, new Vector3(0, 3.4f, -8), new Vector3(6.3f, .38f, .45f), wood);
            Roof("Entry roof", garden, new Vector3(0, 3.6f, -8), 7, 2.2f, .75f);
            // A low reflecting pond and flower beds stay outside the walkable route.
            Box("Pond border", garden, new Vector3(-4.8f, .12f, 6.8f), new Vector3(3.5f, .25f, 2.7f), stone, true);
            Box("Pond surface", garden, new Vector3(-4.8f, .255f, 6.8f), new Vector3(3.15f, .025f, 2.35f), water);
            for (int i = 0; i < 5; i++)
                Primitive("Lotus leaf", PrimitiveType.Cylinder, garden, new Vector3(-5.8f + i * .42f, .28f, 6.7f + Mathf.Sin(i * 2) * .7f), new Vector3(.38f, .01f, .35f), green);
            foreach (float z in new[] { -2.5f, 3.8f })
            {
                Beam("Festival cord", garden, new Vector3(-8, 4.2f, z), new Vector3(8, 4.2f, z), .025f, wood);
                for (int i = 0; i < 9; i++) DecorativeLantern(garden, new Vector3(-6.8f + i * 1.7f, 3.75f + Mathf.Abs(i - 4) * .06f, z), .38f);
            }
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var position = new Vector3(side * 2, .15f, -5 + (i / 2) * 3.3f);
                Box("Path light base", garden, position, new Vector3(.32f, .3f, .32f), stone);
                Box("Path light glow", garden, position + Vector3.up * .2f, new Vector3(.24f, .12f, .24f), paper);
            }
        }
        static void Wall(Vector3 position, Vector3 size)
        {
            Box("Plaster garden wall", garden, position + Vector3.up * size.y / 2, size, plaster, true);
            Box("Wall stone foot", garden, position + Vector3.up * .2f, new Vector3(size.x + .09f, .4f, size.z + .09f), stone);
            Box("Wall tile cap", garden, position + Vector3.up * size.y, new Vector3(size.x + .2f, .16f, size.z + .2f), roof);
        }
        static void Pavilion(Vector3 position, Vector2 size, float height)
        {
            var root = new GameObject("Small pavilion").transform; root.SetParent(garden); root.localPosition = position;
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                Primitive("Cedar pillar", PrimitiveType.Cylinder, root, new Vector3(x * size.x * .4f, height / 2, z * size.y * .4f), new Vector3(.23f, height / 2, .23f), wood, true);
            Box("Pavilion upper beam", root, new Vector3(0, height, 0), new Vector3(size.x * .9f, .25f, size.y * .9f), wood);
            Roof("Pavilion roof", root, new Vector3(0, height + .15f, 0), size.x + .65f, size.y + 1, 1.15f);
        }
        static void Roof(string name, Transform parent, Vector3 position, float width, float depth, float height)
        {
            const int cols = 20, rows = 7;
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int side = -1; side <= 1; side += 2)
            {
                int offset = vertices.Count;
                for (int row = 0; row <= rows; row++) for (int col = 0; col <= cols; col++)
                {
                    float u = col / (float)cols * 2 - 1, v = row / (float)rows;
                    vertices.Add(new Vector3(u * width / 2, height * (1 - v) * (1 - v) + .35f * Mathf.Pow(Mathf.Abs(u), 3) * Mathf.Pow(v, 3), side * v * depth / 2));
                }
                for (int row = 0; row < rows; row++) for (int col = 0; col < cols; col++)
                {
                    int a = offset + row * (cols + 1) + col, b = a + 1, c = a + cols + 1, d = c + 1;
                    if (side == 1) triangles.AddRange(new[] { a, c, b, b, c, d }); else triangles.AddRange(new[] { a, b, c, b, d, c });
                }
                for (int col = 0; col <= 14; col++)
                {
                    float u = col / 14f * 2 - 1;
                    for (int row = 0; row < rows; row++)
                    {
                        float v0 = row / (float)rows, v1 = (row + 1) / (float)rows;
                        Func<float, Vector3> p = v => position + new Vector3(u * width / 2, .022f + height * (1 - v) * (1 - v) + .35f * Mathf.Pow(Mathf.Abs(u), 3) * Mathf.Pow(v, 3), side * v * depth / 2);
                        Beam("Raised tile seam", parent, p(v0), p(v1), .032f, roof);
                    }
                }
            }
            var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string asset = Root + "/Meshes/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; } else AssetDatabase.CreateAsset(mesh, asset);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<Renderer>().sharedMaterial = roof; go.isStatic = true;
            Box("Roof ridge", parent, position + Vector3.up * height, new Vector3(width + .35f, .12f, .13f), roof);
        }
        static void Bamboo(Vector3 position, int seed)
        {
            var random = new System.Random(seed);
            var root = new GameObject("Bamboo planter").transform; root.SetParent(garden); root.localPosition = position;
            Box("Planter", root, new Vector3(0, .18f, 0), new Vector3(.8f, .36f, 1.2f), stone, true);
            for (int stalk = 0; stalk < 4; stalk++)
            {
                float x = (float)random.NextDouble() * .5f - .25f, z = (float)random.NextDouble() * .7f - .35f;
                float height = 1.6f + (float)random.NextDouble() * 1.2f;
                Primitive("Bamboo stalk", PrimitiveType.Cylinder, root, new Vector3(x, height / 2 + .25f, z), new Vector3(.045f, height / 2, .045f), green);
                for (int leaf = 0; leaf < 5; leaf++)
                {
                    var foliage = Primitive("Bamboo leaf", PrimitiveType.Sphere, root, new Vector3(x + (leaf % 2 == 0 ? .2f : -.2f), height * .55f + leaf * .17f, z), new Vector3(.6f, .055f, .15f), green);
                    foliage.transform.localRotation = Quaternion.Euler(0, leaf * 53, leaf % 2 == 0 ? 22 : -22);
                }
            }
        }
        static void DecorativeLantern(Transform parent, Vector3 position, float scale)
        {
            Primitive("Decorative lantern", PrimitiveType.Sphere, parent, position, new Vector3(scale, scale * 1.15f, scale), paper);
            Primitive("Lantern top", PrimitiveType.Cylinder, parent, position + Vector3.up * scale * .55f, new Vector3(scale * .45f, .035f, scale * .45f), gold);
            Beam("Lantern cord", parent, position + Vector3.up * scale * .6f, position + Vector3.up * .75f, .018f, wood);
            Beam("Lantern tassel", parent, position - Vector3.up * scale * .5f, position - Vector3.up * scale, .025f, red);
        }
        static LanternStation Station(LanternGardenGame game, Vector3 position, int number, LanternRiddle riddle)
        {
            var root = new GameObject("Riddle lantern " + number.ToString("00")); root.transform.position = position;
            var station = root.AddComponent<LanternStation>(); station.game = game; station.riddle = riddle; station.stationNumber = number;
            Box("Stone plinth", root.transform, new Vector3(0, .12f, 0), new Vector3(1.5f, .24f, 1.4f), stone, true);
            Box("Lantern post", root.transform, new Vector3(0, 1.65f, .16f), new Vector3(.16f, 3.15f, .16f), wood, true);
            Box("Hanging arm", root.transform, new Vector3(0, 3.2f, -.24f), new Vector3(.14f, .14f, .9f), wood);
            var body = Primitive("Interactive silk lantern", PrimitiveType.Sphere, root.transform, new Vector3(0, 2.67f, -.56f), new Vector3(.84f, .93f, .84f), red);
            for (int cap = -1; cap <= 1; cap += 2)
                Primitive("Brass lantern cap", PrimitiveType.Cylinder, root.transform, new Vector3(0, 2.67f + cap * .44f, -.56f), new Vector3(.38f, .045f, .38f), gold);
            Beam("Red tassel", root.transform, new Vector3(0, 2.19f, -.56f), new Vector3(0, 1.93f, -.56f), .055f, red);
            station.lanternSurfaces = new[] { body.GetComponent<Renderer>() };
            station.glow = new GameObject("Lantern light").AddComponent<Light>(); station.glow.transform.SetParent(root.transform, false);
            station.glow.transform.localPosition = new Vector3(0, 2.65f, -.7f); station.glow.type = LightType.Point;
            station.glow.color = new Color(1, .48f, .17f); station.glow.shadows = LightShadows.None; station.glow.range = 2.3f; station.glow.intensity = .35f;
            station.panelAnchor = new GameObject("Question anchor").transform; station.panelAnchor.SetParent(root.transform, false);
            station.panelAnchor.localPosition = new Vector3(0, 1.66f, -1.1f);
            Sign("Lantern number", root.transform, new Vector3(0, 1.2f, -.05f), number.ToString("00"), number.ToString("00"), game.font, 4, 1.1f);
            return station;
        }
        static void Sign(string name, Transform parent, Vector3 position, string en, string zh, TMP_FontAsset font, float size, float width)
        {
            var go = new GameObject(name, typeof(TextMeshPro)); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var text = go.GetComponent<TextMeshPro>(); text.font = font; text.fontSize = size; text.color = GardenUI.Paper;
            text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(width, 1); text.text = en;
            var localized = go.AddComponent<LocalizedSceneText>(); localized.content = new LocalizedText(en, zh);
        }
        static LanternRiddle Riddle(int index)
        {
            string target = Root + "/Riddles/Lantern " + (index + 1) + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<LanternRiddle>(target); if (data) return data;
            data = ScriptableObject.CreateInstance<LanternRiddle>(); data.riddleId = "lantern_" + (index + 1);
            if (index == 0)
            {
                data.question = new LocalizedText("I have a face and two hands, but I cannot smile or clap. What am I?", "有脸不会笑，有手不会拍。猜一件物品。");
                data.answers = new[] { new LocalizedText("A lantern", "灯笼"), new LocalizedText("A clock", "时钟"), new LocalizedText("A fan", "扇子") }; data.correctAnswer = 1;
                data.fact = new LocalizedText("Lantern riddles turn a festival decoration into a shared puzzle. Heritage celebrations in Southeast Asia also include riddle-solving activities.", "灯谜让节日装饰变成大家共同参与的谜题。东南亚的文化庆典中，也能见到猜灯谜活动。");
                data.sourceUrl = "https://www.roots.gov.sg/-/media/Roots/Images/resources/publications/i-love-museums/2014-jul-sep-ilm-guide.pdf";
            }
            else if (index == 1)
            {
                data.question = new LocalizedText("I grow smaller while making the room brighter. What am I?", "越是照亮屋子，自己就越小。猜一件物品。");
                data.answers = new[] { new LocalizedText("A candle", "蜡烛"), new LocalizedText("A drum", "鼓"), new LocalizedText("A stone", "石头") }; data.correctAnswer = 0;
                data.fact = new LocalizedText("Lantern processions are part of Mid-Autumn celebrations in Malaysia. Families and communities enjoy the lights together.", "在马来西亚，提灯游行是中秋庆祝活动的一部分。家人与社区可以一起欣赏灯火。");
                data.sourceUrl = "https://ebrochures.malaysia.travel/en/kuala-lumpur/29-31-celebrations-galore/";
            }
            else
            {
                data.question = new LocalizedText("I shine in the night, seem to change shape each month, and borrow light from the Sun. What am I?", "夜晚发光，月月模样不同，光芒却借自太阳。猜一个天体。");
                data.answers = new[] { new LocalizedText("The Sun", "太阳"), new LocalizedText("A cloud", "云"), new LocalizedText("The Moon", "月亮") }; data.correctAnswer = 2;
                data.fact = new LocalizedText("Mid-Autumn falls on the fifteenth day of the eighth lunar month. In Malaysia, Chinese families mark the festival by spending time together.", "中秋节在农历八月十五。在马来西亚，华人家庭会借这个节日相聚，共度时光。");
                data.sourceUrl = "https://www.malaysia.travel/events/the-mid-autumn-festival";
            }
            AssetDatabase.CreateAsset(data, target); return data;
        }
        static void ConfigureBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != "Assets/Scenes_dst/Dragon Boat Scenes.unity").ToList();
            if (!scenes.Any(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
