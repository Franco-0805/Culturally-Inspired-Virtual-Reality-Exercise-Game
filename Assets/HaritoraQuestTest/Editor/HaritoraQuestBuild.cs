using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace HaritoraQuestTest
{
    public static class HaritoraQuestBuild
    {
        public const string ScenePath = "Assets/HaritoraQuestTest/HaritoraQuestProbe.unity";

        public static void Build()
        {
            // Configure XR and Player settings only in the isolated build project.
            if (!File.Exists("ProjectSettings/HaritoraProbeBuild"))
                throw new InvalidOperationException("Use the isolated Haritora probe build project.");

            BuildTargetGroup group = BuildTargetGroup.Android;
            var generalSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            Directory.CreateDirectory("Assets/XR");
            AssetDatabase.Refresh();
            const string settingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            var existing = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(settingsPath);
            if (existing == null)
                AssetDatabase.CreateAsset(generalSettings, settingsPath);
            else
            {
                UnityEngine.Object.DestroyImmediate(generalSettings);
                generalSettings = existing;
            }

            EditorBuildSettings.AddConfigObject("com.unity.xr.management.loader_settings", generalSettings, true);
            if (!generalSettings.HasManagerSettingsForBuildTarget(group))
                generalSettings.CreateDefaultManagerSettingsForBuildTarget(group);
            var settings = generalSettings.SettingsForBuildTarget(group);
            settings.InitManagerOnStart = true;
            var manager = settings.Manager;
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            if (!XRPackageMetadataStore.IsLoaderAssigned("UnityEngine.XR.OpenXR.OpenXRLoader", group)
                && !XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group))
                throw new InvalidOperationException("Could not assign OpenXR loader.");

            FeatureHelpers.RefreshFeatures(group);
            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            var quest = openXr.GetFeature<MetaQuestFeature>();
            quest.enabled = true;
            var questSettings = new SerializedObject(quest);
            var devices = questSettings.FindProperty("targetDevices");
            for (int i = 0; i < devices.arraySize; i++)
            {
                SerializedProperty device = devices.GetArrayElementAtIndex(i);
                device.FindPropertyRelative("enabled").boolValue =
                    device.FindPropertyRelative("manifestName").stringValue == "quest3s";
            }
            questSettings.ApplyModifiedPropertiesWithoutUndo();
            openXr.GetFeature<MetaQuestTouchPlusControllerProfile>().enabled = true;
            openXr.GetFeature<OculusTouchControllerProfile>().enabled = true;
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(openXr);

            PlayerSettings.productName = "HaritoraX Quest Probe";
            PlayerSettings.SetApplicationIdentifier(group, "com.yuechen.haritoraprobe");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;

            CreateScene();
            AssetDatabase.SaveAssets();
            string output = Environment.GetEnvironmentVariable("HARITORA_GRADLE_PROJECT");
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("Set HARITORA_GRADLE_PROJECT to the Gradle export path.");

            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.AcceptExternalModificationsToPlayer
            });
            Debug.Log($"Haritora test export: {result.summary.result} ({result.summary.totalErrors} errors)");
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Haritora test export failed.");
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Quest head", typeof(Camera), typeof(HaritoraQuestProbe));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(7, 11, 19, 255);
            camera.nearClipPlane = 0.03f;
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}");
        }
    }
}
