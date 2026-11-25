using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
static class RaisePagodaFinal {
 const string Request="Library/CulturalRoaming/raise-pagoda-final.request";
 static RaisePagodaFinal(){EditorApplication.update+=Run;}
 static void Run(){
  if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
  File.Delete(Request);
  try{
   var root=GameObject.Find("Chinese Mountain - Layout Prototype");
   var tower=root.transform.Find("Chinese Buddhist Pagoda");
   var stairs=root.transform.Find("Ancient stone staircase");
   var terrain=root.GetComponentInChildren<Terrain>();
   var data=terrain.terrainData;
   var bounds=tower.GetComponent<Renderer>().bounds;
   const float targetHeight=2.8f;
   Undo.RecordObject(tower,"Raise pagoda");
   tower.position+=new Vector3(0,targetHeight-bounds.min.y,0f);
   
   PrefabUtility.RecordPrefabInstancePropertyModifications(tower);
   Undo.RegisterCompleteObjectUndo(data,"Raise pagoda terrain");
   int n=data.heightmapResolution;var heights=data.GetHeights(0,0,n,n);
   for(int z=0;z<n;z++)for(int x=0;x<n;x++){
    float wx=terrain.transform.position.x+x*data.size.x/(n-1);
    float wz=terrain.transform.position.z+z*data.size.z/(n-1);
    float dx=Mathf.Abs(wx-bounds.center.x),dz=Mathf.Abs(wz-bounds.center.z);
    float outside=Mathf.Max(dx-(bounds.extents.x-0.4f),dz-(bounds.extents.z-0.4f));
    float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,4,outside));
    heights[z,x]=Mathf.Lerp(heights[z,x],(targetHeight-terrain.transform.position.y)/data.size.y,blend);
   }
   data.SetHeights(0,0,heights);EditorUtility.SetDirty(data);
   if(stairs && stairs.GetComponentInChildren<Renderer>(true)){
    var r=stairs.GetComponentInChildren<Renderer>(true);var b=r.bounds;
    Undo.RecordObject(stairs,"Align stairs");
    stairs.position+=new Vector3(bounds.center.x-b.center.x,-b.min.y,(bounds.center.z-bounds.extents.z+.4f)-b.max.z);
    PrefabUtility.RecordPrefabInstancePropertyModifications(stairs);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);
   File.WriteAllText(Request+".result","OK tower bottom="+tower.GetComponent<Renderer>().bounds.min.y+" terrain="+terrain.SampleHeight(new Vector3(bounds.center.x,0,bounds.center.z)));
  }catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
 }
}
