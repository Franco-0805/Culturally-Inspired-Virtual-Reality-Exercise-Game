using System.IO;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class PlaceGuideBehindCounter {
 static PlaceGuideBehindCounter(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/place-guide-behind-counter.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var g=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!g)return;
 Undo.RecordObject(g.transform,"Place guide behind counter");
 g.transform.position=new Vector3(235f,g.transform.position.y,12.55f);
 g.transform.rotation=Quaternion.Euler(0,180f,0);
 EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);
 File.WriteAllText("Library/CulturalRoaming/place-guide-behind-counter.result","guide="+g.transform.position+" counter Z=10.8..11.8");File.Delete(rq);
 }
}
