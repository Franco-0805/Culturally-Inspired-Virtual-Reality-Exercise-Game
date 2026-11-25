using System;
using System.Collections.Generic;
using System.IO;
using Silat;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

// An integration check against the actual Play-mode station and world-space button.
// Run explicitly from Tools/Silat; does not change the saved scene.
public static class SilatActivationVerification
{
    static SilatActivation station;
    static SilatDesktopPreview preview;
    static SilatVerificationPose pose;
    static int step;
    static UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager modality;
    static bool savedModality;
    static double since;
    static int activations, completions;
    static bool savedPreview;
    static bool savedLeftController, savedRightController;
    static readonly List<string> passed = new List<string>();

    [MenuItem("Tools/Silat/Verify Activation In Play Mode")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("Enter Play mode first."); return; }
        station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!station) return;
        EditorApplication.update -= Tick;
        preview = station.GetComponent<SilatDesktopPreview>();
        savedPreview = preview.enabled;
        savedLeftController = station.leftController.enableInputTracking;
        savedRightController = station.rightController.enableInputTracking;
        station.leftController.enableInputTracking = false;
        station.rightController.enableInputTracking = false;
        preview.enabled = false;
        station.DesktopPreview = true;
        station.ResetSession();
        modality = UnityEngine.Object.FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
        if (modality) { savedModality = modality.enabled; modality.enabled = false; }
        EditorApplication.isPaused = false;
        File.WriteAllText("Library/SilatActivationVerification.txt", "RUNNING");
        pose = station.gameObject.AddComponent<SilatVerificationPose>();
        pose.station = station;
        passed.Clear(); activations = completions = 0;
        station.onActivated.AddListener(CountActivation);
        station.onWarmupCompleted.AddListener(CountCompletion);
        step = 0; since = Time.timeAsDouble;
        EditorApplication.update += Tick;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
    }

    static void CountActivation() { activations++; }
    static void CountCompletion() { completions++; }
    static void Check(bool result, string name)
    {
        if (!result) throw new Exception(name);
        passed.Add(name);
    }
    static void Next() { step++; since = Time.timeAsDouble; File.WriteAllText("Library/SilatActivationVerification.txt", "RUNNING stage " + step + "\n" + string.Join("\n", passed)); }
    static void Place(bool left, bool right)
    {
        pose.left = left;
        pose.right = right;
        pose.Apply();
    }
    static void ClickStart()
    {
        var data = new PointerEventData(EventSystem.current)
        { position = preview.viewCamera.WorldToScreenPoint(station.startButton.transform.position), button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == station.startButton.gameObject,
            "World-space button is the first clickable raycast hit");
        ExecuteEvents.Execute(station.startButton.gameObject, data, ExecuteEvents.pointerClickHandler);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || !station) { Finish("ABORTED"); return; }
            // The automation tool can move OS focus away from Unity between steps.
            // Model an active foreground session; focus-loss behavior remains in runtime code.
            station.SendMessage("OnApplicationFocus", true);
            double elapsed = Time.timeAsDouble - since;
            if (elapsed > (step == 9 ? station.coach.Duration + 3 : 8)) throw new Exception("Stage timed out: " + step);
            switch (step)
            {
                case 0:
                    if (elapsed < .3) return;
                    ClickStart();
                    Check(station.CurrentPhase == SilatActivation.Phase.Countdown && station.title.text == "3", "Start enters countdown at 3");
                    Next(); break;
                case 1:
                    Place(false, false);
                    if (station.title.text == "3") return;
                    Check(station.title.text == "2", "Countdown displays 2"); Next(); break;
                case 2:
                    Place(false, false);
                    if (station.title.text == "2") return;
                    Check(station.title.text == "1", "Countdown displays 1"); Next(); break;
                case 3:
                    Place(false, false);
                    if (station.CurrentPhase == SilatActivation.Phase.Countdown) return;
                    Check(station.CurrentPhase == SilatActivation.Phase.Holding && station.leftTarget.gameObject.activeSelf,
                        "Countdown reveals targets");
                    var mesh = station.leftTarget.canvasRenderer.GetMesh();
                    Check(mesh != null && mesh.vertexCount > 0, "Target ring has rendered geometry");
                    Next(); break;
                case 4:
                    Place(true, false);
                    if (elapsed < .5) return;
                    Check(station.HoldProgress == 0, "A single hand cannot advance progress"); Next(); break;
                case 5:
                    Place(true, true);
                    if (elapsed < .7) return;
                    Check(station.HoldProgress > .1f && station.HoldProgress < 1, $"Both hands advance partial progress (progress={station.HoldProgress:0.000}, left={Vector3.Distance(station.leftController.transform.position, station.leftTarget.transform.position):0.000}, right={Vector3.Distance(station.rightController.transform.position, station.rightTarget.transform.position):0.000})"); Next(); break;
                case 6:
                    Place(false, true);
                    if (station.HoldProgress > 0 && elapsed < 1) return;
                    Check(station.HoldProgress == 0,
                        $"Leaving a target resets progress (actual progress: {station.HoldProgress:0.000}, phase: {station.CurrentPhase})");
                    Next(); break;
                case 7:
                    Place(true, true);
                    if (station.CurrentPhase == SilatActivation.Phase.Holding) return;
                    Check(station.CurrentPhase == SilatActivation.Phase.WarmingUp && activations == 1,
                        "Two-second activation starts warm-up exactly once");
                    Check(station.leftTarget.IsBursting && station.rightTarget.IsBursting,
                        "Both activation targets play success bursts");
                    Check(station.handVisuals && station.handVisuals.ShowingHands &&
                        station.handVisuals.leftHand.activeSelf && station.handVisuals.rightHand.activeSelf,
                        "Controller visuals switch to hologram hands");
                    Check(station.handVisuals.trails && station.handVisuals.trails.IsActive,
                        "Hand trails start with activation");
                    Check(station.title.text == "WARM-UP", "Panel displays the warm-up stage");
                    Check(Mathf.Abs(station.coach.Duration - station.coach.demonstration.length / station.warmupSpeed) < .01f,
                        "Warm-up duration reflects slowed animation speed");
                    Next(); break;
                case 8:
                    if (elapsed < 1) return;
                    Check(!station.leftTarget.gameObject.activeSelf && !station.rightTarget.gameObject.activeSelf,
                        "Success bursts disappear after their effect finishes");
                    Check(station.CurrentPhase == SilatActivation.Phase.WarmingUp && station.coach.Progress > 0 && station.coach.Progress < 1,
                        "Coach plays the warm-up instead of entering a static-target exercise");
                    Check(station.leftController.hideControllerModel && station.rightController.hideControllerModel,
                        "XRI runtime controller models are hidden");
                    Check((!station.leftController.model || !station.leftController.model.gameObject.activeSelf) &&
                        (!station.rightController.model || !station.rightController.model.gameObject.activeSelf),
                        "Instantiated controller models are not visible behind the hands");
                    foreach (var r in station.handVisuals.leftControllerMeshes) Check(!r.enabled, "Left controller mesh is hidden");
                    foreach (var r in station.handVisuals.rightControllerMeshes) Check(!r.enabled, "Right controller mesh is hidden");
                    Next(); break;
                case 9:
                    if (station.CurrentPhase == SilatActivation.Phase.WarmingUp) return;
                    Check(station.CurrentPhase == SilatActivation.Phase.Complete && station.coach.HasFinished && completions == 1,
                        "Entire animation completes warm-up exactly once");
                    Check(station.handVisuals.trails.IsActive,
                        "Trails remain available after warm-up for subsequent training");
                    Check(station.title.text == "WARM-UP COMPLETE", "Panel announces warm-up completion");
                    Check(activations == 1, "Activation event does not repeat during warm-up");
                    ClickStart();
                    if (station.training && station.training.Available)
                    {
                        Check(station.training.CurrentStage == SilatTrainingSession.Stage.Demonstration,
                            "Warm-up completion button starts formal training");
                        // The formal routine has its own end-to-end verifier. Return
                        // to activation here to retain the tracking-loss regression.
                        station.ResetSession();
                        station.Begin();
                    }
                    Check(!station.handVisuals.trails.IsActive && station.handVisuals.trails.leftTrail.positionCount == 0 && station.handVisuals.trails.rightTrail.positionCount == 0,
                        "Restart clears old hand trails");
                    Check(station.CurrentPhase == SilatActivation.Phase.Countdown && station.HoldProgress == 0 && !station.handVisuals.ShowingHands,
                        "Restart returns to countdown and controller visuals"); Next(); break;
                case 10:
                    Place(false, false);
                    if (station.CurrentPhase == SilatActivation.Phase.Countdown) return;
                    station.DesktopPreview = false;
                    station.leftController.currentControllerState.isTracked = false;
                    station.rightController.currentControllerState.isTracked = false;
                    Next(); break;
                case 11:
                    Place(true, true);
                    if (elapsed < .3) return;
                    Check(station.HoldProgress == 0, "Untracked controllers cannot activate");
                    Finish("PASS"); break;
            }
        }
        catch (Exception ex) { Finish("FAIL: " + ex.Message); }
    }

    static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        if (pose) UnityEngine.Object.DestroyImmediate(pose);
        if (modality) modality.enabled = savedModality;
        if (station)
        {
            station.onActivated.RemoveListener(CountActivation);
            station.onWarmupCompleted.RemoveListener(CountCompletion);
            station.leftController.enableInputTracking = savedLeftController;
            station.rightController.enableInputTracking = savedRightController;
            station.DesktopPreview = true;
            station.ResetSession();
        }
        if (preview) preview.enabled = savedPreview;
        string report = result + "\n" + string.Join("\n", passed);
        File.WriteAllText("Library/SilatActivationVerification.txt", report);
        if (result == "PASS") Debug.Log(report); else Debug.LogError(report);
    }
}

// Supply deterministic poses before the station's Update, rather than between rendered frames.
[DefaultExecutionOrder(-10000)]
public sealed class SilatVerificationPose : MonoBehaviour
{
    public SilatActivation station;
    public bool left, right;
    void Update() { Apply(); }
    public void Apply()
    {
        if (!station) return;
        station.SendMessage("OnApplicationFocus", true);
        station.leftController.transform.position = station.leftTarget.transform.position + (left ? Vector3.zero : Vector3.left);
        station.rightController.transform.position = station.rightTarget.transform.position + (right ? Vector3.zero : Vector3.right);
    }
}
