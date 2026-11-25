using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SilatJurusFiveInstaller
{
    const string ClipPath="Assets/Silat/Training/SilatJurus5VRStudy.anim";
    const string RoutinePath="Assets/Silat/Training/SilatJurus5VRStudy.asset";
    const string Request="Library/SilatJurus5Preview/install.request";
    const string Report="Library/SilatJurus5Preview/install-verification.txt";
    const string VerifyKey="Silat.Jurus5.InstallVerification";
    static SilatActivation station;
    static double started;
    static int step;
    static Vector3 firstTarget;
    static bool moved, countdown, calibration;
    static readonly List<string> checks=new List<string>(); // Includes the latest authored hand pose revision.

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
    [MenuItem("Tools/Silat/Install Approved Jurus 5 VR Training")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before installing training.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open the Silat scene first.");
        station=Object.FindObjectOfType<SilatActivation>();
        if(!station || !station.training || !station.coach)throw new InvalidOperationException("Silat station is incomplete.");
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if(!clip || Mathf.Abs(clip.length-26)>.05f)throw new InvalidOperationException("Approved 26-second animation is missing.");
        Directory.CreateDirectory("Library/SilatJurus5Preview");
        string backup="Library/SilatBeforeJurus5Install-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        EditorSceneManager.SaveScene(scene,backup,true);
        var routine=AssetDatabase.LoadAssetAtPath<SilatTrainingRoutine>(RoutinePath);
        if(!routine){routine=ScriptableObject.CreateInstance<SilatTrainingRoutine>();AssetDatabase.CreateAsset(routine,RoutinePath);}
        Undo.RecordObject(routine,"Configure approved Jurus 5 VR routine");
        routine.displayName="Silat Jurus 5 VR";
        routine.provenance="User-approved larger-knee-range Jurus 5 VR visual study of https://www.youtube.com/watch?v=tHZvw4P4OcI approximately 2:00-2:21. Coordinated pelvis, torso, hand targets and alternating steps; larger stance depth; ambiguous hands use palms. Rhythm informed by https://www.youtube.com/watch?v=INzM6ON_8F0 . 26-second coaching timing with staggered body/hand arrival. Hand-authored approximation, not mocap or certified instruction.";
        routine.animation=clip;
        routine.playbackSpeed=1f; // The approved clip already contains slowed motion.
        routine.scoringStartTime=SilatJurusFiveAnimationBuilder.RemapTime(1.3f);
        routine.scoringEndTime=SilatJurusFiveAnimationBuilder.RemapTime(28.2f);
        routine.cues=new[]
        {
            Cue(0f,"READY","Stand comfortably and prepare to mirror your coach."),
            Cue(1.3f,"PALM GUARD","Settle into your stance and raise one palm with your body turn."),
            Cue(3.3f,"STEP AND LOW PALM","Shift your weight, step, and guide one palm forward with the other low."),
            Cue(6f,"FORWARD GUARD","Keep the hand movement connected to your hips and chest."),
            Cue(7.8f,"HIGH PALM","Rise gently with the high palm guard."),
            Cue(9.7f,"LOW FIST STANCE","Bend your knees comfortably and lower one fist as you settle."),
            Cue(11.7f,"OUTWARD PALM","Turn your body and extend the outward palm together."),
            Cue(13.7f,"CHANGE SUPPORT","Step smoothly and transfer your weight before turning."),
            Cue(16.3f,"HIGH AND LOW GUARD","Lower into a comfortable lunge with one high and one low guard."),
            Cue(18.4f,"RISE AND REACH","Rise smoothly and bring your palms forward."),
            Cue(21.3f,"LEVEL PALM","Bring one hand to the waist and extend the other palm with your turn."),
            Cue(23.5f,"LOW PALM FINISH","Lower into your comfortable stance and turn the forward palm upward."),
            Cue(28.2f,"RETURN TO STANDING","Rise slowly, lower your hands, and return to a relaxed stance.")
        };
        Undo.RecordObject(station.training,"Install approved Jurus 5 VR training");
        station.training.routine=routine;
        PrefabUtility.RecordPrefabInstancePropertyModifications(station.training);
        EditorUtility.SetDirty(routine);EditorUtility.SetDirty(station.training);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Report,"INSTALLED: Silat Jurus 5 VR, 26 seconds at approved speed, 13 cues.\nScene backup: "+backup+"\n");
        Debug.Log("Installed approved Jurus 5 VR as the Silat formal training routine.");
    }
    static SilatTrainingRoutine.Cue Cue(float t,string title,string text)
        =>new SilatTrainingRoutine.Cue{time=SilatJurusFiveAnimationBuilder.RemapTime(t),title=title,instruction=text};

    static void OnPlayMode(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(VerifyKey,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            station=Object.FindObjectOfType<SilatActivation>();
            checks.Clear();step=0;moved=countdown=calibration=false;started=EditorApplication.timeSinceStartup;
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
                calibration|=station.training.CurrentStage==SilatTrainingSession.Stage.Calibrating;
                countdown|=station.training.CurrentStage==SilatTrainingSession.Stage.Countdown;
                if(station.training.CurrentStage==SilatTrainingSession.Stage.Following)
                {
                    Check(calibration,"Demonstration includes the four-second calibration stage.");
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
        if(result=="PASS")Debug.Log("Jurus 5 VR installation and full training flow verification PASS.");else Debug.LogError(result);
        EditorApplication.ExitPlaymode();
    }
}
