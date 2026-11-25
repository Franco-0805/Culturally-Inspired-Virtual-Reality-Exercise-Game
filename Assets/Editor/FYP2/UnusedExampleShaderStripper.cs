#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
namespace FYP2.Editor
{
    // The imported water demo's Resources folder otherwise forces its unused,
    // pre-instanced-XR post-processing shaders into every player build.
    public sealed class UnusedExampleShaderStripper:IPreprocessBuildWithReport,IPostprocessBuildWithReport,IPreprocessShaders
    {
        const string Demo="Assets/#NVJOB Water Shaders V2/Example Scenes/PostProcessing/";
        bool unused;
        static bool strip;
        public int callbackOrder=>0;
        public void OnPreprocessBuild(BuildReport report)
        {
            unused=!EditorBuildSettings.scenes.Where(s=>s.enabled).SelectMany(s=>AssetDatabase.GetDependencies(s.path,true)).Any(p=>p.StartsWith(Demo));
            strip=unused;
            if(unused)Debug.Log("FYP2 build: no enabled game scene depends on the old water-demo post-processing; its forced Resources shader variants are excluded. Editor demo assets remain intact.");
        }
        public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> data)
        {if(strip&&AssetDatabase.GetAssetPath(shader).StartsWith(Demo+"Resources/Shaders/"))data.Clear();}
        public void OnPostprocessBuild(BuildReport report){strip=false;}
    }
}
#endif
