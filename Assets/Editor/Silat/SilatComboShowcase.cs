using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Silat;
using Object=UnityEngine.Object;

[DefaultExecutionOrder(1250)]
public sealed class SilatComboShowcaseHands:MonoBehaviour
{
    public SilatActivation station;
    public int mode;
    MethodInfo place;Transform left,right;
    readonly Queue<Tuple<float,Vector3,Vector3>> history=new Queue<Tuple<float,Vector3,Vector3>>();
    void Start(){place=typeof(SilatTrainingSession).GetMethod("Place",BindingFlags.Instance|BindingFlags.NonPublic);left=(Transform)typeof(SilatTrainingSession).GetField("coachRight",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(station.training);right=(Transform)typeof(SilatTrainingSession).GetField("coachLeft",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(station.training);}
    void Update(){Calibrate();}
    void Calibrate(){if(station.training.CurrentStage!=SilatTrainingSession.Stage.Calibrating)return;station.leftController.transform.position=station.head.position+station.head.rotation*new Vector3(-.8f,-.25f,0);station.rightController.transform.position=station.head.position+station.head.rotation*new Vector3(.8f,-.25f,0);}
    void LateUpdate()
    {
        Calibrate();if(station.training.CurrentStage!=SilatTrainingSession.Stage.Following)return;
        
        Vector3 l=station.training.GetGuidePosition(true),r=station.training.GetGuidePosition(false);
        if(mode==1){history.Enqueue(Tuple.Create(Time.time,l,r));while(history.Count>1&&history.Peek().Item1<Time.time-.18f){var sample=history.Dequeue();l=sample.Item2;r=sample.Item3;}var delta=station.head.rotation*new Vector3(.10f,-.08f,-.06f);l+=delta;r+=delta;}
        if(mode==2){l=station.head.position+station.head.rotation*new Vector3(-.28f,-.35f,.45f);r=station.head.position+station.head.rotation*new Vector3(.28f,-.35f,.45f);}
        station.leftController.transform.position+=l-station.LeftHandPosition;station.rightController.transform.position+=r-station.RightHandPosition;
    }
}
public static class SilatComboShowcase
{
    public const string Dir="Artifacts/Silat/ComboShowcase";
    static SilatActivation station;static SilatComboShowcaseHands hands;static Camera capture;
    static RenderTexture rt;static Texture2D texture;static int run,phase,index;static double began,nextCapture,resultUntil;
    static readonly List<object> results=new List<object>();
    static readonly List<string> stamps=new List<string>();
    [InitializeOnLoadMethod]static void Init(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Begin()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
        Directory.CreateDirectory(Dir);SessionState.SetBool("Silat.Combo.Showcase",true);File.WriteAllText(Dir+"/status.txt","STARTING");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Silat.Combo.Showcase",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){run=phase=index=0;station=null;results.Clear();began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;SessionState.SetBool("Silat.Combo.Showcase",false);Cleanup();}
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup-began>150)throw new Exception("Showcase timed out.");
            if(!station){station=Object.FindObjectOfType<SilatActivation>();return;}
            station.SendMessage("OnApplicationFocus",true);
            if(phase==0)
            {
                foreach(var b in Object.FindObjectsOfType<MonoBehaviour>())if(b is SilatDesktopPreview||b.GetType().Name=="XRDeviceSimulator"||b.GetType().Name=="TrackedPoseDriver"||b.GetType().Name=="XRInputModalityManager")b.enabled=false;
                station.leftController.gameObject.SetActive(true);station.rightController.gameObject.SetActive(true);station.leftController.enableInputTracking=false;station.rightController.enableInputTracking=false;station.leftController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.rightController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.DesktopPreview=true;station.training.SuppressScoreHistory=true;
                if(station.handVisuals)station.handVisuals.SetHandsVisible(true);
                var cameraObject=new GameObject("Temporary Combo Capture");cameraObject.hideFlags=HideFlags.HideAndDontSave;capture=cameraObject.AddComponent<Camera>();capture.CopyFrom(station.head.GetComponent<Camera>());capture.enabled=false;capture.stereoTargetEye=StereoTargetEyeMask.None;
                rt=new RenderTexture(960,600,24);texture=new Texture2D(960,600,TextureFormat.RGB24,false);capture.targetTexture=rt;
                var game=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));game.Show();game.Focus();
                station.training.Prepare();phase=1;return;
            }
            if(phase==1)
            {
                station.GetComponent<SilatSidestepTrial>().SelectCombination();
                hands=station.gameObject.AddComponent<SilatComboShowcaseHands>();hands.station=station;hands.mode=run;
                index=0;stamps.Clear();Directory.CreateDirectory(Dir+"/run"+(run+1));nextCapture=0;phase=2;
            }
            if(phase==2)
            {
                if(station.training.CurrentStage==SilatTrainingSession.Stage.Following&&EditorApplication.timeSinceStartup>=nextCapture)
                {
                    nextCapture=EditorApplication.timeSinceStartup+.10;
                    capture.orthographic=false;capture.transform.SetPositionAndRotation(station.head.position,station.head.rotation);
                    Save(Dir+"/run"+(run+1)+"/frame_"+index.ToString("D3")+".png");stamps.Add(index+","+station.coach.ClipTime.ToString("F4",System.Globalization.CultureInfo.InvariantCulture));index++;
                }
                File.WriteAllText(Dir+"/status.txt","RUNNING "+(run+1)+" / 3  "+station.training.CurrentStage);
                if(station.training.CurrentStage!=SilatTrainingSession.Stage.Complete)return;
                var panel=station.GetComponentInChildren<SilatResultsPanel>(true);Canvas.ForceUpdateCanvases();
                results.Add(new{run=run+1,simulation=run==0?"Exact following":run==1?"Position offset and lag":"Stationary hands",scoreText=panel.score.text,accuracy=station.training.LastAccuracy,synchronization=station.training.LastSynchronization,coverage=station.training.LastCoverage});
                File.WriteAllText(Dir+"/results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));File.WriteAllLines(Dir+"/run"+(run+1)+"/timings.csv",stamps);
                var rect=(RectTransform)panel.root.transform;var corners=new Vector3[4];rect.GetWorldCorners(corners);float height=Vector3.Distance(corners[0],corners[1]),width=Vector3.Distance(corners[1],corners[2]);var center=(corners[0]+corners[2])*.5f;
                capture.transform.SetPositionAndRotation(center-rect.forward*1.5f,rect.rotation);capture.orthographic=true;capture.orthographicSize=Mathf.Max(height*.5f,width/(2*1.6f))*1.10f;
                Save(Dir+"/run"+(run+1)+"/result.png");Object.DestroyImmediate(hands);hands=null;resultUntil=EditorApplication.timeSinceStartup+5;phase=3;
            }
            if(phase==3&&EditorApplication.timeSinceStartup>=resultUntil)
            {
                if(run==2){EditorApplication.update-=Tick;File.WriteAllText(Dir+"/status.txt","COMPLETE: three simulated runs recorded; final results paused in Game view.");Cleanup();EditorApplication.isPaused=true;return;}
                run++;station.ResetSession();if(station.handVisuals)station.handVisuals.SetHandsVisible(true);phase=4;return;
            }
            if(phase==4){station.training.Prepare();phase=1;}
        }
        catch(Exception e){EditorApplication.update-=Tick;File.WriteAllText(Dir+"/status.txt","FAIL "+e);Cleanup();Debug.LogException(e);}
    }
    static void Save(string path)
    {
        var old=RenderTexture.active;try{capture.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,960,600),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());}finally{RenderTexture.active=old;}
    }
    static void Cleanup(){if(hands)Object.DestroyImmediate(hands);if(capture){capture.targetTexture=null;Object.DestroyImmediate(capture.gameObject);}if(rt)Object.DestroyImmediate(rt);if(texture)Object.DestroyImmediate(texture);}
}
