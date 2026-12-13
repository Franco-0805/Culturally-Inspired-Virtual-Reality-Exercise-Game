using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// The full return fixture covers both KO outcomes and automatic docking.
// This companion checks the defeat pose, input lock, and recovery timing.
[InitializeOnLoad]
public static class VerifyArenaDefeat
{
    const string Key = "VerifyArenaDefeat";
    const string Request = "Library/CulturalRoaming/verify-arena-defeat.request";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static int step;
    static float started, frozenElapsed;
    static double deadline;
    static CulturalRoamingModule module;
    static ArenaDuel duel;
    static ArenaSwordInteraction sword;
    static Transform monk;
    static Vector3 oldOffset, oldHead;
    static XRDirectInteractor hand;
    static string report;

    static VerifyArenaDefeat() => EditorApplication.update += Tick;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity", OpenSceneMode.Single);
        StartCheck();
    }

    static void StartCheck()
    {
        step = 0;
        report = "";
        deadline = 0;
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }

    static void Finish(bool success, string detail)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Request));
        File.WriteAllText(Request + ".result", (success ? "PASS " : "FAIL ") + detail);
        SessionState.SetBool(Key, false);
        if (success) Debug.Log("ARENA_DEFEAT_REGRESSION PASS " + detail);
        else Debug.LogError("ARENA_DEFEAT_REGRESSION FAIL " + detail);
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    static void Next() { step++; started = Time.unscaledTime; }
    static float Age => Time.unscaledTime - started;

    static void Tick()
    {
        if (File.Exists(Request) && !EditorApplication.isPlaying && !EditorApplication.isCompiling)
        {
            File.Delete(Request);
            StartCheck();
        }
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 90;
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Test timed out");
            if (module && module.ChineseGuide) module.ChineseGuide.Close();
            switch (step)
            {
                case 0:
                    module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                    duel = UnityEngine.Object.FindObjectOfType<ArenaDuel>();
                    sword = UnityEngine.Object.FindObjectOfType<ArenaSwordInteraction>();
                    if (!module || !duel || !sword || !sword.Grab) return;
                    Next();
                    break;
                case 1:
                    if (Age < 1) return;
                    module.SelectChinese();
                    module.origin.MoveCameraToWorldLocation(module.gateThreshold.position + Vector3.up * 1.65f);
                    Next();
                    break;
                case 2:
                    if (!module.InChinese || module.IsTravelling) return;
                    monk = GameObject.Find("1 (2)").transform;
                    module.origin.MoveCameraToWorldLocation(new Vector3(551, 8.05f, -36));
                    hand = module.origin.GetComponentsInChildren<XRDirectInteractor>(true).First(h => h.enabled);
                    sword.Grab.interactionManager.SelectEnter((IXRSelectInteractor)hand, (IXRSelectInteractable)sword.Grab);
                    if (!duel.Active || !sword.Grab.isSelected) throw new Exception("Failed to start duel via XRI");
                    Next();
                    break;
                case 3:
                {
                    if (duel.PlayerEnergy >= 100) return;
                    var center = duel.OpponentBody.bounds.center;
                    if (Vector3.ProjectOnPlane(center - monk.position, Vector3.up).magnitude > .08f)
                        throw new Exception("Collision capsule did not follow the guardian root");
                    var cc = module.origin.GetComponent<CharacterController>();
                    for (int i = 0; i < 35; i++)
                    {
                        var toward = Vector3.ProjectOnPlane(center - module.origin.Camera.transform.position, Vector3.up).normalized;
                        cc.Move(toward * .1f);
                    }
                    Physics.SyncTransforms();
                    if (Vector3.ProjectOnPlane(module.origin.Camera.transform.position - center, Vector3.up).magnitude < .52f)
                        throw new Exception("Controller penetrated attacking guardian");
                    report += "Repeated controller movement blocked. ";
                    module.origin.MoveCameraToWorldLocation(center + Vector3.right * 1.3f + Vector3.up * .65f);
                    typeof(ArenaPlayerContact).GetField("ready", Flags).SetValue(module.GetComponent<ArenaPlayerContact>(), false);
                    Next();
                    break;
                }
                case 4:
                {
                    if (Age < .2f) return;
                    var center = duel.OpponentBody.bounds.center;
                    module.origin.MoveCameraToWorldLocation(new Vector3(center.x - .7f, 8.05f, center.z));
                    Next();
                    break;
                }
                case 5:
                {
                    if (Age < .2f) return;
                    var center = duel.OpponentBody.bounds.center;
                    var eye = module.origin.Camera.transform.position;
                    if (eye.x < center.x || Vector3.ProjectOnPlane(eye - center, Vector3.up).magnitude < .65f)
                        throw new Exception("Fast tracked movement crossed guardian: camera=" + eye + " center=" + center);
                    report += "Fast tracking sweep blocked. ";
                    module.origin.MoveCameraToWorldLocation(new Vector3(552, 8.05f, -38));
                    oldOffset = module.origin.CameraFloorOffsetObject.transform.localPosition;
                    typeof(ArenaDuel).GetMethod("DamagePlayer", Flags).Invoke(duel, new object[] { 200f });
                    Next();
                    break;
                }
                case 6:
                {
                    if (Age < 1.05f) return;
                    var eye = module.origin.Camera.transform.position;
                    var hands = module.origin.GetComponentsInChildren<Transform>(true)
                        .Where(x => x.name == "Left Virtual Hand" || x.name == "Right Virtual Hand").ToArray();
                    if (!duel.PlayerDowned || duel.Active || duel.Outcome != "KNOCKOUT — YOU LOSE" || duel.Elapsed >= 60)
                        throw new Exception("KO did not end the duel while preserving the player fall");
                    if ((!sword.IsReturning && !sword.IsDocked) || duel.ReadyForRound)
                        throw new Exception("KO did not trigger automatic recall while the player was down");
                    if (eye.y < 6.55f || eye.y > 6.85f) throw new Exception("Downed eye height " + eye.y);
                    if (hands.Length != 2 || hands.Any(h => h.position.y < 6.4f || h.position.y > 6.8f))
                        throw new Exception("Hands not grounded: " + string.Join(",", hands.Select(h => h.position.ToString())));
                    if (sword.Grab.isSelected || sword.Grab.enabled) throw new Exception("Sword still selectable while downed");
                    if (module.origin.GetComponentsInChildren<XRBaseInteractor>(true).Any(x => x.enabled))
                        throw new Exception("Combat interactions still active");
                    report += "Both hands grounded during KO, interaction suspended. ";
                    frozenElapsed = duel.Elapsed;
                    oldHead = module.origin.Camera.transform.localPosition;
                    module.origin.Camera.transform.localPosition += new Vector3(.4f, .5f, .2f);
                    Next();
                    break;
                }
                case 7:
                    if (Age < .15f) return;
                    if (module.origin.Camera.transform.position.y > 6.85f) throw new Exception("Tracked input overrode defeat pose");
                    module.origin.Camera.transform.localPosition = oldHead;
                    Next();
                    break;
                case 8:
                    if (Age < 5) return;
                    if (duel.Active || duel.PlayerDowned || duel.Outcome != "KNOCKOUT — YOU LOSE" || !Mathf.Approximately(duel.Elapsed, frozenElapsed))
                        throw new Exception("Defeat did not recover with the result and timer frozen");
                    if (Vector3.Distance(module.origin.CameraFloorOffsetObject.transform.localPosition, oldOffset) > .01f || !hand.enabled)
                        throw new Exception("Camera offset or interactor not restored");
                    if (!sword.Grab.enabled || sword.IsReturning || !sword.IsDocked || !duel.ReadyForRound || Vector3.Distance(sword.Grab.transform.position, sword.HomePosition) > .015f)
                        throw new Exception("Recovery did not return the sword to its rack and unlock the next duel");
                    if (Vector3.Distance(monk.position, duel.MonkHome) > .05f) throw new Exception("Guardian not reset");
                    sword.Grab.interactionManager.SelectEnter((IXRSelectInteractor)hand, (IXRSelectInteractable)sword.Grab);
                    if (!sword.Grab.isSelected || !duel.Active)
                        throw new Exception("A new grab after the automatic reset did not start another duel");
                    Finish(true, report + "Player recovered, guardian and sword automatically returned home, and a new grab started another duel.");
                    break;
            }
        }
        catch (Exception e) { Finish(false, "step " + step + ": " + e + "\n" + report); }
    }
}
