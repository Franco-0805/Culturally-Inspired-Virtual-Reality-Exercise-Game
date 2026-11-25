using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CulturalRoaming;
[InitializeOnLoad] public static class MoveRestaurantGuideInside {
 static MoveRestaurantGuideInside(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/move-restaurant-guide.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var g=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!g)return;
 Undo.RecordObject(g.transform,"Move restaurant guide inside");g.transform.position=new Vector3(235f,.14f,9.5f);
 EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);
 File.WriteAllText("Library/CulturalRoaming/move-restaurant-guide.result",g.transform.position.ToString());File.Delete(rq);
 }
}
