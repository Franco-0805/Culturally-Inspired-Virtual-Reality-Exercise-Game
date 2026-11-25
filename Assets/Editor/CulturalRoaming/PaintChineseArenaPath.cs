using System.Linq;
using UnityEditor;
using UnityEngine;
public static class PaintChineseArenaPath
{
    [MenuItem("Cultural Roaming/Environment/Paint Courtyard Arena Mud Road")]
    public static void Build()
    {
        var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");var data=terrain.terrainData;
        var source=AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainSampleAssets/TerrainLayers/Muddy_TerrainLayer.terrainlayer");
        const string folder="Assets/CulturalRoaming/Chinese/Chinese Mountain Terrain";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/CulturalRoaming/Chinese","Chinese Mountain Terrain");
        var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(folder+"/Arena Mud Road.terrainlayer");
        if(!layer){layer=Object.Instantiate(source);layer.name="Arena Mud Road";layer.tileSize=new Vector2(3,3);layer.smoothness=0;AssetDatabase.CreateAsset(layer,folder+"/Arena Mud Road.terrainlayer");}
        Undo.RegisterCompleteObjectUndo(data,"Paint courtyard to arena mud road");
        var layers=data.terrainLayers.ToList();if(!layers.Contains(layer)){layers.Add(layer);data.terrainLayers=layers.ToArray();}int mud=layers.IndexOf(layer);
        var nodes=new[]{new Vector3(501f,0,-18),new Vector3(506,0,-18.8f),new Vector3(513,0,-21),new Vector3(521,0,-26),new Vector3(528,0,-32),new Vector3(534.9f,0,-36.57f),new Vector3(536.2f,0,-36.57f)};
        var points=new System.Collections.Generic.List<Vector3>();for(int i=0;i<nodes.Length-1;i++)for(float t=0;t<1;t+=.025f){var a=nodes[Mathf.Max(0,i-1)];var b=nodes[i];var c=nodes[i+1];var d=nodes[Mathf.Min(nodes.Length-1,i+2)];points.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}points.Add(nodes.Last());
        float minX=points.Min(p=>p.x)-3,maxX=points.Max(p=>p.x)+3,minZ=points.Min(p=>p.z)-3,maxZ=points.Max(p=>p.z)+3;
        var origin=terrain.transform.position;int res=data.alphamapResolution;
        int x0=Mathf.Clamp(Mathf.FloorToInt((minX-origin.x)/data.size.x*res),0,res-1),z0=Mathf.Clamp(Mathf.FloorToInt((minZ-origin.z)/data.size.z*res),0,res-1);
        int w=Mathf.Min(res-x0,Mathf.CeilToInt((maxX-origin.x)/data.size.x*res)-x0+1),h=Mathf.Min(res-z0,Mathf.CeilToInt((maxZ-origin.z)/data.size.z*res)-z0+1);
        // Clear only this road's previous paint, preserving the ratios of the original ground layers.
        int oldX=Mathf.FloorToInt((496-origin.x)/data.size.x*res),oldZ=Mathf.FloorToInt((-40-origin.z)/data.size.z*res);
        int oldW=Mathf.CeilToInt(46/data.size.x*res),oldH=Mathf.CeilToInt(49/data.size.z*res);
        var previous=data.GetAlphamaps(oldX,oldZ,oldW,oldH);
        for(int z=0;z<oldH;z++)for(int x=0;x<oldW;x++){float sum=1-previous[z,x,mud];if(sum>.0001f){for(int l=0;l<layers.Count;l++)if(l!=mud)previous[z,x,l]/=sum;previous[z,x,mud]=0;}}
        data.SetAlphamaps(oldX,oldZ,previous);
        var alpha=data.GetAlphamaps(x0,z0,w,h);int painted=0;
        for(int z=0;z<h;z++)for(int x=0;x<w;x++){
            var p=origin+new Vector3((x+x0+.5f)/res*data.size.x,0,(z+z0+.5f)/res*data.size.z);float dist=points.Min(q=>new Vector2(q.x-p.x,q.z-p.z).sqrMagnitude);dist=Mathf.Sqrt(dist);
            float edge=1.6f+(Mathf.PerlinNoise(p.x*.8f,p.z*.8f)-.5f)*.32f;float strength=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(edge-.6f,edge+.25f,dist));if(strength<=0)continue;
            float target=Mathf.Max(alpha[z,x,mud],strength*.96f),other=1-alpha[z,x,mud];for(int l=0;l<layers.Count;l++)if(l!=mud)alpha[z,x,l]=other>.0001f?alpha[z,x,l]/other*(1-target):0;alpha[z,x,mud]=target;painted++;
        }
        data.SetAlphamaps(x0,z0,alpha);
        var trees=data.treeInstances;data.treeInstances=trees.Where(tree=>{var p=origin+Vector3.Scale(tree.position,data.size);return points.Min(q=>new Vector2(q.x-p.x,q.z-p.z).sqrMagnitude)>2.2f*2.2f;}).ToArray();
        var old=GameObject.Find("Training path");if(old){Undo.RecordObject(old,"Replace flat path with terrain mud");old.SetActive(false);}
        terrain.Flush();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Debug.Log("Arena mud road painted: "+painted+" samples; cleared "+(trees.Length-data.treeInstanceCount)+" obstructing trees.");
    }
}
