using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad] public static class InspectPakCikBindings {
 static InspectPakCikBindings(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/inspect-pakcik-bindings.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var p="Assets/pakcik-malay-bargain/source/Talking.fbx";var obj=AssetDatabase.LoadAssetAtPath<GameObject>(p);if(!obj)return;
 var g=(GameObject)PrefabUtility.InstantiatePrefab(obj);var animator=g.GetComponentInChildren<Animator>();string s="animator="+(animator?animator.name:"none")+"\n";
 foreach(var t in g.GetComponentsInChildren<Transform>(true))s+=AnimationUtility.CalculateTransformPath(t,g.transform)+"\n";
 foreach(var path in new[]{"Assets/pakcik-malay-bargain/animation/Standing W_Briefcase Idle.fbx","Assets/pakcik-malay-bargain/animation/Salute.fbx","Assets/pakcik-malay-bargain/animation/Talking.fbx","Assets/pakcik-malay-bargain/animation/Talking (1).fbx"}){
 var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));if(!clip)continue;
 var bindings=AnimationUtility.GetCurveBindings(clip);int matched=0;foreach(var b in bindings)if(string.IsNullOrEmpty(b.path)||g.transform.Find(b.path))matched++;
 s+=path+" bindings="+bindings.Length+" matched="+matched+" first="+string.Join(" | ",bindings.Take(6).Select(x=>x.path).ToArray())+"\n";
 }
 Object.DestroyImmediate(g);File.WriteAllText("Library/CulturalRoaming/inspect-pakcik-bindings.result",s);File.Delete(rq);
 }
}
