using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class ShaolinHighGround
{
    const string Request = "Library/CulturalRoaming/shaolin-high-ground.request";
    static ShaolinHighGround() { EditorApplication.update += Build; }
    static void Build()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var terrain = root.GetComponentInChildren<Terrain>();
            var data = terrain.terrainData;
            var center = root.transform.TransformPoint(new Vector3(49, 0, -38));
            var size = new Vector2(12, 10);
            const float height = 5f;
            const float transition = 9f;
            Undo.RegisterCompleteObjectUndo(data, "Create Shaolin high ground");
            int resolution = data.heightmapResolution;
            var heights = data.GetHeights(0, 0, resolution, resolution);
            for (int z=0; z<resolution; z++) for (int x=0; x<resolution; x++) {
                float wx=terrain.transform.position.x+x*data.size.x/(resolution-1);
                float wz=terrain.transform.position.z+z*data.size.z/(resolution-1);
                float dx=Mathf.Max(0,Mathf.Abs(wx-center.x)-size.x);
                float dz=Mathf.Max(0,Mathf.Abs(wz-center.z)-size.y);
                float distance=Mathf.Sqrt(dx*dx+dz*dz);
                float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,transition,distance));
                heights[z,x]=Mathf.Lerp(heights[z,x],(height-terrain.transform.position.y)/data.size.y,blend);
            }
            data.SetHeights(0,0,heights);
            var trees=new List<TreeInstance>(); int removed=0;
            foreach(var tree in data.treeInstances) {
                var p=terrain.transform.position+Vector3.Scale(tree.position,data.size);
                if(Mathf.Abs(p.x-center.x)<size.x+4 && Mathf.Abs(p.z-center.z)<size.y+4) removed++;
                else trees.Add(tree);
            }
            data.treeInstances=trees.ToArray();
            var marker=new GameObject("Shaolin temple high ground - placement marker");
            marker.transform.SetParent(root.transform); marker.transform.position=new Vector3(center.x,height,center.z);
            Undo.RegisterCreatedObjectUndo(marker,"Mark Shaolin high ground");
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject=marker;
            File.WriteAllText(Request+".result","OK center="+marker.transform.position+" trees removed="+removed);
        }catch(Exception e){File.WriteAllText(Request+".result",e.ToString());}
    }
}
