using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class DiagnoseCoastalAnimals {
 static DiagnoseCoastalAnimals(){EditorApplication.update+=Run;}
 static void Run(){
 const string rq="Library/CulturalRoaming/diagnose-animals.request";
 if(!File.Exists(rq)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var m=Object.FindObjectOfType<CulturalRoamingModule>(true);if(!m||!m.malayArea)return;
 var root=m.malayArea.transform.Find("Coastal Wildlife"); if(!root){File.WriteAllText("Library/CulturalRoaming/diagnose-animals.result","NO GROUP");File.Delete(rq);return;}
 string s="area active="+m.malayArea.activeSelf+" group="+root.gameObject.activeSelf+"\n";
 foreach(Transform t in root){
 var a=t.GetComponent<CoastalAnimalMotion>();s+=t.name+" pos="+t.position+" scale="+t.localScale+" active="+t.gameObject.activeSelf+" animator="+(a&&a.animator)+" clip="+(a&&a.clip?a.clip.name:"null")+"\n";
 foreach(var r in t.GetComponentsInChildren<Renderer>(true))s+="  "+r.name+" enabled="+r.enabled+" active="+r.gameObject.activeSelf+" bounds="+r.bounds+" mats="+string.Join(",",System.Array.ConvertAll(r.sharedMaterials,x=>x?x.name:"missing"))+"\n";
 }
 File.WriteAllText("Library/CulturalRoaming/diagnose-animals.result",s);File.Delete(rq);
 }
}
