using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// Opt-in integration smoke test. All test movement happens only in Play mode.
[InitializeOnLoad]
public static class VerifyKapakGame
{
    const string Flag="KapakSmokeRunning";
    static int phase;
    static double next;
    static KapakAxe axe;
    static XRDirectInteractor hand;
    static XRRayInteractor ray;
    static KapakInstructions instructions;
    static KapakChallenge challenge;
    static KapakTargetMotion knockedTarget;
    static Vector3 targetPositionBeforeMove;
    static Vector3 stuckWorldPosition, stuckLocalPosition;
    static Vector3 start;
    static int moves;
    static string report;
    static VerifyKapakGame(){EditorApplication.update+=Tick;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);report+="PASS "+message+"\n";}
    static void Tick()
    {
        if(EditorApplication.isCompiling)return;
        if(!EditorApplication.isPlaying){
            if(File.Exists("Library/CulturalRoaming/test-kapak.request")&&!EditorApplication.isPlayingOrWillChangePlaymode){
                File.Delete("Library/CulturalRoaming/test-kapak.request");SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
            }
            return;
        }
        if(!SessionState.GetBool(Flag,false)||EditorApplication.timeSinceStartup<next)return;
        try{
            if(phase==0){phase=1;next=EditorApplication.timeSinceStartup+3;return;}
            if(phase==1){
                var axes=UnityEngine.Object.FindObjectsOfType<KapakAxe>(true);Check(axes.Length==5,"Five configured axes");axe=axes[0];
                var module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                module.malayArea.SetActive(true);module.hubArea.SetActive(false);module.enabled=false;
                instructions=UnityEngine.Object.FindObjectOfType<KapakInstructions>();Check(instructions!=null,"Proximity instructions installed");
                challenge=UnityEngine.Object.FindObjectOfType<KapakChallenge>();
                Check(challenge&&challenge.targets.Length==3,"Three target movement controllers installed");
                Check(!challenge.MovingPhase&&!challenge.targets.Any(t=>t.IsMoving),"Targets stand still for first throw");
                var camera=instructions.playerCamera;start=instructions.tables[0].bounds.center+new Vector3(0,1.3f,-1.6f);
                module.origin.transform.position+=start-camera.transform.position;
                hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First();
                foreach(var r in module.origin.GetComponentsInChildren<XRRayInteractor>(true))r.enabled=false;
                ray=module.origin.GetComponentsInChildren<XRRayInteractor>(true).First(r=>r.name=="Ray Interactor");
                hand.gameObject.SetActive(true);hand.enabled=true;
                phase=2;next=EditorApplication.timeSinceStartup+2;return;
            }
            if(phase==2){
                if(!instructions.IsVisible)instructions.Show();
                Check(instructions.IsVisible,"Instructions are available near table");
                CapturePanel();
                instructions.transform.Find("Axe Throwing Instructions/Start Throwing").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(!instructions.IsVisible&&instructions.Acknowledged,"Start button dismisses instructions");
                ray.enabled=true;
                ray.transform.parent.position+=axe.transform.position-new Vector3(0,0,1.2f)-ray.transform.position;
                Check(axe.IsSelectableBy(ray),"Controller ray can select axe");
                ray.StartManualInteraction((IXRSelectInteractable)axe);
                phase=20;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(phase==20){
                Check(axe.isSelected&&axe.PreviewVisible,"Ray grip picks up axe and shows trajectory");
                var axeCenter=axe.GetComponentsInChildren<Renderer>()[0].bounds.center;
                report+="Ray snap diagnostics: force="+ray.useForceGrab+" axe="+axeCenter+" ray="+ray.transform.position+" attach="+ray.GetAttachTransform(axe).position+"\n";
                Check(Vector3.Distance(axeCenter,ray.transform.position)<.6f,"Ray-selected axe snaps to controller hand");
                var grip=axe.transform.Find("Axe grip point");
                Check(grip && Vector3.Dot(grip.position-axeCenter,axe.transform.forward)<-.08f,"Hand grips the handle instead of axe centre");
                Check(Vector3.Dot(axe.transform.forward,ray.transform.up)>.55f,"Held axe head angles upward in front of hand");
                var visuals=UnityEngine.Object.FindObjectOfType<ControllerHandVisuals>();
                var handMesh=visuals ? visuals.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Right Virtual Hand"||t.name=="Left Virtual Hand") : null;
                report+="Hand visual diagnostics: component="+(visuals!=null)+" mesh="+(handMesh!=null)+" renderers="+(handMesh?string.Join(",",handMesh.GetComponentsInChildren<Renderer>(true).Select(r=>r.name+":"+r.enabled+":"+r.bounds)):"none")+"\n";
                CaptureHeldPose();
                var preview=axe.GetComponentInChildren<LineRenderer>();
                var visual=axe.GetComponentsInChildren<Renderer>().First(r=>r is MeshRenderer);
                Check(preview.GetPosition(0).y >= visual.bounds.max.y-.015f,"Trajectory starts above the axe");
                Check(preview.positionCount>2 && Vector3.Dot(preview.GetPosition(2)-preview.GetPosition(0),Vector3.ProjectOnPlane(ray.transform.forward,Vector3.up).normalized)>0,"Trajectory points forward from axe");
                ray.EndManualInteraction();ray.enabled=false;
                phase=21;next=EditorApplication.timeSinceStartup+.25;return;
            }
            if(phase==21){
                axe.ResetToTable();
                hand.transform.position=axe.transform.position;hand.StartManualInteraction((IXRSelectInteractable)axe);
                phase=3;next=EditorApplication.timeSinceStartup+.3;return;
            }
            if(phase==3){
                Check(axe.isSelected,"Direct hand can grab axe");Check(axe.PreviewVisible,"Held axe displays trajectory");
                phase=4;moves=0;
            }
            if(phase==4){
                hand.transform.position+=new Vector3(0,.015f,.07f);moves++;
                if(moves<12){next=EditorApplication.timeSinceStartup+.02;return;}
                hand.EndManualInteraction();phase=5;next=EditorApplication.timeSinceStartup+.15;return;
            }
            if(phase==5){
                Check(!axe.PreviewVisible,"Trajectory hides on release");Check(axe.InFlight&&!axe.GetComponent<Rigidbody>().isKinematic,"Release starts physical throw");
                Check(!challenge.MovingPhase,"First axe flies toward still targets");
                Check(axe.GetComponent<Rigidbody>().velocity.magnitude>1,"Hand movement supplies release velocity");
                var target=UnityEngine.Object.FindObjectsOfType<KapakTarget>().First();
                knockedTarget=target.GetComponentInParent<KapakTargetMotion>();
                var face=target.transform.TransformPoint(target.faceCenter);
                var body=axe.GetComponent<Rigidbody>();
                axe.transform.rotation=Quaternion.identity;
                axe.transform.position+=face-Vector3.forward*1.2f-body.worldCenterOfMass;
                body.velocity=Vector3.forward*8;body.angularVelocity=Vector3.zero;body.useGravity=false;
                typeof(KapakAxe).GetField("previousFlightCenter",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(axe,body.worldCenterOfMass);
                Physics.SyncTransforms();phase=6;next=EditorApplication.timeSinceStartup+.5;return;
            }
            if(phase==6){
                Check(axe.Stuck&&axe.GetComponent<Rigidbody>().isKinematic,"Thrown axe sticks on target face");
                Check(axe.transform.IsChildOf(knockedTarget.transform)&&knockedTarget.IsDown,"Hit knocks target backward with axe attached");
                stuckWorldPosition=axe.transform.position;
                stuckLocalPosition=axe.transform.localPosition;
                Check(Vector3.Distance(axe.GetComponentInChildren<MeshRenderer>().bounds.center,knockedTarget.target.transform.TransformPoint(knockedTarget.target.faceCenter))<1f,"Axe is visibly placed on target face");
                CaptureTarget("Kapak-Target-Down");
                Check(!instructions.IsVisible,"Acknowledged instructions stay closed");
                phase=7;next=EditorApplication.timeSinceStartup+2.9;return;
            }
            if(phase==7){
                Check(challenge.MovingPhase,"Targets move after first throw");
                Check(knockedTarget.RelocationCount==1&&!knockedTarget.IsDown,"Knocked target rises at a new position");
                Check(axe.Stuck&&axe.transform.IsChildOf(knockedTarget.transform)&&Vector3.Distance(axe.transform.localPosition,stuckLocalPosition)<.001f,"Axe remains attached in target local space");
                Check(Vector3.Distance(axe.transform.position,stuckWorldPosition)>.01f,"Axe moves with target relocation");
                CaptureTarget("Kapak-Target-Recovered");
                targetPositionBeforeMove=challenge.targets.First(t=>t!=knockedTarget).transform.position;
                phase=8;next=EditorApplication.timeSinceStartup+.5;return;
            }
            if(phase==8){
                Check(Vector3.Distance(targetPositionBeforeMove,challenge.targets.First(t=>t!=knockedTarget).transform.position)>.01f,"Targets travel sideways within their lanes");
                axe.ResetToTable();Check(!axe.Stuck&&!axe.InFlight,"Axe can reset to its table pose");
                File.WriteAllText("Library/CulturalRoaming/test-kapak.txt","SUCCESS\n"+report);Finish();
            }
        }catch(Exception e){File.WriteAllText("Library/CulturalRoaming/test-kapak.txt",report+"FAIL "+e);Finish();}
    }
    static void CaptureTarget(string name){
        var c=new GameObject("Temporary Target Preview").AddComponent<Camera>();
        var center=knockedTarget.target.GetComponent<Renderer>().bounds.center;
        c.transform.position=center+new Vector3(3f,2f,-6f);c.transform.LookAt(center);c.orthographic=true;c.orthographicSize=2.3f;
        c.nearClipPlane=.01f;c.farClipPlane=30f;
        var rt=new RenderTexture(1000,800,24);var previous=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1000,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,800),0,0);tex.Apply();
        File.WriteAllBytes("Artifacts/CulturalRoaming/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    static void CaptureHeldPose(){
        var c=new GameObject("Temporary Axe Grip Preview").AddComponent<Camera>();
        var center=ray.transform.position+ray.transform.up*.16f+ray.transform.forward*.08f;
        c.transform.position=center+new Vector3(.25f,1.0f,-.35f);
        c.transform.LookAt(center);c.orthographic=true;c.orthographicSize=.46f;c.nearClipPlane=.01f;c.farClipPlane=30;
        var rt=new RenderTexture(1000,800,24);var previous=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1000,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,800),0,0);tex.Apply();
        File.WriteAllBytes("Artifacts/CulturalRoaming/Axe-Held-Grip.png",tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    static void CapturePanel(){
        var panel=instructions.transform.Find("Axe Throwing Instructions");
        var c=new GameObject("Temporary Instructions Preview").AddComponent<Camera>();
        c.transform.SetPositionAndRotation(panel.position-panel.forward*1.5f,panel.rotation);c.fieldOfView=36;c.nearClipPlane=.01f;c.farClipPlane=100;
        var rt=new RenderTexture(1200,900,24);var previous=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1200,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,900),0,0);tex.Apply();
        File.WriteAllBytes("Artifacts/CulturalRoaming/Kapak-Instructions.png",tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    static void Finish(){SessionState.SetBool(Flag,false);EditorApplication.isPlaying=false;}
}
