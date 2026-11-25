using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class EnrichMalayVegetation {
 static EnrichMalayVegetation() { EditorApplication.update += Apply; }
 static void Apply() {
  const string request="Library/CulturalRoaming/enrich-malay-vegetation.request";
  if(!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
  try {
   var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
   if(!m || !m.malayArea) return;
   var area=m.malayArea.transform;
   if(area.Find("Coastal Vegetation Clusters")) { File.WriteAllText("Library/CulturalRoaming/enrich-malay-vegetation.result","Already installed"); File.Delete(request); return; }
   var source=area.Find("Natural Groundcover - replaces planter beds");
   if(!source || source.childCount<6) throw new Exception("Original plant group unavailable");
   var samples=source.Cast<Transform>().GroupBy(t=>t.name.Split(' ')[0]).Select(g=>g.First()).ToArray();
   var group=new GameObject("Coastal Vegetation Clusters").transform; group.SetParent(area,false);
   Undo.RegisterCreatedObjectUndo(group.gameObject,"Add coastal vegetation");
   Vector2[] centers={new Vector2(228,-24),new Vector2(239,-24),new Vector2(261,-24),new Vector2(276,-23),new Vector2(225,23),new Vector2(275,24),new Vector2(228,35),new Vector2(270,35)};
   var rng=new System.Random(2391); int count=0;
   foreach(var center in centers) for(int i=0;i<4;i++) {
    var sample=samples[(count*3+i)%samples.Length];
    var obj=UnityEngine.Object.Instantiate(sample.gameObject,group); obj.name=sample.name.Split(' ')[0]+" coastal "+(++count);
    obj.transform.position=new Vector3(center.x+(float)(rng.NextDouble()*2-1),.01f,center.y+(float)(rng.NextDouble()*2-1));
    obj.transform.rotation=Quaternion.Euler(0,(float)(rng.NextDouble()*360),0);
    obj.transform.localScale=sample.lossyScale*(float)(.8+rng.NextDouble()*.4);
    foreach(var c in obj.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    var rs=obj.GetComponentsInChildren<Renderer>(true);
    if(rs.Length>0) { float bottom=rs.Min(r=>r.bounds.min.y); obj.transform.position+=Vector3.up*(.01f-bottom); }
   }
   EditorSceneManager.MarkSceneDirty(m.gameObject.scene); EditorSceneManager.SaveScene(m.gameObject.scene);
   File.WriteAllText("Library/CulturalRoaming/enrich-malay-vegetation.result","Added "+count+" plants in "+centers.Length+" groups"); File.Delete(request);
  } catch(Exception e) { File.WriteAllText("Library/CulturalRoaming/enrich-malay-vegetation.result",e.ToString()); File.Delete(request); Debug.LogException(e); }
 }
}
