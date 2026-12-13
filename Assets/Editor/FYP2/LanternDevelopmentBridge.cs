#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class LanternDevelopmentBridge
{
    [Serializable] private class Command { public string operation; public string id; }
    static double nextCheck;
    static LanternDevelopmentBridge()
    {
        EditorApplication.update += Tick;
        EditorApplication.delayCall += () => {
            var directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library/FYP2");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "bridge-online.txt"), Directory.GetCurrentDirectory() + "\n" + Application.dataPath);
        };
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextCheck || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        nextCheck = EditorApplication.timeSinceStartup + .3;
        const string request = "Library/FYP2/command.json";
        if (!File.Exists(request)) return;
        Command command;
        try { command = JsonUtility.FromJson<Command>(File.ReadAllText(request)); File.Delete(request); }
        catch { return; }
        try
        {
            switch (command.operation)
            {
                case "verify_editor_xr_mode": Invoke("FYP2.Editor.EditorXRInputMode", "VerifyIsolationConfiguration"); break;
                case "bald_dragon_crew": Invoke("FYP2.Editor.DragonBaldCrewSetup", "Apply"); break;
                case "fix_dragon_footing": Invoke("FYP2.Editor.DragonCrewFootingSetup", "Apply"); break;
                case "inspect_dragon_footing": Invoke("FYP2.Editor.DragonCrewFootingSetup", "Inspect"); break;
                case "verify_dragon_crew": Invoke("FYP2.Editor.DragonCrewVerification", "Run"); break;
                case "verify_dragon_hud": Invoke("FYP2.Editor.DragonHudVerification", "Run"); break;
                case "open_cultural_hub":
                    if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before opening the park.");
                    var currentHub=EditorSceneManager.GetActiveScene();if(currentHub.isDirty)EditorSceneManager.SaveScene(currentHub);
                    EditorSceneManager.OpenScene("Assets/Scenes_dst/Main Menu Scence.unity");break;
                case "status": Status(command.id); break;
                case "dragon_festival_setup": Invoke("FYP2.Editor.DragonBoatFestivalSetup", "Apply"); break;
                case "verify_dragon_storage_failure": Invoke("FYP2.Editor.DragonStorageFailureVerification", "Run"); break;
                case "verify_dragon_festival": Invoke("FYP2.Editor.DragonBoatFestivalVerification", "Run"); break;
                case "verify_dragon_championship": Invoke("FYP2.Editor.DragonBoatFestivalVerification", "RunChampionship"); break;
                case "dragon_capture": Invoke("FYP2.Editor.DragonBoatFestivalSetup", "Capture"); break;
                case "dragon_audit": Invoke("FYP2.Editor.DragonBoatFestivalSetup", "Audit"); break;
                case "lantern_guide_setup": Invoke("FYP2.Editor.LanternGuideSetup", "Apply"); break;
                case "forest_capture": Invoke("FYP2.Editor.ForestParkVerification", "Run"); break;
                case "refine_hub_after_headset": Invoke("FYP2.Editor.CulturalHubBuilder", "ApplyHeadsetRefinements"); break;
                case "verify_headset_park": Invoke("FYP2.Editor.ForestParkVerification", "VerifyHeadsetRefinements"); break;
                case "verify_roaming_model_imports": Invoke("FYP2.Editor.CulturalHubBuilder", "ValidateRoamingModelImports"); break;
                case "build_cultural_hub": Invoke("FYP2.Editor.CulturalHubBuilder", "Build"); break;
                case "verify_local_data": Invoke("FYP2.Editor.LocalDataVerification", "Run"); break;
                case "verify_final_demo": Invoke("FYP2.Editor.FinalDemoVerification", "Run"); break;
                case "verify_cultural_hub": Invoke("FYP2.Editor.CulturalHubVerification", "Run"); break;
                case "configure_pcvr": Invoke("FYP2.Editor.PCVRSetup", "Apply"); break;
                case "cleanup_wau_cameras": Invoke("FYP2.Editor.CulturalSceneCleanup", "Apply"); break;
                case "audit_hub_art": Invoke("FYP2.Editor.CulturalHubBuilder", "AuditArt"); break;
                case "build_windows_pcvr": Invoke("FYP2.Editor.CulturalParkBuild", "BuildWindows"); break;
                case "build_windows_quest_link": Invoke("FYP2.Editor.CulturalParkBuild", "BuildQuestLink"); break;
                case "build_windows_quest_playtest": Invoke("FYP2.Editor.CulturalParkBuild", "BuildQuestPlaytest"); break;
                case "build_windows_quest_polish": Invoke("FYP2.Editor.CulturalParkBuild", "BuildQuestPolish"); break;
                case "verify_tai_chi_help_hidden": Invoke("FYP2.Editor.TaiChiHelpVisibilityVerification", "Run"); break;
                case "audit_main_scene": Invoke("FYP2.Editor.MainSceneReadOnlyAudit", "Run"); break;
                case "build": Invoke("FYP2.Editor.LanternSceneBuilder", "Build"); break;
                case "verify": Invoke("FYP2.Editor.LanternVerification", "Run"); break;
                case "lantern_art_setup": Invoke("FYP2.Editor.LanternArtSetup", "Apply"); break;
                case "lantern_sky_setup": Invoke("FYP2.Editor.LanternSkySetup", "Apply"); break;
                case "tai_chi_boundary_setup": Invoke("FYP2.Editor.TaiChiBoundarySetup", "Apply"); break;
                case "tai_chi_routine_setup": Invoke("FYP2.Editor.TaiChiRoutineSetup", "Apply"); break;
                case "assign_tai_chi_player_avatar": Invoke("FYP2.Editor.TaiChiSceneBuilder", "AssignPlayerAvatar"); break;
                case "verify_tai_chi_webcam": Invoke("FYP2.Editor.TaiChiWebcamVerification", "Run"); break;
                case "verify_tai_chi_without_webcam": Invoke("FYP2.Editor.TaiChiRoutineVerification", "RunControllerRegression"); break;
                case "verify_tai_chi_webcam_replay": Invoke("FYP2.Editor.TaiChiCameraDeviceCheck", "RunReplay"); break;
                case "test_tai_chi_webcam_device": Invoke("FYP2.Editor.TaiChiCameraDeviceCheck", "Run"); break;
                case "build_windows_quest_wrist_menu": Invoke("FYP2.Editor.CulturalParkBuild", "BuildQuestWristMenu"); break;
                case "verify_hub_wrist_menu": Invoke("FYP2.Editor.HubWristMenuVerification", "Run"); break;
                case "build_windows_quest_webcam": Invoke("FYP2.Editor.CulturalParkBuild", "BuildQuestWebcam"); break;
                case "verify_tai_chi_routine": EditorApplication.isPaused = false; Invoke("FYP2.Editor.TaiChiRoutineVerification", "Run"); break;
                case "capture_expansion": Invoke("FYP2.Editor.FYP2ExpansionCapture", "Capture"); break;
                case "open_lantern":
                    if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before opening Lantern Garden.");
                    var current = EditorSceneManager.GetActiveScene(); if (current.isDirty) EditorSceneManager.SaveScene(current);
                    EditorSceneManager.OpenScene("Assets/Scenes_dst/LanternRiddles.unity"); break;
                case "verify_tai_chi": EditorApplication.isPaused = false; Invoke("FYP2.Editor.TaiChiVerification", "Run"); break;
                case "tai_chi_auto_setup": Invoke("FYP2.Editor.TaiChiImmersionSetup", "Apply"); break;
                case "tai_chi_art_setup": Invoke("FYP2.Editor.TaiChiArtSetup", "Apply"); break;
                case "tai_chi_teacher_setup": Invoke("FYP2.Editor.TaiChiTeacherSetup", "Apply"); break;
                case "tai_chi_master_setup": Invoke("FYP2.Editor.TaiChiMasterSetup", "Apply"); break;
                case "tai_chi_sanctuary_setup": Invoke("FYP2.Editor.TaiChiSanctuarySetup", "Apply"); break;
                case "setup_vr_hands_controllers": Invoke("FYP2.Editor.VrHandAndControllerSetup", "Apply"); break;
                case "record_clean_demo_video": Invoke("FYP2.Editor.CleanGameplayVideoCapture", "Run"); break;
                case "record_clean_demo_tail": Invoke("FYP2.Editor.CleanGameplayVideoCapture", "RunTail"); break;
                case "record_clean_demo_taichi": Invoke("FYP2.Editor.CleanGameplayVideoCapture", "RunTaiChiOnly"); break;
                case "record_clean_demo_234": Invoke("FYP2.Editor.CleanGameplayVideoCapture", "RunFixed234"); break;
                case "open_tai_chi":
                    if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before opening Tai Chi.");
                    var active = EditorSceneManager.GetActiveScene();
                    if (active.isDirty) EditorSceneManager.SaveScene(active);
                    EditorSceneManager.OpenScene("Assets/Scenes_dst/TaiChiPractice.unity");
                    break;
                case "clear_console":
                    typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
                    break;
                case "capture": Invoke("FYP2.Editor.LanternVerification", "Capture"); break;
                case "play": EditorApplication.isPlaying = true; break;
                case "stop": EditorApplication.isPlaying = false; break;
                case "unpause": EditorApplication.isPaused = false; break;
                case "refresh": AssetDatabase.Refresh(); break;
                case "uvcs_status": Invoke("FYP2.Editor.UnityVcsBridge", "RunStatus"); break;
                case "uvcs_checkin": Invoke("FYP2.Editor.UnityVcsBridge", "RunCheckin"); break;
                case "verify_milestone1": Invoke("FYP2.Editor.Milestone1Verification", "Run"); break;
                default: throw new InvalidOperationException("Unknown FYP2 development command.");
            }
            File.WriteAllText("Library/FYP2/last-command.txt", command.id + " " + command.operation + " accepted");
        }
        catch (Exception e)
        {
            File.WriteAllText("Library/FYP2/last-command.txt", command.id + " " + e);
            Debug.LogException(e);
        }
    }
    static void Invoke(string typeName, string method)
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName)).FirstOrDefault(t => t != null);
        if (type == null) throw new InvalidOperationException(typeName + " has not compiled.");
        type.GetMethod(method, BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
    }
    static void Status(string id)
    {
        Directory.CreateDirectory("Library/FYP2");
        var scene = EditorSceneManager.GetActiveScene();
        int errors = 0, warnings = 0, logs = 0;
        try
        {
            var type = typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
            object[] counts = { errors, warnings, logs };
            type.GetMethod("GetCountsByType", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, counts);
            errors = (int)counts[0]; warnings = (int)counts[1]; logs = (int)counts[2];
        }
        catch { errors = -1; }
        var report = new StatusReport { requestId = id, project = Directory.GetCurrentDirectory(), scene = scene.path,
            dirty = scene.isDirty, playing = EditorApplication.isPlaying, paused = EditorApplication.isPaused, errors = errors, warnings = warnings, logs = logs,
            buildScenes = EditorBuildSettings.scenes.Select(s => s.path + " exists=" + File.Exists(s.path)).ToArray() };
        File.WriteAllText("Library/FYP2/status.json", JsonUtility.ToJson(report, true));
    }
    [Serializable] class StatusReport
    {
        public string requestId, project, scene;
        public bool dirty, playing, paused;
        public int errors, warnings, logs;
        public string[] buildScenes;
    }
}
#endif
