using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class RepairPagodaTerrain
{
    const string Request="Library/CulturalRoaming/repair-pagoda-terrain.request";
    static RepairPagodaTerrain(){EditorApplication.update+=Run;}
    static void Run()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(Request);
        try {
            var root=GameObject.Find("Chinese Mountain - Layout Prototype");
            var terrain=root.GetComponentInChildren<Terrain>();
            var tower=root.transform.Find("Chinese Buddhist Pagoda");
            var courtyard=root.transform.Find("Courtyard").GetComponent<Renderer>().bounds;
            var bounds=tower.GetComponent<Renderer>().bounds;
            var data=terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data,"Repair terrain around courtyard");
            int n=data.heightmapResolution;
            var heights=data.GetHeights(0,0,n,n);
            // Restore the former plateau and its hard edge to the original low courtyard grade.
            Vector3 oldCenter=bounds.center-new Vector3(0,0,28);
            for(int z=0;z<n;z++)for(int x=0;x<n;x++) {
                float wx=terrain.transform.position.x+x*data.size.x/(n-1);
                float wz=terrain.transform.position.z+z*data.size.z/(n-1);
                float dx=Mathf.Abs(wx-oldCenter.x),dz=Mathf.Abs(wz-oldCenter.z);
                float edge=Mathf.Max(dx-(bounds.extents.x+2),dz-(bounds.extents.z+2));
                float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,7,edge));
                float grade=(courtyard.min.y-terrain.transform.position.y-.015f)/data.size.y;
                heights[z,x]=Mathf.Lerp(heights[z,x],Mathf.Clamp01(grade),blend);
            }
            // Smooth the transition approaching the new raised pagoda across a wider slope.
            for(int z=0;z<n;z++)for(int x=0;x<n;x++) {
                float wx=terrain.transform.position.x+x*data.size.x/(n-1);
                float wz=terrain.transform.position.z+z*data.size.z/(n-1);
                float edge=Mathf.Max(Mathf.Abs(wx-bounds.center.x)-(bounds.extents.x-1),Mathf.Abs(wz-bounds.center.z)-(bounds.extents.z-1));
                float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,9,edge));
                heights[z,x]=Mathf.Lerp(heights[z,x],(bounds.min.y-terrain.transform.position.y)/data.size.y,weight);
            }
            data.SetHeights(0,0,heights);EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);
            File.WriteAllText(Request+".result","OK courtyard="+courtyard.min.y+" pagoda="+bounds.min.y);
        }catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
    }
}
