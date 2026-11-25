using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class AddCoastalGulls {
 static AddCoastalGulls(){EditorApplication.update+=Run;}
 static void Run(){
  const string req="Library/CulturalRoaming/add-coastal-gulls.request";
  if(!File.Exists(req)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  try{
   var module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
   if(!module||!module.malayArea)return;
   var wildlife=module.malayArea.transform.Find("Coastal Wildlife");
   var original=wildlife?wildlife.Find("Seagull 1"):null;
   if(!original)throw new Exception("Existing gull group not found.");
   var centers=new[]{new Vector3(245,11,-24),new Vector3(262,14,-24),new Vector3(252,17,25)};
   int added=0;
   for(int i=0;i<centers.Length;i++){
    string name="Seagull "+(i+3);if(wildlife.Find(name))continue;
    var clone=UnityEngine.Object.Instantiate(original.gameObject,wildlife);
    clone.name=name;clone.transform.position=centers[i];clone.transform.rotation=Quaternion.Euler(0,90+i*45,0);
    var motion=clone.GetComponent<CoastalAnimalMotion>();
    if(!motion)throw new Exception("Flight component not found.");
    motion.radius=4;motion.speed=1.5f+i*.2f;motion.phase=i*2.1f;
    Undo.RegisterCreatedObjectUndo(clone,"Add coastal seagull");added++;
   }
   EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
   if(!EditorSceneManager.SaveScene(module.gameObject.scene))throw new Exception("Could not save scene.");
   File.WriteAllText("Library/CulturalRoaming/add-coastal-gulls.result","Added "+added+" gulls; total "+wildlife.Cast<Transform>().Count(t=>t.name.StartsWith("Seagull "))+". Separate circle centers and altitudes.");
   File.Delete(req);
  }catch(Exception ex){File.WriteAllText("Library/CulturalRoaming/add-coastal-gulls.result","ERROR "+ex);File.Delete(req);Debug.LogException(ex);}
 }
}
