#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
namespace FYP2.Editor
{
    // The desktop simulator and a live OpenXR runtime must not drive one editor Play session together.
    // Only the in-memory Editor setting is overridden; builds retain their PCVR initialization.
    [InitializeOnLoad]
    public static class EditorXRInputMode
    {
        const string HeadsetKey="FYP2.Editor.UsePCVRHeadset",Override="FYP2.Editor.XROverride",Previous="FYP2.Editor.XRPrevious";
        const string SimOverride="FYP2.Editor.SimOverride",SimPrevious="FYP2.Editor.SimPrevious";
        public const string ForceSimulation="FYP2.Editor.ForceSimulationForTest";
        static EditorXRInputMode(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlayingOrWillChangePlaymode)Restore();};}
        [MenuItem("Tools/FYP2/Editor Input/Use XR Device Simulator")]
        public static void Simulator(){EditorPrefs.SetBool(HeadsetKey,false);Debug.Log("Editor Play: XR Device Simulator. Windows PCVR build configuration is preserved.");}
        [MenuItem("Tools/FYP2/Editor Input/Use XR Device Simulator",true)]static bool SimulatorChecked(){Menu.SetChecked("Tools/FYP2/Editor Input/Use XR Device Simulator",!EditorPrefs.GetBool(HeadsetKey,false));return !EditorApplication.isPlayingOrWillChangePlaymode;}
        [MenuItem("Tools/FYP2/Editor Input/Use PCVR Headset")]
        public static void Headset(){EditorPrefs.SetBool(HeadsetKey,true);Debug.Log("Editor Play: PCVR headset. Connect the headset/runtime before entering Play.");}
        [MenuItem("Tools/FYP2/Editor Input/Use PCVR Headset",true)]static bool HeadsetChecked(){Menu.SetChecked("Tools/FYP2/Editor Input/Use PCVR Headset",EditorPrefs.GetBool(HeadsetKey,false));return !EditorApplication.isPlayingOrWillChangePlaymode;}
        static void Changed(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.ExitingEditMode)
            {
                var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
                bool useHeadset=EditorPrefs.GetBool(HeadsetKey,false)&&!SessionState.GetBool(ForceSimulation,false);
                SetSimulator(!useHeadset);
                if(xr&&!useHeadset){SessionState.SetBool(Previous,xr.InitManagerOnStart);SessionState.SetBool(Override,true);xr.InitManagerOnStart=false;}
            }
            if(state==PlayModeStateChange.EnteredEditMode){Restore();SessionState.SetBool(ForceSimulation,false);}
        }
        static ScriptableObject SimulatorSettings()=>AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset");
        static FieldInfo SimulatorFlag(ScriptableObject setting)=>setting.GetType().GetField("m_AutomaticallyInstantiateSimulatorPrefab",BindingFlags.NonPublic|BindingFlags.Instance);
        static void SetSimulator(bool enabled)
        {
            var setting=SimulatorSettings();if(!setting)return;var flag=SimulatorFlag(setting);if(flag==null)throw new InvalidOperationException("Unsupported XR simulator settings schema.");
            SessionState.SetBool(SimPrevious,(bool)flag.GetValue(setting));SessionState.SetBool(SimOverride,true);flag.SetValue(setting,enabled);
        }
        public static void Restore()
        {
            if(SessionState.GetBool(Override,false))
            {
                var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);if(xr)xr.InitManagerOnStart=SessionState.GetBool(Previous,true);SessionState.SetBool(Override,false);
            }
            if(SessionState.GetBool(SimOverride,false))
            {
                var setting=SimulatorSettings();if(setting)SimulatorFlag(setting)?.SetValue(setting,SessionState.GetBool(SimPrevious,true));SessionState.SetBool(SimOverride,false);
            }
        }
        public static void VerifyIsolationConfiguration()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var setting=SimulatorSettings();var flag=SimulatorFlag(setting);bool originalSimulator=(bool)flag.GetValue(setting);var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);bool originalXR=xr.InitManagerOnStart;bool preference=EditorPrefs.GetBool(HeadsetKey,false);
            try
            {
                EditorPrefs.SetBool(HeadsetKey,false);Changed(PlayModeStateChange.ExitingEditMode);
                if(xr.InitManagerOnStart||!(bool)flag.GetValue(setting))throw new InvalidOperationException("Simulator mode must enable the simulator and suppress live XR initialization.");Changed(PlayModeStateChange.EnteredEditMode);
                EditorPrefs.SetBool(HeadsetKey,true);Changed(PlayModeStateChange.ExitingEditMode);
                if(xr.InitManagerOnStart!=originalXR||(bool)flag.GetValue(setting))throw new InvalidOperationException("Headset mode must preserve live XR initialization and suppress the simulator.");Changed(PlayModeStateChange.EnteredEditMode);
                if(xr.InitManagerOnStart!=originalXR||(bool)flag.GetValue(setting)!=originalSimulator)throw new InvalidOperationException("Input settings were not restored.");
                File.WriteAllText("Library/FYP2/editor-xr-isolation.txt","PASS\n"+DateTime.Now.ToString("s")+"\nBoth mode configurations and restoration checked without starting a live XR loader. Simulator mode: simulator on / XR auto init off. Headset mode: simulator off / original XR init. Both settings restored. Headset hardware not exercised.");
            }
            finally{Restore();EditorPrefs.SetBool(HeadsetKey,preference);}
        }
    }
    public sealed class RestoreXRBeforeBuild:IPreprocessBuildWithReport
    {public int callbackOrder=>-1000;public void OnPreprocessBuild(BuildReport report){EditorXRInputMode.Restore();}}
}
#endif
