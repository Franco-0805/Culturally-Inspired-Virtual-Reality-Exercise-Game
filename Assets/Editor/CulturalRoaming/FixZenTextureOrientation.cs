using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class FixZenTextureOrientation {
 const string Req="Library/CulturalRoaming/fix-zen-texture.request";
 static FixZenTextureOrientation(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling)return;var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/zen-garden/Zen Garden.mat");var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/zen-garden/Zen Original Color.png");if(!mat||!texture)return;File.Delete(Req);mat.mainTexture=texture;EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();File.WriteAllText(Req+".result","OK");}
}
