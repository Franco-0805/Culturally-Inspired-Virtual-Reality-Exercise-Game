using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad] public static class InspectPakCik {
 static InspectPakCik(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/inspect-pakcik.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 string[] paths={"Assets/pakcik-malay-bargain/source/Talking.fbx","Assets/pakcik-malay-bargain/animation/Standing W_Briefcase Idle.fbx","Assets/pakcik-malay-bargain/animation/Salute.fbx","Assets/pakcik-malay-bargain/animation/Talking.fbx","Assets/pakcik-malay-bargain/animation/Talking (1).fbx"};
 string report="";foreach(var path in paths){var obj=AssetDatabase.LoadAssetAtPath<GameObject>(path);var imp=AssetImporter.GetAtPath(path) as ModelImporter;report+="\n"+path+" model="+(obj!=null)+" rig="+(imp?imp.animationType.ToString():"missing")+"\n";foreach(var a in AssetDatabase.LoadAllAssetsAtPath(path))if(a is AnimationClip c&&!c.name.StartsWith("__preview__"))report+="clip "+c.name+" len="+c.length+" humanoid="+c.isHumanMotion+"\n";
 if(obj){var x=(GameObject)PrefabUtility.InstantiatePrefab(obj);foreach(var a in x.GetComponentsInChildren<Animator>(true))report+="animator "+a.name+" avatar="+(a.avatar?a.avatar.name:"none")+" valid="+(a.avatar&&a.avatar.isValid)+" human="+(a.avatar&&a.avatar.isHuman)+"\n";foreach(var r in x.GetComponentsInChildren<Renderer>(true))report+="renderer "+r.name+" "+r.bounds+" mats="+string.Join(",",System.Array.ConvertAll(r.sharedMaterials,v=>v?v.name:"missing"))+"\n";Object.DestroyImmediate(x);}}
 File.WriteAllText("Library/CulturalRoaming/inspect-pakcik.result",report);File.Delete(rq);
 }
}
