using System;
using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class ImportLuohanBed {
 const string Root="Assets/CulturalRoaming/Chinese/weathered-dark-wood-luohan-bed-arhat-bed";
 static ImportLuohanBed(){EditorApplication.update+=Run;}
 static void Run(){var req="Library/CulturalRoaming/import-luohan-bed.request";if(!File.Exists(req)||EditorApplication.isCompiling)return;File.Delete(req);try {
 string normal=Root+"/textures/Original_Image_2.jpg";var ti=(TextureImporter)AssetImporter.GetAtPath(normal);if(ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/source/Chinese_Luohan_Bed_Unity.fbx");if(model==null)throw new Exception("FBX not imported");
 var color=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/textures/Original_Image_0.jpg");var norm=AssetDatabase.LoadAssetAtPath<Texture2D>(normal);if(color==null||norm==null)throw new Exception("Textures missing");
 string matPath=Root+"/LuohanBed_Wood.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,matPath);}mat.color=Color.white;mat.mainTexture=color;mat.SetTexture("_BumpMap",norm);mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_Metallic",0);mat.SetFloat("_Glossiness",0.35f);EditorUtility.SetDirty(mat);
 var go=(GameObject)PrefabUtility.InstantiatePrefab(model);go.name="Chinese Luohan Bed";var rs=go.GetComponentsInChildren<MeshRenderer>(true);foreach(var r in rs){var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=mat;r.sharedMaterials=ms;}
 string path=Root+"/Chinese Luohan Bed.prefab";PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);AssetDatabase.SaveAssets();Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(path);EditorGUIUtility.PingObject(Selection.activeObject);File.WriteAllText(req+".result","Prefab: "+path+" dimensions="+AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<Renderer>().bounds.size+" renderers="+rs.Length+" base="+color.name+" normal="+norm.name);
 }catch(Exception e){File.WriteAllText(req+".result",e.ToString());}}
}
