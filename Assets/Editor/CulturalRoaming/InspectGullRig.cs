using UnityEngine;
using UnityEditor;
using CulturalRoaming;
using System.IO;
using System.Linq;
[InitializeOnLoad] public static class InspectGullRig {
 static InspectGullRig(){EditorApplication.update+=Run;}
 static void Run(){
 string rq="Library/CulturalRoaming/inspect-gull-rig.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var root=m.malayArea.transform.Find("Coastal Wildlife/Seagull 1");if(!root)return;
 var motion=root.GetComponent<CoastalAnimalMotion>();string s="animator="+motion.animator.name+" clip="+motion.clip.name+"\n";
 foreach(var t in root.GetComponentsInChildren<Transform>(true))s+="T "+AnimationUtility.CalculateTransformPath(t,root)+" local="+t.localRotation.eulerAngles+"\n";
 foreach(var b in AnimationUtility.GetCurveBindings(motion.clip))s+="C "+b.path+" "+b.propertyName+"\n";
 File.WriteAllText("Library/CulturalRoaming/inspect-gull-rig.result",s);File.Delete(rq);
 }
}
