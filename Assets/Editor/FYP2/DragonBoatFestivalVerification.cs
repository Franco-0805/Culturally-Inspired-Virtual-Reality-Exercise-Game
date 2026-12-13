#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Dragon;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonBoatFestivalVerification
    {
        const string Pending="FYP2.DragonFestivalVerification.Pending",Output="Documentation/FYP2/DragonBoat";
        const string FullChampionship="FYP2.DragonFestivalVerification.FullChampionship";
        static IEnumerator steps;static int lastFrame;static string oldPath;static bool oldBackground,oldLanguage;
        static readonly List<string> checks=new List<string>();
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run()
        {
            if(steps!=null)throw new InvalidOperationException("Dragon verification already running.");
            if(!EditorApplication.isPlaying){var scene=EditorSceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;return;}Begin();
        }
        public static void RunChampionship()
        {
            SessionState.SetBool(FullChampionship,true);
            Run();
        }
        static void OnPlay(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);Begin();}}
        static void Begin(){checks.Clear();oldPath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/DragonVerification/"+Guid.NewGuid().ToString("N")+"/test.db");oldBackground=Application.runInBackground;oldLanguage=SessionLanguage.IsChinese;Application.runInBackground=true;steps=Steps();lastFrame=-1;EditorApplication.update+=Tick;}
        static void Tick(){EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}}
        static void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add("PASS "+label);Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/verification-progress.txt",checks);}
        static IEnumerator Wait(Func<bool> ready,float seconds=20){double end=EditorApplication.timeSinceStartup+seconds;while(!ready()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException("Dragon phase initialization timed out.");yield return null;}}
        static Button FindButton(string name)=>Object.FindObjectsOfType<Button>().First(b=>b.name==name&&b.isActiveAndEnabled);
        static void Click(string name,Camera camera)
        {
            var b=FindButton(name);Canvas.ForceUpdateCanvases();var rect=(RectTransform)b.transform;var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var results=new List<RaycastResult>();EventSystem.current.RaycastAll(data,results);
            Check(results.Any(r=>r.gameObject==b.gameObject||r.gameObject.transform.IsChildOf(b.transform)),"Visible world-space UI raycast reaches "+name);ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        static IEnumerator Steps()
        {
            VerifyPaddleGrip();
            var wait=Wait(()=>Object.FindObjectOfType<DragonBoatFestival>()&&Object.FindObjectsOfType<Button>().Any(b=>b.name=="Drumming mode"));while(wait.MoveNext())yield return null;
            var game=Object.FindObjectOfType<DragonBoatFestival>();var camera=game.head.GetComponent<Camera>();var owner=LocalGameDatabase.CreateProfile("Dragon test player");
            var simulator=DragonHudVerification.IsolateSimulator();
            foreach(var controller in Object.FindObjectsOfType<ActionBasedController>()){controller.enableInputTracking=false;controller.enabled=false;}
            SessionLanguage.SetChinese(false);yield return null;
            Check(!UnityEngine.XR.XRSettings.isDeviceActive,"Simulator test has no competing live OpenXR headset");
            var guide = game.GetComponentInChildren<DragonBoatQuayGuide>();
            Check(guide && guide.GetComponentInChildren<SkinnedMeshRenderer>() &&
                game.gameObject.scene.GetRootGameObjects().Any(root=>root.name=="china comp"&&!root.activeSelf),
                "The Dragon Boat quay activates the standing rigged guide in place of the legacy merchant");
            var guideBones = guide.GetComponentsInChildren<Transform>();
            float ankleY = guideBones.Where(bone => bone.name == "Foot_L" || bone.name == "Foot_R").Average(bone => bone.position.y);
            float guideHeadY = guideBones.First(bone => bone.name == "Head").position.y;
            Check(Mathf.Abs(guideHeadY - ankleY - 1.397f) < .06f &&
                Mathf.Abs(ankleY - guide.transform.position.y - .09f) < .025f,
                "The quay guide renders at human scale with planted feet");
            Vector3 guideView = guide.transform.position + guide.transform.forward * 2.5f + guide.transform.right * .75f + Vector3.up * 1.3f;
            Vector3 guideLookAt = guide.transform.position + Vector3.up * .9f;
            FYP2ExpansionCapture.Shot(guideView, Quaternion.LookRotation(guideLookAt - guideView), 47, Output + "/14-quay-guide.png");
            Check(game.rivals.Length==5&&game.rivals.All(t=>t)&&game.stageLandmarks.Length==5,"Player and five rival boats, plus all five river presets, are present");
            Check(!Object.FindObjectOfType<Terrain>()&&game.driver&&game.paddles.All(p=>p.boatRigidbody==game.boat),"Compact river scene retains the original driving and paddle-physics integration");
            Check(DragonRaceRules.UnlockedStage()==0&&!FindButton("River 1").interactable,"New player begins with only Sarawak unlocked");
            Directory.CreateDirectory(Output);FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,Output+"/01-mode-selection.png");
            Click("Drumming mode",camera);yield return null;Check(game.Mode==DragonRaceMode.Drumming,"Drumming mode is selected through the scene UI");
            Click("Continue",camera);yield return null;Click("Practice",camera);yield return null;
            Check(game.Phase==DragonRacePhase.Practice&&game.driver.IsBoarded&&game.drum.gameObject.activeSelf&&!game.playerPaddle.gameObject.activeSelf,"Practice boards the existing seat and equips drumsticks without a paddle");
            // Actual controller-tip motion crosses the drum; this exercises collision-by-position, not RegisterAction directly.
            float start=Time.unscaledTime;int previous=-1;while(Time.unscaledTime-start<5)
            {
                MoveDrummingHands(game,Time.unscaledTime-start,ref previous);yield return null;
            }
            Check(game.Perfects+game.Goods>0,"Moving controller tips down onto the drum registers timed physical strikes");
            Check(LocalGameDatabase.History("dragonboat").Count==0,"Practice creates no race result");
            Click("Practice start",camera);wait=Wait(()=>game.Phase==DragonRacePhase.Racing,8);while(wait.MoveNext())yield return null;
            float raceStart=Time.unscaledTime;previous=-1;bool paused=false;bool drumActionCaptured=false;Vector3 positionBefore=game.boat.position;
            while(game.Phase==DragonRacePhase.Racing&&Time.unscaledTime-raceStart<140)
            {
                MoveDrummingHands(game,game.Elapsed,ref previous);
                if(!paused&&game.Elapsed>4)
                {
                    DragonBoatFestivalSetup.Capture();game.Pause();float elapsed=game.Elapsed;Vector3 position=game.boat.position;float until=Time.unscaledTime+.6f;while(Time.unscaledTime<until)yield return null;
                    Check(game.Phase==DragonRacePhase.Paused&&game.Elapsed==elapsed&&Vector3.Distance(position,game.boat.position)<.02f,"Pause freezes boat physics and the race clock");game.Resume();paused=true;
                }
                if(!drumActionCaptured&&game.Combo>=7)
                {
                    drumActionCaptured=true;
                    FYP2ExpansionCapture.Shot(game.head.position+new Vector3(-0.18f,0.12f,0f),Quaternion.LookRotation(Vector3.right+Vector3.down*0.18f),82,Output+"/17-drumming-orbs-action.png");
                }
                yield return null;
            }
            checks.Add("Drumming telemetry: phase="+game.Phase+", distance="+game.Distance+", time="+game.Elapsed+", hits="+(game.Perfects+game.Goods)+", misses="+game.Misses);
            Check(game.Phase==DragonRacePhase.Results&&game.Distance>=game.Stage.length,"Drumming controller motion completes a full Sarawak race through normal Update and physics");
            var first=LocalGameDatabase.History("dragonboat").Single();Check(first.profileId==owner.id&&(string)first.details["mode"]=="Drumming"&&(bool)first.details["qualified"]&&DragonRaceRules.UnlockedStage()==1,"Full race saves a qualified drumming result and unlocks Pearl River");
            Check((int)first.details["metricVersion"]==1 && (string)first.details["metric"]=="rhythm_accuracy" &&
                Mathf.Abs((float)first.details["beatSeconds"]-60f/game.Stage.bpm)<.001f &&
                (int)first.details["perfects"]+(int)first.details["goods"]>0,
                "Dragon Boat stores the recorded rhythm counts and beat interval with the result");
            FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,Output+"/02-drumming-result.png");
            Click("Next stage",camera);yield return null;Check(game.StageIndex==1&&game.stageLandmarks[1].activeSelf&&game.stageLandmarks.Where((g,i)=>i!=1).All(g=>!g.activeSelf),"Next River changes course length, tempo and cultural scenery");
            FYP2ExpansionCapture.Shot(game.boat.position+new Vector3(-3.5f,3.6f,-7.5f),Quaternion.LookRotation(game.boat.position+new Vector3(45f,2.2f,0f)-(game.boat.position+new Vector3(-3.5f,3.6f,-7.5f))),76,Output+"/19-pearl-river-dusk.png");
            game.ShowSelection();yield return null;Click("Rowing mode",camera);game.SelectStage(0);game.ShowTutorial();yield return null;
            FYP2ExpansionCapture.Shot(game.head.position, game.head.rotation, 75, Output+"/15-two-hand-rowing-tutorial.png");
            Click("Practice",camera);
            float practiceStart=Time.unscaledTime;
            SetSimulatedGrips(simulator, true, false);
            while (Time.unscaledTime-practiceStart < .5f)
            {
                MoveRowingHands(game,Time.unscaledTime-practiceStart);
                yield return null;
            }
            Check(game.playerPaddle.gameObject.activeSelf&&!game.drum.gameObject.activeSelf,"Rowing equips the paddle and hides the drum");
            Check(!game.paddles[0].inputEnabled&&game.Perfects+game.Goods==0,
                "One simulated grip cannot enable paddle propulsion");
            VerifyLivePaddleGeometry(game);
            SetSimulatedGrips(simulator, true, true);
            while(Time.unscaledTime-practiceStart<4){MoveRowingHands(game,Time.unscaledTime-practiceStart);yield return null;}
            Check(game.paddles[0].inputEnabled&&game.Perfects+game.Goods>0,
                "Two simulated grips and physical paddle motion through water register rowing rhythm");
            Vector3 paddleView = game.head.position + new Vector3(.40f, -.21f, .75f);
            Vector3 paddleFocus = Vector3.Lerp(game.leftHand.position, game.paddles[0].transform.position, .5f);
            FYP2ExpansionCapture.Shot(paddleView, Quaternion.LookRotation(paddleFocus - paddleView), 63, Output+"/16-two-hand-paddle.png");
            SetSimulatedGrips(simulator, false, true);
            float releasedAt=Time.unscaledTime;
            while (Time.unscaledTime-releasedAt < .18f)
            {
                MoveRowingHands(game,Time.unscaledTime-practiceStart);
                yield return null;
            }
            Check(!game.paddles[0].inputEnabled,"Releasing either grip disables physical propulsion");
            SetSimulatedGrips(simulator, true, true);
            game.StartRace();wait=Wait(()=>game.Phase==DragonRacePhase.Racing,8);while(wait.MoveNext())yield return null;
            bool rowActionCaptured=false;
            raceStart=Time.unscaledTime;while(game.Phase==DragonRacePhase.Racing&&Time.unscaledTime-raceStart<150){MoveRowingHands(game,game.Elapsed);if(!rowActionCaptured&&game.Combo>=6){rowActionCaptured=true;FYP2ExpansionCapture.Shot(game.head.position+new Vector3(-0.25f,0.18f,-0.25f),Quaternion.LookRotation(Vector3.right+Vector3.down*0.16f+Vector3.forward*0.20f),84,Output+"/18-rowing-gates-action.png");}yield return null;}
            checks.Add("Rowing telemetry: phase="+game.Phase+", distance="+game.Distance+", time="+game.Elapsed+", hits="+(game.Perfects+game.Goods)+", misses="+game.Misses);
            Check(game.Phase==DragonRacePhase.Results&&game.Distance>=game.Stage.length,"Water-blade motion propels the boat through a full rowing race");
            var rows=LocalGameDatabase.History("dragonboat");Check(rows.Count==2&&rows.Any(r=>(string)r.details["mode"]=="Rowing")&&rows.Any(r=>(string)r.details["mode"]=="Drumming"),"Separate role results are stored once per race in shared SQLite");
            game.Finish(false);Check(LocalGameDatabase.History("dragonboat").Count==2,"Repeated completion cannot duplicate a result");
            FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,Output+"/03-rowing-result.png");
            Click("Replay",camera);yield return null;Check(game.Phase==DragonRacePhase.Countdown&&game.Distance<.2f&&game.Combo==0,"Replay resets boat position, score, rivals and countdown");
            LocalGameDatabase.Close();Check(LocalGameDatabase.History("dragonboat").Count==2&&DragonRaceRules.UnlockedStage()>=1,"Results and championship unlocks survive closing and reopening the database");
            var second=LocalGameDatabase.CreateProfile("Second player");Check(DragonRaceRules.UnlockedStage()==0&&LocalGameDatabase.History("dragonboat").Count==0,"Another local player has independent championship progress");LocalGameDatabase.SelectProfile(owner.id);
            for(int i=1;i<5;i++)LocalGameDatabase.Save(new GameRecord{sessionId=Guid.NewGuid().ToString("N"),gameId="dragonboat",score=1,durationSeconds=1,completionRate=1,completedStages=1,totalStages=1,details=new Newtonsoft.Json.Linq.JObject{{"stageIndex",i},{"qualified",true}}});
            Check(DragonRaceRules.UnlockedStage()==4,"Five-river progression caps safely at the final stage");
            if(SessionState.GetBool(FullChampionship,false))
            {
                for(int stageIndex=1;stageIndex<DragonRaceRules.Stages.Length;stageIndex++)
                {
                    foreach(var mode in new[]{DragonRaceMode.Rowing,DragonRaceMode.Drumming})
                    {
                        game.ShowSelection();yield return null;
                        Click(mode==DragonRaceMode.Rowing?"Rowing mode":"Drumming mode",camera);yield return null;
                        Click("River "+stageIndex,camera);yield return null;
                        Check(game.StageIndex==stageIndex,"Select the correct river preset for "+mode+" stage "+(stageIndex+1));
                        Click("Continue",camera);yield return null;
                        int savedBefore=LocalGameDatabase.History("dragonboat").Count;
                        SetSimulatedGrips(simulator, mode == DragonRaceMode.Rowing, mode == DragonRaceMode.Rowing);
                        Click("Start",camera);
                        wait=Wait(()=>game.Phase==DragonRacePhase.Racing,8);while(wait.MoveNext())yield return null;
                        raceStart=Time.unscaledTime;previous=-1;
                        while(game.Phase==DragonRacePhase.Racing&&Time.unscaledTime-raceStart<230)
                        {
                            if(mode==DragonRaceMode.Rowing)MoveRowingHands(game,game.Elapsed);
                            else MoveDrummingHands(game,game.Elapsed,ref previous);
                            yield return null;
                        }
                        Check(game.Phase==DragonRacePhase.Results&&game.Distance>=game.Stage.length,
                            "Complete "+game.Stage.english+" "+mode+" using controller trajectories: "+game.Distance.ToString("F1")+" m in "+game.Elapsed.ToString("F2")+" s");
                        var saved=LocalGameDatabase.History("dragonboat");
                        Check(saved.Count==savedBefore+1&&saved.Any(r=>(int?)r.details["stageIndex"]==stageIndex&&(string)r.details["mode"]==mode.ToString()&&r.completedStages==1),
                            "Save exactly one completed record for stage "+(stageIndex+1)+" "+mode);
                        if(stageIndex==4)Check(!FindButton("Next stage").interactable,"Final river disables next-stage navigation for "+mode);
                    }
                }
                checks.Add("PASS All five rivers completed in both roles using simulated controller trajectories. Four one-point records only seed access to later stages and are excluded from completed physical-race evidence.");
            }
            SetSimulatedGrips(simulator, false, false);
            game.SelectMode(DragonRaceMode.Drumming);game.BeginPractice();yield return null;
            Check(Vector3.Distance(game.drumTop.position,game.head.position)<1&&game.Distance<.2f,"After a completed race, drumming replay recenters both seat and reachable drum");
            // A physical headset translation must remain visible after seat following.
            var movement=DragonHudVerification.VerifyHeadTranslation(game,simulator);while(movement.MoveNext())yield return null;
            Check(true,"Seated boat following preserves a tracked player's natural head translation");
            for(int i=0;i<3;i++)yield return null;
            game.ShowSelection();SessionLanguage.SetChinese(true);yield return null;Check(Object.FindObjectsOfType<TMP_Text>().Any(t=>t.text.Contains("龙舟巡回赛")),"Chinese language selection updates championship UI");
            int missing=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));Check(missing==0,"The expanded dragon scene contains no missing-script components");
            bool requested=false;SceneTravel.PreviewOverride=path=>requested=path==SceneTravel.HubScene;Click("Park",camera);yield return null;Check(requested,"Return control requests the shared Cultural Park destination");
            checks.Add("Controller trajectories were simulated in the Unity Editor. Headset tracking, comfort and performance require device testing.");
        }
        static void VerifyPaddleGrip()
        {
            var grip = new DragonPaddleGrip();
            Vector3 lower = new Vector3(1, 2, 3);
            Vector3 upper = lower + new Vector3(-.22f, .54f, .26f);
            grip.TryUpdate(upper, true, 1, lower, true, 0, Quaternion.identity, 0, out _, out _);
            Check(grip.UpperHeld && !grip.LowerHeld && !grip.CanStroke(1), "Upper grip alone cannot arm propulsion");
            grip.TryUpdate(upper, true, 0, lower, true, 1, Quaternion.identity, 1, out _, out _);
            Check(!grip.UpperHeld && grip.LowerHeld && !grip.CanStroke(2), "Lower grip alone cannot arm propulsion");
            Check(grip.TryUpdate(upper, true, 1, lower, true, 1, Quaternion.identity, 2,
                    out Pose paddle, out float span) &&
                grip.UpperHeld && grip.LowerHeld && !grip.CanStroke(2) && grip.CanStroke(2.2f),
                "Both grips arm after the transition delay without a nearby starting marker");
            VerifyGripPoints(upper, lower, paddle, span);

            Vector3 raised = upper + new Vector3(.14f, .22f, -.17f);
            grip.TryUpdate(raised, true, 1, lower, true, 1, Quaternion.Euler(10, 25, 15), 2.25f,
                out Pose aimed, out float raisedSpan);
            VerifyGripPoints(raised, lower, aimed, raisedSpan);
            grip.TryUpdate(raised, true, 0, lower, true, 1, Quaternion.identity, 3, out _, out _);
            Check(!grip.UpperHeld && !grip.CanStroke(3), "Releasing the upper grip immediately disarms propulsion");
            grip.TryUpdate(raised, true, 1, lower, true, 1, Quaternion.identity, 3.1f, out _, out _);
            Check(!grip.CanStroke(3.1f) && grip.CanStroke(3.3f), "Regripping restarts the arming delay");
            grip.TryUpdate(lower, true, 1, lower, true, 1, Quaternion.identity, 4, out Pose coincident, out float shortSpan);
            Check(!grip.HasStrokeSpacing && !grip.CanStroke(4.5f) && shortSpan < .001f &&
                Vector3.Dot(coincident.rotation * Vector3.up, aimed.rotation * Vector3.up) > .995f,
                "Coincident hands retain a finite orientation and cannot propel");
            grip.TryUpdate(raised, true, 1, lower, false, 1, Quaternion.identity, 5, out _, out _);
            Check(!grip.HandsTracked && !grip.CanStroke(5.5f), "Losing one tracked controller disables propulsion");
        }

        static void VerifyGripPoints(Vector3 upper, Vector3 lower, Pose pose, float span)
        {
            Check(Vector3.Distance(pose.position, lower) < .001f &&
                Vector3.Distance(pose.position + pose.rotation * (Vector3.up * span), upper) < .001f &&
                Mathf.Abs(span - Vector3.Distance(lower, upper)) < .001f,
                "Paddle axis passes exactly through both measured hand positions");
        }

        static void VerifyLivePaddleGeometry(DragonBoatFestival game)
        {
            Vector3 upper = game.leftHand.position;
            Vector3 lower = game.rightHand.position;
            Vector3 shaft = (upper-lower).normalized;
            var grip = game.playerPaddle.Find("Grip");
            var blade = game.playerPaddle.Find("Water blade");
            Check(grip && blade && Vector3.Distance(game.playerPaddle.position, lower) < .015f &&
                Vector3.Distance(grip.position, upper) < .015f &&
                Vector3.Distance(blade.position, lower-shaft*.86f) < .015f,
                "The scene paddle passes through both grips and keeps the blade beyond the right hand");
        }

        static void SetSimulatedGrips(XRDeviceSimulator simulator, bool left, bool right)
        {
            SetSimulatedGrip(simulator, "Left", left);
            SetSimulatedGrip(simulator, "Right", right);
        }

        static void SetSimulatedGrip(XRDeviceSimulator simulator, string side, bool held)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var simulatorType = typeof(XRDeviceSimulator);
            var stateField = simulatorType.GetField("m_"+side+"ControllerState", flags);
            var deviceField = simulatorType.GetField("m_"+side+"ControllerDevice", flags);
            var state = (XRSimulatedControllerState)stateField.GetValue(simulator);
            state.grip = held ? 1f : 0f;
            state.WithButton(ControllerButton.GripButton, held);
            stateField.SetValue(simulator, state);
            var device = (XRSimulatedController)deviceField.GetValue(simulator);
            if (device == null) throw new InvalidOperationException("The simulated "+side+" controller is unavailable.");
            InputState.Change(device, state);
        }
        static void MoveDrummingHands(DragonBoatFestival game,float clock,ref int previous)
        {
            float beat=60/game.Stage.bpm;int nearest=Mathf.RoundToInt(clock/beat);float offset=clock/beat-nearest;
            for(int i=0;i<2;i++)
            {
                var hand=i==0?game.leftHand:game.rightHand;hand.rotation=Quaternion.LookRotation(Vector3.right);
                float y=i==nearest%2?Mathf.Lerp(.20f,-.025f,Mathf.InverseLerp(-.17f,.04f,offset)):.24f;
                hand.position=game.drumTop.position-Vector3.right*.30f+Vector3.up*y+Vector3.forward*(i==0?-.07f:.07f);
            }
        }
        static void MoveRowingHands(DragonBoatFestival game,float clock)
        {
            float phase=Mathf.Repeat(clock/(60/game.Stage.bpm)+.12f,1);float pull=phase<.48f?Mathf.Lerp(.42f,-.34f,phase/.48f):Mathf.Lerp(-.34f,.42f,(phase-.48f)/.52f);
            var blade=game.paddles[0];
            float surfaceY=blade.waterTransform?blade.waterTransform.position.y:blade.waterSurfaceY;
            Vector3 lower=new Vector3(game.head.position.x+pull,surfaceY+(phase<.48f?.64f:1.15f),game.head.position.z-.87f);
            Vector3 upper=lower+new Vector3(0,.53f,.24f);
            Quaternion handRotation=Quaternion.LookRotation(Vector3.right);
            game.rightHand.SetPositionAndRotation(lower,handRotation);
            game.leftHand.SetPositionAndRotation(upper,handRotation);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;steps=null;SessionState.SetBool(FullChampionship,false);SceneTravel.PreviewOverride=null;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldPath;SessionLanguage.SetChinese(oldLanguage);Application.runInBackground=oldBackground;Directory.CreateDirectory(Output);File.WriteAllText(Output+"/verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+(error==null?"":"\n"+error));if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;
        }
    }
}
#endif
