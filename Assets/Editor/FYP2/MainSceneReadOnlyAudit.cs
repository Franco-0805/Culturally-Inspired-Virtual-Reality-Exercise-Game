#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FYP2.Editor
{
    public static class MainSceneReadOnlyAudit
    {
        [Serializable] sealed class Dependency {public string path,guid;public long bytes;}
        [Serializable] sealed class Report
        {public string inspectedScene,activeScene,terrainSummary;public bool openedInspectedScene;public long sourceBytes;public double referencedSourceMiB;public Dependency[] dependencies;}
        public static void Run()
        {
            const string path="Assets/Scenes_dst/Main Menu Scence.unity";
            var deps=AssetDatabase.GetDependencies(path,true).Where(File.Exists)
                .Select(p=>new Dependency{path=p,guid=AssetDatabase.AssetPathToGUID(p),bytes=new FileInfo(p).Length})
                .OrderByDescending(x=>x.bytes).ToArray();
            var report=new Report{inspectedScene=path,activeScene=EditorSceneManager.GetActiveScene().path,openedInspectedScene=false,
                sourceBytes=new FileInfo(path).Length,referencedSourceMiB=deps.Sum(d=>(double)d.bytes)/1048576,dependencies=deps};
            var terrainPath=deps.FirstOrDefault(d=>d.path=="Assets/New Terrain 1.asset");
            if(terrainPath!=null)
            {
                var terrain=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath.path);
                if(terrain)report.terrainSummary="Size="+terrain.size+"; heightmap="+terrain.heightmapResolution+"; detail resolution="+terrain.detailResolution+"; tree instances="+terrain.treeInstanceCount+"; terrain layers="+terrain.terrainLayers.Length;
            }
            const string output="Documentation/FYP2/FinalisationReview";Directory.CreateDirectory(output);
            File.WriteAllText(output+"/main-scene-dependencies.json",JsonUtility.ToJson(report,true));
            var text=new StringBuilder();text.AppendLine("READ-ONLY MAIN SCENE ASSET AUDIT "+DateTime.Now.ToString("s"));
            text.AppendLine("Main Menu was not opened. Active scene: "+report.activeScene);
            text.AppendLine("Referenced source files: "+deps.Length+"; total source size: "+report.referencedSourceMiB.ToString("0.0")+" MiB.");
            text.AppendLine("Terrain: "+report.terrainSummary);
            text.AppendLine("Source size is not runtime memory or measured load time. Binary importer dependencies are resolved by Unity AssetDatabase.");
            foreach(var d in deps.Take(45))text.AppendLine((d.bytes/1048576.0).ToString("0.00")+" MiB  "+d.path);
            File.WriteAllText(output+"/main-scene-dependencies.txt",text.ToString());
        }
    }
}
#endif
