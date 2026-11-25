#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
namespace FYP2.Editor
{
    public static class PCVRSetup
    {
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before XR configuration.");
            var general=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if(!general||!general.Manager)throw new InvalidOperationException("Standalone XR settings are missing.");
            if(!XRPackageMetadataStore.AssignLoader(general.Manager,"UnityEngine.XR.OpenXR.OpenXRLoader",BuildTargetGroup.Standalone))throw new InvalidOperationException("OpenXR loader could not be assigned.");
            general.InitManagerOnStart=true;general.Manager.automaticLoading=true;general.Manager.automaticRunning=true;
            var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            foreach(var feature in settings.GetFeatures<UnityEngine.XR.OpenXR.Features.OpenXRFeature>())
                if(feature is OculusTouchControllerProfile||feature is ValveIndexControllerProfile||feature is HTCViveControllerProfile||feature is KHRSimpleControllerProfile)feature.enabled=true;
            EditorUtility.SetDirty(general);EditorUtility.SetDirty(general.Manager);EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Documentation/FYP2/CulturalHub");File.WriteAllText("Documentation/FYP2/CulturalHub/pcvr-configuration.txt","Configured "+DateTime.Now.ToString("s")+"\nStandalone Windows uses OpenXR, automatic initialization and standard controller profiles.\nPICO headset connection, SteamVR runtime, tracking and input mapping still require real-device testing.\nNo Android/standalone PICO build or hand-tracking SDK is configured by this change.\n");
        }
    }
}
#endif
