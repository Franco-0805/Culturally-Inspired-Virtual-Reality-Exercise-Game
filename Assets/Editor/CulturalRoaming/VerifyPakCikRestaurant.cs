using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class VerifyPakCikRestaurant {
 static int step; static double when; static string report="";static RestaurantFoodGuide guide;static CulturalRoamingModule m;static Transform bone;static Quaternion initial;static float maxAngle;
 static VerifyPakCikRestaurant(){EditorApplication.update+=Run;}
 static string State(){return typeof(RestaurantFoodGuide).GetField("state",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(guide).ToString();}
 static void Log(string label){report+=label+" state="+State()+" armChange="+maxAngle+"\n";maxAngle=0;if(bone)initial=bone.localRotation;}
 static void Run(){
 const string rq="Library/CulturalRoaming/verify-pakcik-restaurant.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 if(!EditorApplication.isPlaying){if(step==0){step=1;EditorApplication.isPlaying=true;}return;}
 EditorApplication.isPaused=false;
 if(step<=1){
 m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;m.malayArea.SetActive(true);
 typeof(CulturalRoamingModule).GetField("<InMalay>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,true);
 guide=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!guide||!guide.characterAnimator)return;
 bone=guide.characterAnimator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="mixamorig:RightArm");if(!bone)return;
 var cam=m.origin.Camera;var ctl=m.origin.GetComponent<CharacterController>();if(ctl)ctl.enabled=false;
 m.origin.transform.position+=guide.transform.position+new Vector3(0,1.65f,-2f)-cam.transform.position;if(ctl)ctl.enabled=true;
 initial=bone.localRotation;when=EditorApplication.timeSinceStartup;step=2;return;
 }
 if(bone)maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(initial,bone.localRotation));
 double dt=EditorApplication.timeSinceStartup-when;
 if(step==2&&dt>1.2){Log("Greeting");step=3;return;}
 if(step==3&&dt>4.1){Log("After salute");var food=m.malayArea.GetComponentsInChildren<Transform>(true).First(t=>t.name=="roti canai");guide.PointAt(food);when=EditorApplication.timeSinceStartup;step=4;return;}
 if(step==4&&dt>.9){Log("Talking A");step=5;return;}
 if(step==5&&dt>4.5){Log("Talking B");step=6;return;}
 if(step==6&&dt>10.8){Log("After speech");File.WriteAllText("Library/CulturalRoaming/verify-pakcik-restaurant.result",report);File.Delete(rq);step=7;EditorApplication.isPlaying=false;}
 }
}
