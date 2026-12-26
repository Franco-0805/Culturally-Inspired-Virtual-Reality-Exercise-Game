using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using CulturalRoaming;

// Run in a disposable editor instance. Never save or modify the author's scenes.
public static class QuestMapAudit
{
    const string Folder = "Artifacts/MapAudit";
    static readonly Regex Props = new Regex(@"(?:^|[ _-])(chair|bench|table|stool|cabinet|food|bowl|plate|vase|pot|shelf|bed|crate|bin|bottle|basket|barrel|planter|carpet|rug|seat|kiosk|statue|stair|lantern|lamp post)(?:$|[ _0-9-])", RegexOptions.IgnoreCase);
    static readonly Regex Walls = new Regex(@"(?:^|[ _-])(wall|fence|railing|balustrade|barrier)(?:$|[ _0-9-])", RegexOptions.IgnoreCase);
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent)+"/"+t.name : t.name;
    static string sceneName;
    static StreamWriter issues, summary;
    static void Note(string kind, Transform t, string message) =>
        issues.WriteLine($"{sceneName}\t{kind}\t{PathOf(t)}\t{t.position:F3}\t{message}");

    [MenuItem("Tools/FYP2/Run scene physics audit")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !Application.isBatchMode && Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(s => s.isDirty || string.IsNullOrEmpty(s.path)))
            throw new InvalidOperationException("Save all open scenes and leave Play mode before the audit.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory(Folder);
        try
        {
            using (issues = new StreamWriter(Folder+"/review.tsv"))
            using (summary = new StreamWriter(Folder+"/scenes.tsv"))
            {
                issues.WriteLine("scene\tcheck\tpath\tposition\tobservation");
                summary.WriteLine("scene\tobjects\tcolliders\tprops\twalls\tgrabs\tterrain\ttriangles\tspawn ground distance (m)");
                foreach (var info in EditorBuildSettings.scenes.Where(s=>s.enabled))
                {
                    var scene = EditorSceneManager.OpenScene(info.path, OpenSceneMode.Single);
                    sceneName = scene.name;
                    var roots = scene.GetRootGameObjects();
                    var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                    if (module) { module.malayArea.SetActive(true); module.chineseArea.SetActive(true); }
                    Physics.SyncTransforms();
                    Scan(roots);
                    if (module) ScanRoutes(module);
                    // Discard the temporary probes, open doors and track visibility changes.
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            Debug.Log("[MapAudit] Completed. See " + System.IO.Path.GetFullPath(Folder));
        }
        finally
        {
            if (!Application.isBatchMode && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    static bool Ground(Vector3 origin, float max, Transform ignore, out RaycastHit hit)
    {
        hit = default;
        foreach (var h in Physics.RaycastAll(origin,Vector3.down,max,~0,QueryTriggerInteraction.Ignore))
        {
            if (h.collider is CharacterController || h.normal.y < .45f || (ignore && h.collider.transform.IsChildOf(ignore))) continue;
            if (!hit.collider || h.distance < hit.distance) hit = h;
        }
        return hit.collider;
    }

    static void Scan(GameObject[] roots)
    {
        var all = roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        int props=0,walls=0,grabs=0,colliders=0,terrains=0;
        long triangles=0;
        var spawns=new List<string>();
        foreach (var t in all)
        {
            var active=t.gameObject.activeInHierarchy;
            if (t.TryGetComponent<XRGrabInteractable>(out var grab))
            {
                grabs++;
                var body=t.GetComponent<Rigidbody>();
                if (!body || !t.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled && !c.isTrigger))
                    Note("grab",t,"Check body and solid collider, including runtime setup");
                else if(!body.useGravity && !grab.forceGravityOnDetach)
                    Note("gravity",t,"No automatic gravity after release. Verify scripted attachment.");
            }
            if (!active) continue;
            foreach(var col in t.GetComponents<Collider>())
            {
                if (!col.enabled) continue;
                colliders++;
                if (col is MeshCollider mc && !mc.sharedMesh) Note("empty collider",t,"No mesh");
                if (col is CharacterController)
                    spawns.Add(Ground(t.position+Vector3.up*.35f,6,t,out var h)?(h.distance-.35f).ToString("F3"):"no floor");
            }
            if(t.TryGetComponent<Terrain>(out var terrain))
            {
                terrains++;
                if(!t.TryGetComponent<TerrainCollider>(out var tc)||!tc.enabled||tc.terrainData!=terrain.terrainData)
                    Note("terrain",t,"Missing or mismatched terrain collision");
            }
            if (t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && t.TryGetComponent<MeshRenderer>(out var mr) && mr.enabled)
            {
                for(int i=0;i<mf.sharedMesh.subMeshCount;i++)
                    if(mf.sharedMesh.GetTopology(i)==MeshTopology.Triangles)triangles+=mf.sharedMesh.GetIndexCount(i)/3;
            }
            bool wall=Walls.IsMatch(t.name), prop=Props.IsMatch(t.name);
            if(!wall&&!prop || t.GetComponentInParent<Canvas>())continue;
            var meshes=t.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            if(meshes.Length==0)continue;
            Bounds b=meshes[0].bounds;
            foreach(var r in meshes)b.Encapsulate(r.bounds);
            if(wall && b.size.y>.65f && Mathf.Max(b.size.x,b.size.z)>.8f)
            {
                walls++;
                if(!Physics.OverlapBox(b.center,b.extents*.98f,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)
                    .Any(c=>!(c is TerrainCollider) && c.bounds.max.y>b.center.y && c.bounds.min.y<b.center.y))
                    Note("wall",t,"No solid collider across mid-height. Check access before adding one.");
            }
            if(!prop||b.size.magnitude>8f||b.size.magnitude<.055f) continue;
            props++;
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            {
                var p=new Vector3(b.center.x+i*b.extents.x*.74f,b.min.y+.35f,b.center.z+j*b.extents.z*.74f);
                if(!Ground(p,4,t,out var hit))continue;
                float gap=hit.distance-.35f;
                lo=Mathf.Min(lo,gap);hi=Mathf.Max(hi,gap);
            }
            if(float.IsInfinity(lo))Note("support",t,"No separate support hit within 3.65 m");
            else if(lo>.065f||hi<-.12f)Note(lo>0?"gap":"buried",t,$"bounds to collision {lo:F3}..{hi:F3} m");
        }
        summary.WriteLine($"{sceneName}\t{all.Length}\t{colliders}\t{props}\t{walls}\t{grabs}\t{terrains}\t{triangles}\t{string.Join(",",spawns)}");
    }

    static void ScanRoutes(CulturalRoamingModule m)
    {
        using var report=new StreamWriter(Folder+"/routes.tsv");
        using var walks=new StreamWriter(Folder+"/walks.tsv");
        walks.WriteLine("route\tdirection\ttravel (m)\tremaining (m)\tend height (m)\tresult");
        var probe = new GameObject("Temporary walking clearance probe");
        var controller = probe.AddComponent<CharacterController>();
        controller.height=1.75f;
        controller.radius=.16f;
        controller.center=Vector3.up*.875f;
        controller.skinWidth=.02f;
        controller.minMoveDistance=0;
        controller.slopeLimit=45;
        controller.stepOffset=.25f;
        controller.enabled=false;
        ArenaDuel.InstallArenaFloor(GameObject.Find("Ancient Chinese Arena"));
        Physics.SyncTransforms();
        void Walk(string name,Vector3 from,Vector3 to,string direction)
        {
            var span=Vector3.ProjectOnPlane(to-from,Vector3.up);
            probe.transform.position=from+Vector3.up*.06f;
            controller.enabled=true;
            Physics.SyncTransforms();
            int steps=Mathf.CeilToInt(span.magnitude/.025f);
            for(int i=0;i<steps;i++) controller.Move(span/steps-Vector3.up*.025f);
            var end=probe.transform.position;
            controller.enabled=false;
            float gap=Vector3.ProjectOnPlane(to-end,Vector3.up).magnitude;
            string result=gap<.15f && Mathf.Abs(end.y-to.y)<.15f?"OK":"REVIEW";
            walks.WriteLine($"{name}\t{direction}\t{span.magnitude:F2}\t{gap:F3}\t{end.y:F3}\t{result}");
        }
        report.WriteLine("route\tsample\tfloor (m)\tstep (m)\tclearance blockers");
        foreach(var point in new[]{m.hubSpawn,m.chineseSpawn,m.malaySpawn})
        {
            if(!Ground(point.position+Vector3.up*.5f,2,m.origin.transform,out var ground))throw new Exception("Unsupported spawn "+point.name);
            report.WriteLine($"{point.name}\tspawn\t{ground.point.y:F3}\t{ground.point.y-point.position.y:F3}\t{ground.collider.name}");
        }
        void Path(string name,Vector3 start,Vector3 end)
        {
            int count=Mathf.CeilToInt(Vector3.Distance(start,end)/.1f);
            Walk(name,start,end,"in");
            Walk(name,end,start,"out");
            float last=start.y;
            for(int i=0;i<=count;i++)
            {
                var p=Vector3.Lerp(start,end,i/(float)count);
                if(!Ground(p+Vector3.up*.75f,1.6f,null,out var h))
                {
                    report.WriteLine($"{name}\t{i}\t-\t-\tNO FLOOR");
                    continue;
                }
                var blockers=Physics.OverlapCapsule(h.point+Vector3.up*.32f,h.point+Vector3.up*1.56f,.14f,~0,QueryTriggerInteraction.Ignore)
                    .Where(c=>!(c is CharacterController)).Select(c=>c.name).Distinct();
                report.WriteLine($"{name}\t{i}\t{h.point.y:F3}\t{h.point.y-last:F3}\t{string.Join(",",blockers)}");
                last=h.point.y;
            }
        }
        Path("Restaurant front",new Vector3(235.95f,0,15),new Vector3(235.95f,.55f,12.15f));
        Path("Restaurant side",new Vector3(242,0,6.51f),new Vector3(238,.55f,6.51f));
        var door=m.malayArea.GetComponentInChildren<MosqueAutoDoor>();
        var so = new SerializedObject(door);
        foreach(string side in new[]{"first","second"})
        {
            var hinge=(Transform)so.FindProperty(side+"Hinge").objectReferenceValue;
            hinge.localRotation*=Quaternion.Euler(0,so.FindProperty(side+"OpenAngle").floatValue,0);
        }
        Physics.SyncTransforms();
        Path("Mosque open",new Vector3(261.5f,0,14.27f),new Vector3(269,.31f,14.27f));
        Path("Temple left aisle",new Vector3(498,.02f,21),new Vector3(498,.02f,25.75f));
        Path("Temple right aisle",new Vector3(500.6f,.02f,21),new Vector3(500.6f,.02f,25.75f));
        // The rear courtyard wall at z=43 is intentional. Approach from the lamp-lined east side.
        var landing=new Vector3(505,3.2f,44.02f);
        var turn=new Vector3(504.85f,3.24f,44.74f);
        var entrance=new Vector3(501.65f,3.52f,44.74f);
        Path("Pagoda east",new Vector3(511,2.8f,44.02f),landing);
        Path("Pagoda landing",landing,turn);
        Path("Pagoda approach",turn,entrance);
        Path("Pagoda doorway",entrance,new Vector3(501.65f,3.52f,47.43f));
        Path("Arena",new Vector3(535.85f,4.85f,-36.57f),new Vector3(541,6.37f,-36.57f));
    }
}
