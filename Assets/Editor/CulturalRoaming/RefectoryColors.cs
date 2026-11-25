using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class RefectoryColors
{
    const string Folder = "Assets/CulturalRoaming/Chinese/ImperialBuilding/Colors/";
    const string Path = "Assets/CulturalRoaming/Chinese/Chinese_Building_Colored.fbx";
    const string Request = "Library/CulturalRoaming/refectory-colors";
    static RefectoryColors() { EditorApplication.delayCall += Apply; }
    static void Apply()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Path);
            var report = new List<string>();
            var slots = new HashSet<Material>();
            foreach (var renderer in AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponentsInChildren<Renderer>(true))
                foreach (var mat in renderer.sharedMaterials) if (mat) slots.Add(mat);
            foreach (var source in slots) {
                string texture;
                switch(source.name.ToLowerInvariant()) {
                    case "roof": texture = "RoofingTiles012B_1K-JPG_Color"; break;
                    case "colorful pattern": texture = "2152123_20230603202204565204_1"; break;
                    case "stone brick": texture = "Bricks061_1K-JPG_Color"; break;
                    case "stone brick large (2)": texture = "Bricks008_1K-JPG_Color"; break;
                    case "red plaster": texture = "PaintedPlaster001_1K-JPG_Color"; break;
                    default: continue;
                }
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+texture+".jpeg");
                if (!map) throw new Exception("Missing "+texture);
                var material = new Material(Shader.Find("Standard"));
                material.mainTexture = map;
                material.color = source.name=="red plaster" ? new Color(.75f,.18f,.12f) : Color.white;
                material.SetFloat("_Glossiness",.2f);
                AssetDatabase.CreateAsset(material,Folder+source.name+".mat");
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),source.name),material);
                report.Add(source.name+" -> "+texture);
            }
            importer.SaveAndReimport();
            File.WriteAllLines(Request+".result",report);
        } catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
    }
}
