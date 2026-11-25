using System.Linq;
using UnityEditor;
using UnityEngine;
public static class PlaceGardenChessAndReliefs
{
    const string Folder="Assets/CulturalRoaming/Chinese/PlumGarden/";
    [MenuItem("Cultural Roaming/Environment/Place Garden Chess and New Reliefs")]
    public static void Build()
    {
        var garden=GameObject.Find("Plum Blossom Seating Corner");var table=garden.transform.Find("Stone Table Under Plum Tree");var old=garden.transform.Find("Chinese Chess on Stone Table");if(old)Undo.DestroyObjectImmediate(old.gameObject);
        var chess=Spawn("Assets/CulturalRoaming/Chinese/chinese-chess/source/chess_model.fbx",garden.transform,"Chinese Chess on Stone Table");var mat=Mat("Chinese Chess",new Color(1,1,1),"Assets/CulturalRoaming/Chinese/chinese-chess/textures/chinese_chess_basecolor.png");foreach(var r in chess.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;
        var b=Bounds(chess);chess.transform.localScale*=.70f/Mathf.Max(b.size.x,b.size.z);b=Bounds(chess);var top=Bounds(table.gameObject);chess.transform.position+=new Vector3(top.center.x-b.center.x,top.max.y+.008f-b.min.y,top.center.z-b.center.z);
        var wall=GameObject.Find("White Walls - Three Building Courtyard");var previous=wall.transform.Find("New Imported Wall Reliefs");if(previous)Undo.DestroyObjectImmediate(previous.gameObject);var group=new GameObject("New Imported Wall Reliefs");group.transform.SetParent(wall.transform,false);
        var stone=Mat("New Stone Engraving",Color.white,"Assets/CulturalRoaming/Chinese/chinese-stone-engraving-opt/textures/engraving2_final_mosaic.jpg");
        Mount("Assets/CulturalRoaming/Chinese/chinese-stone-engraving-opt/source/Chinese Stone Engraving.fbx",stone,group.transform,"East exterior carved stone",new Vector3(532.20f,0,17),Vector3.right,1.25f);
        Mount("Assets/CulturalRoaming/Chinese/chinese-stone-engraving-opt/source/Chinese Stone Engraving.fbx",stone,group.transform,"West exterior carved stone",new Vector3(467.8f,0,13),Vector3.left,1.25f);
        var wood=Mat("Wooden Dragon Carving",new Color(.38f,.22f,.12f),null);
        Mount("Assets/CulturalRoaming/Chinese/DragonWallRelief/WoodenDragonRelief.fbx",wood,group.transform,"Wooden dragon exterior relief",new Vector3(532.20f,0,-1),Vector3.right,1.25f);
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(garden.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }
    static GameObject Spawn(string path,Transform parent,string name){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));g.name=name;g.transform.SetParent(parent,true);foreach(var light in g.GetComponentsInChildren<Light>(true))light.enabled=false;foreach(var camera in g.GetComponentsInChildren<Camera>(true))camera.enabled=false;return g;}
    static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static Material Mat(string name,Color color,string texture){var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+name+".mat");if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,Folder+name+".mat");}m.color=color;m.SetFloat("_Glossiness",.15f);if(texture!=null)m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);EditorUtility.SetDirty(m);return m;}
    static void Mount(string path,Material mat,Transform parent,string name,Vector3 surface,Vector3 normal,float height){var g=Spawn(path,parent,name);g.transform.rotation=Quaternion.LookRotation(name.Contains("Wooden dragon")?-normal:normal,Vector3.up);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");surface.y=terrain.SampleHeight(surface)+terrain.transform.position.y+1.6f;float depth=Vector3.Dot(b.size,new Vector3(Mathf.Abs(normal.x),0,Mathf.Abs(normal.z)));g.transform.position+=surface+normal*(depth/2+.015f)-b.center;foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;}
}
