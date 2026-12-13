using System;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CulturalRoaming;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// Collision, interruption and reaction-time checks in the actual arena.
// The full input-to-step path is exercised separately by RecordGuardianCombat.
[InitializeOnLoad]
public static class VerifyGuardianFootwork
{
    const string Key="VerifyGuardianFootwork";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static ArenaDuel duel;
    static CulturalRoamingModule module;
    static BronzeGuardian actor;
    static ArenaSwordInteraction sword;
    static Rigidbody body;
    static Vector3 start,previous,side;
    static float began,ended,peakStep;
    static int step;
    static string report;

    static VerifyGuardianFootwork()=>EditorApplication.update+=Tick;
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Require(bool value,string error){if(!value)throw new InvalidOperationException(error);}
    static void Set(string key,object value)=>typeof(ArenaDuel).GetField(key,Private).SetValue(duel,value);
    static bool Begin(int sign)=>(bool)typeof(ArenaDuel).GetMethod("BeginStep",Private).Invoke(duel,new object[]{sign});
    static bool Clear(Vector3 origin,Vector3 travel)=>(bool)typeof(ArenaDuel).GetMethod("StepClear",Private).Invoke(duel,new object[]{origin,travel});
    static void Finish(bool ok,string detail)
    {
        var result=(ok?"PASS":"FAIL")+"\n"+report+detail;
        Directory.CreateDirectory("Library/CulturalRoaming");
        File.WriteAllText("Library/CulturalRoaming/verify-guardian-footwork.txt",result);
        Debug.Log("GUARDIAN_FOOTWORK "+result);
        SessionState.SetBool(Key,false);
        if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);else EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.frameCount<15)return;
        try
        {
            if(step>0)Require(Time.time-began<8,"Timeout at step "+step);
            switch(step)
            {
                case 0:
                    module=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                    duel=module.GetComponent<ArenaDuel>();actor=UnityEngine.Object.FindObjectOfType<BronzeGuardian>();
                    sword=module.GetComponent<ArenaSwordInteraction>();body=actor.GetComponent<Rigidbody>();
                    foreach(var sim in UnityEngine.Object.FindObjectsOfType<XRDeviceSimulator>())sim.enabled=false;
                    foreach(var ctrl in module.origin.GetComponentsInChildren<ActionBasedController>(true))
                    {ctrl.enableInputTracking=false;ctrl.enabled=false;}
                    typeof(CulturalRoamingModule).GetProperty("InChinese").SetValue(module,true);
                    module.ChineseScore.Begin();
                    body.position=start=previous=new Vector3(547,6.37f,-36.5f);body.rotation=Quaternion.identity;
                    side=Vector3.right;
                    module.origin.MoveCameraToWorldLocation(start+Vector3.up*1.63f+Vector3.forward*1.04f);
                    Physics.SyncTransforms();
                    var hand=module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First(h=>h.enabled);
                    hand.StartManualInteraction((IXRSelectInteractable)sword.Grab);
                    Require(duel.Active,"Could not start the test round");
                    hand.EndManualInteraction();
                    Set("nextAttack",Time.time+4);
                    began=Time.time;step++;break;
                case 1:
                    if(Time.time-began<.5f)return;
                    Require(!duel.IsEvading&&duel.Evasions==0,"Idle player triggered a step");
                    Require(!Clear(new Vector3(554.4f,6.37f,-36.5f),side*.68f),"Would step off arena");
                    var obstacle=new GameObject("Evasion clearance test").AddComponent<BoxCollider>();
                    obstacle.size=new Vector3(.12f,1.4f,.6f);
                    obstacle.transform.position=start+side*.9f+Vector3.up;
                    Physics.SyncTransforms();
                    Require(!Clear(start,side*.68f)&&Clear(start,-side*.68f),"Blocked side not detected");
                    Require(Begin(1)&&duel.IsEvading&&duel.Evasions==1,"Did not step to alternate side");
                    UnityEngine.Object.Destroy(obstacle.gameObject);
                    step++;break;
                case 2:
                    float delta=Vector3.Distance(body.position,previous);previous=body.position;
                    peakStep=Mathf.Max(peakStep,delta);
                    Require(duel.OpponentBody.enabled&&duel.BlocksHeldSword&&!duel.AttackTelegraph,"Evasion disabled collision or left an attack active");
                    if(duel.IsEvading)return;
                    float displacement=Vector3.Dot(start-body.position,side);
                    Require(Mathf.Abs(displacement-.68f)<.035f&&peakStep<.18f,"Invalid side travel "+displacement+" peak "+peakStep);
                    Require(!Begin(1),"No cooldown after sidestep");
                    report=$"Blocked side avoided. Stage edge rejected. Body moved {displacement:F3} m. Peak frame step {peakStep:F3} m. Collider remained live. Cooldown enforced.\n";
                    ended=Time.time;step++;break;
                case 3:
                    if(!duel.AttackTelegraph)return;
                    float elapsed=Time.time-ended;
                    Require(elapsed<.75f,"Too slow to reengage "+elapsed);
                    report+=$"Counter wind-up after {elapsed:F3} s.\n";
                    // A later, legal step must be interruptible by normal incoming damage.
                    Set("nextEvade",0f);Set("attackEndAt",0f);
                    Require(Begin(-1),"Could not start second step");
                    ended=Time.time;step++;break;
                case 4:
                    if(Time.time-ended<.14f)return;
                    Require(duel.IsEvading,"Step ended prematurely");
                    Require(duel.ReceiveSwordQiHit()&&duel.MonkEnergy==82&&!duel.IsEvading,"Hit was ignored or step was not interrupted");
                    Finish(true,"Mid-step damage registered and interrupted the evasion.");
                    break;
            }
        }
        catch(Exception e){Finish(false,"Step "+step+" "+e);}
    }
}
