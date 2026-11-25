using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad] public static class FixRestaurantGuidePlacement {
 static FixRestaurantGuidePlacement(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/fix-restaurant-guide-placement.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try{
 var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var guide=m.malayArea.GetComponentInChildren<RestaurantFoodGuide>(true);if(!guide)throw new Exception("Restaurant guide missing");
 Undo.RecordObject(guide.transform,"Place restaurant guide behind counter");
 var rs=guide.GetComponentsInChildren<Renderer>(true);float bottom=rs.Min(r=>r.bounds.min.y);
 guide.transform.position+=Vector3.up*(.56f-bottom);
 guide.transform.position=new Vector3(235f,guide.transform.position.y,9.5f);
 var a=guide.GetComponentInChildren<Animator>(true);if(a){Undo.RecordObject(a,"Keep guide animated");a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.applyRootMotion=false;}
 EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);
 File.WriteAllText("Library/CulturalRoaming/fix-restaurant-guide-placement.result","root="+guide.transform.position+" bottom="+rs.Min(r=>r.bounds.min.y));File.Delete(rq);
 }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/fix-restaurant-guide-placement.result","ERROR "+e);File.Delete(rq);Debug.LogException(e);}
 }
}
