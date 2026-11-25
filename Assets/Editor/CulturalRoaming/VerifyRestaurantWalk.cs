using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class VerifyRestaurantWalk {
 static int step;static double start;static RestaurantFoodGuide guide;static Transform arm;static Quaternion q;static float maxAngle,minY=999;static Vector3 before;
 static VerifyRestaurantWalk(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/verify-restaurant-walk.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 if(!EditorApplication.isPlaying){if(step==0){step=1;EditorApplication.isPlaying=true;}return;}
 EditorApplication.isPaused=false;
 if(step<=1){
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;m.malayArea.SetActive(true);
 typeof(CulturalRoamingModule).GetField("<InMalay>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,true);
 guide=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!guide)return;
 arm=guide.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="mixamorig:LeftArm");if(!arm)return;
 start=EditorApplication.timeSinceStartup;step=2;return;
 }
 if(step==2&&EditorApplication.timeSinceStartup-start>.6){q=arm.localRotation;before=guide.transform.position;var food=Object.FindObjectsOfType<Transform>(true).First(t=>t.name=="250331_Sotong Kangkung");guide.PointAt(food);start=EditorApplication.timeSinceStartup;step=3;return;}
 if(step==3){maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(q,arm.localRotation));foreach(var r in guide.GetComponentsInChildren<SkinnedMeshRenderer>(true))minY=Mathf.Min(minY,r.bounds.min.y);
 if(EditorApplication.timeSinceStartup-start>1.3){File.WriteAllText("Library/CulturalRoaming/verify-restaurant-walk.result","distance="+Vector3.Distance(before,guide.transform.position)+" armDegrees="+maxAngle+" lowestMesh="+minY+" position="+guide.transform.position);File.Delete(rq);step=4;EditorApplication.isPlaying=false;}}
 }
}
