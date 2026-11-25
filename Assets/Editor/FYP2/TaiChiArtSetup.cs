#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Editor
{
    public static class TaiChiArtSetup
    {
        const string Root = "Assets/FYP2/TaiChi/Art";
        [Serializable] class BambooMaterials { public MaterialRecord[] materials; }
        [Serializable] class MaterialRecord { public string name, baseMap, normalMap; public float[] color; }
        [MenuItem("Tools/FYP2/Apply Tai Chi Chinese Garden Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before replacing art.");
            var game = UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if (!game || game.gameObject.scene.path != TaiChiSceneBuilder.ScenePath) throw new InvalidOperationException("Keep TaiChiPractice open.");
            EditorSceneManager.SaveScene(game.gameObject.scene);
            var previous = GameObject.Find("Tai Chi - Chinese garden art");
            if (previous) Undo.DestroyObjectImmediate(previous);
            var placeholders = GameObject.Find("Tai Chi - lightweight practice courtyard");
            if (placeholders) { Undo.RecordObject(placeholders, "Replace prototype environment"); placeholders.SetActive(false); }
            var art = new GameObject("Tai Chi - Chinese garden art").transform;
            var floorMat = Pbr("Slate courtyard", Root + "/Ground/slate_floor_02_diff_1k.png", Root + "/Ground/slate_floor_02_nor_gl_1k.png", Color.white, .25f);
            floorMat.mainTextureScale = Vector2.one * 5;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Stone practice terrace"; floor.transform.SetParent(art, false);
            floor.transform.localPosition = new Vector3(0, -.08f, 2); floor.transform.localScale = new Vector3(16, .16f, 18); floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            var pavilion = Spawn(Root + "/Pavilion/ChinesePavilion.fbx", "Chinese pavilion - Freepoly", art);
            foreach (var renderer in pavilion.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(source => {
                    string key = source.name.Split('.')[0];
                    return Pbr("Pavilion " + key, Root + "/Pavilion/Textures/" + key + "_baseColor.jpeg", Root + "/Pavilion/Textures/" + key + "_normal.jpg", Color.white, .2f);
                }).ToArray();
            }
            Place(pavilion, new Vector3(0, 0, 5.6f), 5.8f, 0);
            var rockMat = Pbr("Moss stone", Root + "/Rocks/Textures/rock_moss_set_01_diff_1k.png", Root + "/Rocks/Textures/rock_moss_set_01_nor_gl_1k.png", Color.white, .12f);
            var rockPositions = new[] { new Vector3(-3.1f, 0, -.7f), new Vector3(3.6f, 0, 2.5f), new Vector3(-3.7f, 0, 5.7f) };
            for (int i = 0; i < rockPositions.Length; i++)
            {
                var rocks = Spawn(Root + "/Rocks/MossRocks.fbx", "Garden moss rock " + (i + 1), art);
                var renderers = rocks.GetComponentsInChildren<Renderer>();
                for (int n = 0; n < renderers.Length; n++) { renderers[n].gameObject.SetActive(n == i % renderers.Length); renderers[n].sharedMaterial = rockMat; }
                Place(rocks, rockPositions[i], .72f + i * .12f, i * 67);
            }
            var data = JsonUtility.FromJson<BambooMaterials>(File.ReadAllText(Root + "/Bamboo/material-data.json"));
            var bambooMats = data.materials.ToDictionary(r => r.name, r => Pbr("Bamboo " + r.name,
                string.IsNullOrEmpty(r.baseMap) ? "" : Root + "/Bamboo/Textures/" + r.baseMap,
                string.IsNullOrEmpty(r.normalMap) ? "" : Root + "/Bamboo/Textures/" + r.normalMap,
                string.IsNullOrEmpty(r.baseMap) ? new Color(r.color[0], r.color[1], r.color[2]) : Color.white, .23f));
            var bambooPositions = new[] { new Vector3(-2.5f, 0, 1.7f), new Vector3(3.2f, 0, .5f), new Vector3(-3.7f, 0, 4.1f), new Vector3(3.5f, 0, 5.6f) };
            for (int i = 0; i < bambooPositions.Length; i++)
            {
                var plant = Spawn(Root + "/Bamboo/PottedBamboo.fbx", "Potted bamboo " + (i + 1), art);
                foreach (var renderer in plant.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => bambooMats.TryGetValue(m.name, out var replacement) ? replacement : m).ToArray();
                Place(plant, bambooPositions[i], 1.7f + (i % 2) * .2f, i * 53);
            }
            var ink = Pbr("Taiji dark stone", "", "", new Color(.065f, .075f, .07f), .3f);
            var ivory = Pbr("Taiji light stone", "", "", new Color(.82f, .81f, .73f), .3f);
            var inlay = new GameObject("Taiji stone inlay").transform; inlay.SetParent(art, false); inlay.localPosition = new Vector3(0, .008f, -1.5f);
            Disk("White base", inlay, Vector2.zero, 1.25f, 0, ivory);
            Disk("Dark half", inlay, Vector2.zero, 1.25f, .001f, ink, true);
            Disk("Upper curve", inlay, new Vector2(0, .625f), .625f, .002f, ivory);
            Disk("Lower curve", inlay, new Vector2(0, -.625f), .625f, .003f, ink);
            Disk("Dark eye", inlay, new Vector2(0, .625f), .14f, .004f, ink);
            Disk("Light eye", inlay, new Vector2(0, -.625f), .14f, .005f, ivory);
            var hdr = AssetDatabase.LoadAssetAtPath<Texture>(Root + "/Environment/chinese_garden_2k.hdr");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Chinese garden sky.mat");
            if (!sky) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, Root + "/Materials/Chinese garden sky.mat"); }
            sky.SetTexture("_MainTex", hdr); sky.SetFloat("_Exposure", .85f); sky.SetFloat("_Rotation", 35); sky.SetFloat("_Mapping", 1);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = .65f; RenderSettings.reflectionIntensity = .45f;
            var sun = GameObject.Find("Morning sun")?.GetComponent<Light>();
            if (sun) { sun.intensity = .9f; sun.color = new Color(1, .94f, .84f); sun.transform.rotation = Quaternion.Euler(46, -35, 0); }
            DynamicGI.UpdateEnvironment();
            foreach (var renderer in art.GetComponentsInChildren<Renderer>()) renderer.receiveShadows = true;
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene);
            File.WriteAllText("Documentation/FYP2/TaiChi/art-setup.txt", "Chinese pavilion: Freepoly CC0, reduced from 896001 to 125440 triangles.\nPotted bamboo: Ken Xie, free BlenderKit Royalty Free.\nMoss rocks, slate and Chinese Garden HDRI: Poly Haven CC0.\nPrototype environment is disabled and preserved. Teacher replacement is handled separately.\n");
        }
        static GameObject Spawn(string path, string name, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new InvalidOperationException("Missing imported model: " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = name; go.transform.SetParent(parent, false); return go;
        }
        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds); return bounds;
        }
        static void Place(GameObject go, Vector3 ground, float height, float yaw)
        {
            // Imported FBX roots may contain the Blender Z-up to Unity Y-up correction.
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
            go.transform.localScale *= height / Mathf.Max(.001f, Bounds(go).size.y);
            var bounds = Bounds(go); go.transform.position += ground - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var component in go.GetComponentsInChildren<Transform>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
            foreach (var component in go.GetComponentsInChildren<Transform>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        static Material Pbr(string name, string albedoPath, string normalPath, Color tint, float gloss)
        {
            var path = Root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
            mat.color = tint; mat.SetFloat("_Metallic", 0); mat.SetFloat("_Glossiness", gloss); mat.enableInstancing = true;
            if (!string.IsNullOrEmpty(albedoPath)) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (!string.IsNullOrEmpty(normalPath))
            {
                var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (importer && importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath)); mat.SetFloat("_BumpScale", .7f); mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat); return mat;
        }
        static void Disk(string name, Transform parent, Vector2 offset, float radius, float y, Material mat, bool half = false)
        {
            const int segments = 128; var vertices = new Vector3[segments + 2]; var triangles = new int[segments * 3];
            for (int i = 0; i <= segments; i++)
            {
                float angle = (half ? -Mathf.PI / 2 + Mathf.PI * i / segments : Mathf.PI * 2 * i / segments);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                if (i == segments) continue; triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 2; triangles[i * 3 + 2] = i + 1;
            }
            string path = Root + "/Materials/Inlay " + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear(); mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(offset.x, y, offset.y);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
#endif
