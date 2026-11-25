using System;using System.IO;using System.Linq;using System.Reflection;using CulturalRoaming;using UnityEditor;using UnityEngine;using UnityEngine.XR.Interaction.Toolkit;
[InitializeOnLoad] static class VerifyArenaDefeat
{
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static int step;static double start,deadline;static CulturalRoamingModule module;static ArenaDuel duel;static ArenaSwordInteraction sword;static Transform monk;static Vector3 standing,oldOffset;static string report;
 static VerifyArenaDefeat(){EditorApplication.update+=Tick;}
 static void Tick(){const string p="Library/CulturalRoaming/verify-arena-defeat.request";
 if(File.Exists(p)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(p);step=0;report="";SessionState.SetBool("VerifyArenaDefeat",true);deadline=EditorApplication.timeSinceStartup+55;EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("VerifyArenaDefeat",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{
 if(EditorApplication.timeSinceStartup>deadline&&deadline>0)throw new Exception("Test timeout at "+step);
 if(step==0){module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();duel=UnityEngine.Object.FindObjectOfType<ArenaDuel>();sword=UnityEngine.Object.FindObjectOfType<ArenaSwordInteraction>();if(!module||!duel||!sword)return;start=EditorApplication.timeSinceStartup;step=1;return;}
 if(step==1&&EditorApplication.timeSinceStartup-start>1){module.SelectChinese();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=2;return;}
 if(step==2&&module.InChinese&&!module.IsTravelling){module.ChineseGuide.Close();monk=GameObject.Find("1 (2)").transform;module.origin.MoveCameraToWorldLocation(new Vector3(551,8.05f,-36));var manager=UnityEngine.Object.FindObjectOfType<XRInteractionManager>();var hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First();manager.SelectEnter((IXRSelectInteractor)hand,(IXRSelectInteractable)sword.Grab);start=EditorApplication.timeSinceStartup;step=3;return;}
 if(step==3&&duel.PlayerEnergy<100){
 var body=monk.GetComponentInChildren<CapsuleCollider>();var center=body.bounds.center;var pelvis=monk.Find("Bip01/Bip01 Pelvis");if(Vector3.ProjectOnPlane(center-pelvis.position,Vector3.up).magnitude>.08f)throw new Exception("Body collider not following attack pelvis");
 var cc=module.origin.GetComponent<CharacterController>();for(int i=0;i<35;i++){var toward=Vector3.ProjectOnPlane(center-module.origin.Camera.transform.position,Vector3.up).normalized;cc.Move(toward*.1f);}Physics.SyncTransforms();
 if(Vector3.ProjectOnPlane(module.origin.Camera.transform.position-center,Vector3.up).magnitude<.52f)throw new Exception("Controller penetrated attacking monk");
 report+="attack torso collider and repeated controller movement blocked; ";
 // Place on one side, allow contact history to settle, then emulate a tracked jump through him.
 module.origin.MoveCameraToWorldLocation(center+Vector3.right*1.3f+Vector3.up*.65f);typeof(ArenaPlayerContact).GetField("ready",Flags).SetValue(module.GetComponent<ArenaPlayerContact>(),false);start=EditorApplication.timeSinceStartup;step=4;return;}
 if(step==4&&EditorApplication.timeSinceStartup-start>.2){var center=monk.GetComponentInChildren<CapsuleCollider>().bounds.center;module.origin.MoveCameraToWorldLocation(new Vector3(center.x-.7f,8.05f,center.z));start=EditorApplication.timeSinceStartup;step=5;return;}
 if(step==5&&EditorApplication.timeSinceStartup-start>.2){var center=monk.GetComponentInChildren<CapsuleCollider>().bounds.center;if(module.origin.Camera.transform.position.x<center.x || Vector3.ProjectOnPlane(module.origin.Camera.transform.position-center,Vector3.up).magnitude<.65f)throw new Exception("Fast tracked movement crossed opponent: camera="+module.origin.Camera.transform.position+" center="+center);report+="fast tracking sweep blocked; ";module.origin.MoveCameraToWorldLocation(new Vector3(552,8.05f,-38));standing=module.origin.Camera.transform.position;oldOffset=module.origin.CameraFloorOffsetObject.transform.localPosition;typeof(ArenaDuel).GetMethod("DamagePlayer",Flags).Invoke(duel,new object[]{200f});start=EditorApplication.timeSinceStartup;step=6;return;}
 if(step==6&&EditorApplication.timeSinceStartup-start>1.3){
 var eye=module.origin.Camera.transform.position;var hands=module.origin.GetComponentsInChildren<Transform>(true).Where(x=>x.name=="Left Virtual Hand"||x.name=="Right Virtual Hand").ToArray();
 if(!duel.PlayerDowned||!duel.Active||duel.Outcome!=null)throw new Exception("Defeat ended round early or no downed state");
 if(eye.y<6.55f||eye.y>6.85f)throw new Exception("Downed eye height "+eye.y);
 if(hands.Length!=2||hands.Any(h=>h.position.y<6.4f||h.position.y>6.8f))throw new Exception("Hands not grounded: "+string.Join(",",hands.Select(h=>h.position.ToString())));
 if(sword.Grab.isSelected||sword.Grab.enabled)throw new Exception("Sword still selectable while downed");
 if(module.origin.GetComponentsInChildren<XRBaseInteractor>(true).Any(x=>x.enabled))throw new Exception("Combat interactions still active");
 report+="eye at "+eye.y.ToString("F2")+", both hands near ground, interaction locked, round still running; ";
 // Simulator input cannot lift or move the defeated camera.
 module.origin.Camera.transform.localPosition+=new Vector3(.4f,.5f,.2f);start=EditorApplication.timeSinceStartup;step=7;return;}
 if(step==7&&EditorApplication.timeSinceStartup-start>.2){if(module.origin.Camera.transform.position.y>6.85f)throw new Exception("Tracked input overrode defeat pose");typeof(ArenaDuel).GetField("elapsed",Flags).SetValue(duel,59.95f);start=EditorApplication.timeSinceStartup;step=8;return;}
 if(step==8&&EditorApplication.timeSinceStartup-start>5){if(duel.Active||duel.PlayerDowned||duel.Outcome==null||!duel.Outcome.Contains("LOSE"))throw new Exception("Defeat did not settle/recover");if(Vector3.Distance(module.origin.CameraFloorOffsetObject.transform.localPosition,oldOffset)>.01f)throw new Exception("Camera offset not restored");if(!sword.Grab.enabled||Vector3.Distance(sword.Grab.transform.position,sword.HomePosition)>.05f)throw new Exception("Sword not reset");if(Vector3.Distance(monk.position,duel.MonkHome)>.05f)throw new Exception("Monk not reset");report+="timeout loss, camera/input restored, sword and monk home";File.WriteAllText(p+".result","PASS: "+report);SessionState.SetBool("VerifyArenaDefeat",false);EditorApplication.isPlaying=false;}
 }catch(Exception e){File.WriteAllText(p+".result","FAIL step "+step+": "+e+"\n"+report);SessionState.SetBool("VerifyArenaDefeat",false);EditorApplication.isPlaying=false;}}
}
