using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEngine;

public static class SilatTrainingVerification
{
    static SilatActivation station;
    static SilatTrainingSession training;
    static Animator animator;
    static float warmupSpeed;
    static double started;
    static int step;
    static Vector3 firstTarget;
    static bool countdownSeen, targetMoved;
    static readonly List<string> checks = new List<string>();

    [MenuItem("Tools/Silat/Verify Foundation Training In Play Mode")]
    public static void Start()
    {
        if (!EditorApplication.isPlaying) return;
        station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.training || !station.training.Available) return;
        EditorApplication.update -= Tick;
        station.ResetSession();
        training = station.training;
        animator = station.coach.GetComponent<Animator>();
        warmupSpeed = station.warmupSpeed;
        checks.Clear(); step = 0; countdownSeen = targetMoved = false;
        started = EditorApplication.timeSinceStartup;
        station.SendMessage("OnApplicationFocus",true);
        station.SendMessage("BeginWarmup");
        Check(station.coach.CurrentClip == station.coach.demonstration && !station.coach.demonstration.isHumanMotion && animator.avatar == null,
            "Original warm-up starts from the generated natural-stance transition clip");
        EditorApplication.update += Tick;
        Write("RUNNING");
    }
    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || !station) { Finish("CANCELLED"); return; }
            station.SendMessage("OnApplicationFocus",true);
            if (EditorApplication.timeSinceStartup-started > 150) throw new Exception("Training timed out");
            if (step == 0 && training.CurrentStage == SilatTrainingSession.Stage.Ready)
            {
                Check(station.title.text == "WARM-UP COMPLETE" && station.buttonLabel.text == "START TRAINING", "Warm-up offers formal training");
                station.startButton.onClick.Invoke();
                Check(training.CurrentStage == SilatTrainingSession.Stage.Demonstration && station.coach.CurrentClip == training.routine.animation, "Start Training plays the new animation");
                Check(!station.startButton.gameObject.activeSelf, "Start button is hidden during playback");
                step = 1; Write("RUNNING");
            }
            if (step == 1)
            {
                if (training.CurrentStage == SilatTrainingSession.Stage.Countdown) countdownSeen = true;
                if (training.CurrentStage == SilatTrainingSession.Stage.Following)
                {
                    Check(countdownSeen, "Demonstration leads into the three-second countdown");
                    Check(station.leftTarget.gameObject.activeSelf && station.rightTarget.gameObject.activeSelf, "Follow-along shows both hand guides");
                    firstTarget = station.leftTarget.transform.position;
                    step = 2; Write("RUNNING");
                }
            }
            if (step == 2)
            {
                targetMoved |= Vector3.Distance(firstTarget,station.leftTarget.transform.position) > .05f;
                if (training.CurrentStage == SilatTrainingSession.Stage.Complete)
                {
                    Check(targetMoved, "Hand guides move with the coach");
                    Check(station.title.text == "TRAINING COMPLETE" && station.startButton.gameObject.activeSelf, "Routine completes with a replay button");
                    Check(!station.leftTarget.gameObject.activeSelf && !station.rightTarget.gameObject.activeSelf, "Guides disappear after training");
                    station.startButton.onClick.Invoke();
                    Check(training.CurrentStage == SilatTrainingSession.Stage.Demonstration, "Practise Again replays the routine");
                    station.ResetSession();
                    Check(station.coach.CurrentClip == station.coach.idlePose && animator.avatar == null,
                        "Reset returns to the looping natural, arms-down idle pose");
                    Check(training.CurrentStage == SilatTrainingSession.Stage.Unavailable, "Reset returns training to unavailable until warm-up completes again");
                    Finish("PASS");
                }
            }
        }
        catch (Exception e) { Finish("FAIL: "+e.Message); }
    }
    static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); checks.Add(message); }
    static void Write(string result) => File.WriteAllText("Library/SilatTrainingVerification.txt",result+"\n"+string.Join("\n",checks));
    static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        if (station) { station.warmupSpeed = warmupSpeed; station.ResetSession(); }
        Write(result);
        if (result == "PASS") Debug.Log("Silat formal training verification PASS\n"+string.Join("\n",checks));
        else Debug.LogError(result);
    }
}
