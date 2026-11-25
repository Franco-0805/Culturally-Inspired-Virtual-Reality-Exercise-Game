using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SilatJurusOneInstaller
{
    const string ClipPath="Assets/Silat/Training/SilatJurus1Study.anim";
    const string RoutinePath="Assets/Silat/Training/SilatJurus1Study.asset";
    const string Request="Library/SilatJurus1Preview/install.request";
    const string Report="Library/SilatJurus1Preview/install-verification.txt";
    const string VerifyKey="Silat.Jurus1.InstallVerification";
    static SilatActivation station;
    static double started;
    static int step;
    static Vector3 firstTarget;
    static bool moved, countdown;
    static readonly List<string> checks=new List<string>();

    [InitializeOnLoadMethod]
    static void Initialize()
    {
        EditorApplication.playModeStateChanged+=OnPlayMode;
        EditorApplication.delayCall+=()=>
        {
            if(!File.Exists(Request))return;
            File.Delete(Request);
            try
            {
                Install();
                SessionState.SetBool(VerifyKey,true);
                EditorApplication.EnterPlaymode();
            }
            catch(Exception e){File.WriteAllText(Report,"FAIL: "+e);Debug.LogException(e);}
        };
    }
    [MenuItem("Tools/Silat/Install Approved Jurus 1 Training")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before installing training.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open the Silat scene first.");
        station=Object.FindObjectOfType<SilatActivation>();
        if(!station || !station.training || !station.coach)throw new InvalidOperationException("Silat station is incomplete.");
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if(!clip || Mathf.Abs(clip.length-28)>.05f)throw new InvalidOperationException("Approved 28-second animation is missing.");
        Directory.CreateDirectory("Library/SilatJurus1Preview");
        string backup="Library/SilatBeforeJurus1Install-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        EditorSceneManager.SaveScene(scene,backup,true);
        var routine=AssetDatabase.LoadAssetAtPath<SilatTrainingRoutine>(RoutinePath);
        if(!routine){routine=ScriptableObject.CreateInstance<SilatTrainingRoutine>();AssetDatabase.CreateAsset(routine,RoutinePath);}
        Undo.RecordObject(routine,"Configure approved Jurus 1 routine");
        routine.displayName="Silat Jurus 1";
        routine.provenance="Approved hand-authored visual study based on Aktipis22, Tutorial Jurus Tunggal IPSI | Jurus 1, https://www.youtube.com/watch?v=YkBll6QF1_s . Approximation rather than motion capture or certified instruction. Ambiguous hand gestures use a relaxed open palm. Clear fists retained. Baked for the existing coach skeleton, with eased transitions and constrained wrists.";
        routine.animation=clip;
        routine.playbackSpeed=1f; // The approved clip already contains slowed motion.
        routine.cues=new[]
        {
            Cue(0,"READY","Stand comfortably and prepare to mirror your coach."),
            Cue(1.3f,"RAISE GUARD","Raise your guard gently and settle into your stance."),
            Cue(3,"FIST AND PALM GUARD","Hold one fist near face level and support the guard with the other palm."),
            Cue(5.5f,"KNEE LIFT","Follow the arm movement while keeping your balance."),
            Cue(7.2f,"DOUBLE PALM","Extend both palms clearly in front of you. Keep your elbows relaxed."),
            Cue(9,"CROSS GUARD","Draw your arms into the crossed guard and shift your weight gently."),
            Cue(11.5f,"LOW FIST GUARD","Bring both fists down in front of your waist as the coach lifts a knee."),
            Cue(15.2f,"CHANGE SUPPORT","Settle both feet before changing your supporting leg."),
            Cue(16.4f,"PALM GUARD","Keep one open palm near your chest and the other hand low."),
            Cue(18.5f,"TURN AND PUNCH","Turn with your coach, extend the fist, and keep the other hand in guard."),
            Cue(21.6f,"SIDE PALM","Open the lead hand into a palm while settling into a wider stance."),
            Cue(24.2f,"RETURN TO STANDING","Rise gently, lower your hands, and return to a relaxed stance.")
        };
        Undo.RecordObject(station.training,"Install approved Jurus 1 training");
        station.training.routine=routine;
        PrefabUtility.RecordPrefabInstancePropertyModifications(station.training);
        EditorUtility.SetDirty(routine);EditorUtility.SetDirty(station.training);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Report,"INSTALLED: Silat Jurus 1, 28 seconds at approved speed, 12 cues.\nScene backup: "+backup+"\n");
        Debug.Log("Installed approved Jurus 1 as the Silat formal training routine.");
    }
    static SilatTrainingRoutine.Cue Cue(float t,string title,string text)
        =>new SilatTrainingRoutine.Cue{time=t,title=title,instruction=text};

    static void OnPlayMode(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(VerifyKey,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            station=Object.FindObjectOfType<SilatActivation>();
            checks.Clear();step=0;moved=countdown=false;started=EditorApplication.timeSinceStartup;
            EditorApplication.update+=Tick;
        }
        if(state==PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update-=Tick;
            SessionState.SetBool(VerifyKey,false);
        }
    }
    static void Check(bool condition,string message)
    {if(!condition)throw new InvalidOperationException(message);checks.Add(message);}
    static void Tick()
    {
        try
        {
            if(!station)throw new InvalidOperationException("Silat station disappeared during playback.");
            if(EditorApplication.timeSinceStartup-started>130)throw new TimeoutException("Training playback timed out.");
            station.SendMessage("OnApplicationFocus",true);
            if(step==0)
            {
                Check(station.training.routine.animation==AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath),"Approved clip is assigned to the scene.");
                station.ResetSession();station.SendMessage("BeginWarmup");
                Check(station.coach.CurrentClip==station.coach.demonstration,"Existing warm-up still starts correctly.");
                step=1;
            }
            else if(step==1 && station.training.CurrentStage==SilatTrainingSession.Stage.Ready)
            {
                Check(station.startButton.gameObject.activeSelf,"Warm-up completes and offers Start Training.");
                station.startButton.onClick.Invoke();
                Check(station.training.CurrentStage==SilatTrainingSession.Stage.Demonstration,"Start Training plays the approved demonstration.");
                step=2;
            }
            else if(step==2)
            {
                countdown|=station.training.CurrentStage==SilatTrainingSession.Stage.Countdown;
                if(station.training.CurrentStage==SilatTrainingSession.Stage.Following)
                {
                    Check(countdown,"Demonstration leads into the countdown and follow-along.");
                    firstTarget=station.leftTarget.transform.position;step=3;
                }
            }
            else if(step==3)
            {
                moved|=Vector3.Distance(firstTarget,station.leftTarget.transform.position)>.05f;
                if(station.training.CurrentStage==SilatTrainingSession.Stage.Complete)
                {
                    Check(moved,"Follow-along hand targets follow the new clip.");
                    var results=station.GetComponentInChildren<SilatResultsPanel>(true);
                    Check(results && results.root.activeSelf,"New routine finishes with the results panel.");
                    Check(!station.leftTarget.gameObject.activeSelf && !station.rightTarget.gameObject.activeSelf,"Hand guides disappear after completion.");
                    results.trainAgain.onClick.Invoke();
                    Check(station.training.CurrentStage==SilatTrainingSession.Stage.Demonstration,"Train Again replays the approved clip.");
                    Finish("PASS");return;
                }
            }
            File.WriteAllText(Report,"RUNNING: step "+step+"\n"+string.Join("\n",checks));
        }
        catch(Exception e){Finish("FAIL: "+e);}
    }
    static void Finish(string result)
    {
        EditorApplication.update-=Tick;SessionState.SetBool(VerifyKey,false);
        if(station)station.ResetSession();
        File.WriteAllText(Report,result+"\n"+string.Join("\n",checks));
        if(result=="PASS")Debug.Log("Jurus 1 installation and full training flow verification PASS.");else Debug.LogError(result);
        EditorApplication.ExitPlaymode();
    }
}
