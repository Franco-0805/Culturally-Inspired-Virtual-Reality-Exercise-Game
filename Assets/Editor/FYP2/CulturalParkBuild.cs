#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
namespace FYP2.Editor
{
    public static class CulturalParkBuild
    {
        public static void BuildWindows()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before building.");
            const string output="D:/Bussiness/unity/Builds/PCVR-CulturalPark/CulturalPark.exe";Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});var s=report.summary;
            File.WriteAllText("Documentation/FYP2/CulturalHub/windows-build.txt",s.result+"\n"+DateTime.Now.ToString("s")+"\nOutput: "+output+"\nBuild time: "+s.totalTime+"\nBytes: "+s.totalSize+"\nErrors: "+s.totalErrors+"\nWarnings: "+s.totalWarnings+"\nWindows x64 development build; PICO hardware acceptance still required.\n"+string.Join("\n",report.steps.SelectMany(step=>step.messages).Where(m=>m.type==UnityEngine.LogType.Error||m.type==UnityEngine.LogType.Exception).Select(m=>m.content)));
            if(s.result!=BuildResult.Succeeded||s.totalErrors>0)throw new InvalidOperationException("Windows build did not pass the zero-error check; see windows-build.txt.");
        }
    }
}
#endif
