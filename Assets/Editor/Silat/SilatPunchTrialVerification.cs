using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Silat;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

// Editor-only integration check: exercise the real trial button and scoring flow.
public static class SilatPunchTrialVerification
{
    static bool Combination=>SessionState.GetBool("Silat.Trial.Combination",false);
    static string Report=>Combination?"Artifacts/Silat/Blender/UnityCombination/verification.txt":"Artifacts/Silat/Blender/UnityPunch/verification.txt";
    static SilatActivation station;
    static SilatScoringTestDriver driver;
    static int phase;
    static double started;
    static readonly List<string> checks=new List<string>();
    static readonly HashSet<int> parts=new HashSet<int>();
    static float oldScale;
    [InitializeOnLoadMethod] static void Init(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
    public static void Begin(bool combination=false)
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
        SessionState.SetBool("Silat.Trial.Combination",combination);
        checks.Clear();parts.Clear();phase=0;station=null;driver=null;
        Directory.CreateDirectory(Path.GetDirectoryName(Report));File.WriteAllText(Report,"STARTING");
        EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;
        SessionState.SetBool("Silat.Punch.Verify",true);
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("Silat.Punch.Verify",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=0;station=null;driver=null;checks.Clear();parts.Clear();started=EditorApplication.timeSinceStartup;oldScale=Time.timeScale;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=Changed;SessionState.SetBool("Silat.Punch.Verify",false);Time.timeScale=oldScale;}
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks.Add(message);}
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup-started>65)throw new Exception("Trial integration timeout.");
            if(!station){station=Object.FindObjectOfType<SilatActivation>();return;}
            station.SendMessage("OnApplicationFocus",true);
            if(phase==0)
            {
                Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Main practice initially 180 seconds.");
                foreach(var p in Object.FindObjectsOfType<SilatDesktopPreview>())p.enabled=false;
                foreach(var b in Object.FindObjectsOfType<MonoBehaviour>())if(b.GetType().Name=="XRDeviceSimulator")b.enabled=false;
                station.leftController.enableInputTracking=false;station.rightController.enableInputTracking=false;station.leftController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;station.rightController.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;
                station.DesktopPreview=true;station.training.SuppressScoreHistory=true;station.training.Prepare();phase=1;return;
            }
            if(phase==1)
            {
                var buttons=station.startButton.transform.parent.GetComponentsInChildren<UnityEngine.UI.Button>();
                var punch=buttons.Single(b=>b.name==(Combination?"Try Silat Combo":"Try Blender Punch"));
                var side=buttons.Single(b=>b.name=="Try Blender Sidestep");
                Check(punch.gameObject.activeInHierarchy&&side.gameObject.activeInHierarchy,"Both trial buttons visible after warm-up preparation.");
                var rects=buttons.Select(b=>(RectTransform)b.transform).OrderBy(r=>r.anchoredPosition.x).ToArray();
                for(int i=1;i<rects.Length;i++)Check(rects[i].anchoredPosition.x-rects[i-1].anchoredPosition.x>(rects[i-1].rect.width+rects[i].rect.width)*.5f,"Training choices do not overlap: "+i);
                foreach(var b in buttons){var label=b.GetComponentInChildren<TMPro.TMP_Text>();Check(label.GetPreferredValues(label.text).x<=label.rectTransform.rect.width,"Label fits: "+label.text);}
                punch.onClick.Invoke();
                Check(station.training.CurrentStage==SilatTrainingSession.Stage.Demonstration,"Punch button starts demonstration.");
                Check(Mathf.Abs(station.training.PracticeDuration-(Combination?5:10.2f))<.01f,"Selected follow-along duration: "+station.training.PracticeDuration);
                Check(station.coach.CurrentClip==AssetDatabase.LoadAssetAtPath<AnimationClip>(Combination?"Assets/Silat/Training/Blender/SilatCombinationPowerGrounded.anim":"Assets/Silat/Training/Blender/SilatPunchGrounded.anim"),"Punch uses the grounded Unity clip.");
                driver=station.gameObject.AddComponent<SilatScoringTestDriver>();driver.station=station;
                Time.timeScale=1;phase=2;return;
            }
            if(phase==2)
            {
                if(station.training.CurrentStage==SilatTrainingSession.Stage.Following)
                {
                    int index=(int)typeof(SilatTrainingSession).GetField("practiceIndex",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(station.training);parts.Add(index);
                    if(Vector3.Dot(station.leftTarget.transform.position-station.head.position,station.head.forward)<.39f)throw new Exception("Left target left the front reach zone.");
                    if(Vector3.Dot(station.rightTarget.transform.position-station.head.position,station.head.forward)<.39f)throw new Exception("Right target left the front reach zone.");
                }
                if(station.training.CurrentStage!=SilatTrainingSession.Stage.Complete)return;
                Check(parts.Count==(Combination?1:3),"Selected practice completed with targets in front; parts: "+parts.Count);
                Check(station.training.LastCoverage>.9f,"Simulated hand tracking coverage >90%.");
                Check(station.training.LastAccuracy>98,"Simulated exact-follow accuracy >98%: "+station.training.LastAccuracy);
                Check(station.training.LastSynchronization>95,"Simulated exact-follow synchronization >95%: "+station.training.LastSynchronization);
                var results=station.GetComponentInChildren<SilatResultsPanel>(true);
                Check(results&&results.gameObject.activeInHierarchy,"Results displayed.");
                Check(!station.leftTarget.gameObject.activeSelf&&!station.rightTarget.gameObject.activeSelf,"Practice targets hidden after completion.");
                Object.DestroyImmediate(driver);station.ResetSession();phase=3;return;
            }
            if(phase==3)
            {
                Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Reset restores 180-second main practice.");
                Check(station.training.routine.name=="SilatJurus5VRStudy","Reset restores original Jurus 5 demonstration.");
                station.training.Prepare();phase=4;return;
            }
            if(phase==4)
            {
                station.GetComponent<SilatSidestepTrial>().SelectTrial();
                Check(Mathf.Abs(station.training.PracticeDuration-12.6f)<.01f,"Existing sidestep trial still starts / 12.6 seconds.");
                station.ResetSession();phase=5;return;
            }
            if(phase==5){Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Sidestep reset also restores main practice.");station.training.Prepare();phase=6;return;}
            if(phase==6){station.GetComponent<SilatSidestepTrial>().SelectPunch();Check(Mathf.Abs(station.training.PracticeDuration-10.2f)<.01f,"Independent punch trial retained / 10.2 seconds.");station.ResetSession();phase=7;return;}
            if(phase==7){Check(Mathf.Abs(station.training.PracticeDuration-180)<.01f,"Punch reset also restores main practice.");Finish("PASS");}
        }
        catch(Exception e){Finish("FAIL "+e);}
    }
    static void Finish(string status)
    {
        EditorApplication.update-=Tick;
        SessionState.SetBool("Silat.Punch.Verify",false);
        if(driver)Object.DestroyImmediate(driver);
        Time.timeScale=oldScale;
        File.WriteAllText(Report,status+"\n"+string.Join("\n",checks)+"\nEditor simulated hands; not PICO hardware validation.");
        if(status=="PASS")Debug.Log("Silat punch trial verification PASS");else Debug.LogError(status);
    }
}
