using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] static class LowHouseMaterials {
 const string Req="Library/CulturalRoaming/low-house-materials.request";
 static LowHouseMaterials(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try {
 var house=GameObject.Find("Low Big House");if(!house)return;
 var rs=house.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)throw new Exception("No renderers");
 string folder="Assets/CulturalRoaming/Chinese/low-big-house/textures/";
 foreach(var name in new[]{"big_house_normalNew","Roof_New_normal"}) {var imp=(TextureImporter)AssetImporter.GetAtPath(folder+name+".png");if(imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}}
 foreach(var r in rs){
 string prefix=r.name.EndsWith("Mesh1")?"big_house":r.name.EndsWith("Mesh2")?"Roof_New":"top_roof";
 string color=prefix=="big_house"?"big_house_albedo":prefix+"_albedoAo";
 string matPath="Assets/CulturalRoaming/Chinese/low-big-house/"+prefix+".mat";
 var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
 if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,matPath);}
 mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+color+".png");mat.color=Color.white;mat.SetFloat("_Glossiness",.15f);
 string normal=prefix=="big_house"?"big_house_normalNew":prefix=="Roof_New"?"Roof_New_normal":null;
 if(normal!=null){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+normal+".png"));mat.EnableKeyword("_NORMALMAP");}
 string ao=prefix=="big_house"?"big_house_aoNew1":prefix+"_ao";
 mat.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+ao+".png"));
 EditorUtility.SetDirty(mat);Undo.RecordObject(r,"Apply house textures");var slots=r.sharedMaterials;for(int i=0;i<slots.Length;i++)slots[i]=mat;r.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
 }
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(house.scene);EditorSceneManager.SaveScene(house.scene);
 File.Delete(Req);File.WriteAllText(Req+".result","OK "+rs.Length);

 }catch(Exception e){File.Delete(Req);File.WriteAllText(Req+".inspect",e.ToString());}}
}
