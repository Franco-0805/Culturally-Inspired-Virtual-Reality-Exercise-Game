#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FYP2.Shared;
using FYP2.LocalData;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class TaiChiRoutineVerification
    {
        const string Pending="FYP2.RoutineVerification.Pending",Output="Documentation/FYP2/TaiChi";
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        static IEnumerator steps;static int frame;static bool oldBackground,oldLanguage,hadHistory;
        static string history,originalHistory;
        static string oldDatabasePath;static XRDeviceSimulator simulator;
        static readonly List<string> checks=new List<string>();
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        [MenuItem("Tools/FYP2/Verify Tai Chi Stepping Lesson In Play Mode")]
        public static void Run()
        {
            if(steps!=null)throw new InvalidOperationException("Routine verification already running.");
            EditorApplication.isPaused=false;
            if(!EditorApplication.isPlaying)
            {
                if(EditorSceneManager.GetActiveScene().path!=TaiChiSceneBuilder.ScenePath)throw new InvalidOperationException("Open TaiChiPractice first.");
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
            }
            else Begin();
        }
        static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);Begin();}}
        static void Begin(){checks.Clear();history=null;oldBackground=Application.runInBackground;oldLanguage=SessionLanguage.IsChinese;Application.runInBackground=true;frame=-1;steps=Steps();EditorApplication.update+=Tick;}
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||frame==Time.frameCount)return;frame=Time.frameCount;
            try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}
        }
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add("PASS "+name);File.WriteAllLines("Library/FYP2/routine-progress.txt",checks);}
        static IEnumerator Steps()
        {
            double deadline=EditorApplication.timeSinceStartup+30;
            TaiChiPracticeGame g;
            do{g=Object.FindObjectOfType<TaiChiPracticeGame>();if(g&&g.PracticePanel&&g.leftController.model&&g.rightController.model)break;yield return null;}while(EditorApplication.timeSinceStartup<deadline);
            Check(g&&g.PracticePanel,"Practice scene initializes with visible native controllers");
            simulator=Object.FindObjectOfType<XRDeviceSimulator>();Check(simulator,"Native XR Device Simulator is retained");
            var store=g.GetComponent<SessionResultStore>();store.allowCloudSave=false;oldDatabasePath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/GameplayVerification/"+Guid.NewGuid().ToString("N")+"/test.db");history=store.LocalPath;
            Check(g.RoutineCount==6&&Mathf.Abs(g.requiredHoldSeconds-17)<.01f&&Mathf.Abs(g.successDisplaySeconds-2)<.01f&&TaiChiRoutine.NominalSeconds==180,"Six sourced stepping drills have a nominal 180 second route");
            Check(!g.playerRig.GetComponentsInChildren<TunnelingVignetteController>(true).Any(v=>v.isActiveAndEnabled),"Unwanted movement vignette stays disabled");
            CheckBoundary();FYP2ExpansionCapture.Capture();
            SessionLanguage.SetChinese(false);g.flow.BeginPlaying();
            for(int i=0;i<5;i++){Hands(g,false,false);yield return null;}
            Check(g.Stage==PracticeStage.Positioning&&g.PositioningRemaining>1&&!g.leftTarget.gameObject.activeSelf,"The guide first prepares the stance with hand circles hidden");
            float demo=g.PositioningRemaining;g.flow.Pause();
            double until=EditorApplication.timeSinceStartup+.25;while(EditorApplication.timeSinceStartup<until)yield return null;
            Check(Mathf.Abs(demo-g.PositioningRemaining)<.01f,"Pause freezes stance preparation and teacher route");g.flow.Resume();
            deadline=EditorApplication.timeSinceStartup+17;while(g.Stage!=PracticeStage.Matching&&EditorApplication.timeSinceStartup<deadline){Hands(g,false,false);yield return null;}
            Check(g.Stage==PracticeStage.Matching&&g.HeldSeconds==0&&!g.PracticeButton.gameObject.activeSelf,"Following begins automatically without a START button");
            until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until){Hands(g,true,false);yield return null;}
            Check(g.HeldSeconds<.01f,"One hand alone cannot move the route forward");
            until=EditorApplication.timeSinceStartup+.6;while(EditorApplication.timeSinceStartup<until){Hands(g,true,true);yield return null;}
            Check(g.HeldSeconds>.15f,"Both native tracked controllers advance the moving route");
            float earned=g.HeldSeconds;
            until=EditorApplication.timeSinceStartup+.3;while(EditorApplication.timeSinceStartup<until){Hands(g,true,true,false);yield return null;}
            Check(!g.BothTracked&&Mathf.Abs(earned-g.HeldSeconds)<.1f,"Tracking loss freezes the route and preserves earned movement");
            until=EditorApplication.timeSinceStartup+.3;while(EditorApplication.timeSinceStartup<until){Hands(g,false,false);yield return null;}
            earned=g.HeldSeconds;Vector3 stopped=g.leftTarget.position;
            until=EditorApplication.timeSinceStartup+.3;while(EditorApplication.timeSinceStartup<until){Hands(g,false,false);yield return null;}
            Check(Mathf.Abs(earned-g.HeldSeconds)<.01f&&Vector3.Distance(stopped,g.leftTarget.position)<.001f,"Missed targets wait in place instead of advancing on a timer");
            // Hold the controllers still at the starting point: the whole sequence must not pass.
            Vector3 fixedL=g.leftTarget.position,fixedR=g.rightTarget.position;
            until=EditorApplication.timeSinceStartup+3;
            while(EditorApplication.timeSinceStartup<until){Set(g.leftController,"m_LeftControllerState",fixedL,true);Set(g.rightController,"m_RightControllerState",fixedR,true);yield return null;}
            Check(g.CompletedPoses==0&&g.HeldSeconds<g.requiredHoldSeconds,"Static hands cannot complete the entire exercise");
            g.RecenterPose();g.ChangeReach(-.1f);Check(g.reachScale<1,"Reach adjustment remains available");g.ChangeReach(.1f);
            // Recenter from a seated eye height, then restore the standing calibration.
            Head(new Vector3(0,-.4f,0));for(int i=0;i<6;i++)yield return null;g.RecenterPose();
            Check(Mathf.Abs(g.leftTarget.position.y-(g.head.position.y+TaiChiRoutine.Sample(0,0).left.y))<.03f,"Recenter still adapts every trajectory to seated eye height");
            Head(Vector3.zero);for(int i=0;i<6;i++)yield return null;g.RecenterPose();
            float started=g.flow.DurationSeconds;
            var rig=g.guideRoot.GetComponent<TaiChiGuideRig>();Check(rig&&rig.IsConfigured,"Approved rigged Village head demonstrates the routine");
            var teacher=g.guideRoot.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(teacher&&teacher.sharedMaterials.Length==3&&teacher.sharedMaterials.Any(m=>m.shader.name=="FYP2/TaiChi White Cloth")&&teacher.sharedMaterials.Any(m=>m.shader.name=="FYP2/TaiChi Scalp"),"White clothing, preserved skin and uncovered scalp use separate material regions");
            Check(teacher.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),"The reconstructed scalp retains blended skin vertex colors");
            Check(rig.BodyConfigured,"The complete spine, shoulders and leg chains drive the demonstration");
            var hips=g.guideRoot.GetComponentsInChildren<Transform>().First(t=>t.name=="Hips");
            for(int index=0;index<6;index++)
            {
                Check(g.PoseIndex==index,"Movement "+(index+1)+" starts in sequence");
                bool captured=false;Vector3 first=g.leftTarget.position;float travel=0;Vector3 previous=first;
                double nextDiagnostic=0;
                float hipMin=float.PositiveInfinity,hipMax=float.NegativeInfinity,kneeMax=0,handError=0;
                bool havePractice=false,leftWasPlanted=false,rightWasPlanted=false,liftCaptured=false,landCaptured=false;
                Vector3 firstLeft=Vector3.zero,firstRight=Vector3.zero,leftAnchor=Vector3.zero,rightAnchor=Vector3.zero;
                float startFootY=0,footTravel=0,footLift=0,plantSlide=0,footError=0;
                deadline=EditorApplication.timeSinceStartup+45;
                while(g.Stage!=PracticeStage.Success&&EditorApplication.timeSinceStartup<deadline)
                {
                    Hands(g,true,true);travel+=Vector3.Distance(previous,g.leftTarget.position);previous=g.leftTarget.position;
                    hipMin=Mathf.Min(hipMin,hips.position.x);hipMax=Mathf.Max(hipMax,hips.position.x);kneeMax=Mathf.Max(kneeMax,rig.KneeFlexionDegrees);
                    if(g.Stage==PracticeStage.Matching&&g.HeldSeconds>1)
                    {
                        var frame=TaiChiRoutine.Sample(index,g.HeldSeconds/g.requiredHoldSeconds);
                        Vector3 Demo(Vector3 p)=>g.guideRoot.position+new Vector3(p.x,rig.referenceHeight+p.y,-p.z)*rig.demonstrationScale;
                        handError=Mathf.Max(handError,Vector3.Distance(rig.viewLeftHand.position,Demo(frame.left)),Vector3.Distance(rig.viewRightHand.position,Demo(frame.right)));
                    }
                    if(g.Stage==PracticeStage.Matching)
                    {
                        var l=rig.DemonstrationLeftFoot.position;var r=rig.DemonstrationRightFoot.position;
                        Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
                        if(!havePractice){havePractice=true;firstLeft=l;firstRight=r;startFootY=Mathf.Min(l.y,r.y);leftAnchor=l;rightAnchor=r;}
                        footTravel=Mathf.Max(footTravel,Vector3.Distance(Flat(l),Flat(firstLeft)),Vector3.Distance(Flat(r),Flat(firstRight)));
                        footLift=Mathf.Max(footLift,l.y-startFootY,r.y-startFootY);
                        footError=Mathf.Max(footError,Vector3.Distance(l,rig.LeftFootGoal),Vector3.Distance(r,rig.RightFootGoal));
                        if(rig.LeftFootPlanted){if(!leftWasPlanted)leftAnchor=l;else plantSlide=Mathf.Max(plantSlide,Vector3.Distance(Flat(l),Flat(leftAnchor)));}
                        if(rig.RightFootPlanted){if(!rightWasPlanted)rightAnchor=r;else plantSlide=Mathf.Max(plantSlide,Vector3.Distance(Flat(r),Flat(rightAnchor)));}
                        leftWasPlanted=rig.LeftFootPlanted;rightWasPlanted=rig.RightFootPlanted;
                        if((!liftCaptured&&(rig.AppliedFrame.leftFoot.y>.065f||rig.AppliedFrame.rightFoot.y>.065f))||(!landCaptured&&g.TeacherProgress>.94f))
                        {
                            string phase=!liftCaptured?"lift":"land";if(!liftCaptured)liftCaptured=true;else landCaptured=true;
                            FYP2ExpansionCapture.Shot(g.guideRoot.position+new Vector3(.15f,1.07f,-2.65f),Quaternion.LookRotation(g.guideRoot.position+Vector3.up*.88f-(g.guideRoot.position+new Vector3(.15f,1.07f,-2.65f))),43,Output+"/teacher-step-"+(index+1)+"-"+phase+".png");
                        }
                    }
                    if(EditorApplication.timeSinceStartup>=nextDiagnostic)
                    {
                        nextDiagnostic=EditorApplication.timeSinceStartup+1;
                        File.WriteAllText("Library/FYP2/routine-live.txt","Phase="+g.flow.Phase+" stage="+g.Stage+" movement="+g.PoseIndex+" held="+g.HeldSeconds+" tracked="+g.BothTracked+" distance="+Vector3.Distance(g.leftController.transform.position,g.leftTarget.position)+"/"+Vector3.Distance(g.rightController.transform.position,g.rightTarget.position));
                    }
                    if(g.Stage==PracticeStage.Matching&&g.HeldSeconds>3&&!captured)
                    {
                        captured=true;Capture(g,"routine-"+(index+1)+"-en.png");
                        if(index==2){SessionLanguage.SetChinese(true);Capture(g,"routine-3-zh.png");Check(g.StatusText.text.Contains("跟随"),"Dynamic guidance switches to Chinese");SessionLanguage.SetChinese(false);}
                        FYP2ExpansionCapture.Shot(g.guideRoot.position+new Vector3(.12f,1.15f,-2.5f),Quaternion.LookRotation(g.guideRoot.position+Vector3.up*.95f-(g.guideRoot.position+new Vector3(.12f,1.15f,-2.5f))),47,Output+"/teacher-flow-"+(index+1)+".png");
                    }
                    yield return null;
                }
                Check(g.Stage==PracticeStage.Success&&g.CompletedPoses==index+1,"Tracked continuous movement "+(index+1)+" completes once; "+File.ReadAllText("Library/FYP2/routine-live.txt"));
                Check(travel>.18f,"Movement "+(index+1)+" travels through a changing hand path");
                Check(kneeMax>20,"Movement "+(index+1)+" visibly bends the knees: "+kneeMax.ToString("0.0")+" degrees");
                Check(footTravel>.12f&&footLift>.05f,"Drill "+(index+1)+" actually lifts and relocates a foot: horizontal="+footTravel.ToString("0.000")+", lift="+footLift.ToString("0.000")+" metres");
                Check(plantSlide<.035f,"Support feet stay stable in drill "+(index+1)+": planar slide="+plantSlide.ToString("0.000")+" metres");
                Check(footError<.045f,"Leg solving reaches both foot placements in drill "+(index+1)+": error="+footError.ToString("0.000")+" metres");
                Check(handError<.17f,"Movement "+(index+1)+" keeps the teaching hands near their mirrored path: "+handError.ToString("0.000")+" metres");
                float remaining=g.NextPoseInSeconds;
                if(index==0)
                {
                    Vector3 pausedHips=hips.position;g.flow.Pause();until=EditorApplication.timeSinceStartup+.25;while(EditorApplication.timeSinceStartup<until)yield return null;
                    Check(Mathf.Abs(remaining-g.NextPoseInSeconds)<.01f,"Pause freezes feedback countdown");g.flow.Resume();
                    Check(Vector3.Distance(pausedHips,hips.position)<.001f,"Pause freezes the full-body demonstration as well");
                }
                deadline=EditorApplication.timeSinceStartup+6;
                while(g.flow.AcceptsGameplay&&g.PoseIndex==index&&EditorApplication.timeSinceStartup<deadline){Hands(g,false,false);yield return null;}
            }
            Check(g.flow.Phase==SessionPhase.Results&&g.flow.Result.completedStages==6&&g.flow.Result.totalStages==6,"All six movements produce one complete result");
            float measured=g.flow.DurationSeconds-started;
            Check(measured>=178&&measured<210,"Full automatic stepping lesson lasts approximately three minutes: "+measured.ToString("0.0")+" seconds");
            Check(LocalGameDatabase.History().Any(r=>r.sessionId==g.flow.Result.sessionId),"Completed routine is saved locally");
            Capture(g,"routine-results-en.png");SessionLanguage.SetChinese(true);Capture(g,"routine-results-zh.png");
            g.sessionPanel.SecondaryButton.onClick.Invoke();
            Check(g.sessionPanel.BodyText.text.Contains(TaiChiRoutine.Fact(0))&&!g.sessionPanel.BodyText.text.Contains(TaiChiRoutine.Fact(5)),"First review page shows the first three movements");
            g.sessionPanel.SecondaryButton.onClick.Invoke();
            Check(g.sessionPanel.ReviewPage==1&&g.sessionPanel.BodyText.text.Contains(TaiChiRoutine.Fact(5)),"Second review page shows the remaining three movements");
            Capture(g,"routine-review-zh.png");g.sessionPanel.SecondaryButton.onClick.Invoke();
            g.flow.Restart();Check(g.CompletedPoses==0&&g.PoseIndex==0&&g.HeldSeconds==0&&g.flow.Result==null,"Replay resets the six-movement sequence and result");
            g.flow.BeginPlaying();string destination=null;g.flow.PreviewExitOverride=s=>destination=s;g.flow.ReturnToMenu();
            Check(destination=="Main Menu Scence","Return destination is verified without loading Main Menu");
        }
        static void CheckBoundary()
        {
            Check(GameObject.Find(TaiChiBoundarySetup.Group),"Natural boundary group exists");Physics.SyncTransforms();
            foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
            {
                var probe=new GameObject("Temporary collision probe");probe.transform.position=new Vector3(0,.02f,2);
                var cc=probe.AddComponent<CharacterController>();cc.radius=.22f;cc.height=1.65f;cc.center=Vector3.up*.85f;cc.stepOffset=.2f;
                cc.Move(direction*30);
                Check(Mathf.Abs(probe.transform.position.x)<7.1f&&probe.transform.position.z>-5.7f&&probe.transform.position.z<9.7f,"Stone railing blocks CharacterController movement toward "+direction);
                Object.DestroyImmediate(probe);
            }
            foreach(var p in new[]{new Vector3(-8,0,-6),new Vector3(8,0,10),new Vector3(12,0,2),new Vector3(-12,0,2)})
                Check(Physics.Raycast(p+Vector3.up*12,Vector3.down,30),"Ground continues beyond visible terrace at "+p);
        }
        static void Hands(TaiChiPracticeGame g,bool l,bool r,bool tracked=true)
        {
            simulator.leftControllerIsTracked=simulator.rightControllerIsTracked=tracked;
            simulator.leftControllerTrackingState=simulator.rightControllerTrackingState=tracked?(InputTrackingState)3:InputTrackingState.None;
            var field=typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput",Private);field.SetValue(simulator,Enum.ToObject(field.FieldType,0));
            Set(g.leftController,"m_LeftControllerState",g.leftTarget.position+(l?Vector3.zero:Vector3.right),tracked);
            Set(g.rightController,"m_RightControllerState",g.rightTarget.position+(r?Vector3.zero:Vector3.right),tracked);
        }
        static void Set(ActionBasedController controller,string field,Vector3 world,bool tracked)
        {
            var info=typeof(XRDeviceSimulator).GetField(field,Private);var state=(XRSimulatedControllerState)info.GetValue(simulator);
            state.devicePosition=controller.transform.parent.InverseTransformPoint(world);state.deviceRotation=Quaternion.identity;state.trigger=0;state.buttons=0;state.isTracked=tracked;state.trackingState=tracked?3:0;info.SetValue(simulator,state);
            // Editor update and player-loop rates differ. Commit to the actual simulated
            // Input System device as well, so moving-pose input is not left a frame behind.
            string deviceField=field=="m_LeftControllerState"?"m_LeftControllerDevice":"m_RightControllerDevice";
            var device=typeof(XRDeviceSimulator).GetField(deviceField,Private).GetValue(simulator) as UnityEngine.InputSystem.InputDevice;
            if(device!=null)InputState.Change(device,state);
        }
        static void Head(Vector3 p){var f=typeof(XRDeviceSimulator).GetField("m_HMDState",Private);var state=(XRSimulatedHMDState)f.GetValue(simulator);state.devicePosition=state.centerEyePosition=p;f.SetValue(simulator,state);}
        static void Capture(TaiChiPracticeGame g,string name){Canvas.ForceUpdateCanvases();FYP2ExpansionCapture.Shot(g.head.position,g.head.rotation,75,Output+"/"+name);}
        static void Finish(Exception exception)
        {
            EditorApplication.update-=Tick;steps=null;
            try
            {
                SessionLanguage.SetChinese(oldLanguage);Application.runInBackground=oldBackground;
                LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldDatabasePath;
                File.WriteAllText(Output+"/routine-verification.txt",(exception==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+(exception==null?"":"\n"+exception));
                File.WriteAllText("Library/FYP2/routine-progress.txt",(exception==null?"PASS":"FAIL")+"\n"+string.Join("\n",checks)+(exception==null?"":"\n"+exception));
                if(exception!=null)Debug.LogError(exception);else Debug.Log("Three-minute Tai Chi stepping lesson and physical boundary verification passed.");
            }finally{EditorApplication.isPlaying=false;}
        }
    }
}
#endif
