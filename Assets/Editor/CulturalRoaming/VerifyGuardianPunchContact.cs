using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Uses the imported SG skeletal clips, animated hand and ankle joints and a real
// CharacterController capsule. No scene progression or Quest device is required.
public static class VerifyGuardianPunchContact
{
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> results=new List<string>();
    static Type motionType,actionType;
    static GameObject root;
    static ArenaDuel duel;
    static BronzeGuardian guardian;
    static CharacterController player;
    static object motion;
    static MethodInfo update,play,strikeCenter,heading,wantsApproach;
    static float closest,firstDamageAt;

    public static void Run()
    {
        results.Clear();var oldScene=SceneManager.GetActiveScene();Scene testScene=default;
        bool success=false;
        try
        {
            Debug.Log("GUARDIAN_PUNCH_REGRESSION START");
            testScene=Application.isBatchMode
                ?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single)
                :EditorSceneManager.NewPreviewScene();
            root=new GameObject("Guardian punch contact regression");
            SceneManager.MoveGameObjectToScene(root,testScene);
            duel=root.AddComponent<ArenaDuel>();duel.enabled=false;
            var actor=new GameObject("Test guardian");actor.transform.SetParent(root.transform,false);
            guardian=actor.AddComponent<BronzeGuardian>();guardian.enabled=false;
            var prefab=Resources.Load<GameObject>("ArenaCombat/ShaolinGuardian");
            Require(prefab,"Missing ShaolinGuardian resources prefab");
            var visual=UnityEngine.Object.Instantiate(prefab,actor.transform,false);
            foreach(var animator in visual.GetComponentsInChildren<Animator>())animator.enabled=false;
            foreach(var animation in visual.GetComponentsInChildren<Animation>())animation.enabled=false;
            motionType=typeof(ArenaDuel).Assembly.GetType("CulturalRoaming.GuardianMotion",true);
            actionType=motionType.GetNestedType("Action",BindingFlags.Public|BindingFlags.NonPublic);
            motion=Activator.CreateInstance(motionType,new object[]{actor.transform,visual.transform});
            Set(guardian,"motion",motion);Set(duel,"guardian",guardian);Set(duel,"monk",actor.transform);
            var p=new GameObject("Tracked player body");p.transform.SetParent(root.transform,false);
            player=p.AddComponent<CharacterController>();player.height=1.72f;player.radius=.22f;player.center=Vector3.up*.86f;
            var c=new GameObject("Tracked head");c.transform.SetParent(p.transform,false);c.transform.localPosition=Vector3.up*1.63f;
            Set(duel,"cameraView",c.AddComponent<Camera>());Set(duel,"playerController",player);
            Set(duel,"phase",Enum.Parse(typeof(ArenaDuel).GetNestedType("Phase",BindingFlags.NonPublic),"Fighting"));
            Set(duel,"playerEnergy",100f);Set(duel,"monkEnergy",100f);
            update=motionType.GetMethod("Update",All);play=motionType.GetMethod("Play",All);strikeCenter=motionType.GetMethod("StrikeCenter",All);
            heading=typeof(ArenaDuel).GetMethod("AttackHeading",All);
            wantsApproach=typeof(ArenaDuel).GetMethod("WantsToApproach",BindingFlags.Static|BindingFlags.NonPublic);
            var callback=Delegate.CreateDelegate(typeof(Action),duel,typeof(ArenaDuel).GetMethod("ProcessOpponentStrike",All));
            motionType.GetEvent("PoseSampled",All).AddEventHandler(motion,callback);
            foreach(var move in new[]{"Mountain","Palm","Wind","Cross","Awakened","Sweep","Shift","Kick"})
            {
                RunStrike(move,new Vector3(0,0,1.0f),null);
                Require(Mathf.Abs(duel.PlayerEnergy-90)<.001f,$"{move}: near animated contact did not deal exactly 10 damage; energy={duel.PlayerEnergy}, closest joint/body axis={closest:F3}");
                if(move=="Cross")Require(firstDamageAt>=.22f&&firstDamageAt<=.37f,"Cross: standing in range must register the opening hand");
                Pass($"{move}: animated contact at 1.00 m; one hit only at {firstDamageAt:P1}, closest axis {closest:F3} m");
                RunStrike(move,new Vector3(0,0,1.45f),null);
                Require(duel.PlayerEnergy==100,$"{move}: remote air punch dealt damage");
                RunStrike(move,new Vector3(1,0,.2f),null);
                Require(duel.PlayerEnergy==100,$"{move}: side air punch dealt damage");
                Pass(move+": far and side targets take no damage");
                RunStrike(move,new Vector3(0,0,1.0f),t=>{
                    if(t>=(move=="Cross"?.18f:.30f))player.transform.position=new Vector3(move=="Sweep"?1.1f:.85f,0,1.0f);
                });
                Require(duel.PlayerEnergy==100,$"{move}: dodging after commitment still took damage");
                Pass(move+": post-commitment side dodge avoids damage");
                bool interrupted=false;
                RunStrike(move,Vector3.forward,t=>{
                    if(interrupted||t<(move=="Cross"?.20f:.32f))return;
                    interrupted=true;
                    play.Invoke(motion,new object[]{Enum.Parse(actionType,"Recoil"),.08f,.28f,true});
                });
                Require(interrupted&&duel.PlayerEnergy==100,move+": interrupted action still dealt damage");
                Pass(move+": interrupted before contact, no delayed damage");
            }
            RunStrike("Cross",Vector3.forward*1.45f,t=>{
                if(t>=.44f)player.transform.position=Vector3.forward;
            });
            Require(duel.PlayerEnergy==90&&firstDamageAt>=.50f&&firstDamageAt<=.68f,
                $"Cross: returning in range for the second hand failed, energy={duel.PlayerEnergy}, damage phase={firstDamageAt:F3}");
            Pass($"Cross: first hand missed, second hand hit once at {firstDamageAt:P1}");
            CheckFacing();CheckApproach();CheckThinSweep();CheckSelection();CheckSteps();
            success=true;
        }
        catch(Exception ex){results.Add("FAIL "+ex);Debug.LogError("GUARDIAN_PUNCH_REGRESSION FAIL "+ex);}
        finally
        {
            // BronzeGuardian normally owns/destroys its runtime visual; this fixture
            // separately owns the prefab and only lends it the sampler.
            if(guardian)Set(guardian,"motion",null);
            if(root)UnityEngine.Object.DestroyImmediate(root);
            if(testScene.IsValid()&&!Application.isBatchMode)EditorSceneManager.ClosePreviewScene(testScene);
            if(oldScene.IsValid()&&oldScene.isLoaded)SceneManager.SetActiveScene(oldScene);
            string path="Library/CulturalRoaming/verify-guardian-punch-contact.txt";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,(success?"PASS":"FAIL")+"\n"+string.Join("\n",results));
            Debug.Log("GUARDIAN_PUNCH_REGRESSION "+(success?"PASS":"FAIL")+" — "+path);
            if(Application.isBatchMode)EditorApplication.Exit(success?0:1);
        }
    }
    static void RunStrike(string name,Vector3 playerPosition,Action<float> beforeSample)
    {
        Set(duel,"attackPending",false);Set(duel,"playerEnergy",100f);Set(duel,"knockbackRemaining",0f);
        player.transform.position=playerPosition;guardian.transform.rotation=Quaternion.identity;
        var guard=Enum.Parse(actionType,"Guard");var action=Enum.Parse(actionType,name);
        play.Invoke(motion,new object[]{guard,0f,0f,true});update.Invoke(motion,new object[]{0f});
        float seconds=(float)motionType.GetMethod("AttackSeconds",BindingFlags.Public|BindingFlags.Static).Invoke(null,new[]{action});
        float tempo=(name=="Mountain"||name=="Palm")?.92f:(name=="Wind"||name=="Cross")?1.12f:1.32f;seconds/=tempo;
        play.Invoke(motion,new object[]{action,.12f,seconds,true});
        Set(duel,"attackMove",action);Set(duel,"attackPending",true);Set(duel,"previousStrikePhase",0f);
        Set(duel,"previousLeftStrike",strikeCenter.Invoke(motion,new object[]{true}));
        Set(duel,"previousRightStrike",strikeCenter.Invoke(motion,new object[]{false}));
        Set(duel,"attackStartedAt",Time.time);Set(duel,"attackDuration",seconds);Set(duel,"attackEndAt",Time.time+seconds);
        closest=float.PositiveInfinity;firstDamageAt=-1;
        // 120 samples also exercise repeated callback frames after the initial contact.
        for(int i=1;i<=120;i++)
        {
            float t=i/120f;beforeSample?.Invoke(t);update.Invoke(motion,new object[]{seconds/120f});
            if(duel.PlayerEnergy<100&&firstDamageAt<0)firstDamageAt=t;
            if(t>=.18f&&t<=.70f)
            {
                foreach(bool left in new[]{false,true})
                {
                    if((name=="Mountain"||name=="Palm"||name=="Kick")&&left||(name=="Wind"||name=="Sweep"||name=="Shift")&&!left)continue;
                    if(name=="Cross"&&left!=(t<.43f))continue;
                    var hand=(Vector3)strikeCenter.Invoke(motion,new object[]{left});
                    closest=Mathf.Min(closest,Vector3.ProjectOnPlane(hand-player.transform.position,Vector3.up).magnitude);
                }
            }
        }
        Require(!(bool)Get(duel,"attackPending"),name+": attack window failed to close");
    }
    static void CheckFacing()
    {
        Set(duel,"attackMove",Enum.Parse(actionType,"Mountain"));
        Set(duel,"attackPending",true);Set(duel,"attackStartedAt",10f);Set(duel,"attackDuration",1f);Set(duel,"attackEndAt",11f);
        var before=(Quaternion)heading.Invoke(duel,new object[]{Quaternion.identity,Vector3.right,10.10f,.02f});
        float turned=Quaternion.Angle(Quaternion.identity,before);
        Require(turned>2.7f&&turned<3f,"Preparation must follow at bounded 145 degrees/s");
        var after=(Quaternion)heading.Invoke(duel,new object[]{before,Vector3.left,10.35f,.02f});
        Require(Quaternion.Angle(before,after)<.001f,"Committed attack steered after release");
        Set(duel,"attackMove",Enum.Parse(actionType,"Cross"));
        var early=(Quaternion)heading.Invoke(duel,new object[]{before,Vector3.left,10.20f,.02f});
        Require(Quaternion.Angle(before,early)<.001f,"Cross kept aiming during the opening strike");
        Pass("Preparation follows at 145 degrees/s; committed strikes lock heading, including the earlier Cross commitment");
    }
    static void CheckSelection()
    {
        var next=typeof(ArenaDuel).GetMethod("NextAttack",All);
        Require(next!=null,"Missing attack selector");
        var randomState=UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(4273);
            string previous=null;
            foreach(var form in new[]{BronzeGuardian.Form.Mountain,BronzeGuardian.Form.Wind,BronzeGuardian.Form.Awakened})
            {
                var expected=new HashSet<string>(new[]{"Mountain","Palm","Shift"});
                if(form!=BronzeGuardian.Form.Wind)expected.Add("Sweep");
                if(form!=BronzeGuardian.Form.Mountain)expected.UnionWith(new[]{"Wind","Cross","Kick"});
                if(form==BronzeGuardian.Form.Awakened)expected.Add("Awakened");
                var openers=new HashSet<string>();
                for(int round=0;round<8;round++)
                {
                    var seen=new HashSet<string>();
                    for(int i=0;i<expected.Count;i++)
                    {
                        var chosen=next.Invoke(duel,new object[]{form});
                        string name=chosen.ToString();
                        if(i==0)openers.Add(name);
                        Require(previous!=name&&seen.Add(name)&&expected.Contains(name),$"{form}: invalid or repeated {name}");
                        previous=name;
                    }
                }
                Require(openers.Count>1,form+": fixed opener");
                Pass($"{form}: eight complete sets of {expected.Count} moves, {openers.Count} openers, no adjacent repeats");
            }
        }
        finally{UnityEngine.Random.state=randomState;}
    }
    static void CheckSteps()
    {
        var incoming=typeof(ArenaDuel).GetMethod("IncomingGesture",BindingFlags.Static|BindingFlags.NonPublic);
        bool Detected(Vector3 change)=> (bool)incoming.Invoke(null,new object[]{Vector3.forward,change,.016f});
        Require(Detected(Vector3.back*.035f)&&!Detected(Vector3.zero)&&!Detected(Vector3.forward*.03f)&&
            !Detected(Vector3.back*.6f)&&!Detected(Vector3.right*.04f),"Gesture direction or tracking-jump filter failed");
        Pass("Detects approaching gestures, ignores stationary, retreating, tangential and tracking jumps");
        var motionCheck=typeof(ArenaDuel).GetMethod("IndependentMotion",BindingFlags.Static|BindingFlags.NonPublic);
        var rest=new Vector3(.72f,-.8f,.33f);
        bool Independent(float angle,Vector3 extra)
        {
            var turn=Quaternion.AngleAxis(angle,Vector3.up);
            return (bool)motionCheck.Invoke(null,new object[]{rest,turn*rest+extra,Vector3.forward,turn*Vector3.forward,.016f});
        }
        Require(!Independent(6,Vector3.zero)&&!Independent(-8,Vector3.zero)&&!Independent(45,.05f*Vector3.left)
            &&Independent(5,.03f*Vector3.left),"Head and controller turn compensation failed");
        Pass("Rigid left and right turns, head-only turns with stationary hand, and snap turns ignored. Independent gesture while turning retained.");
        foreach(var dir in new[]{-1,1})
        {
            var target=Enum.Parse(actionType,dir<0?"StepLeft":"StepRight");
            var rig=(IReadOnlyDictionary<string,Transform>)motionType.GetProperty("Joints").GetValue(motion);
            play.Invoke(motion,new object[]{target,0f,.50f,true});update.Invoke(motion,new object[]{0f});
            var lead=rig[dir<0?"Foot.L":"Foot.R"];var trail=rig[dir<0?"Foot.R":"Foot.L"];
            var a=lead.position;var b=trail.position;
            float slip=0;
            for(int i=1;i<=60;i++)
            {
                float t=i/60f;
                update.Invoke(motion,new object[]{.50f/60});
                var offset=Vector3.right*dir*.68f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.825f,t));
                if(t<=.34f)slip=Mathf.Max(slip,Vector3.Distance(trail.position+offset,b));
                if(t>=.54f)slip=Mathf.Max(slip,Vector3.Distance(lead.position+offset,a+Vector3.right*dir*.68f));
            }
            Require(slip<.035f,$"{target} planted shoe slid {slip:F3} m");
            Pass($"{target}: 60 samples of imported clip, supporting ankle slip {slip:F3} m");
        }
    }
    static void CheckApproach()
    {
        bool moving=true;
        moving=(bool)wantsApproach.Invoke(null,new object[]{1.0f,moving});Require(!moving,"Did not stop at contact distance");
        foreach(float d in new[]{1.025f,1.04f,1.03f,1.10f,1.08f,1.025f})
        {moving=(bool)wantsApproach.Invoke(null,new object[]{d,moving});Require(!moving,"Near-range jitter restarted running");}
        moving=(bool)wantsApproach.Invoke(null,new object[]{1.18f,moving});Require(moving,"Did not resume chasing outside hysteresis");
        moving=(bool)wantsApproach.Invoke(null,new object[]{1.10f,moving});Require(moving,"Chase stopped before reaching contact distance");
        Pass("Approach stops at 1.02 m and resumes beyond 1.17 m without boundary oscillation");
    }
    static void CheckThinSweep()
    {
        player.transform.position=Vector3.zero;
        var test=typeof(ArenaDuel).GetMethod("SweptHandTouchesPlayer",BindingFlags.Static|BindingFlags.NonPublic);
        Require((bool)test.Invoke(null,new object[]{new Vector3(-.6f,1.3f,0),new Vector3(.6f,1.3f,0),player}),"Fast hand sweep tunneled through torso");
        Require(!(bool)test.Invoke(null,new object[]{new Vector3(-.6f,2.4f,0),new Vector3(.6f,2.4f,0),player}),"Sweep above real capsule incorrectly hit");
        Pass("Fast hand sweep crosses torso without tunneling; above-body sweep misses");
    }
    static object Get(object obj,string name)=>obj.GetType().GetField(name,All).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,All).SetValue(obj,value);
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void Pass(string message){results.Add("PASS "+message);Debug.Log("GUARDIAN_PUNCH_REGRESSION PASS "+message);}
}
