using System.IO;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]
public static class InspectAnimals {
 static InspectAnimals(){EditorApplication.update+=Run;}
 static void Run(){
  var rq="Library/CulturalRoaming/inspect-animals.request";
  if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  string s="";
  foreach(var p in new[]{"Assets/chicken-rigged.fbx","Assets/seagull/source/Sketchfab_2022_02_14_15_08_30.blend"}) {
   var g=AssetDatabase.LoadAssetAtPath<GameObject>(p);s+="\n"+p+" loaded="+(g!=null)+"\n";
   if(g) {var x=(GameObject)PrefabUtility.InstantiatePrefab(g);foreach(var r in x.GetComponentsInChildren<Renderer>(true))s+="renderer "+r.name+" bounds="+r.bounds+" materials="+string.Join(",",System.Array.ConvertAll(r.sharedMaterials,a=>a?a.name:"NULL"))+"\n";Object.DestroyImmediate(x);}
   foreach(var a in AssetDatabase.LoadAllAssetsAtPath(p)) if(a is AnimationClip c)s+="clip "+c.name+" duration "+c.length+" legacy "+c.legacy+"\n";
  }
  File.WriteAllText("Library/CulturalRoaming/inspect-animals.result",s);File.Delete(rq);
 }
}
