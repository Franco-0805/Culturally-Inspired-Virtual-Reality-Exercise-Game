using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Opt-in Play Mode integration regression. Create the request file while the
// Cultural Roaming scene is open, or invoke Run from the editor bridge.
[InitializeOnLoad]
public static class VerifyArenaRoundReturn
{
    const string Key="VerifyArenaRoundReturn";
    const string Request="Library/CulturalRoaming/verify-arena-round-return.request";
    const string Screenshot="Library/CulturalRoaming/arena-automatic-return.png";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static CulturalRoamingModule module;
    static ArenaDuel duel;
    static ArenaSwordInteraction sword;
    static XRInteractionManager manager;
    static IXRSelectInteractor hand;
    static Transform monk;
    static int step;
    static double began,stageAt;
    enum EndCase { Escape, PlayerKO, GuardianKO, DroppedKO, TimeUp, TrackExpiry }
    static EndCase scenario;
    static float beforePlayer,beforeMonk,finalElapsed,dropTime,initialEarned;
    static IslandDayNightCycle testDay;
    static float previousStartHour;
    static bool previousDayEnabled,daylightPrepared;
    static bool controlsPrepared;
    static readonly List<(Behaviour component,bool enabled)> savedInputBehaviours=new List<(Behaviour,bool)>();
    static readonly List<(ActionBasedController controller,bool tracking)> savedTracking=new List<(ActionBasedController,bool)>();
    static readonly List<string> passed=new List<string>();
    static readonly List<string> physicsWarnings=new List<string>();

