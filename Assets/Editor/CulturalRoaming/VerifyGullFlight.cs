using UnityEditor;
using UnityEngine;
using CulturalRoaming;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class VerifyGullFlight {
 static int step;static double start;static Vector3 p;static Quaternion q;static Transform gull,wing;
 static VerifyGullFlight(){EditorApplication.update+=Run;}
 static void Run(){
  string rq="Library/CulturalRoaming/verify-gull-flight.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(!EditorApplication.isPlaying){if(step==0){step=1;EditorApplication.isPlaying=true;}return;}
  EditorApplication.isPaused=false;
  if(step<=1){
   var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
   m.malayArea.SetActive(true);
   gull=m.malayArea.transform.Find("Coastal Wildlife/Seagull 1");if(!gull)return;
   wing=gull.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Bn-L-Wing-1");if(!wing)return;
   start=EditorApplication.timeSinceStartup;step=2;return;
  }
  if(step==2&&EditorApplication.timeSinceStartup-start>.8){p=gull.position;q=wing.localRotation;start=EditorApplication.timeSinceStartup;step=3;return;}
  if(step==3&&EditorApplication.timeSinceStartup-start>.35){
   float distance=Vector3.Distance(p,gull.position), angle=Quaternion.Angle(q,wing.localRotation);
   File.WriteAllText("Library/CulturalRoaming/verify-gull-flight.result","distance="+distance+" wing_rotation_degrees="+angle+" elapsed="+(EditorApplication.timeSinceStartup-start)+"\n");
   File.Delete(rq);step=4;EditorApplication.isPlaying=false;
  }
 }
}
