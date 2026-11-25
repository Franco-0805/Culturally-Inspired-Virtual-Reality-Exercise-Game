using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
public static class InstallKapakGame
{
    static T Ensure<T>(GameObject go) where T:Component { var c=go.GetComponent<T>(); return c ? c : Undo.AddComponent<T>(go); }
    [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Auto;}
    static void Auto(){if(!File.Exists("Library/CulturalRoaming/install-kapak.request"))return;File.Delete("Library/CulturalRoaming/install-kapak.request");Install();}
    [MenuItem("Cultural Roaming/Install Axe Throwing")]
    public static void Install()
    {
        try {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes_dst/Cultural Roaming.unity"||EditorApplication.isPlaying)throw new Exception("Open Cultural Roaming in edit mode.");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var area=all.Single(t=>t.name=="Traditional Throwing Area");
            var tables=area.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("Kapak Kecil Table")).ToArray();
            var axes=all.Where(t=>t.name.StartsWith("Axe")&&t.GetComponentsInChildren<MeshRenderer>(true).Length>0&&(!t.parent||!t.parent.name.StartsWith("Axe"))).ToList();
            if(axes.Count<4||tables.Length==0)throw new Exception("Expected at least four axes and a Kapak table.");
            if(axes.Count==4){
                var fifth=UnityEngine.Object.Instantiate(axes[0].gameObject,axes[0].parent);fifth.name="Axe (4)";Undo.RegisterCreatedObjectUndo(fifth,"Add fifth axe");
                var spare=tables.OrderByDescending(r=>r.bounds.center.x).First();
                var b=fifth.GetComponentsInChildren<Renderer>()[0].bounds;
                fifth.transform.position+=new Vector3(spare.bounds.center.x-b.center.x,spare.bounds.max.y+.015f-b.min.y,spare.bounds.center.z-b.center.z);
                axes.Add(fifth.transform);
            }
            var shader=Shader.Find("Sprites/Default");
            const string materialPath="Assets/CulturalRoaming/Materials/Kapak Trajectory.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,materialPath);}
            foreach(var axe in axes){
                // Preserve the user's model transforms and tabletop arrangement.
                var body=Ensure<Rigidbody>(axe.gameObject);
                body.mass=.7f;body.isKinematic=true;body.useGravity=false;body.drag=0;body.angularDrag=.05f;body.maxAngularVelocity=30;
                body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                foreach(var mesh in axe.GetComponentsInChildren<MeshFilter>()){
                    var collider=Ensure<BoxCollider>(mesh.gameObject);
                    collider.center=mesh.sharedMesh.bounds.center;collider.size=mesh.sharedMesh.bounds.size;collider.isTrigger=false;
                }
                var grab=Ensure<KapakAxe>(axe.gameObject);
                grab.trajectoryMaterial=mat;grab.movementType=XRBaseInteractable.MovementType.Kinematic;
                grab.throwOnDetach=false;grab.useDynamicAttach=false;grab.matchAttachPosition=true;grab.matchAttachRotation=true;
                var grip=axe.Find("Axe grip point");
                if(!grip){var gripGo=new GameObject("Axe grip point");Undo.RegisterCreatedObjectUndo(gripGo,"Create axe grip point");grip=gripGo.transform;grip.SetParent(axe,false);}
                var axeBounds=axe.GetComponentsInChildren<Renderer>()[0].bounds;
                // The visible model runs from the handle at -forward to the head at +forward.
                grip.position=axeBounds.center-axe.forward*axeBounds.extents.z*.7f;
                // Rotate the held axe so its head rises in front of the fist.
                grip.localRotation=Quaternion.Euler(60f,0f,0f);
                grab.attachTransform=grip;
                EditorUtility.SetDirty(grip);
                PrefabUtility.RecordPrefabInstancePropertyModifications(grip);
                grab.selectMode=InteractableSelectMode.Single;
                grab.colliders.Clear();grab.colliders.AddRange(axe.GetComponentsInChildren<Collider>());
                EditorUtility.SetDirty(body);EditorUtility.SetDirty(grab);
            }
            foreach(var table in tables){var mesh=table.GetComponent<MeshFilter>();var c=Ensure<MeshCollider>(table.gameObject);c.sharedMesh=mesh.sharedMesh;c.convex=false;EditorUtility.SetDirty(c);}
            var targets=area.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.StartsWith("archery target")).ToArray();
            var motions=new KapakTargetMotion[targets.Length];
            for(int targetIndex=0;targetIndex<targets.Length;targetIndex++){
                var r=targets[targetIndex];
                var collider=Ensure<MeshCollider>(r.gameObject);collider.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;collider.convex=false;
                var target=Ensure<KapakTarget>(r.gameObject);
                var b=r.bounds;target.radius=b.extents.x*.96f;
                // Imported targets face the entrance (-Z); exclude the stand below the circular face.
                var face=new Vector3(b.center.x,b.max.y-target.radius,b.center.z-.12f);
                Physics.SyncTransforms();
                if(collider.Raycast(new Ray(new Vector3(face.x,face.y,b.min.z-1f),Vector3.forward),out var faceHit,b.size.z+2f)) face=faceHit.point;
                target.faceCenter=r.transform.InverseTransformPoint(face);target.faceNormal=r.transform.InverseTransformDirection(Vector3.back);EditorUtility.SetDirty(target);
                var pivot=r.GetComponentInParent<KapakTargetMotion>();
                if(!pivot){
                    var pivotGo=new GameObject("Kapak Target Pivot - "+r.name);
                    Undo.RegisterCreatedObjectUndo(pivotGo,"Make knockdown target pivot");
                    pivotGo.transform.SetParent(area,false);
                    pivotGo.transform.position=new Vector3(b.center.x,b.min.y,b.center.z);
                    Undo.SetTransformParent(r.transform,pivotGo.transform,"Parent target to knockdown pivot");
                    pivot=Undo.AddComponent<KapakTargetMotion>(pivotGo);
                }
                var targetBody=Ensure<Rigidbody>(pivot.gameObject);
                targetBody.isKinematic=true;targetBody.useGravity=false;
                targetBody.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                pivot.target=target;EditorUtility.SetDirty(pivot);
                motions[targetIndex]=pivot;
            }
            var challenge=Ensure<KapakChallenge>(area.gameObject);
            challenge.targets=motions;
            challenge.axes=axes.Select(a=>a.GetComponent<KapakAxe>()).ToArray();
            EditorUtility.SetDirty(challenge);
            var module=all.Select(t=>t.GetComponent<CulturalRoamingModule>()).First(m=>m);
            // The Starter Assets ray prefab leaves selected objects at the hit point.
            // Force grab brings a ray-selected axe to the controller, like the can pickup.
            foreach(var ray in module.origin.GetComponentsInChildren<XRRayInteractor>(true))
                if(ray.name=="Ray Interactor"){
                    ray.useForceGrab=true;PrefabUtility.RecordPrefabInstancePropertyModifications(ray);EditorUtility.SetDirty(ray);
                }
            var instructions=Ensure<KapakInstructions>(area.gameObject);
            instructions.playerCamera=module.origin.Camera;instructions.tables=tables;EditorUtility.SetDirty(instructions);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Library/CulturalRoaming/install-kapak.txt","SUCCESS\nAxes: "+axes.Count+"\nTargets: "+targets.Length+"\nTables: "+tables.Length+"\nMoving targets: "+motions.Length+"\nCamera: "+instructions.playerCamera.name+"\nRay force grab: "+string.Join(",",module.origin.GetComponentsInChildren<XRRayInteractor>(true).Where(r=>r.name=="Ray Interactor").Select(r=>r.useForceGrab.ToString())));
        } catch(Exception e){File.WriteAllText("Library/CulturalRoaming/install-kapak.txt",e.ToString());Debug.LogException(e);}
    }
}
