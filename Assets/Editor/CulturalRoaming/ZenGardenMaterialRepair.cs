using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class ZenGardenMaterialRepair {
 const string Req="Library/CulturalRoaming/zen-garden-repair.request";
 static ZenGardenMaterialRepair(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling)return;var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/zen-garden/Zen Garden.mat");var shader=Shader.Find("Cultural Roaming/Refectory Two Sided");if(!mat||!shader)return;File.Delete(Req);var color=mat.mainTexture;mat.shader=shader;mat.mainTexture=color;mat.color=Color.white;mat.SetFloat("_Glossiness",.08f);EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();File.WriteAllText(Req+".result","OK");}
}
