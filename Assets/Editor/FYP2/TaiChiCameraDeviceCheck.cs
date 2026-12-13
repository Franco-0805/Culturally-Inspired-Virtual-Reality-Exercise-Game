#if UNITY_EDITOR
using System;
using System.IO;
using FYP2.LocalData;
using FYP2.TaiChi;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Editor
{
    public static class TaiChiCameraDeviceCheck
    {
        const string Key="FYP2.CameraDeviceCheck";
        const string Target="Assets/Scenes_dst/TaiChiPractice.unity";
        const string Report="Documentation/FYP2/TaiChi/Webcam/device-check.json";
        static double started, clickedAt;
        static TaiChiPracticeGame game;
        static bool clicked, replay, previousLanguage, previousBackground;
        static System.Collections.IEnumerator replaySteps;
        static string previousDatabase;
        static string device;
        [InitializeOnLoadMethod] static void Install()
        {
            EditorApplication.playModeStateChanged-=OnPlay;
            EditorApplication.playModeStateChanged+=OnPlay;
        }
        [MenuItem("Tools/FYP2/Test Built-in Webcam In Tai Chi (15 seconds)")]
        public static void Run() => StartCheck(false);
        [MenuItem("Tools/FYP2/Verify Tai Chi Camera Replay In Play Mode")]
        public static void RunReplay() => StartCheck(true);
        static void StartCheck(bool useReplay)
        {
            var active=EditorSceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || active.isDirty || EditorSceneManager.sceneCount!=1)
                throw new InvalidOperationException("Save the active scene and stop Play before the camera test.");
            SessionState.SetString(Key+"Scene",active.path);
            SessionState.SetBool(Key+"Replay",useReplay);
            if(active.path!=Target) EditorSceneManager.OpenScene(Target);
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                started=EditorApplication.timeSinceStartup; clicked=false; replaySteps=null;
                replay=SessionState.GetBool(Key+"Replay",false);
                if(replay) TaiChiWebcamReplay.Prepare();
                previousLanguage=FYP2.Shared.SessionLanguage.IsChinese; previousBackground=Application.runInBackground;
                previousDatabase=LocalGameDatabase.VerificationPath; Application.runInBackground=true;
                LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/PoseResearch/camera-device-test.db");
                EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
                string path=SessionState.GetString(Key+"Scene","");
                if(File.Exists(path) && path!=Target && !EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(path);
            }
        }
        static void Tick()
        {
            try
            {
                if(!clicked)
                {
                    game=UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
                    if(!game || game.CameraFootwork==null || !game.sessionPanel.PrimaryButton)
                    {
                        if(EditorApplication.timeSinceStartup-started>40) Finish("Practice did not initialize.");
                        return;
                    }
                    if(replay) replaySteps=TaiChiWebcamReplay.Run(game);
                    else
                    {
                        device=TaiChiWebcam.DefaultDevice();
                        game.sessionPanel.SecondaryButton.onClick.Invoke();
                        game.CameraSetupPanel.transform.Find("Enable camera").GetComponent<Button>().onClick.Invoke();
                    }
                    clicked=true;clickedAt=EditorApplication.timeSinceStartup;
                }
                EditorApplication.QueuePlayerLoopUpdate();
                if(replay)
                {
                    if(!replaySteps.MoveNext())Finish("");
                    else if(EditorApplication.timeSinceStartup-clickedAt>45)Finish("Replay timeout");
                }
                else if(EditorApplication.timeSinceStartup-clickedAt>=15) Finish("");
            }
            catch(Exception ex){Finish(ex.Message);}
        }
        static void Finish(string error)
        {
            EditorApplication.update-=Tick;
            if(replay) TaiChiWebcamReplay.Finish(error);
            else WriteDeviceResult(error);
            FYP2.Shared.SessionLanguage.SetChinese(previousLanguage);
            Application.runInBackground=previousBackground;
            LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=previousDatabase;
            EditorApplication.isPlaying=false;
        }
        static void WriteDeviceResult(string error)
        {
            var feet=game?game.CameraFootwork:null;
            var report=new JObject {["testedAtUtc"]=DateTime.UtcNow.ToString("o"),["device"]=device,
                ["input"]="physical webcam via the Tai Chi preparation screen in Unity Play Mode",["windowSeconds"]=15,
                ["inferenceFrames"]=feet?.FramesReceived??0,["framesWithVisibleLegs"]=feet?.FramesWithVisibleLegs??0,
                ["standingCalibration"]=feet?.Calibrated??false,["error"]=error,["headsetWearerTrial"]="pending"};
            Directory.CreateDirectory(Path.GetDirectoryName(Report));File.WriteAllText(Report,report.ToString());

        }
    }
}
#endif
