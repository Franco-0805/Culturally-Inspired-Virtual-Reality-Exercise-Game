using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SilatJurusFourInstaller
{
    const string ClipPath="Assets/Silat/Training/SilatJurus4VRStudy.anim";
    const string RoutinePath="Assets/Silat/Training/SilatJurus4VRStudy.asset";
    const string Request="Library/SilatJurus4Preview/install.request";
    const string Report="Library/SilatJurus4Preview/install-verification.txt";
    const string VerifyKey="Silat.Jurus4.InstallVerification";
    static SilatActivation station;
    static double started;
    static int step;
    static Vector3 firstTarget;
    static bool moved, countdown;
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
    [MenuItem("Tools/Silat/Install Approved Jurus 4 VR Training")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before installing training.");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes_dst/Silat scene.unity")throw new InvalidOperationException("Open the Silat scene first.");
        station=Object.FindObjectOfType<SilatActivation>();
        if(!station || !station.training || !station.coach)throw new InvalidOperationException("Silat station is incomplete.");
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if(!clip || Mathf.Abs(clip.length-36)>.05f)throw new InvalidOperationException("Approved 36-second animation is missing.");
        Directory.CreateDirectory("Library/SilatJurus4Preview");
        string backup="Library/SilatBeforeJurus4Install-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        EditorSceneManager.SaveScene(scene,backup,true);
        var routine=AssetDatabase.LoadAssetAtPath<SilatTrainingRoutine>(RoutinePath);
        if(!routine){routine=ScriptableObject.CreateInstance<SilatTrainingRoutine>();AssetDatabase.CreateAsset(routine,RoutinePath);}
        Undo.RecordObject(routine,"Configure approved Jurus 4 VR routine");
        routine.displayName="Silat Jurus 4 VR";
        routine.provenance="Hand-authored VR approximation of Jurus 4, https://www.youtube.com/watch?v=tHZvw4P4OcI 1:36-2:00. Kneeling is replaced by a standing low lunge, high kick lowered, travel compressed. Ambiguous hands use relaxed palms; clear fists retained. Constrained wrists, eased transitions. Not motion capture or certified instruction.";
        routine.animation=clip;
        routine.playbackSpeed=1f; // The approved clip already contains slowed motion.
        routine.cues=new[]
        {
            Cue(0f,"READY","Stand comfortably and prepare to mirror your coach."),
            Cue(1.3f,"LOW LUNGE","Lower into a comfortable standing lunge and sweep the hands low."),
            Cue(4.5f,"PALM UP","Raise one open palm smoothly and keep the other hand low."),
            Cue(7.3f,"RISE AND GUARD","Rise with control and bring the upright palm beside your face."),
            Cue(10.6f,"STEP AND LOW FIST","Shift your stance and lower one fist while the other hand guards your chest."),
            Cue(12.5f,"TURN AND PUNCH","Turn gently and extend the fist without locking your elbow."),
            Cue(15.4f,"PALM GUARD","Open your hands and settle into a comfortable lunge."),
            Cue(17.4f,"KNEE LIFT","Lift only as high as comfortable and keep your balance."),
            Cue(19.4f,"LOW KICK","Extend a controlled low kick, or take a small step instead."),
            Cue(20.7f,"STEP DOWN","Put your foot down before shifting your weight."),
            Cue(22.1f,"DIAGONAL PALM","Extend one palm diagonally upward and keep the opposite palm at your chest."),
            Cue(25.5f,"TURN AND SWEEP","Turn smoothly with the circular palm sweep."),
            Cue(28.9f,"HOLD GUARD","Keep your wrists comfortable and maintain the guard."),
            Cue(30.3f,"RETURN TO STANDING","Rise gently, lower your hands, and return to a relaxed stance.")
        };
        Undo.RecordObject(station.training,"Install approved Jurus 4 VR training");
        station.training.routine=routine;
        PrefabUtility.RecordPrefabInstancePropertyModifications(station.training);
        EditorUtility.SetDirty(routine);EditorUtility.SetDirty(station.training);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Report,"INSTALLED: Silat Jurus 4 VR, 36 seconds at approved speed, 14 cues.\nScene backup: "+backup+"\n");
        Debug.Log("Installed approved Jurus 4 VR as the Silat formal training routine.");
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
        if(result=="PASS")Debug.Log("Jurus 4 VR installation and full training flow verification PASS.");else Debug.LogError(result);
        EditorApplication.ExitPlaymode();
    }
}
