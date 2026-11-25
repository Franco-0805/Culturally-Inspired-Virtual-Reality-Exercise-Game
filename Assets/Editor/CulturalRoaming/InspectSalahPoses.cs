using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class InspectSalahPoses {
 static InspectSalahPoses(){EditorApplication.delayCall+=Run;}
 static void Run(){const string path="Library/CulturalRoaming/salah-poses.request";if(!File.Exists(path))return;File.Delete(path);
 var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/muslim-prayer-islam-salah/source/abdul male.fbx");var clip=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));var go=Object.Instantiate(asset);go.hideFlags=HideFlags.HideAndDontSave;var bones=go.GetComponentsInChildren<Transform>(true);var sb=new StringBuilder();sb.AppendLine(string.Join("\n",bones.Select(x=>x.name)));
 for(float t=0;t<clip.length;t+=1){clip.SampleAnimation(go,t);sb.Append(t+": ");foreach(var b in bones.Where(x=>x.name.ToLower().Contains("head")||x.name.ToLower().Contains("hand")||x.name.ToLower().Contains("hips")))sb.Append(b.name+"="+go.transform.InverseTransformPoint(b.position).ToString("F2")+" ");sb.AppendLine();}Object.DestroyImmediate(go);File.WriteAllText(path+".result",sb.ToString());}
}
