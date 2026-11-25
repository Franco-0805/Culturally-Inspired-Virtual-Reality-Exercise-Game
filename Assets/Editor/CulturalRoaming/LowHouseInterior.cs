using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] static class LowHouseInterior {
 const string Req="Library/CulturalRoaming/low-house-interior.request";
 static LowHouseInterior(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try {
 var shader=Shader.Find("Cultural Roaming/Refectory Two Sided");if(!shader)return;
 var house=GameObject.Find("Low Big House");if(!house)return;
 foreach(string name in new[]{"big_house","Roof_New","top_roof"}){
 var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/low-big-house/"+name+".mat");if(!m)throw new Exception("Missing material "+name);
 var color=m.mainTexture; m.shader=shader;m.mainTexture=color;EditorUtility.SetDirty(m);
 }
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(house.scene);EditorSceneManager.SaveScene(house.scene);File.Delete(Req);File.WriteAllText(Req+".result","OK");
 }catch(Exception e){File.Delete(Req);File.WriteAllText(Req+".result",e.ToString());}}
}
