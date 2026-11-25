using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
[InitializeOnLoad] static class VerifyMalayEating
{
 static int step; static double start; static CulturalRoamingModule module; static RestaurantFoodInteraction food; static MalayEatingPresentation presentation; static EdibleServing serving; static CulturalRoamingHud hud; static float before;
 const string Request = "Library/CulturalRoaming/verify-malay-eating.request";
 static VerifyMalayEating() { start=EditorApplication.timeSinceStartup; EditorApplication.update += Tick; }
 static void Tick()
 {
  if(File.Exists(Request) && !EditorApplication.isPlaying && !EditorApplication.isCompiling) { File.Delete(Request); SessionState.SetBool("MalayEatingTest", true); step=0; start=EditorApplication.timeSinceStartup; EditorApplication.isPlaying=true; }
  if(!SessionState.GetBool("MalayEatingTest",false) || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
  try {
   if(EditorApplication.timeSinceStartup-start>45)throw new Exception("Timed out at step "+step+" module="+module+" food="+food+" hud="+hud);
   if(step==0) { module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(); food=UnityEngine.Object.FindObjectsOfType<RestaurantFoodInteraction>(true).FirstOrDefault(x=>x.ServingCount>0); hud=UnityEngine.Object.FindObjectOfType<CulturalRoamingHud>(true); if(!module||!food||!hud)return; module.SelectMalay(); module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f); step=1; }
   else if(step==1 && module.InMalay && !module.IsTravelling) {
    if(food.ServingCount<4)throw new Exception("Missing servings: "+food.ServingCount+" roots="+string.Join(",",module.gameObject.scene.GetRootGameObjects().Select(x=>x.name))+" matches="+string.Join(",",module.gameObject.scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).Where(x=>x.name.Contains("Nasi")||x.name.Contains("roti")).Select(x=>x.name+":"+x.GetComponentsInChildren<Renderer>(true).Length)));
    presentation=(MalayEatingPresentation)typeof(RestaurantFoodInteraction).GetProperty("Presentation",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(food); serving=UnityEngine.Object.FindObjectsOfType<EdibleServing>().First();
    var grab=serving.GetComponent<XRGrabInteractable>(); var hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First(); var manager=UnityEngine.Object.FindObjectOfType<XRInteractionManager>();
    manager.SelectEnter((IXRSelectInteractor)hand,(IXRSelectInteractable)grab); if(!grab.isSelected)throw new Exception("Grab failed");
    hud.RestoreStamina(-30); before=hud.Stamina;
    if(!presentation.Begin(serving,hand))throw new Exception("Eating did not start"); step=2;
   }
   else if(step==2 && !presentation.IsActive) {
    if(!serving.Consumed || serving.gameObject.activeSelf)throw new Exception("Food not consumed");
    if(hud.Stamina<before+8)throw new Exception("Stamina not restored");
    if(presentation.CompletedMeals!=1)throw new Exception("Meal count wrong");
    start=EditorApplication.timeSinceStartup; step=3;
   }
   else if(step==3 && EditorApplication.timeSinceStartup-start>1) {
    food.ResetSession(); if(!serving.gameObject.activeSelf || serving.Consumed || !serving.GetComponent<XRGrabInteractable>().enabled)throw new Exception("Reset failed");
    Finish("PASS: XR grab, 1.25s hand/food animation, consumption, stamina restoration and session reset in Play Mode. Physical headset and mouth proximity not tested.");
   }
  } catch(Exception e){Finish("FAIL: "+e);}
 }
 static void Finish(string result){File.WriteAllText(Request+".result",result); SessionState.SetBool("MalayEatingTest",false); EditorApplication.isPlaying=false;}
}
