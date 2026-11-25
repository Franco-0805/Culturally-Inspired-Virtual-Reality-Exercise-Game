using System.Linq;
using UnityEditor;
using UnityEngine;
public static class PlantChineseBambooGroves
{
    const string Folder="Assets/CulturalRoaming/Chinese/BambooGarden/";
    [MenuItem("Cultural Roaming/Environment/Plant Small Bamboo Groves")]
    public static void Build()
    {
        var old=GameObject.Find("Chinese Bamboo Groves");if(old)Undo.DestroyObjectImmediate(old);var root=new GameObject("Chinese Bamboo Groves");root.transform.SetParent(GameObject.Find("Chinese track").transform,false);Undo.RegisterCreatedObjectUndo(root,"Plant Chinese bamboo");
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Bamboo.fbx");var materials=new System.Collections.Generic.Dictionary<string,Material>();foreach(var original in model.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct()){
            var name=original.name;var path=Folder+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Cultural Roaming/Bamboo Foliage"));AssetDatabase.CreateAsset(m,path);}m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+"_BaseColor.png");var normalPath=Folder+name+"_Normal.png";var importer=(TextureImporter)AssetImporter.GetAtPath(normalPath);if(importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));EditorUtility.SetDirty(m);materials[name]=m;
        }
        var points=new[]{new Vector3(475.2f,0,-8.9f),new Vector3(476.4f,0,-8.6f),new Vector3(477.4f,0,-9),new Vector3(523,0,32),new Vector3(524.4f,0,33.2f),new Vector3(525.5f,0,32.4f)};var heights=new[]{3.0f,3.35f,2.85f,3.6f,3.9f,3.25f};var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");
        for(int i=0;i<points.Length;i++){var g=(GameObject)PrefabUtility.InstantiatePrefab(model);g.name="Bamboo Clump "+(i+1);g.transform.SetParent(root.transform,true);g.transform.rotation=Quaternion.Euler(0,i*67,0);var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);g.transform.localScale*=heights[i]/b.size.y;b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);var p=points[i];p.y=terrain.SampleHeight(p)+terrain.transform.position.y;g.transform.position+=new Vector3(p.x-b.center.x,p.y-b.min.y,p.z-b.center.z);foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(m=>materials[m.name]).ToArray();foreach(var l in g.GetComponentsInChildren<Light>(true))l.enabled=false;foreach(var c in g.GetComponentsInChildren<Camera>(true))c.enabled=false;}
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=root;
    }
}
