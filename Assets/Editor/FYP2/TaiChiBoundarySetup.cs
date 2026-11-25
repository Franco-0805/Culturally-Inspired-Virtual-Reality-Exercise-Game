#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FYP2.Editor
{
    public static class TaiChiBoundarySetup
    {
        const string Root="Assets/FYP2/TaiChi/Art";
        public const string Group="Tai Chi - natural garden boundary";
        [MenuItem("Tools/FYP2/Apply Tai Chi Garden Boundary")]
        public static void Apply()
        {
            var game=UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if (EditorApplication.isPlaying || !game || game.gameObject.scene.path!=TaiChiSceneBuilder.ScenePath)
                throw new InvalidOperationException("Keep TaiChiPractice open outside Play.");
            var old=GameObject.Find(Group); if(old) UnityEngine.Object.DestroyImmediate(old);
            var parent=new GameObject(Group).transform;
            var stone=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Boundary weathered stone.mat");
            if(!stone){stone=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(stone,Root+"/Materials/Boundary weathered stone.mat");}
            stone.color=new Color(.67f,.67f,.59f); stone.SetFloat("_Glossiness",.16f);
            stone.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Rocks/Textures/rock_moss_set_01_diff_1k.png");
            stone.mainTextureScale=Vector2.one*1.4f; EditorUtility.SetDirty(stone);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Boundary/StoneBalustrade.fbx");
            if(!asset)throw new InvalidOperationException("Import StoneBalustrade.fbx first.");
            void Run(Vector3 a,Vector3 b)
            {
                float length=Vector3.Distance(a,b); int n=Mathf.CeilToInt(length/2);
                for(int i=0;i<n;i++)
                {
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(asset); go.name="Weathered stone railing";
                    go.transform.SetParent(parent,false);
                    var bounds=Bounds(go); go.transform.localScale*=1.11f/bounds.size.y;
                    go.transform.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.right,b-a,Vector3.up),Vector3.up)*go.transform.rotation;
                    bounds=Bounds(go); go.transform.position+=Vector3.Lerp(a,b,(i+.5f)/n)-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    var wrapper=new GameObject("Fitted balustrade").transform; wrapper.SetParent(parent,false);wrapper.position=go.transform.position;
                    go.transform.SetParent(wrapper,true);
                    bool horizontal=Mathf.Abs(b.x-a.x)>Mathf.Abs(b.z-a.z);
                    var s=Vector3.one; if(horizontal)s.x=(length/n+.025f)/Bounds(go).size.x; else s.z=(length/n+.025f)/Bounds(go).size.z;wrapper.localScale=s;
                    foreach(var r in go.GetComponentsInChildren<Renderer>()){r.sharedMaterial=stone;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                    foreach(var t in go.GetComponentsInChildren<Transform>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                var collider=new GameObject("Solid railing collision").AddComponent<BoxCollider>();collider.transform.SetParent(parent,false);
                collider.center=(a+b)*.5f+Vector3.up*.57f;
                collider.size=new Vector3(Mathf.Abs(a.x-b.x)+.38f,1.14f,Mathf.Abs(a.z-b.z)+.38f);
            }
            Run(new Vector3(-7.2f,0,-5.8f),new Vector3(7.2f,0,-5.8f));
            Run(new Vector3(-7.2f,0,9.8f),new Vector3(7.2f,0,9.8f));
            Run(new Vector3(-7.2f,0,-5.8f),new Vector3(-7.2f,0,9.8f));
            Run(new Vector3(7.2f,0,-5.8f),new Vector3(7.2f,0,9.8f));
            Landscape(parent);
            var rock=GameObject.Find("Garden moss rock 1");
            var bamboo=GameObject.Find("Potted bamboo 1");
            for(int i=0;i<12;i++)
            {
                float x=i<8?(i%2==0?-8.3f:8.3f):(-5.4f+(i-8)*3.6f);
                float z=i<8?(-4.2f+(i/2)*4.1f):10.8f;
                var source=i%3==0?rock:bamboo;if(!source)continue;
                var clone=UnityEngine.Object.Instantiate(source,parent);clone.name=i%3==0?"Outer moss garden stone":"Boundary bamboo cluster";
                clone.transform.position+=new Vector3(x,0,z)-new Vector3(Bounds(clone).center.x,Bounds(clone).min.y,Bounds(clone).center.z);
            }
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogColor=new Color(.64f,.70f,.68f);RenderSettings.fogDensity=.008f;
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);
            File.WriteAllText("Documentation/FYP2/TaiChi/boundary-setup.txt","Closed weathered stone balustrade: x +/-7.2, z -5.8 to 9.8; continuous 1.14m physical colliders.\n120m sculpted landscape extends underneath the terrace and beyond all visible ground edges.\nExisting Poly Haven rock texture, moss rocks and Ken Xie bamboo reused.\n");
        }
        static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static void Landscape(Transform parent)
        {
            const int n=100;var vertices=new Vector3[(n+1)*(n+1)];var uv=new Vector2[vertices.Length];var triangles=new int[n*n*6];
            for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)
            {
                float px=(x/(float)n-.5f)*120,pz=(z/(float)n-.5f)*120+2;
                float edge=Mathf.Max(Mathf.Abs(px)/10,Mathf.Abs(pz-2)/12);
                float outside=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,3,edge));
                float h=-.19f+outside*(1.8f+Mathf.PerlinNoise(px*.037f+12,pz*.037f+18)*7);
                int i=z*(n+1)+x;vertices[i]=new Vector3(px,h,pz);uv[i]=new Vector2(px,pz)*.12f;
                if(x==n||z==n)continue;int t=(z*n+x)*6;
                triangles[t]=i;triangles[t+1]=i+n+1;triangles[t+2]=i+1;triangles[t+3]=i+1;triangles[t+4]=i+n+1;triangles[t+5]=i+n+2;
            }
            string path=Root+"/Boundary/Garden landscape.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Moss landscape.mat");
            if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,Root+"/Materials/Moss landscape.mat");}
            mat.color=new Color(.78f,.88f,.67f);mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Boundary/forrest_ground_01_diff_1k.png");
            string normalPath=Root+"/Boundary/forrest_ground_01_nor_gl_1k.png";
            var importer=AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if(importer&&importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));mat.SetFloat("_BumpScale",.45f);mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Glossiness",.05f);EditorUtility.SetDirty(mat);
            var go=new GameObject("Continuous moss landscape and low hills",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;go.GetComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
}
#endif
