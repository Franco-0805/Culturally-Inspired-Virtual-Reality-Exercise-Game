using System.IO;
using UnityEditor;
using UnityEngine;
using CulturalRoaming;
[InitializeOnLoad]
public static class InspectMalayLife {
 static InspectMalayLife() { EditorApplication.update += Run; }
 static void Run() {
  var rq="Library/CulturalRoaming/inspect-life.request";
  if (!File.Exists(rq) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
  var m=Object.FindObjectOfType<CulturalRoamingModule>(true);
  if(!m || !m.malayArea) return;
  string s=""; var area=m.malayArea.transform;
  foreach (Transform child in area) {
   s += child.name+" pos="+child.position+" children="+child.childCount+"\n";
   if(child.name.Contains("Vegetation") || child.name.Contains("Groundcover"))
    foreach(Transform p in child) s+="  "+p.name+" at "+p.position+" scale="+p.localScale+"\n";
  }
  File.WriteAllText("Library/CulturalRoaming/inspect-life.result",s);File.Delete(rq);
 }
}
