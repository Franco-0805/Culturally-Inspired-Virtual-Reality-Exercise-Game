#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using TMPro;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object=UnityEngine.Object;

// Reproducible Editor-only action review. Does not save scene or change game assets.
[InitializeOnLoad]
public static class RecordGuardianCombat
{
    const string Pending="RecordGuardianCombat.Pending";
    public static readonly string Output=Path.GetFullPath("Library/CulturalRoaming/GuardianCombatRecording");
    static RecordGuardianCombat()=>EditorApplication.update+=Poll;
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.isPlaying=true;
    }
    static void Poll()
    {
        if(!SessionState.GetBool(Pending,false)||!EditorApplication.isPlaying||Time.frameCount<12)return;
        SessionState.SetBool(Pending,false);
        new GameObject("Guardian action review capture").AddComponent<GuardianCombatCapture>();
    }
}

// Drive the simulated controllers before XRI resolves grabs. Capture only
// after the rig, grab and guardian have all been updated for the same frame.
[DefaultExecutionOrder(-20000)]
public sealed class GuardianReviewInput:MonoBehaviour
{
    public GuardianCombatCapture capture;
    void Update(){if(capture)capture.DriveControllers();}
}

[DefaultExecutionOrder(20000)]
public sealed class GuardianCombatCapture:MonoBehaviour
{
    const int Fps=60, Width=1280, Height=720;
    const int ShuffleSeed=70421;
    const float Length=55f;
    const float EngageDistance=1.00f, SidestepDistance=.78f, SidestepSpeed=3.8f;
    const BindingFlags Priv=BindingFlags.Instance|BindingFlags.NonPublic;
    CulturalRoamingModule module;
    ArenaDuel duel;
    ArenaSwordInteraction sword;
    BronzeGuardian guardian;
    object motion;
    Camera camera;
    Transform left,right,guardianHead,leftFoot,rightFoot;
    CharacterController playerBody;
    FieldInfo knockbackField,attackStartedField,attackDurationField;
    XRDirectInteractor hand;
    RenderTexture target;
    Texture2D pixels;
    Canvas overlay;
    TMP_Text status;
    BinaryWriter sound;
    string folder,lastAction;
    readonly Dictionary<string,float> aimCommit=new Dictionary<string,float>();
    readonly HashSet<string>[] signatures=new HashSet<string>[3];
    readonly HashSet<BronzeGuardian.Form> forms=new HashSet<BronzeGuardian.Form>();
    int frame,hitCount,falls,rises,completedRises,attackCount,evades,attempts,evadedSwings;
    int knockbackFrames,simultaneousFrames,fullSteps;
    bool started,engaged,recordingAudio,swinging,hitSent,done,evadeLogged,sidestepping,dodge;
    bool evaded,knockbackAtInput,reverseCamera;
    float swingStart,nextSwing,oldEnergy,lastAttackStart=-1,attackDuration,attackStart,gripExpectedAt;
    float minUprightPixels=float.PositiveInfinity,observerFocusHeight=1.11f,reviewCompleteAt=-1;
    float maxGripError,maxPickupGap,maxKnockbackGap,maxSimultaneousGap;
    const float ObserverDistance=3.28f;
    float changeSideAt=-1;
    Vector3 observerFloor;
    Vector3 viewerAnchor,duelForward,observerDirection,attackForward,attackSide,stepOrigin,aimPoint;
    Quaternion viewRotation,controllerToGrip=Quaternion.identity;
    readonly HashSet<string> completed=new HashSet<string>();
    readonly HashSet<string> observed=new HashSet<string>();
    readonly List<string> events=new List<string>();
    float T=>frame/(float)Fps;
    string Action=>motion.GetType().GetProperty("CurrentAction").GetValue(motion).ToString();
    bool Knockback=>(float)knockbackField.GetValue(duel)>0;
    // Read the actual shuffled pools without consuming any draws or touching
    // the opponent's sequence. Only newly unlocked moves gate each phase.
    void ReadForms()
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
        var pools=(Array)typeof(ArenaDuel).GetField("FormMoves",flags).GetValue(null);
        var timing=motion.GetType().GetMethod("Timing",flags);
        for(int i=0;i<pools.Length;i++)
        {
            signatures[i]=new HashSet<string>();
            foreach(object move in (Array)pools.GetValue(i))
            {
                var name=move.ToString();
                if(aimCommit.ContainsKey(name))continue;
                var data=timing.Invoke(null,new[]{move});
                aimCommit.Add(name,(float)data.GetType().GetField("commit").GetValue(data));
                signatures[i].Add(name);
            }
        }
        if(pools.Length!=3||aimCommit.Count!=8||signatures.Any(group=>group.Count==0))
            throw new InvalidOperationException("Expected eight attacks across three progressively unlocked forms.");
    }
    void Start()
    {
        try
        {
            folder=RecordGuardianCombat.Output;
            string frames=Path.Combine(folder,"frames");
            Directory.CreateDirectory(frames);
            // Restrict cleanup to this fixture's numbered output, retaining prior published videos.
            foreach(var file in Directory.EnumerateFiles(frames,"frame_??????.jpg"))
                if(int.TryParse(Path.GetFileNameWithoutExtension(file).Substring(6),out _))File.Delete(file);
            File.WriteAllText(Path.Combine(folder,"progress.txt"),"Starting eight-move review");
            module=Object.FindObjectOfType<CulturalRoamingModule>();
            guardian=Object.FindObjectOfType<BronzeGuardian>();duel=module.GetComponent<ArenaDuel>();sword=module.GetComponent<ArenaSwordInteraction>();
            motion=typeof(BronzeGuardian).GetProperty("Motion",Priv).GetValue(guardian);
            ReadForms();
            knockbackField=typeof(ArenaDuel).GetField("knockbackRemaining",Priv);
            attackStartedField=typeof(ArenaDuel).GetField("attackStartedAt",Priv);
            attackDurationField=typeof(ArenaDuel).GetField("attackDuration",Priv);
            playerBody=module.origin.GetComponent<CharacterController>();
            if(!playerBody||!playerBody.enabled)throw new InvalidOperationException("Action review requires the real enabled player CharacterController.");
            var authored=guardian.transform.Find("Authored Shaolin Guardian");
            var joints=authored.GetComponentsInChildren<Transform>(true);
            guardianHead=joints.First(t=>t.name=="Head");leftFoot=joints.First(t=>t.name=="Foot.L");rightFoot=joints.First(t=>t.name=="Foot.R");
            foreach(var sim in Object.FindObjectsOfType<XRDeviceSimulator>())sim.enabled=false;
            foreach(var ctrl in module.origin.GetComponentsInChildren<ActionBasedController>(true)){ctrl.enableInputTracking=false;ctrl.enabled=false;}
            var grounding=module.GetComponent<ChineseSimulatorGrounding>();if(grounding)grounding.enabled=false;
            foreach(var tracked in module.origin.GetComponentsInChildren<Behaviour>())
                if(tracked.GetType().Name=="TrackedPoseDriver")tracked.enabled=false;
            typeof(CulturalRoamingModule).GetProperty("InChinese").SetValue(module,true);module.ChineseScore.Begin();
            viewerAnchor=new Vector3(547,8,-37);
            module.origin.MoveCameraToWorldLocation(viewerAnchor);
            duelForward=Vector3.ProjectOnPlane(viewerAnchor-guardian.transform.position,Vector3.up).normalized;
            // Opposite the sword hand, with the player to the right of the
            // guardian in frame so the blade no longer masks his reaching arm.
            observerDirection=Quaternion.AngleAxis(53,Vector3.up)*duelForward;
            viewRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(guardian.transform.position-viewerAnchor,Vector3.up));
            module.origin.Camera.transform.rotation=viewRotation;
            left=module.origin.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Left Controller");
            right=module.origin.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Right Controller");
            hand=right.GetComponentInChildren<XRDirectInteractor>(true);
            foreach(var ray in Object.FindObjectsOfType<XRInteractorLineVisual>())ray.enabled=false;
            // Use the track's own midday lighting so the feet and contact are readable.
            var day=Object.FindObjectOfType<IslandDayNightCycle>();
            if(day){day.startHour=12;day.RestartDay();day.enabled=false;}
            foreach(var c in Object.FindObjectsOfType<Camera>())c.enabled=false;
            camera=new GameObject("Action review observer").AddComponent<Camera>();camera.enabled=false;
            camera.fieldOfView=44;camera.nearClipPlane=.05f;camera.farClipPlane=180;
            // Use a fixed three-quarter direction on each side of the review.
            observerFloor=guardian.transform.position;
            FrameObserver("Guard");
            foreach(var listener in Object.FindObjectsOfType<AudioListener>())listener.enabled=false;
            camera.gameObject.AddComponent<AudioListener>();
            target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};target.Create();camera.targetTexture=target;
            pixels=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            BuildOverlay();
            Time.timeScale=1;Time.captureFramerate=Fps;Application.runInBackground=true;
            var config=AudioSettings.GetConfiguration();config.speakerMode=AudioSpeakerMode.Stereo;AudioSettings.Reset(config);
            recordingAudio=AudioRenderer.Start();
            if(recordingAudio)sound=new BinaryWriter(File.Create(Path.Combine(folder,"audio.f32")));
            File.WriteAllText(Path.Combine(folder,"audio-format.txt"),AudioSettings.outputSampleRate+" 2");
            events.Add($"Unity Play Mode; automated input; normal game-time playback; no motion interpolation or retiming.\nRecorded close three-quarter observer camera; not a headset performance measurement.\nReal XRI sword grab and contact detection. No injected hit events, energy edits, invulnerability, or opponent-rule overrides.\nReal CharacterController movement with alternating sidesteps. Unity random seed at pickup: {ShuffleSeed}.\n");
            gameObject.AddComponent<GuardianReviewInput>().capture=this;
        }
        catch(Exception e){Finish("FAIL setup: "+e);}
    }
    void BuildOverlay()
    {
        var go=new GameObject("Recording labels",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));overlay=go.GetComponent<Canvas>();
        overlay.renderMode=RenderMode.ScreenSpaceCamera;overlay.worldCamera=camera;overlay.planeDistance=.3f;overlay.sortingOrder=1000;
        var scale=go.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(Width,Height);
        void Backplate(Vector2 pos,Vector2 size)
        {
            var image=new GameObject("Caption backing",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(go.transform,false);
            image.rectTransform.anchorMin=image.rectTransform.anchorMax=image.rectTransform.pivot=new Vector2(0,1);
            image.rectTransform.anchoredPosition=pos;image.rectTransform.sizeDelta=size;
            image.color=new Color(.04f,.06f,.07f,.72f);image.raycastTarget=false;
        }
        Backplate(new Vector2(14,-9),new Vector2(348,125));
        Backplate(new Vector2(14,-647),new Vector2(500,63));
        void Label(string name,string value,Vector2 pos,Vector2 size,int fontSize,Color color)
        {
            var text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();text.transform.SetParent(go.transform,false);
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(0,1);text.rectTransform.pivot=new Vector2(0,1);text.rectTransform.anchoredPosition=pos;text.rectTransform.sizeDelta=size;
            text.text=value;text.fontSize=fontSize;text.color=color;text.raycastTarget=false;text.fontStyle=FontStyles.Bold;
            if(name=="Current action")status=text;
        }
        Label("Title","SHAOLIN BRONZE GUARDIAN",new Vector2(28,-18),new Vector2(350,30),20,Color.white);
        // Keep labels at the side; the overhead health bar and full punching arm
        // occupy the centre of the closer framing.
        Label("Current action","",new Vector2(28,-52),new Vector2(350,116),20,new Color(1,.8f,.36f));
        Label("Caption","UNITY PLAY MODE  |  SCRIPTED INPUT  |  1x / 60 FPS",new Vector2(28,-657),new Vector2(480,25),16,Color.white);
        Label("Contact disclosure","XRI GRAB  |  LIVE CONTACT DETECTION",new Vector2(28,-683),new Vector2(430,23),14,Color.white);
    }
    void DrivePlayer(float t)
    {
        sidestepping=false;
        knockbackAtInput=Knockback;
        if(!started||!duel.Active||duel.PlayerDowned||duel.PlayerEnergy<=0)return;
        var head=module.origin.Camera.transform;
        float startedAt=(float)attackStartedField.GetValue(duel);
        if(duel.AttackTelegraph&&startedAt>lastAttackStart+.001f)
        {
            lastAttackStart=attackStart=startedAt;attackDuration=(float)attackDurationField.GetValue(duel);
            attackCount++;evadeLogged=false;
            dodge=attackCount%3!=1||duel.PlayerEnergy<=60;
            attackForward=Vector3.ProjectOnPlane(head.position-guardian.transform.position,Vector3.up).normalized;
            attackSide=Vector3.Cross(Vector3.up,attackForward)*(evades%2==0?-1:1);
            events.Add($"{t:F3} Opponent attack {attackCount} {Action}; {(dodge?"sidestep":"hold position / allow real hit")}");
        }
        // Let the initial chase reach the player. Moving a target at a permanent
        // 1.30 m radius made the revised 1.02 m stopping distance chase forever.
        float distance=Vector3.ProjectOnPlane(head.position-guardian.transform.position,Vector3.up).magnitude;
        engaged|=distance<=1.13f||duel.AttackTelegraph;
        if(!engaged||knockbackAtInput||duel.IsEvading||(swinging&&evaded))return;
        // Plant the simulated player's feet during contact. Real knockback
        // is still applied by ArenaDuel, irrespective of this input.
        if(swinging&&t-swingStart>.13f&&t-swingStart<.45f)return;
        string action=Action;
        float phase=attackDuration>0?(Time.time-attackStart)/attackDuration:1;
        // Start the diagonal retreat while the guardian can still turn to
        // follow it. Its sampled limbs and the player's capsule decide hits.
        sidestepping=dodge&&aimCommit.TryGetValue(action,out float commit)&&phase>=commit*.4f&&phase<.73f;
        var goal=guardian.transform.position+duelForward*EngageDistance;
        if(sidestepping)
        {
            goal=guardian.transform.position+attackForward*(EngageDistance+.40f)+attackSide*SidestepDistance;
            if(!evadeLogged){evadeLogged=true;evades++;events.Add($"{t:F3} Physical sidestep {evades}; attack phase {phase:F2}");}
        }
        // Horizontal movement goes through the actual player collision capsule.
        // Do not cancel the game's knockback or move its hit target separately.
        var delta=Vector3.ProjectOnPlane(goal-head.position,Vector3.up);
        playerBody.Move(Vector3.ClampMagnitude(delta,(sidestepping?SidestepSpeed:1.7f)/Fps));
    }
    void FrameObserver(string action)
    {
        var floor=guardian.transform.position;
        if(!reverseCamera && changeSideAt>=0 && T>=changeSideAt+.46f)
        {
            // A single reverse angle at the simulated hand's change of side
            // keeps the recovery visible behind the foreground controller.
            reverseCamera=true;
            observerDirection=Quaternion.AngleAxis(-53,Vector3.up)*duelForward;
            observerFloor=floor;
            events.Add($"{T:F3} Reverse observer angle. Continuous simulation and capture.");
        }
        bool upright=action!="Fall"&&action!="Rise";
        float bodyHeight=guardianHead.position.y+.25f-floor.y;
        // Lower the framing gently for the extended feet in Fall/Rise. Keep
        // the whole recovery in shot instead of cutting away or accelerating it.
        float framing=!upright ? .91f : action=="Shift" ? .96f : duel.IsEvading ? 1.02f : 1.11f;
        observerFocusHeight=Mathf.MoveTowards(observerFocusHeight,framing,.80f/Fps);
        // Hold the lateral framing for a sidestep so the viewer sees the
        // displacement against the mat. Ease back onto the moving actor.
        var lateral=Vector3.Cross(Vector3.up,observerDirection);
        var lag=Vector3.Project(observerFloor-floor,lateral);
        observerFloor=floor+Vector3.ClampMagnitude(lag*(duel.IsEvading?1f:.90f),.55f);
        var focus=observerFloor+Vector3.up*observerFocusHeight;
        camera.transform.position=focus+observerDirection*ObserverDistance+Vector3.up*.38f;
        camera.transform.LookAt(focus);
        if(upright&&bodyHeight>1.3f)
        {
            var top=camera.WorldToViewportPoint(guardianHead.position+Vector3.up*.25f);
            var bottom=camera.WorldToViewportPoint((leftFoot.position.y<rightFoot.position.y?leftFoot.position:rightFoot.position)-Vector3.up*.08f);
            if(aimCommit.ContainsKey(action))minUprightPixels=Mathf.Min(minUprightPixels,(top.y-bottom.y)*Height);
        }
    }
    public void DriveControllers()
    {
        if(done||!module)return;
        try
        {
            float t=T;
            DrivePlayer(t);
            var head=module.origin.Camera.transform;
            // Finish the attempted stroke towards the original opening when
            // the opponent sidesteps. Do not steer it back onto a moving target.
            if(swinging&&duel.IsEvading)evaded=true;
            if(!swinging||!evaded)aimPoint=duel.OpponentBody.bounds.center;
            var forward=Vector3.ProjectOnPlane(aimPoint-head.position,Vector3.up).normalized;
            if(forward.sqrMagnitude<.5f)forward=Vector3.forward;
            head.rotation=Quaternion.LookRotation(forward);
            var side=Vector3.Cross(Vector3.up,forward);
            float stroke=swinging?Mathf.Clamp01((t-swingStart)/.6f):0;
            // Change the simulated controller's approach side while the
            // guardian is down. Neither dodge direction is set by the test.
            if(changeSideAt<0&&falls==1&&!swinging)
            {
                changeSideAt=t;
                events.Add($"{t:F3} Controller changes side during the first knockdown");
            }
            float crossBody=changeSideAt<0?0:Mathf.SmoothStep(0,1,(t-changeSideAt)/.92f);
            float sign=1-2*crossBody;
            var restsAt=head.position+forward*Mathf.Lerp(.16f,.27f,crossBody)+side*Mathf.Lerp(.37f,-.16f,crossBody)-Vector3.up*.61f;
            var arm=restsAt;
            var restDirection=(side*(sign*.76f)+forward*.30f-Vector3.up*.46f).normalized;
            var direction=restDirection;
            if(swinging)
            {
                // Use a short reversible arc that meets the outside of the
                // collider. A deep follow-through pulls the hand off a clamped prop.
                float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.42f,stroke))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,1,stroke)));
                arm=Vector3.Lerp(restsAt,head.position+forward*.33f+side*Mathf.Lerp(.32f,-.17f,crossBody)-Vector3.up*.32f,reach);
                var toCenter=Vector3.ProjectOnPlane(aimPoint-arm,Vector3.up);
                float angle=Mathf.Asin(Mathf.Clamp01(.508f/Mathf.Max(.51f,toCenter.magnitude)));
                var tangent=toCenter.normalized;
                var swingDirection=(tangent*Mathf.Cos(angle)+Vector3.Cross(Vector3.up,tangent)*(sign*Mathf.Sin(angle))+Vector3.up*.15f).normalized;
                direction=Vector3.Slerp(restDirection,swingDirection,reach);
            }
            right.SetPositionAndRotation(arm,Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Inverse(controllerToGrip));
            left.SetPositionAndRotation(head.position+forward*Mathf.Lerp(.32f,.20f,crossBody)-side*Mathf.Lerp(.26f,.4f,crossBody)-Vector3.up*.43f,Quaternion.LookRotation(forward+Vector3.up*.25f));
            if(!started&&t>=2f)
            {
                UnityEngine.Random.InitState(ShuffleSeed);
                hand.StartManualInteraction((IXRSelectInteractable)sword.Grab);
                if(!sword.Grab.isSelected||!duel.Active)throw new InvalidOperationException("Sword pickup did not start a duel.");
                gripExpectedAt=t+sword.Grab.attachEaseInTime;
                controllerToGrip=Quaternion.Inverse(right.rotation)*hand.GetAttachTransform(sword.Grab).rotation;
                right.rotation=Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Inverse(controllerToGrip);
                started=true;events.Add($"{t:F3} Sword pickup / duel start");
            }
            if(started)right.position+=arm-hand.GetAttachTransform(sword.Grab).position;
            if(started&&duel.CanPlayerAttack&&signatures[(int)guardian.CurrentForm].IsSubsetOf(completed)&&
                hitCount<6&&!swinging&&t>=nextSwing&&!duel.AttackTelegraph&&!duel.IsEvading&&
                !sidestepping&&!knockbackAtInput&&Action!="Fall"&&Action!="Rise"&&
                Vector3.ProjectOnPlane(head.position-guardian.transform.position,Vector3.up).magnitude<=1.15f)
            {
                swinging=true;swingStart=t;hitSent=evaded=false;oldEnergy=duel.MonkEnergy;
                events.Add($"{t:F3} Controller stroke {++attempts} during {Action}");
            }
            if(swinging&&!hitSent&&duel.MonkEnergy<oldEnergy)
            {
                hitSent=true;hitCount++;
                events.Add($"{t:F3} XRI contact {hitCount}; guardian energy {duel.MonkEnergy}");
            }
            if(swinging&&t-swingStart>=.6f)
            {
                if(!hitSent)
                {
                    if(evaded)evadedSwings++;
                    events.Add($"{t:F3} Stroke {attempts} missed; guardian stepped={evaded}");
                }
                swinging=false;nextSwing=t+.10f;
            }
        }
        catch(Exception e){Finish("FAIL driving: "+e);}
    }
    void CheckGrip()
    {
        if(!started)return;
        if(!sword.Grab.isSelected)throw new InvalidOperationException($"Lost XRI grab at {T:F3} s.");
        float gap=Vector3.Distance(sword.Grab.attachTransform.position,hand.GetAttachTransform(sword.Grab).position);
        if(float.IsInfinity(gap)||float.IsNaN(gap))throw new InvalidOperationException("Invalid grip pose.");
        // Measure the rack-to-hand easing separately. Check every held frame,
        // including both ends of the displacement applied by ArenaDuel.Update.
        if(T<gripExpectedAt){maxPickupGap=Mathf.Max(maxPickupGap,gap);return;}
        bool knocked=knockbackAtInput||Knockback;
        if(gap>maxGripError+.005f||gap>=.06f)
            events.Add($"{T:F3} Grip separation {gap:F4} m; stroke={swinging}; knockback={knocked}");
        maxGripError=Mathf.Max(maxGripError,gap);
        if(!knocked)return;
        knockbackFrames++;
        maxKnockbackGap=Mathf.Max(maxKnockbackGap,gap);
        if(!swinging)return;
        simultaneousFrames++;
        maxSimultaneousGap=Mathf.Max(maxSimultaneousGap,gap);
    }
    void LateUpdate()
    {
        if(done||!camera)return;
        try
        {
            var action=Action;
            // Camera.Render below precedes the player loop's before-render
            // callbacks. Give XRI the same final pose update after knockback.
            if(sword.Grab.isSelected)
                sword.Grab.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender);
            CheckGrip();
            if(started&&forms.Add(guardian.CurrentForm))
                events.Add($"{T:F3} Form {guardian.CurrentForm}; guardian energy {duel.MonkEnergy}");
            if(action!=lastAction)
            {
                events.Add($"{T:F3} {action}");
                if(lastAction=="StepLeft"||lastAction=="StepRight")
                {
                    float travel=Vector3.ProjectOnPlane(guardian.transform.position-stepOrigin,Vector3.up).magnitude;
                    if(travel>=.60f&&(action=="Guard"||action=="Run"))fullSteps++;
                    events.Add($"{T:F3} Guardian step distance {travel:F3} m; returned to {action}");
                }
                if(action=="StepLeft"||action=="StepRight")stepOrigin=guardian.transform.position;
                if(action=="Fall")falls++;if(action=="Rise")rises++;
                if(lastAction=="Rise"&&action=="Guard")completedRises++;
                if(lastAction!=null&&aimCommit.ContainsKey(lastAction)&&(action=="Guard"||action=="Run"))
                {
                    completed.Add(lastAction);
                    events.Add($"{T:F3} Completed {lastAction} through recovery");
                }
                lastAction=action;observed.Add(action);
            }
            FrameObserver(action);
            status.text=$"{guardian.Title}\n{T:00.00}s   {action.ToUpperInvariant()}\nPLAYER {duel.PlayerEnergy:0}   |   {completed.Count}/8 MOVES";
            foreach(var canvas in Object.FindObjectsOfType<Canvas>())
                if(canvas!=overlay && canvas.name!="Bronze Guardian overhead health")canvas.enabled=false;
            var health=GameObject.Find("Bronze Guardian overhead health");
            if(health)health.transform.rotation=Quaternion.LookRotation(health.transform.position-camera.transform.position,Vector3.up);
            camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);pixels.Apply(false);RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(folder,"frames",$"frame_{frame:D6}.jpg"),pixels.EncodeToJPG(94));
            if(recordingAudio){int count=AudioRenderer.GetSampleCountForCaptureFrame();using(var buffer=new NativeArray<float>(count*2,Allocator.Temp)){if(AudioRenderer.Render(buffer))foreach(float value in buffer)sound.Write(value);}}
            frame++;
            if(frame%120==0)File.WriteAllText(Path.Combine(folder,"progress.txt"),$"{frame}/{Mathf.RoundToInt(Length*Fps)} frames; {action}; moves={completed.Count}/8; hits={hitCount}; falls={falls}; rises={completedRises}; guardian steps={duel.Evasions}; max grip={maxGripError:F4} m");
            bool complete=hitCount==6&&falls>=2&&completedRises>=2&&evades>=1&&fullSteps>=1&&evadedSwings>=1&&minUprightPixels>=400&&
                duel.Active&&duel.PlayerEnergy>0&&!duel.PlayerDowned&&forms.Count==3&&completed.SetEquals(aimCommit.Keys);
            // Stop on the guard beat after the eighth completed move. Avoid
            // cutting halfway through the next move or adding idle padding.
            if(complete&&reviewCompleteAt<0)reviewCompleteAt=T;
            if(frame>=Mathf.RoundToInt(Length*Fps)||(reviewCompleteAt>=0&&T>=reviewCompleteAt+.067f))
            {
                Finish(complete&&maxGripError<.06f?"PASS":"INCOMPLETE");
            }
        }
        catch(Exception e){Finish("FAIL capturing: "+e);}
    }
    void Finish(string result)
    {
        if(done)return;done=true;
        sound?.Dispose();if(recordingAudio)AudioRenderer.Stop();Time.captureFramerate=0;
        events.Add($"XRI pickup easing until {gripExpectedAt:F3}s, peak rack-to-hand distance {maxPickupGap:F4} m.");
        events.Add($"Grip during knockback: {knockbackFrames} frames, peak {maxKnockbackGap:F4} m. During simultaneous stroke and knockback: {simultaneousFrames} frames, peak {maxSimultaneousGap:F4} m.");
        result+=$" {frame} frames at {Fps} fps; peak grip separation={maxGripError:F4} m; strokes={attempts}; contacts={hitCount}; falls={falls}; rises={rises}; completed rises={completedRises}; completed moves={string.Join(",",completed)}; sidesteps={evades}; guardian steps={(duel?duel.Evasions:0)}; full guardian steps={fullSteps}; evaded swings={evadedSwings}; smallest attacking pose height={minUprightPixels:F1}px; actions={string.Join(",",observed)}";
        events.Add(result);Directory.CreateDirectory(RecordGuardianCombat.Output);File.WriteAllLines(Path.Combine(RecordGuardianCombat.Output,"events.txt"),events);
        Debug.Log(result);EditorApplication.Exit(result.StartsWith("PASS")?0:1);
    }
}
#endif
