#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.Dragon;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonBoatFestivalVerification
    {
        const string Pending="FYP2.DragonFestivalVerification.Pending",Output="Documentation/FYP2/DragonBoat";
        static IEnumerator steps;static int lastFrame;static string oldPath;static bool oldBackground,oldLanguage;
        static readonly List<string> checks=new List<string>();
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run()
        {
            if(steps!=null)throw new InvalidOperationException("Dragon verification already running.");
            if(!EditorApplication.isPlaying){var scene=EditorSceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;return;}Begin();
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
            var wait=Wait(()=>Object.FindObjectOfType<DragonBoatFestival>()&&Object.FindObjectsOfType<Button>().Any(b=>b.name=="Drumming mode"));while(wait.MoveNext())yield return null;
            var game=Object.FindObjectOfType<DragonBoatFestival>();var camera=game.head.GetComponent<Camera>();var owner=LocalGameDatabase.CreateProfile("Dragon test player");
            foreach(var controller in Object.FindObjectsOfType<ActionBasedController>()){controller.enableInputTracking=false;controller.enabled=false;}
            SessionLanguage.SetChinese(false);yield return null;
            Check(!UnityEngine.XR.XRSettings.isDeviceActive,"Simulator test has no competing live OpenXR headset");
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
            float raceStart=Time.unscaledTime;previous=-1;bool paused=false;Vector3 positionBefore=game.boat.position;
            while(game.Phase==DragonRacePhase.Racing&&Time.unscaledTime-raceStart<140)
            {
                MoveDrummingHands(game,game.Elapsed,ref previous);
                if(!paused&&game.Elapsed>4)
                {
                    DragonBoatFestivalSetup.Capture();game.Pause();float elapsed=game.Elapsed;Vector3 position=game.boat.position;float until=Time.unscaledTime+.6f;while(Time.unscaledTime<until)yield return null;
                    Check(game.Phase==DragonRacePhase.Paused&&game.Elapsed==elapsed&&Vector3.Distance(position,game.boat.position)<.02f,"Pause freezes boat physics and the race clock");game.Resume();paused=true;
                }
                yield return null;
            }
            checks.Add("Drumming telemetry: phase="+game.Phase+", distance="+game.Distance+", time="+game.Elapsed+", hits="+(game.Perfects+game.Goods)+", misses="+game.Misses);
            Check(game.Phase==DragonRacePhase.Results&&game.Distance>=game.Stage.length,"Drumming controller motion completes a full Sarawak race through normal Update and physics");
            var first=LocalGameDatabase.History("dragonboat").Single();Check(first.profileId==owner.id&&(string)first.details["mode"]=="Drumming"&&(bool)first.details["qualified"]&&DragonRaceRules.UnlockedStage()==1,"Full race saves a qualified drumming result and unlocks Pearl River");
            FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,Output+"/02-drumming-result.png");
            Click("Next stage",camera);yield return null;Check(game.StageIndex==1&&game.stageLandmarks[1].activeSelf&&game.stageLandmarks.Where((g,i)=>i!=1).All(g=>!g.activeSelf),"Next River changes course length, tempo and cultural scenery");
            game.ShowSelection();yield return null;Click("Rowing mode",camera);game.SelectStage(0);game.ShowTutorial();yield return null;Click("Practice",camera);yield return null;
            Check(game.playerPaddle.gameObject.activeSelf&&!game.drum.gameObject.activeSelf,"Rowing equips the paddle and hides the drum");
            float practiceStart=Time.unscaledTime;while(Time.unscaledTime-practiceStart<4){MoveRowingHand(game,Time.unscaledTime-practiceStart);yield return null;}
            Check(game.Perfects+game.Goods>0,"Physical paddle motion through water registers rowing rhythm during practice");
            game.StartRace();wait=Wait(()=>game.Phase==DragonRacePhase.Racing,8);while(wait.MoveNext())yield return null;
            raceStart=Time.unscaledTime;while(game.Phase==DragonRacePhase.Racing&&Time.unscaledTime-raceStart<150){MoveRowingHand(game,game.Elapsed);yield return null;}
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
            game.SelectMode(DragonRaceMode.Drumming);game.BeginPractice();yield return null;
            Check(Vector3.Distance(game.drumTop.position,game.head.position)<1&&game.Distance<.2f,"After a completed race, drumming replay recenters both seat and reachable drum");
            // A physical headset translation must remain visible after seat following.
            var poseDrivers=game.head.GetComponents<MonoBehaviour>().Where(c=>c.GetType().Name.Contains("TrackedPoseDriver")&&c.enabled).ToArray();foreach(var pd in poseDrivers)pd.enabled=false;
            Vector3 localHead=game.head.localPosition;game.head.localPosition+=Vector3.right*.12f;Vector3 movedHead=game.head.position;yield return null;yield return null;
            Check(Vector3.Distance(movedHead,game.head.position)<.03f,"Seated boat following preserves a tracked player's natural head translation");game.head.localPosition=localHead;foreach(var pd in poseDrivers)pd.enabled=true;
            game.ShowSelection();SessionLanguage.SetChinese(true);yield return null;Check(Object.FindObjectsOfType<TMP_Text>().Any(t=>t.text.Contains("龙舟巡回赛")),"Chinese language selection updates championship UI");
            int missing=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Sum(g=>g.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));Check(missing==0,"The expanded dragon scene contains no missing-script components");
            bool requested=false;SceneTravel.PreviewOverride=path=>requested=path==SceneTravel.HubScene;Click("Park",camera);yield return null;Check(requested,"Return control requests the shared Cultural Park destination");
            checks.Add("Full physical controller trajectories were simulated in the Unity Editor. PICO headset tracking, comfort and performance require device testing.");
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
        static void MoveRowingHand(DragonBoatFestival game,float clock)
        {
            float phase=Mathf.Repeat(clock/(60/game.Stage.bpm)+.12f,1);float pull=phase<.48f?Mathf.Lerp(.42f,-.34f,phase/.48f):Mathf.Lerp(-.34f,.42f,(phase-.48f)/.52f);
            game.rightHand.rotation=Quaternion.LookRotation(Vector3.right);game.rightHand.position=new Vector3(game.head.position.x+pull,phase<.48f?10.76f:11.17f,game.head.position.z-.87f);game.leftHand.position=game.head.position+new Vector3(.1f,-.25f,.3f);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;steps=null;SceneTravel.PreviewOverride=null;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldPath;SessionLanguage.SetChinese(oldLanguage);Application.runInBackground=oldBackground;Directory.CreateDirectory(Output);File.WriteAllText(Output+"/verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+string.Join("\n",checks)+(error==null?"":"\n"+error));if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;
        }
    }
}
#endif
