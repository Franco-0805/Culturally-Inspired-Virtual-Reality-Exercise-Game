using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SilatJurusThreeInstaller
{
    const string ClipPath="Assets/Silat/Training/SilatJurus3VRStudy.anim";
    const string RoutinePath="Assets/Silat/Training/SilatJurus3VRStudy.asset";
    const string Request="Library/SilatJurus3Preview/install.request";
    const string Report="Library/SilatJurus3Preview/install-verification.txt";
    const string VerifyKey="Silat.Jurus3.InstallVerification";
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
    [MenuItem("Tools/Silat/Install Approved Jurus 3 VR Training")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before installing training.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open the Silat scene first.");
        station=Object.FindObjectOfType<SilatActivation>();
        if(!station || !station.training || !station.coach)throw new InvalidOperationException("Silat station is incomplete.");
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if(!clip || Mathf.Abs(clip.length-32)>.05f)throw new InvalidOperationException("Approved 32-second animation is missing.");
        Directory.CreateDirectory("Library/SilatJurus3Preview");
        string backup="Library/SilatBeforeJurus1Install-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        EditorSceneManager.SaveScene(scene,backup,true);
        var routine=AssetDatabase.LoadAssetAtPath<SilatTrainingRoutine>(RoutinePath);
        if(!routine){routine=ScriptableObject.CreateInstance<SilatTrainingRoutine>();AssetDatabase.CreateAsset(routine,RoutinePath);}
        Undo.RecordObject(routine,"Configure approved Jurus 3 VR routine");
        routine.displayName="Silat Jurus 3 VR";
        routine.provenance="VR-adapted hand-authored study of Jurus 3, https://www.youtube.com/watch?v=tHZvw4P4OcI starting at 1:16. High kicks reduced; seated extension replaced with a standing low lunge as approved. Ambiguous gestures use open palms. Baked for the existing coach with constrained wrists and eased motion; not motion capture or certified instruction.";
        routine.animation=clip;
        routine.playbackSpeed=1f; // The approved clip already contains slowed motion.
        routine.cues=new[]
        {
            Cue(0f,"READY","Stand comfortably and prepare to mirror your coach."),
            Cue(1.3f,"LOW LUNGE AND OPEN GUARD","Settle into a comfortable lunge and open your arms."),
            Cue(4.3f,"DIAGONAL GUARD","Rise gently and lift the diagonal guard."),
            Cue(6.3f,"CROSS GUARD","Bring your forearms into a clear crossed guard."),
            Cue(8f,"HIGH PALM GUARD","Raise your open palms with relaxed wrists."),
            Cue(9.7f,"OUTWARD PALM","Extend the outward palm without locking your elbow."),
            Cue(11.3f,"TURN TO FRONT","Turn smoothly toward the front."),
            Cue(12.5f,"KNEE LIFT","Keep your balance and follow the hand positions."),
            Cue(14.8f,"LOW KICK","Keep the kick low and comfortable; stepping is also fine."),
            Cue(15.9f,"STEP DOWN","Place your foot down before shifting weight."),
            Cue(16.7f,"WIDE STANCE","Widen your stance comfortably and sweep your arms."),
            Cue(18.1f,"FIST AND PALM GUARD","Hold one fist near your face and the opposite palm in guard."),
            Cue(19.4f,"KNEE LIFT","Lift only as high as comfortable and maintain balance."),
            Cue(20.6f,"LOW KICK","Extend a controlled low kick or take a small step."),
            Cue(21.5f,"STEP DOWN AND TURN","Set your foot down and turn with control."),
            Cue(23f,"LOW LUNGE FINISH","Use a comfortable standing lunge and lift your palm."),
            Cue(27.2f,"RETURN TO STANDING","Rise slowly and lower your hands to a relaxed stance.")
        };
        Undo.RecordObject(station.training,"Install approved Jurus 3 VR training");
        station.training.routine=routine;
        PrefabUtility.RecordPrefabInstancePropertyModifications(station.training);
        EditorUtility.SetDirty(routine);EditorUtility.SetDirty(station.training);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Report,"INSTALLED: Silat Jurus 3 VR, 32 seconds at approved speed, 17 cues.\nScene backup: "+backup+"\n");
        Debug.Log("Installed approved Jurus 3 VR as the Silat formal training routine.");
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
        if(result=="PASS")Debug.Log("Jurus 3 VR installation and full training flow verification PASS.");else Debug.LogError(result);
        EditorApplication.ExitPlaymode();
    }
}
