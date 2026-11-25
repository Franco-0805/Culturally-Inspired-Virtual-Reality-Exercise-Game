using System;
using System.IO;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
[InitializeOnLoad] public static class InstallRestaurantFoodGuide {
 static InstallRestaurantFoodGuide(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/install-restaurant-guide.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try{
 var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 if(m.malayArea.transform.Find("Restaurant Food Guide")){File.WriteAllText("Library/CulturalRoaming/install-restaurant-guide.result","Already installed");File.Delete(rq);return;}
 var source=m.malayArea.GetComponentInChildren<PrayerGuideNpc>(true);if(!source)throw new Exception("Existing guide model not found");
 var g=UnityEngine.Object.Instantiate(source.gameObject,m.malayArea.transform);g.name="Restaurant Food Guide";
 Undo.RegisterCreatedObjectUndo(g,"Add restaurant guide");
 UnityEngine.Object.DestroyImmediate(g.GetComponent<PrayerGuideNpc>());
 foreach(var x in g.GetComponentsInChildren<XRSimpleInteractable>(true))UnityEngine.Object.DestroyImmediate(x);
 foreach(var c in g.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
 g.transform.position=new Vector3(235f,.14f,13f);g.transform.rotation=Quaternion.Euler(0,180,0);
 g.AddComponent<RestaurantFoodGuide>();EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);
 File.WriteAllText("Library/CulturalRoaming/install-restaurant-guide.result","Installed guide at "+g.transform.position);File.Delete(rq);
 }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/install-restaurant-guide.result","ERROR "+e);File.Delete(rq);Debug.LogException(e);}
 }
}
