using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Android;
using UnityEngine;

public static class Quest3STestBuild
{
    public static void Run()
    {
        var output = Environment.GetEnvironmentVariable("CULTURAL_PARK_QUEST_APK");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        var summary = report.summary;
        Debug.Log($"Quest 3S build: {summary.result}, {summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalSize} bytes");
        if (summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Quest 3S build failed. See the Unity build log.");
    }
}

// The Maven dependency already supplies Gson 2.10.1.
internal sealed class QuestAndroidDependencies : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 10000;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        var buildFile = Path.Combine(unityLibraryPath, "build.gradle");
        var source = File.ReadAllText(buildFile);
        if (source.Contains("exclude: ['gson-2.10.1.jar']")) return;
        var updated = source.Replace("include: ['*.jar']", "include: ['*.jar'], exclude: ['gson-2.10.1.jar']");
        if (source != updated)
            File.WriteAllText(buildFile, updated);
    }
}
