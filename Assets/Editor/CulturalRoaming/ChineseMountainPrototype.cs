using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Standalone, editable layout study. It deliberately does not alter the Malay scene.
public static class ChineseMountainPrototype
{
    const string Folder = "Assets/CulturalRoaming/Chinese";
    const string ScenePath = Folder + "/Chinese Mountain Prototype.unity";
    static Material stone, wood, plaster, roof, earth;
    static Transform root;

    [MenuItem("Tools/Cultural Roaming/Build Chinese Mountain Prototype")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Exit Play mode before building.");
        if (GameObject.Find("Chinese Mountain - Layout Prototype")) throw new Exception("Chinese prototype already exists in the current scene.");
        Directory.CreateDirectory(Folder);
        var current = SceneManager.GetActiveScene();
        if (current.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = SceneManager.GetActiveScene();
        root = new GameObject("Chinese Mountain - Layout Prototype").transform;
        stone = Mat("Stone", new Color(.54f,.53f,.48f));
        wood = Mat("Dark timber", new Color(.25f,.12f,.075f));
        plaster = Mat("Warm plaster", new Color(.78f,.74f,.63f));
        roof = Mat("Grey tile", new Color(.23f,.25f,.25f));
        earth = Mat("Courtyard earth", new Color(.58f,.55f,.46f));
        MakeTerrain();
        Box("Courtyard", new Vector3(0,.12f,4), new Vector3(25,.24f,25), stone);
        Box("Main approach", new Vector3(0,.08f,-17), new Vector3(4,.16f,22), stone);
        Box("Refectory path", new Vector3(-18,.08f,4), new Vector3(12,.16f,3), stone);
        Box("Training path", new Vector3(18,.08f,4), new Vector3(12,.16f,3), stone);
        Gate(new Vector3(0,0,-27));
        Building("Study", new Vector3(-12,0,-14), 9, 8);
        Building("Vegetarian Refectory", new Vector3(-24,0,5), 11, 10);
        Building("Grand Meditation Hall", new Vector3(0,0,24), 17, 12);
        Building("Bronze Training Hall", new Vector3(24,0,5), 13, 12);
        Box("Meditation platform", new Vector3(0,.18f,24), new Vector3(12,.36f,8), earth);
        Box("Refectory counter", new Vector3(-24,.55f,8), new Vector3(7,1.1f,1), wood);
        Box("Study desk", new Vector3(-12,.4f,-12), new Vector3(2,.8f,1), wood);
        Box("Study armchair placeholder", new Vector3(-9,.35f,-15), new Vector3(.8f,.7f,.8f), wood);
        Box("Training floor", new Vector3(24,.13f,5), new Vector3(10,.26f,9), earth);
        var spawn = new GameObject("Player Arrival - facing courtyard").transform;
        spawn.SetParent(root); spawn.position = new Vector3(0,.2f,-23);
        root.position = new Vector3(500, 0, 0);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Chinese mountain prototype added to " + scene.path);
    }
    static Material Mat(string name, Color c)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m,path); }
        m.color=c; m.SetFloat("_Glossiness",.08f); EditorUtility.SetDirty(m); return m;
    }
    static void MakeTerrain()
    {
        var data=new TerrainData { heightmapResolution=257, size=new Vector3(160,35,160) };
        var grass=AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/TerrainSampleAssets/TerrainLayers/Grass_A_TerrainLayer.terrainlayer");
        if(grass) data.terrainLayers=new[]{grass};
        var heights=new float[257,257];
        for(int z=0;z<257;z++) for(int x=0;x<257;x++) {
            float wx=x/256f*160-80, wz=z/256f*160-80;
            float distance=Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(34,75,distance));
            float hills=4+12*Mathf.PerlinNoise((wx+120)*.035f,(wz+120)*.035f);
            heights[z,x]=edge*hills/35f;
        }
        data.SetHeights(0,0,heights);
        AssetDatabase.CreateAsset(data,Folder+"/Chinese Mountain Terrain.asset");
        var terrain=Terrain.CreateTerrainGameObject(data); terrain.name="Editable Mountain Terrain";
        terrain.transform.SetParent(root); terrain.transform.position=new Vector3(-80,0,-80);
    }
    static GameObject Box(string name,Vector3 p,Vector3 s,Material m,Transform parent=null)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name;
        g.transform.SetParent(parent ? parent : root); g.transform.position=p; g.transform.localScale=s;
        g.GetComponent<Renderer>().sharedMaterial=m; return g;
    }
    static void Building(string name,Vector3 p,float w,float d)
    {
        var group=new GameObject(name).transform; group.SetParent(root); group.position=p;
        Box("Stone foundation",p+new Vector3(0,.15f,0),new Vector3(w,.3f,d),stone,group);
        foreach(float x in new[]{-w/2+.35f,w/2-.35f}) foreach(float z in new[]{-d/2+.35f,d/2-.35f})
            Box("Timber column",p+new Vector3(x,1.9f,z),new Vector3(.32f,3.5f,.32f),wood,group);
        Box("Back wall",p+new Vector3(0,1.9f,d/2-.2f),new Vector3(w,3.5f,.2f),plaster,group);
        foreach(int side in new[]{-1,1}) {
            Box("Side wall",p+new Vector3(side*(w/2-.12f),1.9f,0),new Vector3(.2f,3.5f,d),plaster,group);
            float angle=22, half=w*.5f+.65f;
            var panel=Box("Roof slope",p+new Vector3(side*half*.5f,4.05f+Mathf.Tan(angle*Mathf.Deg2Rad)*half*.5f,0),new Vector3(half/Mathf.Cos(angle*Mathf.Deg2Rad),.18f,d+1.5f),roof,group);
            panel.transform.rotation=Quaternion.Euler(0,0,-side*angle);
        }
    }
    static void Gate(Vector3 p)
    {
        var g=new GameObject("Mountain Gate").transform;g.SetParent(root);g.position=p;
        foreach(int side in new[]{-1,1}) Box("Gate post",p+new Vector3(side*2.5f,1.8f,0),new Vector3(.35f,3.6f,.35f),wood,g);
        Box("Gate beam",p+new Vector3(0,3.4f,0),new Vector3(5.5f,.35f,.5f),wood,g);
        Box("Gate roof",p+new Vector3(0,3.75f,0),new Vector3(6.3f,.25f,1.3f),roof,g);
    }
}
