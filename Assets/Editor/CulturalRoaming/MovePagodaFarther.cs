using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class MovePagodaFarther
{
    const string Request = "Library/CulturalRoaming/move-pagoda-farther.request";
    static MovePagodaFarther() { EditorApplication.update += Run; }
    static void Run()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try {
            var root = GameObject.Find("Chinese Mountain - Layout Prototype");
            var tower = root.transform.Find("Chinese Buddhist Pagoda");
            var terrain = root.GetComponentInChildren<Terrain>();
            if (!tower || !terrain) throw new Exception("Pagoda or terrain missing");
            var renderer = tower.GetComponent<Renderer>();
            var old = renderer.bounds;
            var data = terrain.terrainData;
            int n = data.heightmapResolution;
            var heights = data.GetHeights(0,0,n,n);
            var target = old.center + new Vector3(0,0,28f);
            // Stay inside terrain, allowing space for the entire pagoda.
            target.z = Mathf.Min(target.z,terrain.transform.position.z + data.size.z - old.extents.z - 2f);
            float shift = target.z-old.center.z;
            if (shift < 5f) throw new Exception("Insufficient terrain space to move pagoda farther: " + shift);
            Undo.RecordObject(tower,"Move pagoda farther");
            Undo.RegisterCompleteObjectUndo(data,"Reform pagoda terrain");
            float targetHeight=old.min.y;
            for(int z=0;z<n;z++) for(int x=0;x<n;x++) {
                float wx=terrain.transform.position.x+x*data.size.x/(n-1);
                float wz=terrain.transform.position.z+z*data.size.z/(n-1);
                float oldEdge=Mathf.Max(Mathf.Abs(wx-old.center.x)-(old.extents.x-0.4f),Mathf.Abs(wz-old.center.z)-(old.extents.z-0.4f));
                float oldWeight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,4,oldEdge));
                heights[z,x]=Mathf.Lerp(heights[z,x],0,oldWeight);
                float newEdge=Mathf.Max(Mathf.Abs(wx-target.x)-(old.extents.x-0.4f),Mathf.Abs(wz-target.z)-(old.extents.z-0.4f));
                float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,4,newEdge));
                heights[z,x]=Mathf.Lerp(heights[z,x],(targetHeight-terrain.transform.position.y)/data.size.y,weight);
            }
            data.SetHeights(0,0,heights);
            tower.position+=new Vector3(0,0,shift);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tower);
            var stairs=root.transform.Find("Ancient stone staircase");
            if (stairs) { Undo.RecordObject(stairs,"Move pagoda stairs"); stairs.position+=new Vector3(0,0,shift); PrefabUtility.RecordPrefabInstancePropertyModifications(stairs); }
            EditorUtility.SetDirty(data); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject=tower.gameObject;
            File.WriteAllText(Request+".result","OK moved="+shift+" old="+old.center+" new="+renderer.bounds.center);
        } catch(Exception e) { File.WriteAllText(Request+".result",e.ToString()); }
    }
}
