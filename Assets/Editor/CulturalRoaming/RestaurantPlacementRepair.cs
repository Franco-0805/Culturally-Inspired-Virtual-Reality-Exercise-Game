using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class RestaurantPlacementRepair
{
    static RestaurantPlacementRepair() { EditorApplication.update += Tick; }
    static void Tick()
    {
        const string fix = "Library/CulturalRoaming/restaurant-repair.request";
        if (File.Exists(fix) && !EditorApplication.isCompiling)
        {
            File.Delete(fix);
            try { Repair(); } catch(Exception e) { File.WriteAllText("Library/CulturalRoaming/restaurant-repair.txt", e.ToString()); Debug.LogException(e); }
        }
        const string request = "Library/CulturalRoaming/restaurant-inspect.request";
        if (!File.Exists(request) || EditorApplication.isCompiling) return;
        File.Delete(request);
        try { Inspect(); } catch(Exception e) { File.WriteAllText("Library/CulturalRoaming/restaurant-inspect.txt", e.ToString()); }
    }
    static void Inspect()
    {
        var all = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var house = all.First(t=>t.name=="Traditional Malay House - Restaurant");
        var furniture = all.First(t=>t.name=="Restaurant Furniture");
        var planes = new Dictionary<int,float>();
        var report = new StringBuilder();
        foreach(var mf in house.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=mf.sharedMesh; if(!mesh)continue;
            var v=mesh.vertices; var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=mf.transform.TransformPoint(v[triangles[i]]); var b=mf.transform.TransformPoint(v[triangles[i+1]]); var c=mf.transform.TransformPoint(v[triangles[i+2]]);
                var n=Vector3.Cross(b-a,c-a); float area=n.magnitude*.5f;
                if(area<.005f || Mathf.Abs(n.normalized.y)<.999f)continue;
                int y=Mathf.RoundToInt((a.y+b.y+c.y)/3*1000);
                if(!planes.ContainsKey(y))planes[y]=0; planes[y]+=area;
            }
        }
        foreach(var p in planes.OrderBy(p=>p.Key))report.AppendLine($"Horizontal plane Y={p.Key/1000f:F3}, total triangle area={p.Value:F3}");
        foreach(var t in furniture.Cast<Transform>())
        {
            var r=t.GetComponent<Renderer>(); if(r)report.AppendLine($"{t.name}: position={t.position:F4}; bounds={r.bounds.ToString("F4")}");
        }
        File.WriteAllText("Library/CulturalRoaming/restaurant-inspect.txt",report.ToString());
    }

    static void Repair()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Cultural Roaming.unity")throw new Exception("Open Cultural Roaming first.");
        var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var house=all.First(t=>t.name=="Traditional Malay House - Restaurant");
        var furniture=all.First(t=>t.name=="Restaurant Furniture");
        var houseMatrix=house.localToWorldMatrix;
        var triangles=new List<Vector3[]>();
        foreach(var mf in house.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh)continue;
            var vertices=mf.sharedMesh.vertices; var indices=mf.sharedMesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=mf.transform.TransformPoint(vertices[indices[i]]); var b=mf.transform.TransformPoint(vertices[indices[i+1]]); var c=mf.transform.TransformPoint(vertices[indices[i+2]]);
                if(Mathf.Abs((a.y+b.y+c.y)/3-.557f)<.0015f && Mathf.Abs(Vector3.Cross(b-a,c-a).normalized.y)>.999f)
                    triangles.Add(new[]{a,b,c});
            }
        }
        if(triangles.Count==0)throw new Exception("Measured deck plane was not found.");
        var deckBounds=new Bounds(triangles[0][0],Vector3.zero);
        foreach(var triangle in triangles)foreach(var vertex in triangle)deckBounds.Encapsulate(vertex);
        var grid=new StringBuilder("Deck bounds: "+deckBounds.ToString("F5")+"\nX: 231 to 241 in 0.5m steps\n");
        for(float z=3;z<=13;z+=.5f)
        {
            grid.Append($"Z={z:F1} ");
            for(float x=231;x<=241;x+=.5f){try{FloorAt(triangles,x,z);grid.Append('#');}catch{grid.Append('.');}}
            grid.AppendLine();
        }
        File.WriteAllText("Library/CulturalRoaming/restaurant-deck-grid.txt",grid.ToString());
        var report=new StringBuilder();
        var moved=new List<Transform>();
        var anchors=furniture.Cast<Transform>().Where(t=>t.name=="Dining Table").Select(t=>t.position.x).OrderBy(x=>x).ToArray();
        foreach(var t in furniture.Cast<Transform>())
        {
            float offset;
            if(t.name=="Dining Table")offset=.76f;
            else if(t.name=="Table Leg")offset=.36f;
            else if(t.name=="Bench")offset=.42f;
            else if(t.name.StartsWith("Bench Support"))offset=.17f;
            else if(t.name=="Service Counter")offset=.5f;
            else continue;
            var p=t.position;
            if(t.name=="Service Counter")
            {
                p.x=deckBounds.center.x;
                var scale=t.localScale;scale.x=7.2f;t.localScale=scale;
            }
            else
            {
                int cluster=Enumerable.Range(0,anchors.Length).OrderBy(i=>Mathf.Abs(p.x-anchors[i])).First();
                p.x=deckBounds.center.x+(cluster-1)*2.65f+(p.x-anchors[cluster]);
            }
            // Sample the house mesh directly at each piece, rather than using the island ground.
            float floor=FloorAt(triangles,p.x,p.z);
            p.y=floor+offset; t.position=p;
            if(t.name.StartsWith("Bench Support")) { var scale=t.localScale;scale.z=.30f;t.localScale=scale; }
            moved.Add(t);
        }
        foreach(var t in moved.Where(t=>t.name=="Table Leg" || t.name.StartsWith("Bench Support") || t.name=="Service Counter"))
        {
            var b=t.GetComponent<Renderer>().bounds;
            foreach(float x in new[]{b.min.x,b.max.x})foreach(float z in new[]{b.min.z,b.max.z})
            {
                float floor=FloorAt(triangles,x,z);
                if(Mathf.Abs(b.min.y-floor)>.002f)throw new Exception($"{t.name} contact check failed at {x},{z}: bottom={b.min.y}, deck={floor}");
            }
            report.AppendLine($"{t.name}: bottom Y={b.min.y:F6}, all four foot corners contact deck within 2 mm.");
        }

        var board=furniture.Find("Malay Entrance Sign Board") ?? furniture.Find("Restaurant Entrance Sign Board");
        board.name="Restaurant Entrance Sign Board";
        board.position=new Vector3(furniture.position.x,3.08f,1.20f);
        board.localRotation=Quaternion.identity;
        board.localScale=new Vector3(3.6f,.72f,.10f);
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/Teak.mat");
        board.GetComponent<Renderer>().sharedMaterial=wood;
        var title=furniture.Find("Restaurant Sign").GetComponent<TextMeshPro>();
        title.transform.position=board.position+new Vector3(0,.085f,-.057f);
        title.transform.rotation=Quaternion.identity; title.transform.localScale=Vector3.one;
        title.text="RESTORAN PANTAI";
        title.rectTransform.sizeDelta=new Vector2(3.25f,.38f);
        title.enableAutoSizing=true; title.fontSizeMin=1;title.fontSizeMax=3.5f;
        title.enableWordWrapping=false; title.alignment=TextAlignmentOptions.Center;
        title.color=new Color(1,.91f,.70f);title.margin=Vector4.zero;
        title.ForceMeshUpdate(true,true);
        var subtitleTransform=furniture.Find("Restaurant Sign Subtitle");
        var subtitle=subtitleTransform?subtitleTransform.GetComponent<TextMeshPro>():new GameObject("Restaurant Sign Subtitle",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        subtitle.transform.SetParent(furniture,false);
        subtitle.transform.position=board.position+new Vector3(0,-.18f,-.057f);
        subtitle.transform.rotation=Quaternion.identity;
        subtitle.font=title.font;subtitle.text="MASAKAN MELAYU";
        subtitle.fontSize=1.1f; subtitle.characterSpacing=5;
        subtitle.rectTransform.sizeDelta=new Vector2(3.1f,.17f);
        subtitle.alignment=TextAlignmentOptions.Center;subtitle.enableWordWrapping=false;
        subtitle.color=new Color(.9f,.74f,.44f);subtitle.ForceMeshUpdate(true,true);
        var trim=furniture.Find("Restaurant Sign Trim");
        if(trim)UnityEngine.Object.DestroyImmediate(trim.gameObject);
        trim=new GameObject("Restaurant Sign Trim").transform;trim.SetParent(furniture,false);
        var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/CulturalRoaming/Materials/Brass.mat");
        foreach(var data in new[]{new Vector4(0,.326f,3.50f,.018f),new Vector4(0,-.326f,3.50f,.018f),new Vector4(-1.75f,0,.018f,.65f),new Vector4(1.75f,0,.018f,.65f)})
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Sign Inlay";g.transform.SetParent(trim,false);
            g.transform.position=board.position+new Vector3(data.x,data.y,-.057f);g.transform.localScale=new Vector3(data.z,data.w,.008f);
            g.GetComponent<Renderer>().sharedMaterial=brass;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        }
        if(house.localToWorldMatrix!=houseMatrix)throw new Exception("House transform changed unexpectedly.");
        report.AppendLine($"Moved {moved.Count} furniture pieces. House transform and mesh untouched.");
        report.AppendLine($"Title bounds: {title.bounds}; board bounds: {board.GetComponent<Renderer>().bounds}");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var area=house.parent.gameObject;bool wasActive=area.activeSelf;area.SetActive(true);
        Directory.CreateDirectory("Artifacts/CulturalRoaming");
        Capture("Restaurant-Furniture-Fixed",new Vector3(236,2.05f,5.35f),new Vector3(236,1.0f,7.8f));
        Capture("Restaurant-Sign-Fixed",new Vector3(236,2.7f,-6.7f),new Vector3(236,2.35f,3.5f));
        area.SetActive(wasActive);
        report.AppendLine("SUCCESS: saved scene; captured interior and entrance verification images.");
        File.WriteAllText("Library/CulturalRoaming/restaurant-repair.txt",report.ToString());
    }
    static float FloorAt(List<Vector3[]> triangles,float x,float z)
    {
        foreach(var t in triangles)
        {
            var a=t[0];var b=t[1];var c=t[2];
            float d=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
            if(Mathf.Abs(d)<1e-8f)continue;
            float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d;
            float v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d;
            if(u>=-.0001f && v>=-.0001f && u+v<=1.0001f)return u*a.y+v*b.y+(1-u-v)*c.y;
        }
        throw new Exception($"No deck surface under furniture at ({x:F4},{z:F4}).");
    }
    static void Capture(string name,Vector3 position,Vector3 look)
    {
        var camera=new GameObject("Restaurant Verification Camera").AddComponent<Camera>();
        camera.transform.position=position;camera.transform.LookAt(look);camera.fieldOfView=65;camera.farClipPlane=500;camera.nearClipPlane=.03f;
        var rt=new RenderTexture(1440,1000,24);camera.targetTexture=rt;var old=RenderTexture.active;
        camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,1000),0,0);image.Apply();
        File.WriteAllBytes("Artifacts/CulturalRoaming/"+name+".png",image.EncodeToPNG());
        RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);
    }
}
