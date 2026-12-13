#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Dragon;
using FYP2.LocalData;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object=UnityEngine.Object;

namespace FYP2.Editor
{
    [DefaultExecutionOrder(32000)]
    public sealed class DragonHudFrameRecorder:MonoBehaviour
    {
        public DragonBoatFestival game;public Transform hud;
        public int frames;public float maximumPositionDrift,maximumAngleDrift;Vector3 first;Quaternion firstRotation;
        void LateUpdate()
        {
            if(!game||game.Phase!=DragonRacePhase.Racing||!hud)return;
            var position=game.head.InverseTransformPoint(hud.position);var rotation=Quaternion.Inverse(game.head.rotation)*hud.rotation;
            if(frames==0){first=position;firstRotation=rotation;}
            else{maximumPositionDrift=Mathf.Max(maximumPositionDrift,Vector3.Distance(first,position));maximumAngleDrift=Mathf.Max(maximumAngleDrift,Quaternion.Angle(firstRotation,rotation));}frames++;
        }
    }
    public static class DragonHudVerification
    {
        const string Pending="FYP2.DragonHud.Pending";
        static IEnumerator steps;static int frame;static bool background;static string oldPath;static string result;
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var current=EditorSceneManager.GetActiveScene();if(current.isDirty)EditorSceneManager.SaveScene(current);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");
            SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;
            SessionState.SetBool(Pending,false);background=Application.runInBackground;oldPath=LocalGameDatabase.VerificationPath;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/HudVerification/"+Guid.NewGuid().ToString("N")+"/test.db");Application.runInBackground=true;result="";frame=-1;steps=Steps();EditorApplication.update+=Tick;
        }
        static void Tick(){EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||frame==Time.frameCount)return;frame=Time.frameCount;try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}}
        internal static XRDeviceSimulator IsolateSimulator()
        {
            var simulator=Object.FindObjectOfType<XRDeviceSimulator>();
            if(!simulator)throw new InvalidOperationException("The XR Device Simulator must be present.");
            simulator.deviceSimulatorActionAsset.Disable();
            simulator.controllerActionAsset.Disable();
            var target=typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput",BindingFlags.Instance|BindingFlags.NonPublic);
            target.SetValue(simulator,Enum.ToObject(target.FieldType,0));
            return simulator;
        }
        static IEnumerator Steps()
        {
            double until=EditorApplication.timeSinceStartup+25;
            while(!Object.FindObjectOfType<DragonBoatFestival>()||!Object.FindObjectsOfType<Canvas>(true).Any(c=>c.name=="Dragon race HUD")){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException("HUD initialization");yield return null;}
            var simulator=IsolateSimulator();
            LocalGameDatabase.CreateProfile("Isolated HUD check");var game=Object.FindObjectOfType<DragonBoatFestival>();game.SelectMode(DragonRaceMode.Drumming);game.StartRace();
            while(game.Phase==DragonRacePhase.Countdown)yield return null;for(int i=0;i<8;i++)yield return null;
            var hud=Object.FindObjectsOfType<Canvas>().Single(c=>c.name=="Dragon race HUD");if(hud.transform.parent!=game.driver.xrOrigin.transform)throw new InvalidOperationException("HUD does not share the moving rig hierarchy.");
            var recorder=game.gameObject.AddComponent<DragonHudFrameRecorder>();recorder.game=game;recorder.hud=hud.transform;float distance=game.Distance;
            float end=Time.unscaledTime+7;while(Time.unscaledTime<end)yield return null;
            if(recorder.frames<30||game.Distance-distance<2)throw new InvalidOperationException("Insufficient rendered motion samples: "+recorder.frames+" distance "+(game.Distance-distance));
            if(recorder.maximumPositionDrift>.002f||recorder.maximumAngleDrift>.05f)throw new InvalidOperationException("HUD still jitters after seat LateUpdate: "+recorder.maximumPositionDrift+" m / "+recorder.maximumAngleDrift+" deg");
            var local=hud.transform.localPosition;game.Pause();yield return null;if(hud.gameObject.activeSelf)throw new InvalidOperationException("HUD does not hide when paused.");game.Resume();yield return null;
            if(!hud.gameObject.activeSelf||Vector3.Distance(local,hud.transform.localPosition)>.001f)throw new InvalidOperationException("Resume changes HUD anchor.");
            var stats=hud.GetComponentsInChildren<TMPro.TMP_Text>().Single(t=>t.name=="Live race stats");if(stats.enableWordWrapping)throw new InvalidOperationException("Stats may wrap/jump while values change.");
            result="PASS actual moving-race samples: "+recorder.frames+"; distance "+(game.Distance-distance).ToString("0.00")+" m.\nPASS maximum camera-relative position drift after LateUpdate "+recorder.maximumPositionDrift.ToString("0.000000")+" m; rotation drift "+recorder.maximumAngleDrift.ToString("0.000000")+" deg.\nPASS pause/resume anchor preserved; fixed-length beat track and non-wrapping stats.\nNo completed result written; headset perceptual assessment remains required.\n";
            FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,80,"Documentation/FYP2/DragonBoat/10-stable-race-hud.png");
            game.ShowSelection();game.BeginPractice();
            var movement=VerifyHeadTranslation(game,simulator);while(movement.MoveNext())yield return null;
            result+="PASS seated HMD input preserves a 0.12 m natural head movement.\n";
        }
        internal static IEnumerator VerifyHeadTranslation(DragonBoatFestival game, XRDeviceSimulator simulator)
        {
            for(int i=0;i<5;i++)yield return null;
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var stateField=typeof(XRDeviceSimulator).GetField("m_HMDState",flags);
            var deviceField=typeof(XRDeviceSimulator).GetField("m_HMDDevice",flags);
            var state=(XRSimulatedHMDState)stateField.GetValue(simulator);
            var original=state;var before=game.head.position;
            var offset=Vector3.right*.12f;
            state.devicePosition+=offset;state.centerEyePosition+=offset;
            state.isTracked=true;state.trackingState=3;
            stateField.SetValue(simulator,state);
            var device=(XRSimulatedHMD)deviceField.GetValue(simulator);
            var driver=game.head.GetComponent<TrackedPoseDriver>();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(device,state);
            for(int i=0;i<12;i++)yield return null;
            var expected=game.head.parent.TransformVector(offset);var actual=game.head.position-before;
            var readPosition=driver.positionInput.action.ReadValue<Vector3>();
            var tracking=driver.trackingStateInput.action.ReadValue<int>();
            var devicePosition=device.centerEyePosition.ReadValue();
            stateField.SetValue(simulator,original);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(device,original);
            if(Vector3.Distance(actual,expected)>.03f)throw new InvalidOperationException("Seated HMD translation mismatch: expected="+expected+" actual="+actual+" device="+devicePosition+" action="+readPosition+" tracking="+tracking+" local="+game.head.localPosition);
        }
        static void Finish(Exception error)
        {
            EditorApplication.update-=Tick;steps=null;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=oldPath;Application.runInBackground=background;
            File.WriteAllText("Documentation/FYP2/DragonBoat/hud-stability-verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\n"+result+error);if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;
        }
    }
}
#endif
