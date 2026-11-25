using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class AddVillageChickens {
 static AddVillageChickens(){EditorApplication.update+=Run;}
 static void Run(){
  const string req="Library/CulturalRoaming/add-village-chickens.request";
  if(!File.Exists(req)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
  try{
   var module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
   if(!module||!module.malayArea)return;
   var wildlife=module.malayArea.transform.Find("Coastal Wildlife");
   var original=wildlife?wildlife.Find("Village Chicken 1"):null;
   if(!original)throw new Exception("Existing chicken group not found.");
   var points=new[]{new Vector3(226.5f,.02f,-19f),new Vector3(227.8f,.02f,-21.7f),new Vector3(232.5f,.02f,-19.8f),new Vector3(233.5f,.02f,-22.1f),new Vector3(230.7f,.02f,-23f)};
   int added=0;
   for(int i=0;i<points.Length;i++){
    string name="Village Chicken "+(i+4);
    if(wildlife.Find(name))continue;
    var clone=UnityEngine.Object.Instantiate(original.gameObject,wildlife);
    clone.name=name;clone.transform.position=points[i];clone.transform.rotation=Quaternion.Euler(0,37+i*67,0);
    clone.transform.localScale=Vector3.one*(.87f+(i%3)*.08f);
    var animal=clone.GetComponent<CoastalAnimalMotion>();if(animal)animal.phase=i*.71f;
    Undo.RegisterCreatedObjectUndo(clone,"Add village chicken");added++;
   }
   EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
   if(!EditorSceneManager.SaveScene(module.gameObject.scene))throw new Exception("Could not save scene.");
   File.WriteAllText("Library/CulturalRoaming/add-village-chickens.result","Added "+added+" chickens; total "+wildlife.Cast<Transform>().Count(t=>t.name.StartsWith("Village Chicken "))+".");
   File.Delete(req);
  }catch(Exception ex){File.WriteAllText("Library/CulturalRoaming/add-village-chickens.result","ERROR "+ex);File.Delete(req);Debug.LogException(ex);}
 }
}
