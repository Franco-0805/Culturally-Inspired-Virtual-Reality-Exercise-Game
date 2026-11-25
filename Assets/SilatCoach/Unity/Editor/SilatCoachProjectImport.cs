#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class SilatCoachProjectImport
{
    const string Root = "Assets/SilatCoach";
    const string Model = Root + "/SilatCoach_Realistic.fbx";
    const string Report = Root + "/UnityImportStatus.json";
    static double nextCheck;
    static SilatCoachProjectImport()
    {
        if (!File.Exists(Report)) EditorApplication.update += Tick;
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 2;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Model) == null) return;
        EditorApplication.update -= Tick;
        Import();
    }
    [MenuItem("Tools/Silat Coach/Import supplied coach into this project")]
    public static void Import()
    {
        try
        {
            SilatCoachSetup.CreateAtPath(Model);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
            var prefab = Selection.activeObject as GameObject;
            if (prefab == null || !AssetDatabase.GetAssetPath(prefab).EndsWith(".prefab")) throw new Exception("No generated coach prefab found.");
            var data = new ImportReport
            {
                success = true,
                prefab = AssetDatabase.GetAssetPath(prefab),
                avatarValid = avatar != null && avatar.isValid,
                avatarHuman = avatar != null && avatar.isHuman,
                pipeline = GraphicsSettings.currentRenderPipeline == null ? "Built-in" : GraphicsSettings.currentRenderPipeline.GetType().Name,
                meshCount = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length,
                triangleCount = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(r => r.sharedMesh.triangles.Length / 3),
                materials = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name + ": " + m.shader.name).Distinct().ToArray(),
                animationClips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).Select(c => c.name + " / " + c.length + "s").ToArray()
            };
            File.WriteAllText(Report, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(Report);
            Debug.Log("SILAT_COACH_IMPORT_SUCCESS " + data.prefab);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Report, JsonUtility.ToJson(new ImportReport { success = false, error = ex.ToString() }, true));
            Debug.LogException(ex);
        }
    }
    [Serializable] class ImportReport
    {
        public bool success, avatarValid, avatarHuman;
        public string prefab, pipeline, error;
        public int meshCount, triangleCount;
        public string[] materials, animationClips;
    }
}
#endif
