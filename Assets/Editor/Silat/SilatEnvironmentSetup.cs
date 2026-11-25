using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Silat;
using Object=UnityEngine.Object;
public static class SilatEnvironmentSetup
{
    const string Dir="Library/SilatEnvironment";
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=()=>{if(File.Exists(Dir+"/inspect.request")){File.Delete(Dir+"/inspect.request");Inspect();}if(File.Exists(Dir+"/roof.request")){File.Delete(Dir+"/roof.request");Roof();}if(File.Exists(Dir+"/finish.request")){File.Delete(Dir+"/finish.request");Finish();}if(File.Exists(Dir+"/build.request")){File.Delete(Dir+"/build.request");try{Build();}catch(Exception e){File.WriteAllText(Dir+"/status.txt",e.ToString());Debug.LogException(e);}}};}
    static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).ToArray();var b=rs.Length>0?rs[0].bounds:new Bounds(go.transform.position,Vector3.zero);foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
    static void Inspect(){var s=new StringBuilder();foreach(var g in EditorSceneManager.GetActiveScene().GetRootGameObjects())s.AppendLine(g.name+" pos="+g.transform.position+" bounds="+BoundsOf(g));var st=Object.FindObjectOfType<SilatActivation>();if(st){s.AppendLine("HEAD "+st.head.position+" forward="+st.head.forward);s.AppendLine("COACH "+st.coach.transform.position+" bounds="+BoundsOf(st.coach.gameObject));}File.WriteAllText(Dir+"/inspection.txt",s.ToString());}

    const string AssetsDir="Assets/Silat/Environment";
    static Transform root;
    static Material Mat(string name,Color color){string path=AssetsDir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Glossiness",.12f);return m;}
    static GameObject Part(string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat,Transform parent=null){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent?parent:root);g.transform.position=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());g.isStatic=true;return g;}
    [MenuItem("Tools/Silat/Add Minimal House Decoration")]
    public static void Build(){
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open Silat scene in Edit mode first.");
        if(GameObject.Find("Silat House Decoration"))throw new InvalidOperationException("Decoration already exists. Adjust its grouped objects directly.");
        Directory.CreateDirectory(AssetsDir);Directory.CreateDirectory(Dir);
        EditorSceneManager.SaveScene(scene,Dir+"/BeforeDecoration-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);
        root=new GameObject("Silat House Decoration").transform;Undo.RegisterCreatedObjectUndo(root.gameObject,"Decorate Silat house");
        var wood=Mat("Dark Teak",new Color(.22f,.115f,.055f));var clay=Mat("Terracotta",new Color(.47f,.235f,.13f));var dark=Mat("Pot Interior",new Color(.09f,.055f,.03f));var straw=Mat("Woven Natural",new Color(.57f,.43f,.25f));var grass=Mat("Garden Green",new Color(.23f,.34f,.15f));
        // Side-wall furniture stays outside the central player/coach corridor.
        var bench=new GameObject("Teak Bench - Left Wall").transform;bench.SetParent(root);
        Part("Seat",PrimitiveType.Cube,new Vector3(-4.9f,4.69f,-1.8f),new Vector3(.5f,.11f,1.55f),wood,bench);
        foreach(float x in new[]{-5.07f,-4.73f})foreach(float z in new[]{-2.36f,-1.24f})Part("Leg",PrimitiveType.Cube,new Vector3(x,4.43f,z),new Vector3(.075f,.42f,.075f),wood,bench);
        Part("Lower Brace",PrimitiveType.Cube,new Vector3(-4.9f,4.39f,-1.8f),new Vector3(.07f,.07f,1.2f),wood,bench);
        Pot(new Vector3(3.15f,4.225f,-.4f),.55f,clay,dark);Pot(new Vector3(2.65f,4.225f,-.15f),.36f,clay,dark);
        var mat=Part("Small Woven Mat - Beside Bench",PrimitiveType.Cube,new Vector3(-4.65f,4.235f,-3.05f),new Vector3(.85f,.014f,1.15f),straw);
        // A small shared woven texture avoids hundreds of decorative mesh strips.
        var tex=new Texture2D(128,128,TextureFormat.RGB24,true);for(int y=0;y<128;y++)for(int x=0;x<128;x++){bool border=x<7||x>120||y<7||y>120;float v=((x/2+y/2)%2==0)?.94f:1.06f;tex.SetPixel(x,y,(border?new Color(.30f,.21f,.105f):new Color(.72f,.59f,.39f))*v);}tex.Apply();File.WriteAllBytes(AssetsDir+"/WovenTexture.png",tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(AssetsDir+"/WovenTexture.png");straw.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetsDir+"/WovenTexture.png");EditorUtility.SetDirty(straw);
        Part("Garden Ground",PrimitiveType.Cube,new Vector3(-.93f,2.65f,-4),new Vector3(100,.15f,100),grass);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeSingleBendedTwoSided.prefab");
        if(!prefab)throw new InvalidOperationException("Existing palm tree prefab is missing.");
        Vector3[] positions={new Vector3(-8,2.73f,7),new Vector3(5,2.73f,10),new Vector3(12,2.73f,-3),new Vector3(-12,2.73f,-6)};
        for(int i=0;i<positions.Length;i++){
            var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);tree.name="Garden Palm "+(i+1);tree.transform.SetParent(root);tree.transform.rotation=Quaternion.Euler(0,i*91,0);var b=BoundsOf(tree);float factor=(8f+i*.65f)/Mathf.Max(b.size.y,.01f);tree.transform.localScale*=factor;b=BoundsOf(tree);tree.transform.position+=positions[i]-new Vector3(b.center.x,b.min.y,b.center.z);
            foreach(var c in tree.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            foreach(var r in tree.GetComponentsInChildren<Renderer>()){var ms=r.sharedMaterials;for(int j=0;j<ms.Length;j++){var original=ms[j];if(!original)continue;string path=AssetsDir+"/Palm_"+original.name+".mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);if(!copy){copy=new Material(Shader.Find("Standard"));copy.name="Palm "+original.name;copy.mainTexture=original.mainTexture;copy.color=Color.white;copy.SetFloat("_Glossiness",.05f);copy.SetFloat("_Mode",1);copy.SetInt("_ZWrite",1);copy.EnableKeyword("_ALPHATEST_ON");copy.SetFloat("_Cutoff",.4f);copy.SetOverrideTag("RenderType","TransparentCutout");copy.renderQueue=2450;AssetDatabase.CreateAsset(copy,path);}ms[j]=copy;}r.sharedMaterials=ms;r.gameObject.isStatic=true;}
        }
        var light=Object.FindObjectsOfType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);if(light){Undo.RecordObject(light,"Warm Silat sunlight");Undo.RecordObject(light.transform,"Angle Silat sunlight");light.color=new Color(1,.89f,.73f);light.intensity=1.05f;light.transform.rotation=Quaternion.Euler(43,-32,0);EditorUtility.SetDirty(light);}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Capture();
        File.WriteAllText(Dir+"/status.txt","SUCCESS: Added 4 existing palm trees, garden ground, 1 bench, 2 pots and 1 woven mat. Warmed existing directional light. No new lights or runtime scripts. Scene saved; Built-in pipeline retained.");
        Selection.activeGameObject=root.gameObject;Debug.Log("Minimal Silat house decoration saved.");
    }
    [MenuItem("Tools/Silat/Add Simple Pitched Roof")]
    static void Roof(){
        var scene=EditorSceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open Silat scene in Edit mode.");
        if(GameObject.Find("Simple Pitched Roof"))return;
        root=GameObject.Find("Silat House Decoration").transform;
        var group=new GameObject("Simple Pitched Roof").transform;group.SetParent(root);Undo.RegisterCreatedObjectUndo(group.gameObject,"Add Silat pitched roof");
        var roofMat=Mat("Roof Dark Timber",new Color(.20f,.115f,.065f));var beamMat=AssetDatabase.LoadAssetAtPath<Material>(AssetsDir+"/Dark Teak.mat");
        const float cx=-.94f,cz=-4.05f,eave=9.14f,rise=2.2f,half=5.55f;
        float length=Mathf.Sqrt(half*half+rise*rise),angle=Mathf.Atan2(rise,half)*Mathf.Rad2Deg;
        var left=Part("Left Roof Slope",PrimitiveType.Cube,new Vector3(cx-half/2,eave+rise/2,cz),new Vector3(length,.16f,11.25f),roofMat,group);left.transform.rotation=Quaternion.Euler(0,0,angle);
        var right=Part("Right Roof Slope",PrimitiveType.Cube,new Vector3(cx+half/2,eave+rise/2,cz),new Vector3(length,.16f,11.25f),roofMat,group);right.transform.rotation=Quaternion.Euler(0,0,-angle);
        Part("Ridge Beam",PrimitiveType.Cube,new Vector3(cx,eave+rise-.11f,cz),new Vector3(.2f,.24f,11.4f),beamMat,group);
        foreach(float z in new[]{cz-5.11f,cz+5.11f}){
            // Triangular end walls are double-sided and share one persistent mesh.
            string path=AssetsDir+"/RoofGable.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name="Roof Gable"};mesh.vertices=new[]{new Vector3(-4.9f,0,0),new Vector3(4.9f,0,0),new Vector3(0,rise,0)};mesh.triangles=new[]{0,2,1,0,1,2};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);}
            var end=new GameObject("Timber Gable");end.transform.SetParent(group);end.transform.position=new Vector3(cx,eave,z);end.AddComponent<MeshFilter>().sharedMesh=mesh;end.AddComponent<MeshRenderer>().sharedMaterial=roofMat;end.isStatic=true;
            Part("Cross Beam",PrimitiveType.Cube,new Vector3(cx,9.02f,z),new Vector3(10.1f,.18f,.18f),beamMat,group);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Capture();
        var st=Object.FindObjectOfType<SilatActivation>();var cam=new GameObject("Roof Preview Camera").AddComponent<Camera>();cam.fieldOfView=62;cam.farClipPlane=150;cam.transform.position=new Vector3(-14,14,-19);cam.transform.LookAt(new Vector3(-.94f,7,-4));var rt=new RenderTexture(1200,900,24);cam.targetTexture=rt;cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1200,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,900),0,0);tex.Apply();File.WriteAllBytes("Artifacts/Silat/HouseRoofPreview.png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(cam.gameObject);
        File.WriteAllText(Dir+"/roof-status.txt","SUCCESS: simple pitched timber roof with two gables added and saved. No extra lights or colliders. Training preserved: "+st.training.routine.displayName);
    }
    static void Finish(){
        if(EditorApplication.isPlaying)return;
        var roof=GameObject.Find("Simple Pitched Roof");
        if(roof && !GameObject.Find("Soft Interior Fill")){
            var fill=new GameObject("Soft Interior Fill");fill.transform.SetParent(GameObject.Find("Silat House Decoration").transform);fill.transform.rotation=Quaternion.Euler(25,0,0);var light=fill.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.94f,.84f);light.intensity=.65f;light.shadows=LightShadows.None;
        }
        var gable=AssetDatabase.LoadAssetAtPath<Mesh>(AssetsDir+"/RoofGable.asset");if(gable){gable.vertices=new[]{new Vector3(-4.9f,0,0),new Vector3(4.9f,0,0),new Vector3(0,2.2f,0),new Vector3(-4.9f,0,0),new Vector3(4.9f,0,0),new Vector3(0,2.2f,0)};gable.triangles=new[]{0,2,1,3,4,5};gable.RecalculateNormals();gable.RecalculateBounds();EditorUtility.SetDirty(gable);AssetDatabase.SaveAssets();}
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.65f,.70f,.74f);
        RenderSettings.ambientEquatorColor=new Color(.48f,.49f,.43f);
        RenderSettings.ambientGroundColor=new Color(.28f,.23f,.18f);
        var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Capture();
        var group=GameObject.Find("Silat House Decoration");var rs=group.GetComponentsInChildren<Renderer>();int missing=rs.Sum(r=>r.sharedMaterials.Count(m=>!m||!m.shader||!m.shader.isSupported));var station=Object.FindObjectOfType<SilatActivation>();
        File.WriteAllText(Dir+"/verification.txt","Scene saved: "+scene.path+"\nDecor renderer count: "+rs.Length+"\nMissing or unsupported decoration materials: "+missing+"\nBuilt-in pipeline: "+(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline==null)+"\nTraining preserved: "+station.training.routine.displayName+" ("+station.training.routine.animation.length+"s)\nDecoration lights: "+group.GetComponentsInChildren<Light>().Length+"\nDecoration colliders: "+group.GetComponentsInChildren<Collider>().Length);
    }
    static void Pot(Vector3 pos,float height,Material clay,Material dark){
        int sides=32;float[] yy={0,.06f,.24f,.56f,.77f,.9f,1,1,.92f};float[] rr={.22f,.33f,.44f,.45f,.32f,.23f,.25f,.19f,.17f};var vs=new Vector3[sides*yy.Length];var uv=new Vector2[vs.Length];for(int row=0;row<yy.Length;row++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;vs[row*sides+i]=new Vector3(Mathf.Cos(a)*rr[row],yy[row],Mathf.Sin(a)*rr[row])*height;uv[row*sides+i]=new Vector2((float)i/sides,yy[row]);}var tri=new int[(yy.Length-1)*sides*6];int k=0;for(int row=0;row<yy.Length-1;row++)for(int i=0;i<sides;i++){int a=row*sides+i,b=row*sides+(i+1)%sides,c=a+sides,d=b+sides;tri[k++]=a;tri[k++]=c;tri[k++]=b;tri[k++]=b;tri[k++]=c;tri[k++]=d;}var mesh=new Mesh{name="Terracotta Vessel"};mesh.vertices=vs;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();string path=AssetsDir+"/Pot"+height.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+".asset";AssetDatabase.CreateAsset(mesh,path);var g=new GameObject("Terracotta Pot");g.transform.SetParent(root);g.transform.position=pos;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=clay;g.isStatic=true;Part("Dark Interior",PrimitiveType.Cylinder,pos+Vector3.up*height*.87f,new Vector3(height*.34f,.005f,height*.34f),dark,g.transform);
    }
    static void Capture(){var st=Object.FindObjectOfType<SilatActivation>();var camera=new GameObject("Environment Preview Camera").AddComponent<Camera>();camera.CopyFrom(st.head.GetComponent<Camera>());camera.enabled=false;camera.transform.SetPositionAndRotation(st.head.position,st.head.rotation);camera.fieldOfView=70;var rt=new RenderTexture(1440,900,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();Directory.CreateDirectory("Artifacts/Silat");File.WriteAllBytes("Artifacts/Silat/EnvironmentPreview.png",tex.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(camera.gameObject);}
}
