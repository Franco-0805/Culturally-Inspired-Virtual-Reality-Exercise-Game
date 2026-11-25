using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class FixCoastalAnimalPositions {
 static FixCoastalAnimalPositions(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/fix-animal-positions.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 try{
 var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var root=m.malayArea.transform.Find("Coastal Wildlife");if(!root)throw new Exception("Wildlife group missing");
 int fixedCount=0; string report="";
 foreach(Transform animal in root){
  var motion=animal.GetComponent<CoastalAnimalMotion>();if(!motion||!motion.animator)continue;
  var model=motion.animator.transform;
  while(model.parent && model.parent!=animal)model=model.parent;
  if(model.parent!=animal)throw new Exception("Unexpected hierarchy: "+animal.name);
  var renderers=model.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)throw new Exception("No renderer "+animal.name);
  var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
  Undo.RecordObject(model,"Correct animal model position");
  var shift=new Vector3(animal.position.x-b.center.x,animal.position.y-b.min.y,animal.position.z-b.center.z);
  model.position+=shift;
  b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
  report+=animal.name+" root="+animal.position+" mesh="+b+"\n";fixedCount++;
 }
 // A few chickens are visible along the approach near the arrival area.
 var destinations=new[]{new Vector3(245.5f,.02f,-18),new Vector3(243.8f,.02f,-20),new Vector3(246,.02f,-21)};
 for(int i=0;i<destinations.Length;i++){var t=root.Find("Village Chicken "+(i+6));if(t){Undo.RecordObject(t,"Place chickens near arrival");t.position=destinations[i];}}
 EditorSceneManager.MarkSceneDirty(m.gameObject.scene);EditorSceneManager.SaveScene(m.gameObject.scene);
 File.WriteAllText("Library/CulturalRoaming/fix-animal-positions.result","fixed="+fixedCount+"\n"+report);File.Delete(rq);
 }catch(Exception ex){File.WriteAllText("Library/CulturalRoaming/fix-animal-positions.result","ERROR "+ex);File.Delete(rq);Debug.LogException(ex);}
 }
}
