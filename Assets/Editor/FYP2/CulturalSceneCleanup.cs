#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class CulturalSceneCleanup
    {
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var active=EditorSceneManager.GetActiveScene();if(active.isDirty)EditorSceneManager.SaveScene(active);
            string path="Assets/Scenes_dst/Wau Flying Scence.unity",backup="Documentation/FYP2/BeforeCulturalHub-20261019/"+path;
            Directory.CreateDirectory(Path.GetDirectoryName(backup));if(!File.Exists(backup))File.Copy(path,backup);
            var scene=EditorSceneManager.OpenScene(path);var lines=new System.Collections.Generic.List<string>();
            var player=Object.FindObjectOfType<XROrigin>();var primary=player?player.Camera:Camera.main;
            foreach(var c in Object.FindObjectsOfType<Camera>(true))
            {
                string hierarchy=string.Join("/",c.GetComponentsInParent<Transform>(true).Reverse().Select(t=>t.name));var origin=c.GetComponentInParent<XROrigin>();
                lines.Add("Camera "+hierarchy+" enabled="+c.enabled+" origin="+!!origin);
                if(c!=primary){c.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
            }
            foreach(var a in Object.FindObjectsOfType<AudioListener>(true)){lines.Add("Listener "+a.name+" enabled="+a.enabled);if(!primary||a.gameObject!=primary.gameObject){a.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(a);}}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Documentation/FYP2/CulturalHub/wau-camera-cleanup.txt",string.Join("\n",lines)+"\nOnly the active player camera keeps its audio listener. Gameplay scripts, controls and scoring were not changed by this cleanup.");
            EditorSceneManager.OpenScene(CulturalHubBuilder.ScenePath);
        }
    }
}
#endif
