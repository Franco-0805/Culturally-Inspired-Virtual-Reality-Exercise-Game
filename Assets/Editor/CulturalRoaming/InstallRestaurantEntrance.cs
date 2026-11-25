using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] static class InstallRestaurantEntrance {
 const string Req="Library/CulturalRoaming/install-restaurant-entrance.request";
 static InstallRestaurantEntrance(){EditorApplication.update+=Run;}
 static void Run(){
  if(!File.Exists(Req)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
  var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/low-big-house/source/LowHouseEntrance.obj");
  if(!source)return;
  File.Delete(Req);
  try{
   var house=GameObject.Find("Low Big House");if(!house)throw new Exception("House missing");
   var replacement=(GameObject)PrefabUtility.InstantiatePrefab(source,house.transform);
   Undo.RegisterCreatedObjectUndo(replacement,"Install entrance");replacement.name="House with entrance";
   foreach(var r in replacement.GetComponentsInChildren<Renderer>()){
    var mats=r.sharedMaterials;
    for(int i=0;i<mats.Length;i++){
     var name=mats[i]?mats[i].name:"";
     var file=name.Contains("lambert3")?"big_house":name.Contains("lambert2")?"Roof_New":"top_roof";
     mats[i]=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/low-big-house/"+file+".mat");
    }
    r.sharedMaterials=mats;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
   }
   foreach(Transform child in house.transform){if(child==replacement.transform)continue; Undo.RecordObject(child.gameObject,"Hide original house mesh");child.gameObject.SetActive(false);}
   EditorSceneManager.MarkSceneDirty(house.scene);EditorSceneManager.SaveScene(house.scene);
   File.WriteAllText(Req+".result","OK renderers="+replacement.GetComponentsInChildren<Renderer>().Length);
  }catch(Exception e){File.WriteAllText(Req+".result",e.ToString());}
 }
}
