using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ChineseTerrainRefine {
 const string Request="Library/CulturalRoaming/chinese-terrain.request";
 static ChineseTerrainRefine(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return; File.Delete(Request);try{Build();File.WriteAllText("Library/CulturalRoaming/chinese-terrain.result","OK");}catch(Exception e){File.WriteAllText("Library/CulturalRoaming/chinese-terrain.result",e.ToString());Debug.LogException(e);}}
 static void Build(){
 var root=GameObject.Find("Chinese Mountain - Layout Prototype"); if(!root)throw new Exception("Chinese root missing");
 var terrain=root.GetComponentInChildren<Terrain>();var d=terrain.terrainData; int n=d.heightmapResolution;var h=new float[n,n];
 for(int z=0;z<n;z++)for(int x=0;x<n;x++){float wx=x/(float)(n-1)*160-80,wz=z/(float)(n-1)*160-80;float dist=Mathf.Max(Mathf.Abs(wx),Mathf.Abs(wz));float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(33,70,dist));float noise=Mathf.PerlinNoise((wx+310)*.026f,(wz+210)*.026f);float ridge=Mathf.Pow(Mathf.PerlinNoise((wx+40)*.048f,(wz+80)*.048f),2);h[z,x]=edge*(3+12*noise+8*ridge)/35f;}
 d.SetHeights(0,0,h);
 var layers=new[]{"Grass_A","Grass_Soil","Rock"};var ts=new TerrainLayer[layers.Length];for(int i=0;i<layers.Length;i++)ts[i]=AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainSampleAssets/TerrainLayers/"+layers[i]+"_TerrainLayer.terrainlayer");d.terrainLayers=ts;
 int a=d.alphamapResolution;var map=new float[a,a,3];for(int z=0;z<a;z++)for(int x=0;x<a;x++){float u=x/(float)(a-1),v=z/(float)(a-1);float steep=Mathf.InverseLerp(20,48,d.GetSteepness(u,v));float noise=Mathf.PerlinNoise(u*9,v*9);float rock=steep*.8f;float soil=(1-rock)*Mathf.Lerp(.12f,.45f,noise);map[z,x,0]=1-rock-soil;map[z,x,1]=soil;map[z,x,2]=rock;}d.SetAlphamaps(0,0,map);
 var paths=new[]{"Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Medium BOTD.prefab","Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Small BOTD.prefab"}; var proto=new TreePrototype[2];for(int i=0;i<2;i++)proto[i]=new TreePrototype{prefab=AssetDatabase.LoadAssetAtPath<GameObject>(paths[i])};d.treePrototypes=proto;
 var trees=new System.Collections.Generic.List<TreeInstance>();var rng=new System.Random(413);for(int i=0;i<1000;i++){float u=(float)rng.NextDouble(),v=(float)rng.NextDouble();float wx=u*160-80,wz=v*160-80;if(Mathf.Max(Mathf.Abs(wx),Mathf.Abs(wz))<38||d.GetSteepness(u,v)>42)continue;float s=Mathf.Lerp(.65f,1.15f,(float)rng.NextDouble());trees.Add(new TreeInstance{position=new Vector3(u,d.GetInterpolatedHeight(u,v)/35f,v),prototypeIndex=rng.Next(2),widthScale=s,heightScale=s,rotation=(float)rng.NextDouble()*6.28f,color=Color.white,lightmapColor=Color.white});}d.treeInstances=trees.ToArray();terrain.treeDistance=110;terrain.treeBillboardDistance=55;
 EditorUtility.SetDirty(d);EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);AssetDatabase.SaveAssets();
 }
}
