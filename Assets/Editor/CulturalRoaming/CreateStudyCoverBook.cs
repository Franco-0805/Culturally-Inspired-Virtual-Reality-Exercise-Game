using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CreateStudyCoverBook
{
    const string Folder="Assets/CulturalRoaming/Chinese/StudyBookshelf/Books/";
    const float W=.21f,H=.315f,D=.036f;
    [MenuItem("Cultural Roaming/Environment/Create Framed Cover Book")]
    public static void Build()
    {
        var old=GameObject.Find("Book - Deng Xiaoping Era");if(old)Undo.DestroyObjectImmediate(old);
        var root=new GameObject("Book - Deng Xiaoping Era");Undo.RegisterCreatedObjectUndo(root,"Create book on study shelf");
        var paper=Mat("Book Paper",new Color(.84f,.81f,.72f));var board=Mat("Book Grey Cloth",new Color(.23f,.25f,.24f));var edge=Mat("Book Page Edges",new Color(.63f,.60f,.54f));
        var art=Mat("Book Cover Artwork",Color.white);art.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"DengXiaopingEra_CoverSource.png");art.shader=Shader.Find("Unlit/Texture");EditorUtility.SetDirty(art);
        Cube(root.transform,"Paper block",Vector3.zero,new Vector3(W-.012f,H-.012f,D-.005f),paper);
        Cube(root.transform,"Front cover board",new Vector3(0,0,D/2-.001f),new Vector3(W,H,.002f),board);
        Cube(root.transform,"Back cover",new Vector3(0,0,-D/2+.001f),new Vector3(W,H,.002f),board);
        Cube(root.transform,"Cloth spine",new Vector3(-W/2+.001f,0,0),new Vector3(.003f,H,D),board);
        // Map the photographed quadrilateral onto a flat cover: subdivided projective UVs
        // remove the photograph's perspective without repainting the supplied image.
        Surface(root.transform,"Front cover image",false,art,new[]{new Vector2(124,637),new Vector2(490,600),new Vector2(490,44),new Vector2(124,18)});
        Surface(root.transform,"Printed spine",true,art,new[]{new Vector2(56,620),new Vector2(124,637),new Vector2(124,18),new Vector2(56,29)});
        for(int i=0;i<20;i++)Cube(root.transform,"Paper edge line",new Vector3(W/2-.0055f,-H/2+.012f+i*(H-.024f)/19,0),new Vector3(.0006f,.00035f,D-.007f),edge);
        var collider=root.AddComponent<BoxCollider>();collider.size=new Vector3(W,H,D);root.transform.position=Vector3.zero;
        var prefabPath=Folder+"DengXiaopingEraBook.prefab";PrefabUtility.SaveAsPrefabAssetAndConnect(root,prefabPath,InteractionMode.AutomatedAction);
        root.transform.SetParent(GameObject.Find("Chinese Study - Bookshelf").transform,true);root.transform.localScale*=1.5f;root.transform.SetPositionAndRotation(new Vector3(482.48f,3f,8.32f),Quaternion.Euler(0,-100,0)*Quaternion.AngleAxis(-6,Vector3.forward));var renderers=root.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);root.transform.position+=Vector3.up*(2.719f-bounds.min.y);
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=root;
    }
    static Material Mat(string name,Color colour){var path=Folder+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=colour;mat.SetFloat("_Glossiness",.1f);EditorUtility.SetDirty(mat);return mat;}
    static void Cube(Transform parent,string name,Vector3 p,Vector3 scale,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(g.GetComponent<Collider>());}
    static Vector2 Map(float x,float y,Vector2[] c){var a=c[0];var b=c[1];var d=c[3];var e=c[2];float dx1=b.x-e.x,dx2=d.x-e.x,dx3=a.x-b.x+e.x-d.x;float dy1=b.y-e.y,dy2=d.y-e.y,dy3=a.y-b.y+e.y-d.y;float det=dx1*dy2-dx2*dy1;float g=(dx3*dy2-dx2*dy3)/det;float h=(dx1*dy3-dx3*dy1)/det;float denom=g*x+h*y+1;float px=((b.x-a.x+g*b.x)*x+(d.x-a.x+h*d.x)*y+a.x)/denom;float py=((b.y-a.y+g*b.y)*x+(d.y-a.y+h*d.y)*y+a.y)/denom;return new Vector2(px/570f,1-py/644f);}
    static void Surface(Transform parent,string name,bool spine,Material mat,Vector2[] corners){const int N=12;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();for(int y=0;y<=N;y++)for(int x=0;x<=N;x++){float u=x/(float)N,v=y/(float)N;vertices.Add(spine?new Vector3(-W/2-.0003f,(v-.5f)*H,(u-.5f)*D):new Vector3((u-.5f)*W,(v-.5f)*H,D/2+.0003f));uv.Add(Map(1-u,v,corners));}for(int y=0;y<N;y++)for(int x=0;x<N;x++){int i=y*(N+1)+x;triangles.AddRange(new[]{i,i+1,i+N+2,i,i+N+2,i+N+1});}var path=Folder+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;}
}
