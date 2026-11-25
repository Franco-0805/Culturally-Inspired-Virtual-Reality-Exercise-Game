using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
using TMPro;
[InitializeOnLoad] public static class VerifyRestaurantGuide {
 static int step,index;static double deadline;static string result="";static RestaurantFoodGuide g;static Transform[] foods;
 static VerifyRestaurantGuide(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/verify-restaurant-guide.request";if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 if(!EditorApplication.isPlaying){if(step==0){step=1;EditorApplication.isPlaying=true;}return;}
 EditorApplication.isPaused=false;
 if(step<=1){var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;m.malayArea.SetActive(true);
 typeof(CulturalRoamingModule).GetField("<InMalay>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,true);
 g=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!g)return;
 var all=m.malayArea.GetComponentsInChildren<Transform>(true);
 foods=new[]{"240317_Gado Gado","SM_NasiLemak","roti canai","250331_Sotong Kangkung"}.Select(n=>all.First(t=>t.name==n)).ToArray();
 deadline=EditorApplication.timeSinceStartup+.5;step=2;return;}
 if(step==2&&EditorApplication.timeSinceStartup>deadline){g.PointAt(foods[index]);deadline=EditorApplication.timeSinceStartup+2.2;step=3;return;}
 if(step==3&&EditorApplication.timeSinceStartup>deadline){var txt=g.GetComponentInChildren<TextMeshProUGUI>(true);result+=foods[index].name+" pos="+g.transform.position+" text="+(txt?txt.text.Replace('\n',' '):"MISSING")+"\n";index++;if(index<4){step=2;deadline=EditorApplication.timeSinceStartup+.1;}else{File.WriteAllText("Library/CulturalRoaming/verify-restaurant-guide.result",result);File.Delete(rq);step=4;EditorApplication.isPlaying=false;}}
 }
}
