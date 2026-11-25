using System;
using System.IO;
using System.Linq;
using System.Text;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InspectPrayerGuideModel
{
    const string ModelPath = "Assets/baju-pembesar/source/Design_the_regal_atti_0426185612_texture.fbx";
    const string Report = "Library/CulturalRoaming/prayer-guide-model.txt";

    [MenuItem("Cultural Roaming/Inspect Prayer Guide Model")]
    public static void Run()
    {
        GameObject sample = null;
        try
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model) throw new Exception("Model has not imported.");
            sample = UnityEngine.Object.Instantiate(model);
            var sb = new StringBuilder();
            sb.AppendLine("Model: " + model.name);
            sb.AppendLine("Skinned mesh renderers: " + sample.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length);
            sb.AppendLine("Mesh renderers: " + sample.GetComponentsInChildren<MeshRenderer>(true).Length);
            sb.AppendLine("Animator components: " + sample.GetComponentsInChildren<Animator>(true).Length);
            sb.AppendLine("Animation clips: " + AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Count());
            foreach (var renderer in sample.GetComponentsInChildren<Renderer>(true))
                sb.AppendLine("Renderer " + renderer.name + " | bounds " + renderer.bounds +
                    " | material " + string.Join(", ", renderer.sharedMaterials.Select(m => m ? m.name : "null")));
            var scene = EditorSceneManager.GetActiveScene();
            var mat = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PrayerMatArea>(true)).FirstOrDefault();
            if (mat)
            {
                var matRenderers = mat.GetComponentsInChildren<Renderer>(true);
                if (matRenderers.Length > 0)
                {
                    var bounds = matRenderers[0].bounds;
                    foreach (var r in matRenderers.Skip(1)) bounds.Encapsulate(r.bounds);
                    sb.AppendLine("Prayer mat bounds: " + bounds);
                }
            }
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(Report, sb.ToString());
            Debug.Log("Prayer guide model inventory written.");
        }
        catch (Exception ex) { File.WriteAllText(Report, ex.ToString()); Debug.LogException(ex); }
        finally { if (sample) UnityEngine.Object.DestroyImmediate(sample); }
    }
}
