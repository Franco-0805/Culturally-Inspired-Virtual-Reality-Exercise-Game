using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CreateAdditionalStudyBooks
{
    const string Folder="Assets/CulturalRoaming/Chinese/StudyBookshelf/Books/";
    static float W,H,D; static string currentId;static Vector2 imageSize;
    [MenuItem("Cultural Roaming/Environment/Create Additional Study Books")]
    public static void Build()
    {
        BuildBook("LeeKuanYew", "Book - Lee Kuan Yew", new Vector2(606,742),
            new[]{new Vector2(66,735),new Vector2(532,735),new Vector2(532,11),new Vector2(66,11)},null,
            new Color(.12f,.21f,.27f), .30f,.47f,.044f,new Vector3(482.61f,0,9.49f),2.119f,-83,3);
        BuildBook("TanChengLock", "Book - Tan Cheng Lock", new Vector2(938,1368),
            new[]{new Vector2(147,1307),new Vector2(745,1145),new Vector2(833,115),new Vector2(153,70)},
            new[]{new Vector2(85,1280),new Vector2(147,1307),new Vector2(153,70),new Vector2(92,65)},
            new Color(.58f,.045f,.12f), .265f,.46f,.038f,new Vector3(482.61f,0,8.82f),1.810f,-97,-3);
    }
    static void BuildBook(string id,string name,Vector2 sourceSize,Vector2[] front,Vector2[] spine,Color cloth,float width,float height,float depth,Vector3 position,float bottom,float yaw,float lean)
    {
        currentId=id;imageSize=sourceSize;W=width;H=height;D=depth;
        var old=GameObject.Find(name);if(old)Undo.DestroyObjectImmediate(old);
        var root=new GameObject(name);Undo.RegisterCreatedObjectUndo(root,"Add study book");
        var texturePath=Folder+id+"_CoverSource.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.anisoLevel=8;importer.filterMode=FilterMode.Trilinear;importer.SaveAndReimport();
        var paper=Mat("Book Paper",new Color(.84f,.81f,.72f));var board=Mat("Book Grey Cloth",cloth);var edge=Mat("Book Page Edges",new Color(.63f,.60f,.54f));
        var art=Mat("Book Cover Artwork",Color.white);art.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);art.shader=Shader.Find("Unlit/Texture");EditorUtility.SetDirty(art);
        Cube(root.transform,"Paper block",Vector3.zero,new Vector3(W-.012f,H-.012f,D-.005f),paper);
        Cube(root.transform,"Front cover board",new Vector3(0,0,D/2-.001f),new Vector3(W,H,.002f),board);
        Cube(root.transform,"Back cover",new Vector3(0,0,-D/2+.001f),new Vector3(W,H,.002f),board);
        Cube(root.transform,"Cloth spine",new Vector3(-W/2+.001f,0,0),new Vector3(.003f,H,D),board);
        // Map the photographed quadrilateral onto a flat cover: subdivided projective UVs
        // remove the photograph's perspective without repainting the supplied image.
        Surface(root.transform,"Front cover image",false,art,front);
        if(spine!=null)Surface(root.transform,"Printed spine",true,art,spine);
        for(int i=0;i<20;i++)Cube(root.transform,"Paper edge line",new Vector3(W/2-.0055f,-H/2+.012f+i*(H-.024f)/19,0),new Vector3(.0006f,.00035f,D-.007f),edge);
        var collider=root.AddComponent<BoxCollider>();collider.size=new Vector3(W,H,D);root.transform.position=Vector3.zero;
        var prefabPath=Folder+id+"Book.prefab";PrefabUtility.SaveAsPrefabAssetAndConnect(root,prefabPath,InteractionMode.AutomatedAction);
        root.transform.SetParent(GameObject.Find("Chinese Study - Bookshelf").transform,true);root.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)*Quaternion.AngleAxis(lean,Vector3.forward));var renderers=root.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);root.transform.position+=new Vector3(position.x-bounds.center.x,bottom-bounds.min.y,position.z-bounds.center.z);
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=root;
    }
    static Material Mat(string name,Color colour){var path=Folder+currentId+"_"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=colour;mat.SetFloat("_Glossiness",.1f);EditorUtility.SetDirty(mat);return mat;}
    static void Cube(Transform parent,string name,Vector3 p,Vector3 scale,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(g.GetComponent<Collider>());}
    static Vector2 Map(float x,float y,Vector2[] c){var a=c[0];var b=c[1];var d=c[3];var e=c[2];float dx1=b.x-e.x,dx2=d.x-e.x,dx3=a.x-b.x+e.x-d.x;float dy1=b.y-e.y,dy2=d.y-e.y,dy3=a.y-b.y+e.y-d.y;float det=dx1*dy2-dx2*dy1;float g=(dx3*dy2-dx2*dy3)/det;float h=(dx1*dy3-dx3*dy1)/det;float denom=g*x+h*y+1;float px=((b.x-a.x+g*b.x)*x+(d.x-a.x+h*d.x)*y+a.x)/denom;float py=((b.y-a.y+g*b.y)*x+(d.y-a.y+h*d.y)*y+a.y)/denom;return new Vector2(px/imageSize.x,1-py/imageSize.y);}
    static void Surface(Transform parent,string name,bool spine,Material mat,Vector2[] corners){const int N=12;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();for(int y=0;y<=N;y++)for(int x=0;x<=N;x++){float u=x/(float)N,v=y/(float)N;vertices.Add(spine?new Vector3(-W/2-.0003f,(v-.5f)*H,(u-.5f)*D):new Vector3((u-.5f)*W,(v-.5f)*H,D/2+.0003f));uv.Add(Map(1-u,v,corners));}for(int y=0;y<N;y++)for(int x=0;x<N;x++){int i=y*(N+1)+x;triangles.AddRange(new[]{i,i+1,i+N+2,i,i+N+2,i+N+1});}var path=Folder+currentId+"_"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;}
}
