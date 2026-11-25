using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class InspectRestaurantGuide {
 static InspectRestaurantGuide(){EditorApplication.update+=Run;}
 static void Run(){
 const string req="Library/CulturalRoaming/inspect-restaurant-guide.request";
 if(!File.Exists(req)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var guide=m.malayArea.GetComponentInChildren<PrayerGuideNpc>(true);string s="guide="+(guide?guide.name:"missing")+" at "+(guide?guide.transform.position.ToString():"")+"\n";
 foreach(var t in m.malayArea.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("240317_Gado Gado")||t.name.StartsWith("SM_NasiLemak")||t.name.StartsWith("roti canai")||t.name.StartsWith("250331_Sotong Kangkung"))){
 var rs=t.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);s+=t.name+" "+b+"\n";
 }
 File.WriteAllText("Library/CulturalRoaming/inspect-restaurant-guide.result",s);File.Delete(req);
 }
}
