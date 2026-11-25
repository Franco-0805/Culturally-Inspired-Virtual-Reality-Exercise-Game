using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Silat;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[DefaultExecutionOrder(1250)]
public sealed class SilatScoringTestDriver:MonoBehaviour
{
    public SilatActivation station;
    public bool stationary;
    MethodInfo place;
    Transform left,right;
    void Start(){place=typeof(SilatTrainingSession).GetMethod("Place",BindingFlags.Instance|BindingFlags.NonPublic);var animator=station.coach.GetComponent<Animator>();left=FindBone("coachRight");right=FindBone("coachLeft");}
    Transform FindBone(string field)=>(Transform)typeof(SilatTrainingSession).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(station.training);
    void Update(){if(station&&station.training.CurrentStage==SilatTrainingSession.Stage.Calibrating){var yaw=Quaternion.Euler(0,station.head.eulerAngles.y,0);station.leftController.transform.position=station.head.position+yaw*new Vector3(-.8f,-.25f,0);station.rightController.transform.position=station.head.position+yaw*new Vector3(.8f,-.25f,0);}}
    void LateUpdate()
    {
        var stage=station.training.CurrentStage;
        if(stage==SilatTrainingSession.Stage.Calibrating){var yaw=Quaternion.Euler(0,station.head.eulerAngles.y,0);station.leftController.transform.position=station.head.position+yaw*new Vector3(-.8f,-.25f,0);station.rightController.transform.position=station.head.position+yaw*new Vector3(.8f,-.25f,0);}
        if(stage!=SilatTrainingSession.Stage.Following)return;
        if(stationary){station.leftController.transform.position=station.head.position+new Vector3(-.3f,-.35f,.45f);station.rightController.transform.position=station.head.position+new Vector3(.3f,-.35f,.45f);return;}
        
        station.leftController.transform.position+=station.training.GetGuidePosition(true)-station.LeftHandPosition;station.rightController.transform.position+=station.training.GetGuidePosition(false)-station.RightHandPosition;
    }
}
public static class SilatScoringVerification
{
    const string Dir="Library/SilatScoringVerification";
    static SilatActivation station;static SilatScoringTestDriver driver;static int run;static double started;static float oldScale;static readonly List<string> checks=new List<string>();
    [InitializeOnLoadMethod]static void Init(){EditorApplication.playModeStateChanged+=Changed;EditorApplication.delayCall+=()=>{if(!File.Exists(Dir+"/verify.request"))return;File.Delete(Dir+"/verify.request");try{checks.Clear();MathChecks();SessionState.SetBool("Silat.Scoring.Verify",true);EditorApplication.EnterPlaymode();}catch(Exception e){File.WriteAllText(Dir+"/status.txt","FAIL "+e);Debug.LogException(e);}};}
    static void Check(bool c,string text){if(!c)throw new Exception(text);checks.Add(text);}
    static void MathChecks(){
        foreach(var offset in new[]{new Vector3(-3,-2,-2),new Vector3(3,2,2),new Vector3(0,0,0)})
        foreach(var rotation in new[]{Quaternion.identity,Quaternion.Euler(0,180,0),Quaternion.Euler(65,90,20)})
        {
            var reach=SilatPerformanceMath.FrontReach(offset);var origin=new Vector3(4,1.5f,-3);var world=origin+rotation*reach;
            Check(Vector3.Dot(world-origin,rotation*Vector3.forward)>=.399f,"Guide remains ahead for view "+rotation.eulerAngles+" and offset "+offset);
            Check(reach.z<=.711f&&Mathf.Abs(reach.x)<=reach.z*.551f,"Guide remains inside forward reach cone.");
        }
        Check(SilatPerformanceMath.PositionScore(.05f)==1,"Position within 6 cm receives full credit.");
        Check(SilatPerformanceMath.PositionScore(.30f)==0,"30 cm error receives zero credit.");
        Check(Mathf.Abs(SilatPerformanceMath.PositionScore(.18f)-.5f)<.001f,"18 cm error receives 50 percent.");
        Check(!SilatPerformanceMath.VelocityScore(Vector3.zero,Vector3.zero,out _),"Both stationary provides no synchronization evidence.");
        Check(SilatPerformanceMath.VelocityScore(Vector3.right,Vector3.zero,out float idle)&&idle==0,"Idle hand against moving target scores zero sync.");
        SilatPerformanceMath.VelocityScore(Vector3.right,Vector3.left,out float reverse);Check(reverse==0,"Opposite motion scores zero sync.");
        SilatPerformanceMath.VelocityScore(Vector3.right,Vector3.right,out float perfect);Check(perfect==1,"Matching motion scores full sync.");
    }
    static void Changed(PlayModeStateChange state){if(!SessionState.GetBool("Silat.Scoring.Verify",false))return;if(state==PlayModeStateChange.EnteredPlayMode){checks.Clear();MathChecks();run=0;started=EditorApplication.timeSinceStartup;oldScale=Time.timeScale;EditorApplication.update+=Tick;}if(state==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;Time.timeScale=oldScale;SessionState.SetBool("Silat.Scoring.Verify",false);}}
    static void Tick(){try{
        if(EditorApplication.timeSinceStartup-started>160)throw new Exception("Scoring verification timeout.");
        if(!station){station=Object.FindObjectOfType<SilatActivation>();return;}
        station.SendMessage("OnApplicationFocus",true);
        if(!driver){foreach(var p in Object.FindObjectsOfType<SilatDesktopPreview>())p.enabled=false;foreach(var c in station.GetComponentsInChildren<MonoBehaviour>())if(c.GetType().Name=="XRDeviceSimulator")c.enabled=false;station.leftController.enableInputTracking=false;station.rightController.enableInputTracking=false;station.leftController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.rightController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.DesktopPreview=true;station.training.SuppressScoreHistory=true;station.training.Prepare();station.training.TryBegin();driver=station.gameObject.AddComponent<SilatScoringTestDriver>();driver.station=station;Time.timeScale=3;}
        if(station.training.CurrentStage==SilatTrainingSession.Stage.Complete){
            Check(station.training.MeasuredArmSpan,"Run "+run+": extended-arm calibration accepted.");
            Check(station.training.LastCoverage>.9f,"Run "+run+": valid tracking coverage >90 percent.");
            if(run==0){Check(station.training.LastAccuracy>98,"Exact target following accuracy >98: "+station.training.LastAccuracy);Check(station.training.LastSynchronization>95,"Exact moving-target sync >95: "+station.training.LastSynchronization);driver.stationary=true;run=1;station.training.TryBegin();}
            else{Check(station.training.LastSynchronization<10,"Stationary hands sync <10: "+station.training.LastSynchronization);Check(station.training.LastAccuracy<50,"Stationary hands accuracy <50: "+station.training.LastAccuracy);Finish("PASS");return;}
        }
        File.WriteAllText(Dir+"/status.txt","RUNNING "+run+" "+station.training.CurrentStage+"\n"+string.Join("\n",checks));
    }catch(Exception e){Finish("FAIL "+e);}}
    static void Finish(string result){EditorApplication.update-=Tick;SessionState.SetBool("Silat.Scoring.Verify",false);Time.timeScale=oldScale;if(station)station.ResetSession();File.WriteAllText(Dir+"/status.txt",result+"\n"+string.Join("\n",checks));if(result=="PASS")Debug.Log("Silat scoring verification PASS");else Debug.LogError(result);EditorApplication.ExitPlaymode();}
}
