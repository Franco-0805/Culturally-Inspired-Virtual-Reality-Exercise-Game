using System.Linq;
using UnityEditor;
using UnityEngine;
public static class DecorateChineseCourtyardWalls
{
    [MenuItem("Cultural Roaming/Environment/Decorate Courtyard Walls")]
    public static void Build()
    {
        var wall=GameObject.Find("White Walls - Three Building Courtyard");if(!wall)throw new System.Exception("Create courtyard walls first");
        var old=wall.transform.Find("Stone Relief Decorations");if(old)Undo.DestroyObjectImmediate(old.gameObject);
        var preview=GameObject.Find("Decoration Preview");if(preview)Undo.DestroyObjectImmediate(preview);
        var group=new GameObject("Stone Relief Decorations");group.transform.SetParent(wall.transform,false);Undo.RegisterCreatedObjectUndo(group,"Decorate courtyard walls");
        var terrain=Terrain.activeTerrains.First(t=>t.name=="Editable Mountain Terrain");
        var landscape=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/AncientWall/ChineseCarvedWall.prefab");
        var dragon=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CulturalRoaming/Chinese/BuddhistProps/Carved_Granite_Panel.fbx");
        var dragonMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Chinese/BuddhistProps/Carved Panel Material.mat");
        Mount(landscape,null,group.transform,"Entrance landscape relief - left",new Vector3(494.5f,0,-11.19f),Vector3.back,1.32f,terrain);
        Mount(landscape,null,group.transform,"Entrance landscape relief - right",new Vector3(505.5f,0,-11.19f),Vector3.back,1.32f,terrain);
        Mount(dragon,dragonMaterial,group.transform,"East garden temple relief - 1",new Vector3(531.81f,0,-1),Vector3.left,1.15f,terrain);
        Mount(dragon,dragonMaterial,group.transform,"East garden temple relief - 2",new Vector3(531.81f,0,18),Vector3.left,1.15f,terrain);
        Mount(landscape,null,group.transform,"Rear garden landscape relief - 1",new Vector3(502,0,42.81f),Vector3.back,1.20f,terrain);
        Mount(landscape,null,group.transform,"Rear garden landscape relief - 2",new Vector3(524,0,42.81f),Vector3.back,1.20f,terrain);
        Mount(dragon,dragonMaterial,group.transform,"West garden temple relief - 1",new Vector3(468.19f,0,13),Vector3.right,1.15f,terrain);
        Mount(dragon,dragonMaterial,group.transform,"West garden temple relief - 2",new Vector3(468.19f,0,33),Vector3.right,1.15f,terrain);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(wall.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=group;
    }
    static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static void Mount(GameObject source,Material material,Transform parent,string name,Vector3 surface,Vector3 normal,float height,Terrain terrain)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(source);go.name=name;go.transform.SetParent(parent,true);go.transform.rotation=Quaternion.LookRotation(normal,Vector3.up);
        if(material)foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=material;
        var b=Bounds(go);go.transform.localScale*=height/b.size.y;b=Bounds(go);
        float thickness=Vector3.Dot(new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z)),b.size);
        surface.y=terrain.SampleHeight(surface)+terrain.transform.position.y+1.60f;
        go.transform.position+=surface+normal*(thickness*.5f+.012f)-b.center;
        foreach(var collider in go.GetComponentsInChildren<Collider>())collider.enabled=false;
        foreach(var r in go.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
    }
}
