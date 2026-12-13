#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
namespace FYP2.Editor
{
    public static class CulturalParkBuild
    {
        public static void BuildWindows()
        {
            Build("D:/Bussiness/unity/Builds/PCVR-CulturalPark/CulturalPark.exe",
                "Documentation/FYP2/CulturalHub/windows-build.txt", BuildOptions.Development);
        }

        public static void BuildQuestLink()
        {
            Build("../FYP2_Final/build/WindowsQuestLink/CulturalPark.exe",
                "../FYP2_Final/build/WindowsQuestLink-build.txt", BuildOptions.None);
        }

        public static void BuildQuestPlaytest()
        {
            if (!EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == "Assets/Scenes_dst/Cultural Roaming.unity"))
                throw new InvalidOperationException("The Cultural Roaming entrance needs an enabled scene in the player build.");
            Build("../FYP2_Final/build/WindowsQuestPlaytest/CulturalPark.exe",
                "../FYP2_Final/build/WindowsQuestPlaytest-build.txt", BuildOptions.None);
        }

        public static void BuildQuestWristMenu()
        {
            Build("../FYP2_Final/build/WindowsQuestWristMenu/CulturalPark.exe",
                "../FYP2_Final/build/WindowsQuestWristMenu-build.txt", BuildOptions.None);
        }

        public static void BuildQuestWebcam()
        {
            Build("../FYP2_Final/build/WindowsQuestWebcam/CulturalPark.exe",
                "../FYP2_Final/build/WindowsQuestWebcam-build.txt", BuildOptions.None);
        }

        public static void BuildQuestPolish()
        {
            Build("../FYP2_Final/build/WindowsQuestPolish/CulturalPark.exe",
                "../FYP2_Final/build/WindowsQuestPolish-build.txt", BuildOptions.None);
        }

        static void Build(string output, string evidencePath, BuildOptions options)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play before building.");

            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if (openXR == null)
                throw new InvalidOperationException("Standalone OpenXR settings are missing.");
            var mock = FeatureHelpers.GetFeatureWithIdForBuildTarget(BuildTargetGroup.Standalone,
                "com.unity.openxr.feature.mockruntime");
            if (mock != null && mock.enabled)
                throw new InvalidOperationException("Disable the Standalone OpenXR Mock Runtime before building for a real headset.");

            output = Path.GetFullPath(output);
            evidencePath = Path.GetFullPath(evidencePath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            Directory.CreateDirectory(Path.GetDirectoryName(evidencePath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            var summary = report.summary;
            var errors = report.steps.SelectMany(step => step.messages)
                .Where(message => message.type == UnityEngine.LogType.Error || message.type == UnityEngine.LogType.Exception)
                .Select(message => message.content);
            bool succeeded = summary.result == BuildResult.Succeeded && summary.totalErrors == 0;
            File.WriteAllText(evidencePath, $"{(succeeded ? "Succeeded" : "Failed")}\n{DateTime.Now:s}\nOutput: {output}\n" +
                $"Build time: {summary.totalTime}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\n" +
                $"Warnings: {summary.totalWarnings}\nWindows x64 PCVR with OpenXR Mock Runtime disabled.\n" +
                string.Join("\n", errors));
            if (!succeeded)
                throw new InvalidOperationException($"Windows build failed. See {evidencePath}.");
        }
    }
}
#endif
