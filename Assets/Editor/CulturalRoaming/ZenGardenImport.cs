using System;
using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class ZenGardenImport {
 const string Req="Library/CulturalRoaming/zen-garden-import.request";
 static ZenGardenImport(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling)return;
 string dir="Assets/CulturalRoaming/Chinese/zen-garden/"; var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"ZenGarden.fbx");var color=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"textures/gltf_embedded_1.png");if(!model||!color)return;
 File.Delete(Req);try {
 var normalImporter=(TextureImporter)AssetImporter.GetAtPath(dir+"textures/gltf_embedded_3.png");if(normalImporter.textureType!=TextureImporterType.NormalMap){normalImporter.textureType=TextureImporterType.NormalMap;normalImporter.SaveAndReimport();}
 var material=AssetDatabase.LoadAssetAtPath<Material>(dir+"Zen Garden.mat");if(!material){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,dir+"Zen Garden.mat");}
 material.mainTexture=color; material.color=Color.white;material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"textures/gltf_embedded_3.png"));material.EnableKeyword("_NORMALMAP");material.SetFloat("_Glossiness",.2f);EditorUtility.SetDirty(material);
 var importer=(ModelImporter)AssetImporter.GetAtPath(dir+"ZenGarden.fbx");int count=0;
 foreach(var r in model.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials)if(m){importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),material);count++;}
 if(count==0)throw new Exception("No material slots");AssetDatabase.SaveAssets();importer.SaveAndReimport();File.WriteAllText(Req+".result","OK material slots="+count);
 }catch(Exception e){File.WriteAllText(Req+".result",e.ToString());}}
}
