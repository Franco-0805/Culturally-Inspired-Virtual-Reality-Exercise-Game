using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class RefinishChineseStudyWalls
{
    const string Folder="Assets/CulturalRoaming/Chinese/StudyInterior/";
    static GameObject root;static List<Vector3> vertices;static List<int> triangles;
    [MenuItem("Cultural Roaming/Environment/Refinish Study Interior Walls")]
    public static void Build()
    {
        var old=GameObject.Find("Study Interior - Warm Plaster and Timber");if(old)Undo.DestroyObjectImmediate(old);root=new GameObject("Study Interior - Warm Plaster and Timber");root.transform.SetParent(GameObject.Find("Chinese track").transform,false);Undo.RegisterCreatedObjectUndo(root,"Refinish study interior");vertices=new List<Vector3>();triangles=new List<int>();
        const float low=2f,high=4.45f;
        // Four inner wall linings. Keep the eastern entrance open and stand behind the exhibits.
        Panel(new Vector3(475.08f,0,-3.02f),new Vector3(475.08f,0,11.98f),low,high);
        Panel(new Vector3(475.08f,0,11.98f),new Vector3(483.04f,0,11.98f),low,high);
        Panel(new Vector3(475.08f,0,-3.02f),new Vector3(483.04f,0,-3.02f),low,high);
        Panel(new Vector3(483.04f,0,-3.02f),new Vector3(483.04f,0,2.95f),low,high);
        Panel(new Vector3(483.04f,0,5.9f),new Vector3(483.04f,0,11.98f),low,high);
        Panel(new Vector3(483.04f,0,2.95f),new Vector3(483.04f,0,5.9f),3.95f,high);
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Study Wall Lining.asset");if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Folder+"Study Wall Lining.asset");}mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Warm Matte Lime Plaster.mat");if(!mat){mat=new Material(Shader.Find("Cultural Roaming/Study Matte Plaster"));AssetDatabase.CreateAsset(mat,Folder+"Warm Matte Lime Plaster.mat");}mat.SetColor("_Color",new Color(.69f,.66f,.58f));EditorUtility.SetDirty(mat);
        var walls=new GameObject("Warm plaster wall lining",typeof(MeshFilter),typeof(MeshRenderer));walls.transform.SetParent(root.transform,false);walls.GetComponent<MeshFilter>().sharedMesh=mesh;walls.GetComponent<MeshRenderer>().sharedMaterial=mat;
        var timber=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Study Timber Trim.mat");if(!timber){timber=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(timber,Folder+"Study Timber Trim.mat");}timber.color=new Color(.18f,.105f,.06f);timber.SetFloat("_Glossiness",.12f);EditorUtility.SetDirty(timber);
        Trim(new Vector3(475.10f,0,-3),new Vector3(475.10f,0,11.96f),timber);
        Trim(new Vector3(475.10f,0,11.96f),new Vector3(483,0,11.96f),timber);
        Trim(new Vector3(475.10f,0,-3),new Vector3(483,0,-3),timber);
        Trim(new Vector3(483,0,-3),new Vector3(483,0,2.95f),timber);
        Trim(new Vector3(483,0,5.9f),new Vector3(483,0,11.96f),timber);
        foreach(float z in new[]{-2.98f,7.02f,10.8f,11.95f})Box(new Vector3(482.995f,3.225f,z),new Vector3(.045f,2.45f,.045f),timber);
        foreach(float z in new[]{-2.98f,1.7f,8.2f,11.95f})Box(new Vector3(475.115f,3.225f,z),new Vector3(.045f,2.45f,.045f),timber);
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=root;
    }
    static void Panel(Vector3 a,Vector3 b,float bottom,float top){int i=vertices.Count;vertices.AddRange(new[]{a+Vector3.up*bottom,b+Vector3.up*bottom,b+Vector3.up*top,a+Vector3.up*top});triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
    static void Trim(Vector3 a,Vector3 b,Material material){var size=b-a;size=new Vector3(Mathf.Abs(size.x)+.045f,.055f,Mathf.Abs(size.z)+.045f);foreach(float y in new[]{2.02f,4.44f})Box((a+b)*.5f+Vector3.up*y,size,material);}
    static void Box(Vector3 p,Vector3 scale,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Slim dark timber trim";g.transform.SetParent(root.transform,false);g.transform.position=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(g.GetComponent<Collider>());}
}
