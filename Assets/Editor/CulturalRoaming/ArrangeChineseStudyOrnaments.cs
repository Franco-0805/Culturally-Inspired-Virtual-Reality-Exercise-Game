using System.Linq;
using UnityEditor;
using UnityEngine;
public static class ArrangeChineseStudyOrnaments
{
    const string Base="Assets/CulturalRoaming/Chinese/";
    const string Folder=Base+"StudyOrnaments/";
    [MenuItem("Cultural Roaming/Environment/Arrange Study Shelf Ornaments")]
    public static void Build()
    {
        var shelf=GameObject.Find("Chinese Study - Bookshelf");
        var old=shelf.transform.Find("Shelf Ornaments");if(old)Undo.DestroyObjectImmediate(old.gameObject);
        var root=new GameObject("Shelf Ornaments");root.transform.SetParent(shelf.transform,true);Undo.RegisterCreatedObjectUndo(root,"Arrange study ornaments");
        var bowl=Material("Ceramic Bowl",Base+"bol-bowl/source/unpacked/tex_u1_v1_diffuse.jpg",.16f);
        var vase=Material("Song Style Vase",Base+"song-noir-chinese-shaped-vase/textures/Vase_Diff.png",.3f);
        var tree=Material("Penjing",Folder+"ChinesePenjing/Texture_0.jpg",.06f);
        var horse=Material("Terracotta Horse",Folder+"TerracottaHorse/Texture_0.jpg",.08f);
        Spawn(root,"Ceramic Bowl",Base+"bol-bowl/source/unpacked/model.fbx",bowl,.135f,new Vector3(482.64f,2.385f,8.83f),15);
        Spawn(root,"Song Style Vase",Base+"song-noir-chinese-shaped-vase/source/Vase.fbx",vase,.42f,new Vector3(482.65f,2.719f,7.55f),-20);
        Spawn(root,"Chinese Penjing",Folder+"ChinesePenjing/ChinesePenjing.fbx",tree,.49f,new Vector3(482.64f,2.692f,9.5f),-85);
        Spawn(root,"Terracotta Horse Sculpture",Folder+"TerracottaHorse/TerracottaHorse.fbx",horse,.44f,new Vector3(482.64f,1.81f,7.6f),90);
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=root;
    }
    static Material Material(string name,string texture,float gloss)
    {
        var path=Folder+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);mat.color=Color.white;mat.SetFloat("_Glossiness",gloss);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);return mat;
    }
    static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static void Spawn(GameObject root,string name,string path,Material material,float height,Vector3 baseCenter,float yaw)
    {
        var holder=new GameObject(name);holder.transform.SetParent(root.transform,true);
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));g.transform.SetParent(holder.transform,false);
        foreach(var l in g.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var c in g.GetComponentsInChildren<Camera>(true))c.enabled=false;
        holder.transform.rotation=Quaternion.Euler(0,yaw,0);var b=Bounds(g);holder.transform.localScale*=height/b.size.y;b=Bounds(g);
        holder.transform.position+=new Vector3(baseCenter.x-b.center.x,baseCenter.y-b.min.y,baseCenter.z-b.center.z);
        foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>material).ToArray();
    }
}
