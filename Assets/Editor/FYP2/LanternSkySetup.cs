#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FYP2.Editor
{
    public static class LanternSkySetup
    {
        const string Root = "Assets/FYP2/LanternGarden/Art";
        public static void Configure()
        {
            var shader = Shader.Find("FYP2/LanternNightSky");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("The moon sky shader is unavailable.");
            string path = Root + "/Materials/Festival moonlit sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!sky) { sky = new Material(shader); AssetDatabase.CreateAsset(sky,path); }
            sky.shader = shader;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Sky/lroc_color_2k.jpg");
            if (!texture) throw new InvalidOperationException("Import the NASA lunar texture first.");
            sky.SetTexture("_MoonTex",texture);
            Vector3 direction = Quaternion.Euler(-32,22,0)*Vector3.forward;
            sky.SetVector("_MoonDirection",direction); sky.SetFloat("_MoonRadius",5.5f);
            EditorUtility.SetDirty(sky); RenderSettings.skybox = sky;
        }
        [MenuItem("Tools/FYP2/Apply Moon And Sparse Stars")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != "Assets/Scenes_dst/LanternRiddles.unity")
                throw new InvalidOperationException("Keep LanternRiddles open outside Play.");
            Configure(); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            File.WriteAllText("Documentation/FYP2/LanternGarden/moon-sky.txt","Large lunar disk: 11 degree diameter, elevation 32 degrees, azimuth 22 degrees.\nNASA SVS CGI Moon Kit lunar albedo, with sparse fixed stars.\nExisting courtyard lighting and fog retained. Stereo sky has no translation parallax.\n");
        }
    }
}
#endif
