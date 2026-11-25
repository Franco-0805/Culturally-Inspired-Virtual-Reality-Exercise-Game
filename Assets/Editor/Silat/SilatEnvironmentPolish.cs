using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class SilatEnvironmentPolish
{
    const string Dir="Assets/Silat/Environment/Polish";
    const string Report="Artifacts/Silat/EnvironmentPolish";
    static Transform root;
    static Material Material(string name,Color color,float smooth=.15f,float metal=0)
    {
        string path=Dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;m.SetFloat("_Glossiness",smooth);m.SetFloat("_Metallic",metal);EditorUtility.SetDirty(m);return m;
    }
    static Texture2D Texture(string name,Func<int,int,Color> pixel)
    {
        const int size=512;var t=new Texture2D(size,size,TextureFormat.RGB24,false);var colors=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)colors[y*size+x]=pixel(x,y);
        t.SetPixels(colors);t.Apply();string path=Dir+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.anisoLevel=4;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static GameObject Part(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,Transform parent=null)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent?parent:root);go.transform.position=position;go.transform.localScale=scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;go.isStatic=true;return go;
    }
    static GameObject Surface(string name,Vector3 center,float width,float length,Vector2 tiling,Material material)
    {
        string path=Dir+"/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,path);}
        mesh.vertices=new[]{new Vector3(-width/2,0,-length/2),new Vector3(-width/2,0,length/2),new Vector3(width/2,0,length/2),new Vector3(width/2,0,-length/2)};
        mesh.triangles=new[]{0,1,2,0,2,3};mesh.uv=new[]{Vector2.zero,new Vector2(0,tiling.y),tiling,new Vector2(tiling.x,0)};mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=center;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;return go;
    }
    static void Beam(string name,Vector3 a,Vector3 b,float thickness,Material material)
    {
        var go=Part(name,PrimitiveType.Cube,(a+b)*.5f,new Vector3(thickness,(b-a).magnitude,thickness),material);go.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
    static void Lantern(Vector3 center,Material timber,Material brass,Material glow)
    {
        var group=new GameObject("Warm Timber Pendant").transform;group.SetParent(root);
        Part("Suspension",PrimitiveType.Cylinder,center+Vector3.up*.91f,new Vector3(.022f,.67f,.022f),brass,group);
        Part("Amber Diffuser",PrimitiveType.Cylinder,center,new Vector3(.26f,.22f,.26f),glow,group);
        foreach(float y in new[]{-.24f,.24f})Part("Frame Cap",PrimitiveType.Cylinder,center+Vector3.up*y,new Vector3(.38f,.035f,.38f),timber,group);
        for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Part("Frame Slat",PrimitiveType.Cube,center+new Vector3(Mathf.Cos(a)*.16f,0,Mathf.Sin(a)*.16f),new Vector3(.027f,.48f,.027f),brass,group);}
        var lightGO=new GameObject("Warm Local Light");lightGO.transform.SetParent(group);lightGO.transform.position=center;var light=lightGO.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.73f,.43f);light.intensity=.65f;light.range=4.5f;light.shadows=LightShadows.None;
    }
    static void Leaves(Vector3 origin,Material material)
    {
        const string path=Dir+"/PlanterLeaves.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh{name="Planter Leaves"};var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();
            for(int i=0;i<9;i++){float a=i*Mathf.PI*2/9;var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var sideways=Vector3.Cross(Vector3.up,outwards);float h=.65f+(i%3)*.08f;int n=vertices.Count;
                vertices.Add(Vector3.zero);vertices.Add(outwards*.27f+Vector3.up*h*.65f-sideways*.065f);vertices.Add(outwards*.52f+Vector3.up*h*.60f);vertices.Add(outwards*.27f+Vector3.up*h*.65f+sideways*.065f);
                triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3,n+2,n+1,n,n+3,n+2,n});}
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);}
        var go=new GameObject("Planter Foliage");go.transform.SetParent(root);go.transform.position=origin;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;
    }
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new Exception("Open Silat scene in Edit mode.");
        if(GameObject.Find("Silat Environment Polish"))throw new Exception("Polish group already exists; adjust it rather than duplicate.");
        Directory.CreateDirectory(Dir);Directory.CreateDirectory(Report);EditorSceneManager.SaveScene(scene,Report+"/BeforePolish.unity",true);
        root=new GameObject("Silat Environment Polish").transform;Undo.RegisterCreatedObjectUndo(root.gameObject,"Polish Silat environment");
        var planks=Texture("TeakPlanks",(x,y)=>{int plank=x/64;int row=(y+(plank%2)*128)%256;float grain=.97f+.035f*Mathf.Sin(x*.6f+Mathf.Sin(y*.03f)*1.4f)+.012f*Mathf.Sin(x*1.9f+y*.015f);float variation=.94f+(plank%3)*.045f;bool seam=x%64<2||row<2;return new Color(.57f,.39f,.235f)*(seam?.33f:grain*variation);});
        var grainTex=Texture("TimberGrain",(x,y)=>{float g=.94f+.07f*Mathf.Sin(x*.14f+Mathf.Sin(y*.025f)*2)+.035f*Mathf.Sin(x*.65f+y*.02f);return Color.white*g;});
        var wood=Material("Warm Teak Grain",new Color(.38f,.235f,.14f));wood.mainTexture=grainTex;
        var dark=Material("Dark Timber Frame",new Color(.13f,.075f,.042f));dark.mainTexture=grainTex;
        var floor=Material("Teak Board Floor",Color.white,.2f);floor.mainTexture=planks;
        var brass=Material("Aged Brass",new Color(.52f,.34f,.14f),.3f,.55f);
        var carving=Material("Carved Honey Timber",new Color(.53f,.32f,.18f),.16f);carving.mainTexture=grainTex;
        var cloth=Material("Matte Burgundy Fabric",new Color(.43f,.055f,.07f),.055f);
        var glow=Material("Warm Amber Diffuser",new Color(.77f,.47f,.20f),.08f);glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(.62f,.27f,.065f)*.8f);EditorUtility.SetDirty(glow);
        var green=Material("Planter Green",new Color(.18f,.30f,.11f),.08f);
        foreach(string name in new[]{"Wall","Wall (1)","Wall (2)","Wall (3)"})foreach(var renderer in GameObject.Find(name).GetComponentsInChildren<Renderer>())
        {
            var materials=renderer.sharedMaterials;bool changed=false;
            for(int i=0;i<materials.Length;i++)if(materials[i]){var n=materials[i].name;Material replacement=n=="New Material"?wood:n=="New Material 7"?dark:n=="New Material 6"?carving:n=="Material.002"?brass:n=="New Material 5"?cloth:null;if(replacement){materials[i]=replacement;changed=true;}}
            if(changed){Undo.RecordObject(renderer,"Refine Silat material");renderer.sharedMaterials=materials;EditorUtility.SetDirty(renderer);}
        }
        Surface("Timber Floor Finish",new Vector3(-.93f,4.218f,-4.05f),9.80f,9.80f,new Vector2(4.9f,4.9f),floor);
        var weave=Texture("Woven Border",(x,y)=>{int edge=Mathf.Min(Mathf.Min(x,511-x),Mathf.Min(y,511-y));bool border=edge<40;float fibers=((x/2+y/2)%2==0)?.92f:1.03f;bool motif=border&&(Mathf.Abs(x%48-24)+Mathf.Abs(y%48-24)<14);return (border?(motif?new Color(.25f,.12f,.075f):new Color(.57f,.35f,.15f)):new Color(.65f,.51f,.30f))*fibers;});
        var rug=Material("Woven Coach Mat",Color.white,.035f);rug.mainTexture=weave;
        Surface("Coach Woven Mat",new Vector3(-.93f,4.2192f,-1.08f),2.55f,2.20f,Vector2.one,rug);
        foreach(float z in new[]{-6.6f,-3.6f,-.6f})
        {
            Beam("Exposed Tie Beam",new Vector3(-5.72f,8.94f,z),new Vector3(3.85f,8.94f,z),.16f,dark);
            Beam("Left Roof Rafter",new Vector3(-5.72f,9.08f,z),new Vector3(-.94f,11.12f,z),.12f,wood);
            Beam("Right Roof Rafter",new Vector3(-.94f,11.12f,z),new Vector3(3.85f,9.08f,z),.12f,wood);
        }
        Lantern(new Vector3(-4.65f,7.34f,-.9f),dark,brass,glow);Lantern(new Vector3(2.85f,7.34f,-.9f),dark,brass,glow);
        Leaves(new Vector3(3.15f,4.77f,-.4f),green);Leaves(new Vector3(2.65f,4.58f,-.15f),green);
        Part("Bench Woven Cushion",PrimitiveType.Cube,new Vector3(-4.90f,4.78f,-1.80f),new Vector3(.43f,.065f,1.05f),rug);
        var roll=Part("Stored Woven Mat",PrimitiveType.Cylinder,new Vector3(-4.80f,4.38f,-3.7f),new Vector3(.19f,.48f,.19f),rug);roll.transform.rotation=Quaternion.Euler(90,0,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.65f,.70f,.72f);RenderSettings.ambientEquatorColor=new Color(.45f,.43f,.37f);RenderSettings.ambientGroundColor=new Color(.24f,.19f,.14f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.68f,.75f,.72f);RenderSettings.fogDensity=.007f;
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);RefineDetails();return Verify();
    }
    public static void RefineDetails()
    {
        var refreshedPlanks=Texture("TeakPlanks",(x,y)=>{int plank=x/64;int row=(y+(plank%2)*128)%256;float grain=.97f+.035f*Mathf.Sin(x*.6f+Mathf.Sin(y*.03f)*1.4f)+.012f*Mathf.Sin(x*1.9f+y*.015f);float variation=.94f+(plank%3)*.045f;bool seam=x%64<2||row<2;return new Color(.57f,.39f,.235f)*(seam?.33f:grain*variation);});
        var refreshedWeave=Texture("Woven Border",(x,y)=>{int edge=Mathf.Min(Mathf.Min(x,511-x),Mathf.Min(y,511-y));bool border=edge<40;float fibers=((x/2+y/2)%2==0)?.92f:1.03f;bool motif=border&&(Mathf.Abs(x%48-24)+Mathf.Abs(y%48-24)<14);return (border?(motif?new Color(.25f,.12f,.075f):new Color(.57f,.35f,.15f)):new Color(.65f,.51f,.30f))*fibers;});
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"/PlanterLeaves.asset");
        var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();
        for(int i=0;i<9;i++)
        {
            float a=i*Mathf.PI*2/9;var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=Vector3.Cross(Vector3.up,outward);int start=vertices.Count;float h=.65f+(i%3)*.08f;
            for(int j=0;j<=8;j++){float t=j/8f;var center=outward*(.52f*Mathf.Pow(t,1.35f))+Vector3.up*(h*Mathf.Sin(t*Mathf.PI*.8f));float width=.065f*Mathf.Sin(t*Mathf.PI);vertices.Add(center-side*width);vertices.Add(center+side*width);}
            for(int j=0;j<8;j++){int v=start+j*2;triangles.AddRange(new[]{v,v+2,v+1,v+1,v+2,v+3,v+1,v+2,v,v+3,v+2,v+1});}
        }
        // Separate front/back vertices so normals do not cancel on thin leaves.
        int frontCount=vertices.Count;vertices.AddRange(vertices.ToArray());var twoSided=new System.Collections.Generic.List<int>();
        for(int i=0;i<triangles.Count;i+=12){for(int j=0;j<6;j++)twoSided.Add(triangles[i+j]);for(int j=6;j<12;j++)twoSided.Add(triangles[i+j]+frontCount);}
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(twoSided,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssets();Capture("after");
    }
    public static void Capture(string name)
    {
        var station=Object.FindObjectOfType<Silat.SilatActivation>();var camera=new GameObject("Polish Preview").AddComponent<Camera>();camera.transform.SetPositionAndRotation(station.head.position,station.head.rotation);camera.fieldOfView=78;
        var rt=new RenderTexture(1440,900,24);var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var old=RenderTexture.active;camera.targetTexture=rt;
        try{camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes(Report+"/"+name+".png",texture.EncodeToPNG());}
        finally{RenderTexture.active=old;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(camera.gameObject);}
    }
    public static string Verify()
    {
        var group=GameObject.Find("Silat Environment Polish");var station=Object.FindObjectOfType<Silat.SilatActivation>();var renderers=group.GetComponentsInChildren<Renderer>();int missing=renderers.Sum(r=>r.sharedMaterials.Count(m=>!m||!m.shader||!m.shader.isSupported));
        var report=new {newRenderers=renderers.Length,newColliders=group.GetComponentsInChildren<Collider>().Length,missingMaterials=missing,addedLights=group.GetComponentsInChildren<Light>().Length,mainPracticeSeconds=station.training.PracticeDuration,comboSeconds=station.GetComponent<Silat.SilatSidestepTrial>().combinationTrial.animation.length,builtInPipeline=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline==null};
        if(missing>0||report.newColliders!=0||Mathf.Abs(report.mainPracticeSeconds-180)>.01f)throw new Exception("Environment verification failed.");
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText(Report+"/verification.json",json);return json;
    }
}
