#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FYP2.Editor
{
    public static class ForestParkVerification
    {
        const string Output="Documentation/FYP2/CulturalHub";
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before auditing the park.");
            if(EditorSceneManager.GetActiveScene().path!=CulturalHubBuilder.ScenePath)throw new InvalidOperationException("Open the reference forest hub first.");
            var hub=Object.FindObjectOfType<CulturalHubController>();
            var trees=Object.FindObjectsOfType<Transform>().Where(t=>t.name.StartsWith("Forest conifer ")).ToArray();
            if(!hub||hub.portals.Length!=6||trees.Length<40||trees.Length>230||Object.FindObjectOfType<Terrain>())throw new InvalidOperationException("Six-entry forest hub structure is invalid.");
            var missing=Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported)).Select(r=>r.name).ToArray();
            if(missing.Length>0)throw new InvalidOperationException("Unsupported or missing material: "+string.Join(", ",missing));
            Physics.SyncTransforms();
            foreach(var portal in hub.portals)if(!Physics.Raycast(portal.returnSpawn.position+Vector3.up,Vector3.down,2))throw new InvalidOperationException("No return landing: "+portal.gameId);
            var plan=ReadWalkingPlan();
            var ground=GameObject.Find("Sculpted continuous woodland ground").GetComponent<MeshCollider>();int samples=0;
            foreach(var route in plan.routes)for(int i=0;i<route.points.Length;i++)
            {
                var floor=route.points[i]+Vector3.up*.09f;
                var forward=(route.points[Mathf.Min(i+1,route.points.Length-1)]-route.points[Mathf.Max(0,i-1)]).normalized;
                var across=Vector3.Cross(Vector3.up,forward).normalized;
                foreach(float offset in new[]{-.3f,0,.3f})
                {
                    var point=floor+across*route.width*offset;
                    if(!Physics.Raycast(point+Vector3.up*.75f,Vector3.down,out var hit,1)||Mathf.Abs(hit.point.y-floor.y)>.13f)throw new InvalidOperationException("Walking floor is missing/obstructed on "+route.name+" at "+point+"; hit="+(hit.collider?hit.collider.name:"none")+" y="+hit.point.y);
                    if(ground.Raycast(new Ray(point+Vector3.up*2,Vector3.down),out var earth,5)&&earth.point.y>floor.y-.18f)throw new InvalidOperationException("Terrain intersects or approaches boards: "+route.name+" at "+point+" earth="+earth.point.y);
                }
                var blocked=Physics.OverlapCapsule(floor+Vector3.up*.4f,floor+Vector3.up*1.55f,.22f,~0,QueryTriggerInteraction.Ignore).Where(c=>!c.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()).ToArray();
                if(blocked.Length>0)throw new InvalidOperationException("Player clearance blocked: "+route.name+" at "+floor+" by "+string.Join(", ",blocked.Select(c=>c.name)));
                if(i+1<route.points.Length){var delta=route.points[i+1]-route.points[i];if(Mathf.Atan2(Mathf.Abs(delta.y),new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg>12)throw new InvalidOperationException("Walking grade exceeds 12 degrees.");}
                samples++;
            }
            int moves=WalkWithRealController(plan);int fences=CheckFenceVolumes();var joints=CheckJoinery();
            var sign=GameObject.Find("Welcome desk").transform;var toward=Vector3.ProjectOnPlane(sign.position-hub.entranceSpawn.position,Vector3.up).normalized;
            if(Vector3.Dot(sign.forward,toward)<.995f)throw new InvalidOperationException("Welcome does not face the entrance spawn.");
            if(Vector3.Dot(sign.position-hub.entranceSpawn.position,hub.entranceSpawn.right)>-3)throw new InvalidOperationException("Welcome is not left of spawn.");
            if(Mathf.Abs(Vector3.Dot(sign.right,Vector3.forward))<.99f)throw new InvalidOperationException("Welcome kiosk has not been rotated lengthwise.");
            var backing=GameObject.Find("Solid Welcome display backing");var local=backing.transform.InverseTransformPoint(sign.position);
            if(local.z>=-backing.GetComponent<BoxCollider>().size.z*.5f-.015f)throw new InvalidOperationException("Welcome graphics are occluded by their physical backing.");
            Directory.CreateDirectory(Output);
            FYP2ExpansionCapture.Shot(hub.entranceSpawn.position+Vector3.up*1.65f,hub.entranceSpawn.rotation,80,Output+"/forest-01-entry.png");
            FYP2ExpansionCapture.Shot(new Vector3(-1,2.4f,-4.8f),Quaternion.Euler(0,24,0),80,Output+"/forest-02-attractions.png");
            FYP2ExpansionCapture.Shot(new Vector3(0,32,-24),Quaternion.LookRotation(new Vector3(0,1,6)-new Vector3(0,32,-24)),58,Output+"/forest-03-overview.png");
            Portrait();
            var eye=hub.entranceSpawn.position+Vector3.up*1.65f;
            FYP2ExpansionCapture.Shot(eye,Quaternion.LookRotation(sign.position-eye),75,Output+"/forest-04-welcome-left.png");
            FYP2ExpansionCapture.Shot(new Vector3(-3.3f,2.9f,-5.7f),Quaternion.LookRotation(new Vector3(-8,3.4f,0)-new Vector3(-3.3f,2.9f,-5.7f)),65,Output+"/forest-05-wau-joinery.png");
            FYP2ExpansionCapture.Shot(new Vector3(-2.7f,2.5f,8.3f),Quaternion.LookRotation(new Vector3(-7.4f,3.8f,12.6f)-new Vector3(-2.7f,2.5f,8.3f)),65,Output+"/forest-06-silat-joinery.png");
            File.WriteAllText(Output+"/forest-verification.txt","PASS\n"+DateTime.Now.ToString("s")+"\nConifers: "+trees.Length+"\nSix entries, including Silat and Cultural Free Roaming.\nWalking support/terrain/clearance/grade samples: "+samples+"\nActual CharacterController movement steps: "+moves+"\nSideways railing collision checks: "+fences+"\nJoinery: "+joints+"\nWelcome is lengthwise left of spawn and faces the player; all return landings supported; supported materials.\nHeadset frame time, tracking and comfort require hardware acceptance.\n");
        }
        static CulturalHubBuilder.WalkingPlan ReadWalkingPlan() =>
            JsonUtility.FromJson<CulturalHubBuilder.WalkingPlan>(File.ReadAllText(Output+"/walking-plan.json"));

        public static void VerifyHeadsetRefinements()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before auditing the park.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save open scenes before auditing the park.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            const string resultPath="Library/FYP2/headset-park-verification.txt";
            try
            {
                if(SceneManager.GetActiveScene().path!=CulturalHubBuilder.ScenePath||SceneManager.sceneCount>1)
                    EditorSceneManager.OpenScene(CulturalHubBuilder.ScenePath,OpenSceneMode.Single);
                var hub=Object.FindObjectOfType<CulturalHubController>();
                var enabledScenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>Path.GetFileNameWithoutExtension(s.path)).ToArray();
                if(hub.portals.Length!=6||!hub.portals.All(p=>enabledScenes.Contains(p.sceneName))||
                   hub.portals.Single(p=>p.gameId==SceneTravel.CulturalRoamingPortalId).sceneName!=SceneTravel.CulturalRoamingScene)
                    throw new InvalidOperationException("Park portals and enabled build scenes do not match: "+
                        string.Join(", ",hub.portals.Select(p=>p.sceneName))+" vs "+string.Join(", ",enabledScenes));
                var floor=Object.FindObjectsOfType<Collider>().Where(CulturalHubBuilder.IsWalkingSurface).ToArray();
                Physics.SyncTransforms();
                var landingCount=0;
                foreach(var spawn in hub.portals.Select(p=>p.returnSpawn).Prepend(hub.entranceSpawn))
                {
                    if(!CulturalHubBuilder.TryFindWalkableFloor(floor,spawn.position,out float height)||
                       Mathf.Abs(spawn.position.y-height-.035f)>.006f)
                        throw new InvalidOperationException("Incorrect spawn support: "+spawn.parent.name+" at "+spawn.position);
                    landingCount++;
                }
                var plan=ReadWalkingPlan();
                var patches=floor.OfType<BoxCollider>().Where(c=>c.name.EndsWith(" join",StringComparison.Ordinal)).ToArray();
                if(patches.Length!=2*(plan.routes.Length-1))
                    throw new InvalidOperationException("Some branch joins have no continuous support.");
                var forwardMoves=WalkWithRealController(plan,hub.rig.GetComponent<CharacterController>());
                foreach(var route in plan.routes)Array.Reverse(route.points);
                var reverseMoves=WalkWithRealController(plan,hub.rig.GetComponent<CharacterController>());
                var railChecks=CheckFenceVolumes();
                File.WriteAllText(resultPath,"PASS\n"+DateTime.Now.ToString("s")+
                    $"\nEnabled portals: 6\nSupported landings: {landingCount}\nSolid branch joins: {patches.Length}"+
                    $"\nCharacterController movement steps: {forwardMoves} forwards, {reverseMoves} backwards"+
                    $"\nRail collisions: {railChecks}\n{CheckJoinery()}\n");
            }
            catch(Exception error)
            {
                File.WriteAllText(resultPath,"FAIL\n"+error);
                throw;
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
        static string CheckJoinery()
        {
            // Audit rendered geometry bounds at every beam end and ray-test real roof triangles above columns.
            var columns=Object.FindObjectsOfType<MeshFilter>().Where(f=>f.name=="Roof bearing column").ToArray();
            if(columns.Length!=17)throw new InvalidOperationException("Expected 17 bearing columns across the four timber structures, got "+columns.Length);
            float maxGap=0;
            foreach(var column in columns)
            {
                var frame=column.transform.parent;var roof=frame.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Malay carved timber canopy");
                var point=column.transform.localPosition;float contact=CulturalHubBuilder.RoofUnderside(frame,roof.transform,point.x,point.z);
                var mesh=column.sharedMesh;var top=frame.InverseTransformPoint(column.transform.TransformPoint(new Vector3(mesh.bounds.center.x,mesh.bounds.max.y,mesh.bounds.center.z))).y;
                float gap=contact-top;maxGap=Mathf.Max(maxGap,gap);if(gap>.008f||gap<-.10f)throw new InvalidOperationException("Column does not bear roof at "+frame.name+": gap "+gap);
            }
            var posts=Object.FindObjectsOfType<BoxCollider>().Where(c=>c.name=="Joined fence bearing post").ToArray();
            var beams=Object.FindObjectsOfType<MeshFilter>().Where(f=>f.name=="Boardwalk handrail"||f.name=="Terrace edge timber rail"||f.name=="Woodland outer fence").ToArray();
            int ends=0;
            foreach(var beam in beams)foreach(int side in new[]{-1,1})
            {
                var point=beam.transform.TransformPoint(new Vector3(0,0,side*.5f));
                if(!posts.Any(p=>Vector3.Distance(p.ClosestPoint(point),point)<.025f))throw new InvalidOperationException("Unsupported railing end at "+point+" on "+beam.name);
                ends++;
            }
            return columns.Length+" roof-to-column contacts (max air gap "+maxGap.ToString("F4")+"m); "+ends+" railing ends seated in "+posts.Length+" bearing posts.";
        }
        static CharacterController Probe(CharacterController template=null)
        {
            var go=new GameObject("Temporary navigation collision probe");var controller=go.AddComponent<CharacterController>();controller.height=1.65f;
            controller.radius=template?template.radius:.2f;
            controller.skinWidth=template?template.skinWidth:.015f;controller.stepOffset=template?template.stepOffset:.18f;controller.slopeLimit=template?template.slopeLimit:35;
            controller.center=Vector3.up*(.825f+(template?template.skinWidth:0));
            controller.minMoveDistance=template?template.minMoveDistance:0;
            foreach(var native in Object.FindObjectsOfType<CharacterController>())if(native!=controller)Physics.IgnoreCollision(controller,native,true);return controller;
        }
        static int WalkWithRealController(CulturalHubBuilder.WalkingPlan plan,CharacterController template=null)
        {
            var probe=Probe(template);int count=0;
            try
            {
                foreach(var route in plan.routes)
                {
                    probe.enabled=false;probe.transform.position=route.points[0]+Vector3.up*.12f;probe.enabled=true;Physics.SyncTransforms();
                    for(int i=1;i<route.points.Length;i++)
                    {
                        var target=route.points[i];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new Vector2(probe.transform.position.x,probe.transform.position.z),new Vector2(target.x,target.z))/.12f));
                        for(int j=0;j<steps;j++){var delta=(target-probe.transform.position)/(steps-j);delta.y=-.045f;probe.Move(delta);count++;}
                        if(Vector2.Distance(new Vector2(probe.transform.position.x,probe.transform.position.z),new Vector2(target.x,target.z))>.17f)throw new InvalidOperationException("CharacterController cannot traverse "+route.name+" toward "+target+"; stopped at "+probe.transform.position);
                        if(Mathf.Abs(probe.transform.position.y-(target.y+.09f))>.17f)throw new InvalidOperationException("CharacterController sinks/falls on "+route.name+" at "+probe.transform.position+" expected "+target);
                    }
                }
            }
            finally{Object.DestroyImmediate(probe.gameObject);}return count;
        }
        static int CheckFenceVolumes()
        {
            var rails=Object.FindObjectsOfType<BoxCollider>().Where(c=>c.name=="Solid timber railing volume").ToArray();if(rails.Length<40)throw new InvalidOperationException("Continuous solid rails missing.");
            var probe=Probe();int count=0;
            try
            {
                for(int i=0;i<rails.Length;i+=Mathf.Max(1,rails.Length/14))
                {
                    var rail=rails[i];var side=rail.transform.right;var start=rail.transform.position+side*.8f-Vector3.up*.50f;
                    probe.enabled=false;probe.transform.position=start;probe.enabled=true;Physics.SyncTransforms();probe.Move(-side*1.6f);
                    if(Vector3.Dot(probe.transform.position-rail.transform.position,side)<.14f)throw new InvalidOperationException("Player can pass through rail "+rail.transform.position);count++;
                }
            }
            finally{Object.DestroyImmediate(probe.gameObject);}return count;
        }
        static void Portrait()
        {
            var go=new GameObject("Temporary reference comparison camera");var camera=go.AddComponent<Camera>();camera.transform.SetPositionAndRotation(CulturalHubBuilder.ReferenceViewPosition,CulturalHubBuilder.ReferenceViewRotation);camera.fieldOfView=52;camera.farClipPlane=180;
            var target=new RenderTexture(1002,1452,24);camera.targetTexture=target;camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(1002,1452,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1002,1452),0,0);image.Apply();File.WriteAllBytes(Output+"/ReferenceLayout/unity-reference-comparison.png",image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;
            Object.DestroyImmediate(image);Object.DestroyImmediate(target);Object.DestroyImmediate(go);
        }
    }
}
#endif
