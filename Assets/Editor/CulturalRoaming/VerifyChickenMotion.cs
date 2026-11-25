using UnityEditor;
using UnityEngine;
using CulturalRoaming;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class VerifyChickenMotion {
 static int step;static double start;static Transform[] bones;static Quaternion[] rotations;static string initial;
 static VerifyChickenMotion(){EditorApplication.update+=Run;}
 static void Run(){
  const string rq="Library/CulturalRoaming/verify-chicken-motion.request";
  if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(!EditorApplication.isPlaying){if(step==0){step=1;EditorApplication.isPlaying=true;}return;}
  EditorApplication.isPaused=false;
  if(step<=1){
   var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
   m.malayArea.SetActive(true);
   var chicken=m.malayArea.transform.Find("Coastal Wildlife/Village Chicken 1");if(!chicken)return;
   var motion=chicken.GetComponent<CoastalAnimalMotion>();
   bones=motion.animator.GetComponentsInChildren<Transform>(true);
   initial="Animator="+motion.animator.name+" clip="+motion.clip.name+" duration="+motion.clip.length+"\n";
   foreach(var t in bones) initial+=t.name+"\n";
   start=EditorApplication.timeSinceStartup;step=2;return;
  }
  if(step==2&&EditorApplication.timeSinceStartup-start>.4){
   rotations=bones.Select(x=>x.localRotation).ToArray();start=EditorApplication.timeSinceStartup;step=3;return;
  }
  if(step==3&&EditorApplication.timeSinceStartup-start>.3){
   var changes=bones.Select((x,i)=>new {x.name,angle=Quaternion.Angle(rotations[i],x.localRotation)}).OrderByDescending(x=>x.angle).Take(8);
   foreach(var c in changes)initial+=c.name+" angle="+c.angle+"\n";
   File.WriteAllText("Library/CulturalRoaming/verify-chicken-motion.result",initial);
   File.Delete(rq);step=4;EditorApplication.isPlaying=false;
  }
 }
}
