using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class OrganizeChineseAssets
{
    const string Request = "Library/CulturalRoaming/organize-chinese-assets.request";
    static OrganizeChineseAssets() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        var moves = new Dictionary<string,string>();
        string destination = "Assets/CulturalRoaming/Chinese";
        foreach (string name in new[] { "ancient-stone-staircase", "bell-shrine", "chinese-buddhist-pagoda", "chinese-tea-table", "floor-material", "low-big-house", "zen-garden", "Chinese_Building_Colored.fbx" }) {
            string source = "Assets/" + name;
            if (AssetDatabase.LoadMainAssetAtPath(source)) moves.Add(source,destination+"/"+name);
        }
        try {
            foreach (var move in moves) if (AssetDatabase.LoadMainAssetAtPath(move.Value)) throw new Exception("Destination exists: "+move.Value);
            var report = new List<string>();
            foreach (var move in moves) {
                string error=AssetDatabase.MoveAsset(move.Key,move.Value);
                if (!string.IsNullOrEmpty(error)) throw new Exception(move.Key+": "+error);
                report.Add(move.Key+" -> "+move.Value);
            }
            // Keep editor tools that refer to these assets usable after the move.
            foreach (var file in Directory.GetFiles("Assets/Editor/CulturalRoaming", "*.cs", SearchOption.AllDirectories)) {
                if (file.EndsWith("OrganizeChineseAssets.cs")) continue;
                string original=File.ReadAllText(file), updated=original;
                foreach(var move in moves) updated=updated.Replace(move.Key,move.Value);
                if (updated!=original) File.WriteAllText(file,updated);
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            File.WriteAllLines(Request+".result",report);
        } catch(Exception e){File.WriteAllText(Request+".result","ERROR "+e);}
    }
}
