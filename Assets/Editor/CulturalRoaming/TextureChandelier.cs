using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TextureChandelier
{
    const string ModelPath = "Assets/chandelier/source/Chandelier to Sketchfab.fbx";
    const string ReportPath = "Library/CulturalRoaming/chandelier-texture-report.txt";
    const string TextureFolder = "Assets/chandelier/textures/";
    const string MaterialFolder = "Assets/chandelier/Materials/";

    [MenuItem("Cultural Roaming/Apply Chandelier Textures")]
    public static void Apply()
    {
        try
        {
            var ceiling = CreateMaterial("Ceil2 Textured", "Chandelier_for_texturing_Ceil_BaseColor.png",
                "Chandelier_for_texturing_Ceil_Normal.png", .05f, .35f);
            var chandelier = CreateMaterial("Chandelier Textured", "Chandelier_for_texturing_Chandelier_BaseCo.png",
                "Chandelier_for_texturing_Chandelier_Normal.png", .65f, .42f);
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (!importer) throw new Exception("Chandelier FBX importer not found.");
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Ceil2"), ceiling);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Chandelier"), chandelier);
            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name.StartsWith("Chandelier to Sketchfab"));
            if (!root) throw new Exception("Chandelier scene instance not found.");
            int ceilingCount = 0, chandelierCount = 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == ceiling) ceilingCount++;
                    else if (material == chandelier) chandelierCount++;
                }
            if (ceilingCount == 0 || chandelierCount == 0)
                throw new Exception("Scene material remap incomplete: ceiling=" + ceilingCount +
                    ", chandelier=" + chandelierCount);
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, "SUCCESS\nCeiling meshes: " + ceilingCount +
                "\nChandelier meshes: " + chandelierCount + "\nBoth materials use base color and normal maps.\n");
            Debug.Log("Chandelier textures applied: " + ceilingCount + " ceiling meshes, " +
                chandelierCount + " chandelier meshes.");
        }
        catch (Exception ex) { File.WriteAllText(ReportPath, ex.ToString()); Debug.LogException(ex); }
    }

    static Material CreateMaterial(string name, string colorFile, string normalFile, float metallic, float smoothness)
    {
        string path = MaterialFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + colorFile);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + normalFile);
        if (!color || !normal) throw new Exception("Missing texture for " + name);
        string normalPath = AssetDatabase.GetAssetPath(normal);
        var textureImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (textureImporter && textureImporter.textureType != TextureImporterType.NormalMap)
        {
            textureImporter.textureType = TextureImporterType.NormalMap;
            textureImporter.SaveAndReimport();
        }
        material.shader = Shader.Find("Standard");
        material.SetTexture("_MainTex", color);
        material.SetTexture("_BumpMap", normal);
        material.EnableKeyword("_NORMALMAP");
        material.SetColor("_Color", Color.white);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    [MenuItem("Cultural Roaming/Inspect Chandelier Materials")]
    public static void Inspect()
    {
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name.StartsWith("Chandelier to Sketchfab"));
            if (!root) throw new Exception("Chandelier scene object not found.");
            var sb = new StringBuilder();
            sb.AppendLine("Scene object: " + root.name);
            sb.AppendLine("Root position: " + root.position + " | parent: " +
                (root.parent ? root.parent.name : "scene root"));
            var mosque = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == "Small Mosque - Preview");
            if (mosque)
            {
                var renderers = mosque.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                    sb.AppendLine("Mosque bounds: " + bounds);
                }
            }
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                sb.AppendLine(renderer.transform.name + " | mesh=" + (filter ? filter.sharedMesh.name : "none") +
                    " | bounds=" + renderer.bounds);
                foreach (var material in renderer.sharedMaterials)
                    sb.AppendLine("  material=" + (material ? material.name : "null") +
                        " | path=" + AssetDatabase.GetAssetPath(material));
            }
            sb.AppendLine("Imported model materials:");
            foreach (var material in AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>())
                sb.AppendLine("  " + material.name);
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log("Chandelier material inventory written.");
        }
        catch (Exception ex) { File.WriteAllText(ReportPath, ex.ToString()); Debug.LogException(ex); }
    }
}
