using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
[InitializeOnLoad] static class VerifyKapakLane {
 const string Path="Library/CulturalRoaming/verify-kapak-lane.request";static double start;static int step;static CulturalRoamingModule module;
 static VerifyKapakLane(){start=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
 static void Tick(){if(File.Exists(Path)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(Path);SessionState.SetBool("KapakLaneTest",true);step=0;start=EditorApplication.timeSinceStartup;EditorApplication.isPlaying=true;}
 if(!SessionState.GetBool("KapakLaneTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
 try{if(EditorApplication.timeSinceStartup-start>50)throw new Exception("Timeout "+step);
 if(step==0){module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();var lane=UnityEngine.Object.FindObjectOfType<KapakLaneSetup>(true);if(!module||!lane)return;module.SelectMalay();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);step=1;return;}
 if(step==1&&module.InMalay&&!module.IsTravelling){var challenge=module.malayArea.GetComponentInChildren<KapakChallenge>();var lane=challenge.GetComponent<KapakLaneSetup>();if(lane.Depth<=0)throw new Exception("Lane not built");
 var point=lane.LaneStart+lane.LaneForward*.15f+Vector3.up*1.65f;var constrained=lane.Constrain(point);if(Vector3.Dot(constrained-lane.LaneStart,lane.LaneForward)>-.29f)throw new Exception("Front entry not blocked");module.origin.MoveCameraToWorldLocation(point);lane.SendMessage("LateUpdate");if(lane.CorrectionCount==0)throw new Exception("XR rig not constrained");
 var turf = lane.transform.Find("Training Floor").GetComponent<BoxCollider>();
 var floor = turf.bounds;
 if (Mathf.Abs(lane.Depth - floor.size.z) > .01f || Mathf.Abs(lane.HalfWidth * 2 - floor.size.x) > .01f ||
     Mathf.Abs(lane.LaneStart.z - floor.min.z) > .01f || Mathf.Abs(lane.LaneStart.x - floor.center.x) > .01f)
     throw new Exception("The lane does not match all four grass edges");
 if (lane.transform.Find("Kapak restricted target lane")) throw new Exception("Obsolete line still present");
 var lights = lane.GetComponentsInChildren<Light>().Where(x => x.name == "Pelita warm light").ToArray();
 if (lights.Length != 2 || lights.Any(x => !x.enabled || x.intensity <= 0 || x.GetComponentInParent<Collider>()))
     throw new Exception("Ground pelita lights missing or blocking physics");
 var terrain = module.malayArea.GetComponentInChildren<TerrainCollider>();
 foreach (var light in lights)
 {
     var basePosition = light.transform.parent.position;
     var rayToGround = new Ray(basePosition + Vector3.up * 10f, Vector3.down);
     if (!terrain || !terrain.Raycast(rayToGround, out var ground, 20f) || Mathf.Abs(ground.point.y - basePosition.y) > .05f)
         throw new Exception("Pelita is not on the terrain: " + basePosition);
 }
 var source = challenge.targets[0].target.GetComponent<MeshFilter>().sharedMesh;
 var art = lane.GetComponentsInChildren<MeshFilter>(true).Where(x => x.name == "Textured wooden target").ToArray();
 if (art.Length != 3 || art.Any(x => x.sharedMesh != source || x.GetComponent<Collider>()))
     throw new Exception("Pop-up targets do not share the painted timber model");
 var culture=UnityEngine.Object.FindObjectOfType<KapakCultureInfo>();var axe=challenge.axes.First(x=>x);var ray=module.origin.GetComponentsInChildren<XRRayInteractor>(true).First();module.origin.MoveCameraToWorldLocation(axe.transform.position+Vector3.up*1.5f);
 var hover=typeof(KapakCultureInfo).GetMethod("OnHover",BindingFlags.Instance|BindingFlags.NonPublic);var args=new HoverEnterEventArgs{interactorObject=ray,interactableObject=axe};var panel=(Transform)typeof(KapakCultureInfo).GetField("panel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(culture);
 hover.Invoke(culture,new object[]{args});if(!panel.gameObject.activeSelf)throw new Exception("Initial introduction missing");challenge.OnAxeThrown(axe);culture.SendMessage("LateUpdate");hover.Invoke(culture,new object[]{args});if(panel.gameObject.activeSelf)throw new Exception("Introduction obstructs later throws");challenge.ResetSession();hover.Invoke(culture,new object[]{args});if(!panel.gameObject.activeSelf)throw new Exception("Introduction did not reset next session");
 File.WriteAllText(Path+".result","PASS: grass edges align, front entry blocked, two grounded pelita lamps, three textured pop-up targets, and introduction resets correctly.");SessionState.SetBool("KapakLaneTest",false);EditorApplication.isPlaying=false;}
 }catch(Exception e){File.WriteAllText(Path+".result","FAIL "+e);SessionState.SetBool("KapakLaneTest",false);EditorApplication.isPlaying=false;}}
}
