#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SilatCoachPreviewValidation
{
    const string Root = "Assets/SilatCoach";
    static double nextCheck;
    static SilatCoachPreviewValidation()
    {
        if (!File.Exists(Root + "/UnityPreviewCheck.json")) EditorApplication.update += Tick;
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 2;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Root + "/Generated/SilatCoach.prefab")) return;
        EditorApplication.update -= Tick;
        Render();
    }
    public static void Render()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        PlayableGraph graph = default;
        RenderTexture rt = null;
        Texture2D image = null;
        var previous = RenderTexture.active;
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Generated/SilatCoach.prefab");
            var character = UnityEngine.Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(character, preview);
            var animator = character.GetComponent<Animator>();
            animator.applyRootMotion = false;
            var clip = AssetDatabase.LoadAllAssetsAtPath(Root + "/SilatCoach_Realistic.fbx").OfType<AnimationClip>().First(c => c.name == "Silat_Ready_Idle");
            graph = PlayableGraph.Create("Silat coach asset validation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Pose", animator);
            output.SetSourcePlayable(AnimationClipPlayable.Create(graph, clip));
            graph.Play(); graph.Evaluate(.1f);
            var skin = character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bounds = skin[0].bounds;
            foreach (var r in skin) bounds.Encapsulate(r.bounds);
            var eye = skin.First(r => r.name.StartsWith("Coach_Eyes"));
            float facing = Mathf.Sign(eye.bounds.center.z - bounds.center.z);
            if (facing == 0) facing = 1;
            var camObject = new GameObject("Validation camera");
            SceneManager.MoveGameObjectToScene(camObject, preview);
            var camera = camObject.AddComponent<Camera>();
            camera.scene = preview;
            camera.transform.position = new Vector3(2.2f, 1.55f, 4.0f * facing);
            camera.transform.LookAt(new Vector3(0, .94f, 0));
            camera.fieldOfView = 29;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.16f, .18f, .20f);
            camera.nearClipPlane = .01f; camera.farClipPlane = 30;
            AddLight(new Vector3(-3, 4, 3 * facing), 1.1f, new Color(1, .92f, .83f));
            AddLight(new Vector3(3, 2, 1 * facing), .65f, new Color(.78f, .86f, 1));
            AddLight(new Vector3(0, 3, -3 * facing), .8f, Color.white);
            rt = new RenderTexture(1000, 1200, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt; camera.Render();
            RenderTexture.active = rt;
            image = new Texture2D(1000, 1200, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1000, 1200), 0, 0); image.Apply();
            File.WriteAllBytes(Root + "/Unity_Imported_Preview.png", image.EncodeToPNG());
            File.WriteAllText(Root + "/UnityPreviewCheck.json", JsonUtility.ToJson(new Check
            {
                success = true, humanoid = animator.isHuman, height = bounds.size.y,
                triangles = skin.Sum(r => r.sharedMesh.triangles.Length / 3),
                unsupportedMaterials = skin.SelectMany(r => r.sharedMaterials).Count(m => m == null || m.shader == null || !m.shader.isSupported),
                missingBaseColorMaps = skin.Where(r => !r.name.Contains("Beard") && !r.name.Contains("Eyebrows")).SelectMany(r => r.sharedMaterials).Count(m => m.mainTexture == null),
                poseEvaluated = true, clipSeconds = clip.length
            }, true));
            AssetDatabase.Refresh();
            Debug.Log("SILAT_COACH_PREVIEW_VALIDATED");
        }
        catch (Exception e)
        {
            File.WriteAllText(Root + "/UnityPreviewCheck.json", JsonUtility.ToJson(new Check { success = false, error = e.ToString() }, true));
            Debug.LogException(e);
        }
        finally
        {
            RenderTexture.active = previous;
            if (graph.IsValid()) graph.Destroy();
            if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        void AddLight(Vector3 position, float intensity, Color color)
        {
            var go = new GameObject("Validation light");
            SceneManager.MoveGameObjectToScene(go, preview);
            var light = go.AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = intensity; light.color = color;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1, 0) - position);
        }
    }
    [Serializable] class Check
    {
        public bool success, humanoid, poseEvaluated;
        public float height, clipSeconds;
        public int triangles, unsupportedMaterials, missingBaseColorMaps;
        public string error;
    }
}
#endif
