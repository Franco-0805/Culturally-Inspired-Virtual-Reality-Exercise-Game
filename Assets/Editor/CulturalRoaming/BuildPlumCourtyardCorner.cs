using System.Linq;
using UnityEditor;
using UnityEngine;
public static class BuildPlumCourtyardCorner
{
    const string Folder="Assets/CulturalRoaming/Chinese/PlumGarden/";
    [MenuItem("Cultural Roaming/Environment/Install Windows and Plum Seating")]
    public static void Build()
    {
        var parent=GameObject.Find("Chinese track").transform;
        var old=GameObject.Find("Plum Blossom Seating Corner");if(old)Undo.DestroyObjectImmediate(old);
        var garden=new GameObject("Plum Blossom Seating Corner");garden.transform.SetParent(parent,false);Undo.RegisterCreatedObjectUndo(garden,"Place plum tree and stone seating");
        var tree=Instantiate("Assets/CulturalRoaming/Chinese/PlumGarden/PrunusMume.fbx",garden.transform,"Prunus Mume - Plum Blossom");Fit(tree,4.5f,new Vector3(509.5f,.24f,-3.5f));
        var table=Instantiate("Assets/CulturalRoaming/Chinese/stonetable/source/rocktable.fbx",garden.transform,"Stone Table Under Plum Tree");var mat=Material("Garden Table Stone",Color.white);mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/stonetable/textures/table_stone_table_BaseColor.png");mat.SetFloat("_Glossiness",.12f);foreach(var r in table.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;Fit(table,.76f,new Vector3(508.2f,.24f,-5.7f));foreach(var f in table.GetComponentsInChildren<MeshFilter>()){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}
        for(int i=0;i<4;i++){float a=(45+90*i)*Mathf.Deg2Rad;var p=new Vector3(508.2f+Mathf.Cos(a)*1.2f,.24f,-5.7f+Mathf.Sin(a)*1.2f);var stool=new GameObject("Round Stone Stool "+(i+1));stool.transform.SetParent(garden.transform,false);Cylinder(stool.transform,"Foot",p+Vector3.up*.05f,.38f,.10f,mat);Cylinder(stool.transform,"Drum pedestal",p+Vector3.up*.23f,.34f,.34f,mat);Cylinder(stool.transform,"Rounded seat",p+Vector3.up*.45f,.49f,.10f,mat);}
        // Tree trunk collision only: leaves and flowers must not block the player.
        var trunk=new GameObject("Plum trunk collision",typeof(CapsuleCollider));trunk.transform.SetParent(garden.transform,false);trunk.transform.position=new Vector3(509.5f,1.14f,-3.5f);var capsule=trunk.GetComponent<CapsuleCollider>();capsule.radius=.16f;capsule.height=1.8f;
        InstallWindows();AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(garden.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=garden;
    }
    static void InstallWindows(){var wall=GameObject.Find("White Walls - Three Building Courtyard");var old=wall.transform.Find("Imported Garden Windows");if(old)Undo.DestroyObjectImmediate(old.gameObject);var lattice=wall.transform.Find("Grey Window Lattice");if(lattice)lattice.gameObject.SetActive(false);var group=new GameObject("Imported Garden Windows");group.transform.SetParent(wall.transform,false);var material=Material("Garden Window Wood",Color.white);material.shader=Shader.Find("Cultural Roaming/Garden Window");material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/window/textures/window_tex.png");material.SetTexture("_Mask",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/window/textures/window_trans2.png"));var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");
        var points=new[]{new Vector3(532,0,8),new Vector3(532,0,27),new Vector3(512,0,43),new Vector3(488,0,43),new Vector3(468,0,23),new Vector3(468,0,5)};
        for(int i=0;i<points.Length;i++){var g=Instantiate("Assets/CulturalRoaming/Chinese/window/source/Window_FBX.fbx",group.transform,"Imported Lattice Window "+(i+1));var normal=i<2?Vector3.left:i<4?Vector3.back:Vector3.right;g.transform.rotation=Quaternion.LookRotation(normal,Vector3.up);var b=Bounds(g);g.transform.localScale*=1.4f/b.size.y;b=Bounds(g);var p=points[i];p.y=terrain.SampleHeight(p)+terrain.transform.position.y+1.70f;g.transform.position+=p-b.center;foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterial=material;}
    }
    static GameObject Instantiate(string path,Transform parent,string name){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));g.name=name;g.transform.SetParent(parent,true);foreach(var light in g.GetComponentsInChildren<Light>(true))light.enabled=false;foreach(var camera in g.GetComponentsInChildren<Camera>(true))camera.enabled=false;return g;}
    static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static void Fit(GameObject g,float height,Vector3 ground){var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(ground.x-b.center.x,ground.y-b.min.y,ground.z-b.center.z);}
    static Material Material(string name,Color color){var path=Folder+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;EditorUtility.SetDirty(m);return m;}
    static void Cylinder(Transform parent,string name,Vector3 p,float diameter,float height,Material mat){var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,true);go.transform.position=p;go.transform.localScale=new Vector3(diameter,height*.5f,diameter);go.GetComponent<Renderer>().sharedMaterial=mat;}
}
