using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CulturalRoaming;
using Object = UnityEngine.Object;

public static class QuestViewAudit
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run this test via Unity batch mode in the Android checkout.");
        foreach (var level in new[]{"Silat scene","DragonBoat"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes_dst/"+level+".unity");
            var colliders=Object.FindObjectsOfType<MeshCollider>(true).ToDictionary(c=>c,c=>c.sharedMesh);
            var filters=Object.FindObjectsOfType<MeshFilter>(true).Where(f=>f.sharedMesh).ToDictionary(f=>f,f=>f.sharedMesh);
            var details=QuestTrackMeshes.InstallScenery(scene);
            // The updated river uses VR stilt houses in place of the high-poly Malay housing FBX.
            // Still require the original LOD test if any legacy house remains.
            if (!details && level=="DragonBoat" && !filters.Values.Any(mesh =>
                AssetDatabase.GetAssetPath(mesh).EndsWith("/3D traditional Malay housing model.fbx", StringComparison.Ordinal)))
            {
                const string stiltHouse="Assets/FYP2/DragonBoat/Art/Blender/SarawakStiltHouse_VR.fbx";
                var houses=filters.Where(p=>AssetDatabase.GetAssetPath(p.Value)==stiltHouse)
                    .GroupBy(p=>PrefabUtility.GetNearestPrefabInstanceRoot(p.Key.gameObject)).ToArray();
                if (houses.Length==0 || colliders.Any(p=>p.Key.sharedMesh!=p.Value))
                    throw new Exception("Missing VR stilt houses or changed DragonBoat collision meshes");
                // The selected river set is active by default. Exercise the alternate set too
                // in this unsaved audit scene, restoring the original selection afterwards.
                if (houses.Any(h=>!h.Key)) throw new Exception("Missing stilt house prefab root");
                var inactiveSets=houses.Select(h=>h.Key.transform.parent.gameObject).Distinct().Where(o=>!o.activeSelf).ToArray();
                foreach (var set in inactiveSets) set.SetActive(true);
                Physics.SyncTransforms();
                foreach (var house in houses)
                {
                    var triangles=house.Sum(p=>Enumerable.Range(0,p.Value.subMeshCount).Sum(i=>(long)p.Value.GetIndexCount(i)/3));
                    if (triangles<=0 || triangles>=500000 || !house.Any(p=>p.Key.TryGetComponent<MeshRenderer>(out var r)
                        && r.enabled && r.gameObject.activeInHierarchy && r.bounds.size.sqrMagnitude>0f))
                        throw new Exception($"Invalid DragonBoat stilt house or exceeds near mesh budget ({triangles} triangles)");
                }
                foreach (var set in inactiveSets) set.SetActive(false);
                Debug.Log($"[MapAudit] {houses.Length} VR stilt houses checked, retained {colliders.Count} collision meshes");
                continue;
            }
            if (!details) throw new Exception("No distant meshes: "+level);
            details.Evaluate(new Vector3(2000,2000,2000));
            var changes=filters.Where(p=>p.Key.sharedMesh!=p.Value).ToArray();
            foreach(var pair in changes)
            {
                if(pair.Key.sharedMesh.subMeshCount!=pair.Value.subMeshCount||pair.Key.sharedMesh.bounds!=pair.Value.bounds)
                    throw new Exception("Bounds or material slots: "+pair.Key.name);
                details.Evaluate(pair.Key.GetComponent<Renderer>().bounds.center);
                if(pair.Key.sharedMesh!=pair.Value) throw new Exception("Full mesh failed to restore: "+pair.Key.name);
            }
            if(changes.Length==0||colliders.Any(p=>p.Key.sharedMesh!=p.Value)) throw new Exception("Check "+level);
            Debug.Log($"[MapAudit] {level} restored {changes.Length} near meshes, retained {colliders.Count} collision meshes");
        }
        var roam=EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        var scenery=QuestTrackMeshes.InstallScenery(roam);
        if(!scenery) throw new Exception("No restaurant LOD");
        var m=Object.FindObjectOfType<CulturalRoamingModule>();
        m.hubArea.SetActive(false);
        m.malayArea.SetActive(true);
        var cam=m.origin.Camera;
        cam.fieldOfView=95;cam.aspect=1;cam.farClipPlane=135;
        var original=Object.FindObjectsOfType<MeshCollider>(true).ToDictionary(c=>c,c=>c.sharedMesh);
        var meshes=Object.FindObjectsOfType<MeshFilter>(true).Where(f=>f.sharedMesh).ToDictionary(f=>f,f=>f.sharedMesh);
        QuestTrackMeshes.Reduce(m);
        var cn=m.chineseArea.transform.root.gameObject;
        var my=m.malayArea;
        QuestTrackVisibility Index(GameObject root, CulturalRoamingModule owner)
        {
            if(!root.TryGetComponent<QuestTrackVisibility>(out var v))v=root.AddComponent<QuestTrackVisibility>();
            v.Initialize(cam.transform,owner);
            return v;
        }
        var c=Index(cn,m);var mv=Index(my,null);
        var md=my.AddComponent<MalayMosqueDetails>();md.Initialize(cam.transform);
        Directory.CreateDirectory("Artifacts/MapAudit");
        using var report=new StreamWriter("Artifacts/MapAudit/views.tsv");
        report.WriteLine("track\tlocation\tyaw\ttriangles\trenderers\totherTrack");
        var sites=new (bool chinese,string name,Vector3 eye)[]{
            (false,"Entry",new Vector3(250,1.65f,-15)),(false,"Mosque gate",new Vector3(257,1.65f,14)),
            (false,"Mosque ramp",new Vector3(263,1.8f,14.27f)),(false,"Prayer hall",new Vector3(270,1.96f,14.27f)),
            (false,"Front stairs",new Vector3(235.95f,1.65f,16)),(false,"Restaurant",new Vector3(236,2.2f,9)),
            (false,"Village",new Vector3(250,1.65f,5)),(false,"Beach",new Vector3(224,1.65f,31)),
            (true,"Entry",new Vector3(500,1.85f,-23)),(true,"Courtyard",new Vector3(500,1.7f,0)),
            (true,"Temple",new Vector3(499.3f,1.65f,25.75f)),(true,"Temple approach",new Vector3(500,1.65f,14)),
            (true,"Pagoda",new Vector3(502,5.1f,47)),(true,"Arena",new Vector3(547.36f,8.02f,-36.57f)),
            (true,"Arena entrance",new Vector3(535.7f,6.5f,-36.57f)),(true,"Hill",new Vector3(522,6.3f,13))
        };
        var rs=Object.FindObjectsOfType<Renderer>(true).Where(r=>r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
        var counts=new Dictionary<Mesh,long>();
        foreach(var site in sites)
        {
            typeof(CulturalRoamingModule).GetProperty("InChinese").SetValue(m,site.chinese);
            my.SetActive(!site.chinese);
            cam.transform.position=site.eye;
            scenery.Evaluate(site.eye);
            c.Refresh();
            if(!site.chinese){mv.Refresh();md.SendMessage("LateUpdate");}
            var active=new List<(Bounds bounds,long triangles,bool other)>();
            foreach(var r in rs)
            {
                if(!r.enabled||!r.gameObject.activeInHierarchy||r.forceRenderingOff)continue;
                var filter=r.GetComponent<MeshFilter>();
                var mesh=filter?filter.sharedMesh:r is SkinnedMeshRenderer s?s.sharedMesh:null;
                if(!mesh)continue;
                if(filter && meshes.TryGetValue(filter,out var src))
                {
                    if(mesh.subMeshCount!=src.subMeshCount)throw new Exception("Material slots: "+filter.name);
                    if((r.name=="Cube.040"||r.name=="Chinese Buddhist Pagoda") && r.bounds.SqrDistance(site.eye)<16f && mesh!=src)
                        throw new Exception("Near view changed: "+filter.name);
                }
                if(!counts.TryGetValue(mesh,out long n))
                    counts[mesh]=n=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(long)mesh.GetIndexCount(i)/3);
                active.Add((r.bounds,n,r.transform.IsChildOf(site.chinese?my.transform:cn.transform)));
            }
            for(int angle=0;angle<360;angle+=45)
            {
                cam.transform.rotation=Quaternion.Euler(0,angle,0);
                var planes=GeometryUtility.CalculateFrustumPlanes(cam);
                long tris=0,other=0;int count=0;
                foreach(var x in active)if(GeometryUtility.TestPlanesAABB(planes,x.bounds))
                {tris+=x.triangles;count++;if(x.other)other+=x.triangles;}
                report.WriteLine($"{(site.chinese?"CN":"MY")}\t{site.name}\t{angle}\t{tris}\t{count}\t{other}");
                if(other>0) throw new Exception("Other route rendered at "+site.name);
            }
        }
        if(original.Any(k=>k.Key.sharedMesh!=k.Value))throw new Exception("MeshCollider changed");
        Debug.Log($"[MapAudit] {sites.Length*8} views, {meshes.Count} filters, {original.Count} mesh collider references checked.");
    }
}
