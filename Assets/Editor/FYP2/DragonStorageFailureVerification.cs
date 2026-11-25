#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using FYP2.Dragon;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using System.Reflection;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonStorageFailureVerification
    {
        const string Pending="FYP2.DragonStorageFailure.Pending";static IEnumerator steps;static int frame;static string previousPath;static bool previousBackground,previousLanguage;
        [InitializeOnLoadMethod]static void Install(){EditorApplication.playModeStateChanged-=OnPlay;EditorApplication.playModeStateChanged+=OnPlay;}
        public static void Run(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");var scene=EditorSceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");SessionState.SetBool(Pending,true);SessionState.SetBool(EditorXRInputMode.ForceSimulation,true);EditorApplication.isPlaying=true;}
        static void OnPlay(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Pending,false))return;SessionState.SetBool(Pending,false);previousPath=LocalGameDatabase.VerificationPath;previousLanguage=SessionLanguage.IsChinese;previousBackground=Application.runInBackground;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=Path.GetFullPath("Library/FYP2/DragonStorageFailure/"+Guid.NewGuid().ToString("N")+"/test.db");Application.runInBackground=true;steps=Steps();frame=-1;EditorApplication.update+=Tick;}
        static void Tick(){EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPaused||frame==Time.frameCount)return;frame=Time.frameCount;try{if(steps.MoveNext())return;Finish(null);}catch(Exception e){Finish(e);}}
        static IEnumerator Steps()
        {
            var game=Object.FindObjectOfType<DragonBoatFestival>();double until=EditorApplication.timeSinceStartup+20;while(!game||!Object.FindObjectsOfType<TMP_Text>().Any(t=>t.name=="Title")){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException();game=Object.FindObjectOfType<DragonBoatFestival>();yield return null;}
            SessionLanguage.SetChinese(false);yield return null;
            var native=Press(Object.FindObjectsOfType<Button>().First(b=>b.name=="Drumming mode"),game);while(native.MoveNext())yield return null;
            if(game.Mode!=DragonRaceMode.Drumming)throw new InvalidOperationException("Native trigger did not select drumming mode.");
            game.BeginPractice();yield return null;yield return null;DragonBoatFestivalSetup.Capture();FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,"Documentation/FYP2/DragonBoat/06-player-drum-view.png");game.Pause();yield return null;
            FYP2ExpansionCapture.Shot(game.head.position,game.head.rotation,85,"Documentation/FYP2/DragonBoat/07-readable-pause-panel.png");
            LocalGameDatabase.Close();string faultDirectory=Path.GetDirectoryName(LocalGameDatabase.VerificationPath);Directory.CreateDirectory(faultDirectory);LocalGameDatabase.VerificationPath=faultDirectory;
            if(DragonRaceRules.UnlockedStage()!=0)throw new InvalidOperationException("Unavailable storage must leave the first course playable.");
            game.ShowSelection();game.BeginPractice();yield return null;if(game.Phase!=DragonRacePhase.Practice)throw new InvalidOperationException("Practice must work when storage cannot open.");
            game.StartRace();until=EditorApplication.timeSinceStartup+8;while(game.Phase!=DragonRacePhase.Racing){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException();yield return null;}
            game.Finish(false);yield return null;if(game.Phase!=DragonRacePhase.Results||!Object.FindObjectsOfType<TMP_Text>().Any(t=>t.text.Contains("Local saving failed")))throw new InvalidOperationException("A failed save must still show results and an honest saving message.");
            if(Object.FindObjectsOfType<Button>().First(b=>b.name=="Next stage").interactable)throw new InvalidOperationException("Unsaved progression must not claim that the next river has been unlocked.");
        }
        static IEnumerator Press(Button button,DragonBoatFestival game)
        {
            var simulator=Object.FindObjectOfType<XRDeviceSimulator>();if(!simulator)throw new InvalidOperationException("XR simulator is missing.");
            var controller=game.rightHand.GetComponent<ActionBasedController>();var ray=Object.FindObjectsOfType<XRRayInteractor>().First(r=>r.xrController==controller&&r.enableUIInteraction);var module=EventSystem.current.GetComponent<XRUIInputModule>();bool mouse=module.enableMouseInput;module.enableMouseInput=false;
            var assets=Object.FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>().SelectMany(m=>m.actionAssets).Distinct().ToArray();var devices=assets.Select(a=>a.devices).ToArray();foreach(var a in assets)a.devices=InputSystem.devices.Where(d=>d.layout.StartsWith("XRSimulated")||d is Keyboard||d is Mouse).ToArray();
            var field=typeof(XRDeviceSimulator).GetField("m_RightControllerState",BindingFlags.Instance|BindingFlags.NonPublic);var target=typeof(XRDeviceSimulator).GetField("m_TargetedDeviceInput",BindingFlags.Instance|BindingFlags.NonPublic);target.SetValue(simulator,Enum.ToObject(target.FieldType,0));
            Vector3 origin=game.head.position+game.head.forward*.3f+game.head.right*.2f-Vector3.up*.15f;var rectangle=(RectTransform)button.transform;var pos=controller.transform.parent.InverseTransformPoint(origin);var rotation=Quaternion.Inverse(controller.transform.parent.rotation)*Quaternion.LookRotation(rectangle.TransformPoint(rectangle.rect.center)-origin);
            Action<bool> set=down=>{var state=(XRSimulatedControllerState)field.GetValue(simulator);state.devicePosition=pos;state.deviceRotation=rotation;state.isTracked=true;state.trackingState=(int)(InputTrackingState.Position|InputTrackingState.Rotation);state.trigger=down?1:0;state.buttons=(ushort)(down?1<<(int)ControllerButton.TriggerButton:0);field.SetValue(simulator,state);};
            try{bool hover=false;double until=EditorApplication.timeSinceStartup+6;while(EditorApplication.timeSinceStartup<until){set(false);Canvas.ForceUpdateCanvases();game.head.GetComponent<Camera>().Render();yield return null;if(ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.gameObject&&(hit.gameObject==button.gameObject||hit.gameObject.transform.IsChildOf(button.transform))){hover=true;break;}}if(!hover)throw new InvalidOperationException("Native controller ray did not reach the championship button.");for(int i=0;i<8;i++){set(true);yield return null;}for(int i=0;i<8;i++){set(false);yield return null;}}
            finally{set(false);module.enableMouseInput=mouse;for(int i=0;i<assets.Length;i++)assets[i].devices=devices[i];}
        }
        static void Finish(Exception error){EditorApplication.update-=Tick;steps=null;LocalGameDatabase.Close();LocalGameDatabase.VerificationPath=previousPath;SessionLanguage.SetChinese(previousLanguage);Application.runInBackground=previousBackground;Directory.CreateDirectory("Documentation/FYP2/DragonBoat");File.WriteAllText("Documentation/FYP2/DragonBoat/storage-failure-verification.txt",(error==null?"PASS":"FAIL")+"\n"+DateTime.Now.ToString("s")+"\nNative XR Device Simulator right-hand ray and trigger select Drumming with mouse input disabled. Fault injection: an existing directory is supplied as the database filename. New menu, practice, countdown and result UI remain usable. Saving failure is visible; no production database is used.\n"+error);if(error!=null)Debug.LogError(error);EditorApplication.isPlaying=false;}
    }
}
#endif
