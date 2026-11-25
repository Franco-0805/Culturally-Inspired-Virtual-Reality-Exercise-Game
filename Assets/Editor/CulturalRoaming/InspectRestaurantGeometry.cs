using UnityEditor;
using UnityEngine;
using System.IO;
using CulturalRoaming;
using System.Linq;
[InitializeOnLoad] static class InspectRestaurantGeometry {
 static InspectRestaurantGeometry(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/inspect-restaurant-geometry.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 string s="";
 foreach(var r in m.malayArea.GetComponentsInChildren<Renderer>(true)){var b=r.bounds;if(b.size.x>1&&b.min.x<236.5f&&b.max.x>234f&&b.min.z<12.5f&&b.max.z>9f&&b.min.y<1.3f&&b.max.y>.3f)s+=r.name+" parent="+r.transform.parent.name+" "+b+"\n";}
 var guide=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);
 if(guide){foreach(var t in guide.GetComponentsInChildren<Transform>(true))if(t.name.Contains("Arm")||t.name.Contains("Foot")||t.name.Contains("Leg"))s+="bone "+t.name+" "+t.position+"\n"; var a=guide.GetComponentInChildren<Animator>(true);s+="animator="+a+" controller="+(a?a.runtimeAnimatorController:null)+"\n";}
 Physics.SyncTransforms();
 for(float z=8;z<14;z+=.5f){var hits=Physics.RaycastAll(new Vector3(235,5,z),Vector3.down,7);s+="z="+z+" "+string.Join(" | ",hits.Select(h=>h.collider.name+" y="+h.point.y.ToString("F2")).ToArray())+"\n";}
 File.WriteAllText("Library/CulturalRoaming/inspect-restaurant-geometry.result",s);File.Delete(rq);
 }
}