    static VerifyArenaRoundReturn()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=Log;
        step=SessionState.GetInt(Key+".Step",0);
        double.TryParse(SessionState.GetString(Key+".Began","0"),NumberStyles.Float,CultureInfo.InvariantCulture,out began);
        double.TryParse(SessionState.GetString(Key+".StageAt","0"),NumberStyles.Float,CultureInfo.InvariantCulture,out stageAt);
        passed.AddRange(SessionState.GetString(Key+".Passed","").Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries));
    }
    public static void Run()
    {
        try
        {
            if(EditorApplication.isCompiling)throw new InvalidOperationException("Wait for compilation before this regression.");
            step=0;began=stageAt=0;passed.Clear();physicsWarnings.Clear();SaveProgress();
            SessionState.SetBool(Key+".StartPlayClock",true);
            SessionState.SetBool(Key,true);Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
            Debug.Log("ARENA_RETURN_REGRESSION START");
            if(!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity",OpenSceneMode.Single);
                EditorApplication.isPlaying=true;
            }
            else Require(module==null||module.gameObject.scene.path=="Assets/Scenes_dst/Cultural Roaming.unity","Run requires the Cultural Roaming scene");
        }
        catch(Exception error){Finish("FAIL starting regression: "+error);}
    }
    static void Log(string text,string stack,LogType type)
    {
        if(!SessionState.GetBool(Key,false))return;
        if((type==LogType.Warning||type==LogType.Error||type==LogType.Exception)&&
            (text.Contains("kinematic Rigidbody")||text.Contains("Cannot throw")||text.Contains("Throw On Detach")||text.Contains("Coroutine couldn't be started")||
            ((text.Contains("velocity")||text.Contains("angular velocity"))&&text.Contains("kinematic"))))physicsWarnings.Add(text);
    }
    static T Get<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,Private).SetValue(target,value);
    static void Require(bool condition,string reason){if(!condition)throw new InvalidOperationException(reason);}
    static void CheckNotice()
    {
        var panel=Get<Canvas>(duel,"panel");
        Require(!GameObject.Find("Arena return target"),"An obsolete sword-return marker is visible");
        if(scenario==EndCase.TrackExpiry)return;
        Require(panel.gameObject.activeInHierarchy,"End result is hidden");
        var message=string.Join(" ",panel.GetComponentsInChildren<TMP_Text>().Select(t=>t.text)).ToLowerInvariant();
        foreach(var instruction in new[]{"return the sword","carry it back","pick up the sword","release it on the rack","release here","unlock the next duel"})
            Require(!message.Contains(instruction),"Obsolete post-duel instruction: "+message);
    }
    static void SaveProgress()
    {
        SessionState.SetInt(Key+".Step",step);
        SessionState.SetString(Key+".Began",began.ToString("R",CultureInfo.InvariantCulture));
        SessionState.SetString(Key+".StageAt",stageAt.ToString("R",CultureInfo.InvariantCulture));
        SessionState.SetString(Key+".Passed",string.Join("\n",passed));
    }
    static void Next(){step++;stageAt=EditorApplication.timeSinceStartup;SaveProgress();}
    static bool Waited(double seconds)=>EditorApplication.timeSinceStartup-stageAt>=seconds;
    static void Pick()
    {
        Require(sword.Grab.enabled,"Sword cannot be picked up");
        manager.SelectEnter(hand,(IXRSelectInteractable)sword.Grab);
        Require(sword.Grab.isSelected,"XR selection failed");
    }
    static string State()
    {
        if(!sword||!sword.Grab)return "state: sword unavailable";
        return $"case={scenario}, frame={Time.frameCount}, held={sword.Grab.isSelected}, returning={sword.IsReturning}, docked={sword.IsDocked}, grabEnabled={sword.Grab.enabled}, pos={sword.Grab.transform.position:F3}, home={sword.HomePosition:F3}, ready={(duel&&duel.ReadyForRound)}";
    }
    static void StartRound()
    {
        module.origin.MoveCameraToWorldLocation(new Vector3(551,8.05f,-36.5f));
        Pick();
        Require(duel.Active,"Rack pickup did not start the next duel");
    }
    static void CheckScore()
    {
        bool completed=scenario!=EndCase.Escape;
        bool won=completed&&scenario!=EndCase.PlayerKO;
        var score=module.ChineseScore;
        Require(score.ArenaCompleted==completed&&score.ArenaWon==won,"Unexpected completion / victory");
        Require(score.Earned==initialEarned+(won?30:completed?15:0),"Completion or victory reward missing or repeated: "+score.Earned);
    }
    static void CheckResult()
    {
        string expected=scenario==EndCase.Escape?"ESCAPED — YOU LOSE":
            scenario==EndCase.PlayerKO?"KNOCKOUT — YOU LOSE":
            scenario==EndCase.TimeUp?"TIME UP — YOU WIN":
            scenario==EndCase.TrackExpiry?"CHALLENGE ENDED":"KNOCKOUT — YOU WIN";
        Require(!duel.Active&&duel.Outcome==expected,"Unexpected end result: "+duel.Outcome);
        Require(!duel.CanPlayerAttack&&!duel.AttackTelegraph,"Combat still active after the result");
        if(scenario==EndCase.PlayerKO)Require(duel.PlayerEnergy==0&&duel.PlayerDowned,"Player did not fall on KO");
        if(scenario==EndCase.GuardianKO||scenario==EndCase.DroppedKO)Require(duel.MonkEnergy==0,"KO did not deplete guardian energy");
        if(scenario!=EndCase.TimeUp)Require(duel.Elapsed<60,"Early result was replaced by timeout");
        CheckNotice();
        CheckScore();
    }
    static void PrepareDaylight()
    {
        if(daylightPrepared)return;
        testDay=UnityEngine.Object.FindObjectOfType<IslandDayNightCycle>();
        if(testDay){previousStartHour=testDay.startHour;previousDayEnabled=testDay.enabled;testDay.startHour=12;testDay.RestartDay();testDay.enabled=false;}
        daylightPrepared=true;
    }
    static void PrepareControlledInputs()
    {
        if(controlsPrepared)return;
        foreach(var simulator in UnityEngine.Object.FindObjectsOfType<XRDeviceSimulator>())
        {savedInputBehaviours.Add((simulator,simulator.enabled));simulator.enabled=false;}
        foreach(var controller in module.origin.GetComponentsInChildren<ActionBasedController>(true))
        {
            savedInputBehaviours.Add((controller,controller.enabled));savedTracking.Add((controller,controller.enableInputTracking));
            controller.enableInputTracking=false;controller.enabled=false;
        }
        controlsPrepared=true;
    }
    static void Finish(string result)
    {
        if(result!="PASS")result+="\n"+State();
        foreach(var item in savedTracking)if(item.controller)item.controller.enableInputTracking=item.tracking;
        foreach(var item in savedInputBehaviours)if(item.component)item.component.enabled=item.enabled;
        savedTracking.Clear();savedInputBehaviours.Clear();controlsPrepared=false;
        if(daylightPrepared&&testDay){testDay.startHour=previousStartHour;testDay.enabled=previousDayEnabled;testDay.RestartDay();}
        daylightPrepared=false;
        Directory.CreateDirectory(Path.GetDirectoryName(Request));
        File.WriteAllText(Request+".result",result+"\n"+string.Join("\n",passed));
        Application.logMessageReceived-=Log;SessionState.SetBool(Key,false);
        bool success=result=="PASS";
        if(success)Debug.Log("ARENA_RETURN_REGRESSION PASS\n"+string.Join("\n",passed));
        else Debug.LogError("ARENA_RETURN_REGRESSION "+result+"\n"+string.Join("\n",passed));
        if(Application.isBatchMode)EditorApplication.Exit(success?0:1);
        else EditorApplication.isPlaying=false;
    }
    struct SavedPose
    {
        public Transform target;public Vector3 position;public Quaternion rotation;
        public SavedPose(Transform value){target=value;position=value.localPosition;rotation=value.localRotation;}
        public void Restore(){if(target)target.SetLocalPositionAndRotation(position,rotation);}
    }
    static void CaptureEscapeNotice()
    {
        if(module.ChineseGuide)module.ChineseGuide.Close();
        Require(!module.ChineseGuide||!module.ChineseGuide.IsOpen,"Entry guide must be closed before capturing the escape notice");
        PrepareDaylight();
        var camera=module.origin.Camera;
        var visuals=module.origin.GetComponent<ControllerHandVisuals>();
        var left=Get<GameObject>(visuals,"leftHand");var right=Get<GameObject>(visuals,"rightHand");
        Require(left&&right&&left.activeInHierarchy&&right.activeInHierarchy,"Actual virtual hand meshes are missing for HUD capture");
        var controllers=new[]{module.origin.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Left Controller"),module.origin.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Right Controller")};
        var poses=new[]{new SavedPose(camera.transform),new SavedPose(controllers[0]),new SavedPose(controllers[1])};
        var previousTarget=camera.targetTexture;var previousActive=RenderTexture.active;
        var previousAspect=camera.aspect;var previousFov=camera.fieldOfView;var previousStereo=camera.stereoTargetEye;
        var hands=new[]{left,right};
        var handSkins=hands.SelectMany(h=>h.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
        var previousOffscreen=handSkins.Select(s=>s.updateWhenOffscreen).ToArray();
        RenderTexture texture=null;Texture2D image=null;
        try
        {
            // Render the player's real camera, real world-space notice and real
            // tracked-hand meshes. Controller poses are a temporary test fixture;
            // no replacement hand model, HUD overlay or image compositing is used.
            camera.transform.rotation=Quaternion.LookRotation(duel.MonkHome+Vector3.up*1.3f-camera.transform.position,Vector3.up);
            camera.aspect=1.6f;camera.fieldOfView=68;camera.stereoTargetEye=StereoTargetEyeMask.None;
            for(int i=0;i<controllers.Length;i++)
            {
                var handCentre=camera.transform.TransformPoint(new Vector3(i==0?-.54f:.54f,-.29f,.95f));
                controllers[i].position=handCentre;
                controllers[i].rotation=camera.transform.rotation*Quaternion.Euler(-8,i==0?8:-8,0);
                var renderers=hands[i].GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                Require(renderers.Length>0,"Virtual hand is hidden before capture");
                var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
                controllers[i].position+=handCentre-bounds.center;
            }
            foreach(var skin in handSkins)skin.updateWhenOffscreen=true;
            typeof(ArenaDuel).GetMethod("LateUpdate",Private).Invoke(duel,null);
            Canvas.ForceUpdateCanvases();
            foreach(var visibleHand in hands)
            {
                var renderers=visibleHand.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                Require(renderers.Length>0,"Hand renderer is hidden during HUD capture");
                var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
                for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++)
                {
                    var p=camera.WorldToViewportPoint(new Vector3(x==0?bounds.min.x:bounds.max.x,y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z));
                    Require(p.z>camera.nearClipPlane&&p.x>.01f&&p.x<.99f&&p.y>.01f&&p.y<.99f,"Virtual hand is clipped by the screenshot frame: "+visibleHand.name+" "+p);
                }
            }
            texture=RenderTexture.GetTemporary(1600,1000,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;
            image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Screenshot));File.WriteAllBytes(Screenshot,image.EncodeToPNG());
            passed.Add("Screenshot: "+Screenshot+"; real player camera/HUD with both virtual hands fully inside frame.");
        }
        finally
        {
            camera.targetTexture=previousTarget;camera.aspect=previousAspect;camera.fieldOfView=previousFov;camera.stereoTargetEye=previousStereo;RenderTexture.active=previousActive;
            foreach(var pose in poses)pose.Restore();
            for(int i=0;i<handSkins.Length;i++)if(handSkins[i])handSkins[i].updateWhenOffscreen=previousOffscreen[i];
            typeof(ArenaDuel).GetMethod("LateUpdate",Private).Invoke(duel,null);
            if(texture)RenderTexture.ReleaseTemporary(texture);if(image)UnityEngine.Object.DestroyImmediate(image);
        }
    }
    static void Tick()
    {
        if(File.Exists(Request)&&!EditorApplication.isPlaying&&!EditorApplication.isCompiling){File.Delete(Request);Run();}
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            // Starting the timer before scene loading/domain reload counts editor
            // initialization as test time and can fail before the first step.
            if(SessionState.GetBool(Key+".StartPlayClock",false)||began<=0)
            {
                began=stageAt=EditorApplication.timeSinceStartup;SessionState.SetBool(Key+".StartPlayClock",false);SaveProgress();
            }
            Require(EditorApplication.timeSinceStartup-began<240,"Regression timed out at step "+step);
            if(step>0&&!module)
            {
                module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();duel=UnityEngine.Object.FindObjectOfType<ArenaDuel>();sword=UnityEngine.Object.FindObjectOfType<ArenaSwordInteraction>();
                if(!module||!duel||!sword||!sword.Grab)return;
                manager=sword.Grab.interactionManager;hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First();monk=GameObject.Find("1 (2)").transform;
            }
            // Arrival can open its guide after the transition coroutine finishes.
            // Dismiss that real guide throughout this combat-specific fixture.
            if(module&&module.ChineseGuide)module.ChineseGuide.Close();
            if(duel&&duel.Active)Set(duel,"nextAttack",Time.time+100f);
            switch(step)
            {
                case 0:
                    module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                    duel=UnityEngine.Object.FindObjectOfType<ArenaDuel>();sword=UnityEngine.Object.FindObjectOfType<ArenaSwordInteraction>();
                    if(!module||!duel||!sword||!sword.Grab)return;
                    manager=sword.Grab.interactionManager;
                    hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First();
                    monk=GameObject.Find("1 (2)").transform;
                    Next();break;
                case 1:
                    if(!Waited(.5))return;
                    module.SelectChinese();module.origin.MoveCameraToWorldLocation(module.gateThreshold.position+Vector3.up*1.65f);
                    Next();break;
                case 2:
                    if(!module.InChinese||module.IsTravelling)return;
                    module.ChineseGuide.Close();PrepareControlledInputs();PrepareDaylight();physicsWarnings.Clear();
                    var panel=Get<Canvas>(duel,"panel");
                    Require(!panel.GetComponentsInChildren<Transform>(true).Any(t=>t.name.Contains("Player energy")||t.name.Contains("Monk energy")),"Old combat energy bar is still in camera HUD");
                    Require(!panel.GetComponentsInChildren<TMP_Text>(true).Any(t=>t && t.text != null && t.text.StartsWith("YOU     ")),"Old YOU health label remains");
                    Require(Get<RectTransform>(duel,"monkFill").IsChildOf(Get<Canvas>(duel,"opponentPanel").transform),"Guardian health is not exclusively overhead");
                    passed.Add("HUD: no camera-space player/opponent energy bars; guardian fill belongs to overhead canvas.");
                    initialEarned=module.ChineseScore.Earned;
                    scenario=EndCase.Escape;
                    StartRound();Next();break;
                case 3:
                    if(!Waited(.25))return;
                    Require(duel.Active&&duel.EnteredArena&&sword.Grab.isSelected,"Setup lost the held sword or did not enter the arena");
                    Require(Vector3.Distance(sword.Grab.transform.position,sword.HomePosition)>.5f,"Sword never moved away from the rack");
                    if(scenario==EndCase.DroppedKO)
                    {
                        dropTime=duel.Elapsed;
                        manager.SelectExit(hand,(IXRSelectInteractable)sword.Grab);
                        Next();break;
                    }
                    if(scenario==EndCase.Escape)
                    {
                        monk.GetComponent<Rigidbody>().position=duel.MonkHome+Vector3.right;
                        module.origin.MoveCameraToWorldLocation(new Vector3(556.5f,8.05f,-36.5f));
                    }
                    else if(scenario==EndCase.TimeUp)
                    {
                        Set(duel,"monkEnergy",60f);Set(duel,"elapsed",59.99f);
                    }
                    else if(scenario==EndCase.TrackExpiry)module.ExpireChineseRound();
                    else typeof(ArenaDuel).GetMethod(scenario==EndCase.PlayerKO?"DamagePlayer":"DamageMonk",Private).Invoke(duel,new object[]{200f});
                    step=4;Next();break;
                case 4:
                    if(!Waited(.4))return;
                    Require(!sword.Grab.isSelected&&!sword.IsReturning&&!sword.IsDocked&&duel.Active&&duel.Elapsed>dropTime,"Dropping mid-fight ended the round or recalled the sword");
                    var loose=sword.Grab.GetComponent<Rigidbody>();
                    Require(!loose.isKinematic&&loose.useGravity,"Dropped sword did not regain gravity");
                    passed.Add("Ordinary release: loose sword obeys gravity and the duel clock continues.");
                    typeof(ArenaDuel).GetMethod("DamageMonk",Private).Invoke(duel,new object[]{200f});
                    Next();break;
                case 5:
                    if(!Waited(.15))return;
                    CheckResult();
                    Require(!sword.Grab.isSelected&&!sword.Grab.enabled&&!duel.ReadyForRound,"Sword remained held or selectable during recall");
                    Require(sword.IsReturning&&!sword.IsDocked,"Sword did not begin an automatic return flight");
                    beforePlayer=duel.PlayerEnergy;beforeMonk=duel.MonkEnergy;finalElapsed=duel.Elapsed;
                    if(scenario==EndCase.Escape)CaptureEscapeNotice();
                    Next();break;
                case 6:
                    Require(Mathf.Abs(duel.Elapsed-finalElapsed)<.001f&&duel.PlayerEnergy==beforePlayer&&duel.MonkEnergy==beforeMonk,"Combat or timer continued after the result");
                    Require(!sword.Grab.isSelected,"Sword reattached without a new grab");
                    if(sword.IsReturning||!sword.IsDocked||duel.PlayerDowned||!duel.ReadyForRound)
                    {
                        Require(!duel.ReadyForRound,"Next round unlocked before recovery and docking");
                        Require(!Waited(15),"Automatic reset never completed");
                        return;
                    }
                    var body=sword.Grab.GetComponent<Rigidbody>();
                    Require(body.isKinematic&&!body.useGravity,"Docked sword still affected by gravity");
                    Require(Vector3.Distance(body.position,sword.HomePosition)<.015f&&Quaternion.Angle(body.rotation,Get<Quaternion>(sword,"homeRotation"))<.5f,"Sword failed to settle in the exact rack pose");
                    Require(Vector3.Distance(monk.position,duel.MonkHome)<.04f,"Guardian failed to return home");
                    Require(!GameObject.Find("Arena return target"),"A return marker remained after docking");
                    CheckScore();
                    passed.Add(scenario+": combat stopped, automatic recall settled, guardian home, one-time score and ready state verified.");
                    if(scenario!=EndCase.TrackExpiry)
                    {
                        Require(sword.Grab.enabled,"Sword unavailable after automatic reset");
                        scenario++;StartRound();step=2;Next();break;
                    }
                    Require(physicsWarnings.Count==0,"Rigidbody/detach warning: "+string.Join("; ",physicsWarnings));
                    passed.Add("No kinematic or throw-on-detach warnings.");
                    Finish("PASS");break;
            }
        }
        catch(Exception error){Finish("FAIL step "+step+": "+error);}
    }
}
