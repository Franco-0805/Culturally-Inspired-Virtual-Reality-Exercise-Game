#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FYP2.Editor
{
    public static class TaiChiHelpVisibilityVerification
    {
        const string Pending="FYP2.HelpVisibility.Pending";
        static double deadline,readyAt;
        static bool keepPlaying;
        [InitializeOnLoadMethod] static void Install()
        {EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes_dst/TaiChiPractice.unity")throw new InvalidOperationException("Open TaiChiPractice first.");
            keepPlaying=EditorApplication.isPlaying;
            if(keepPlaying){BeginCheck();return;}
            if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;
            SessionState.SetBool(Pending,false);keepPlaying=false;BeginCheck();
        }
        static void BeginCheck(){readyAt=EditorApplication.timeSinceStartup+2;deadline=readyAt+15;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if(EditorApplication.timeSinceStartup<readyAt)return;
            var game=UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            var sim=UnityEngine.Object.FindObjectOfType<XRDeviceSimulator>();
            bool ready=game&&game.PracticePanel&&sim&&game.leftController.model&&game.rightController.model;
            if(!ready&&EditorApplication.timeSinceStartup<deadline)return;
            bool overlay=Resources.FindObjectsOfTypeAll<GameObject>().Any(go=>go.scene.IsValid()&&go.activeInHierarchy&&(go.name=="Simulator position controls"||go.name=="Position keys"));
            bool mode=sim&&sim.axis2DTargets==XRDeviceSimulator.Axis2DTargets.Position&&sim.keyboardTranslateSpace==XRDeviceSimulator.Space.Screen;
            bool pass=ready&&!overlay&&mode;
            Directory.CreateDirectory("Documentation/FYP2/TaiChi");
            File.WriteAllText("Documentation/FYP2/TaiChi/help-visibility-verification.txt",(pass?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\nNative controller models initialized: "+ready+"\nBottom position-help banner present: "+overlay+"\nPosition mode and screen-relative keyboard translation retained: "+mode+"\nThe visibility check did not start a session or write result/cloud data.");
            EditorApplication.update-=Tick;if(!keepPlaying)EditorApplication.isPlaying=false;
        }
    }
}
#endif
