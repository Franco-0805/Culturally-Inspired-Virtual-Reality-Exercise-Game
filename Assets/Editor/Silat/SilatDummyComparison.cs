using System;
using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SilatDummyComparison
{
    const string ScenePath = "Assets/Scenes_dst/Silat scene.unity";
    const string PrefabPath = "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M White.prefab";
    const string ModelPath = "Assets/Kevin Iglesias/Human Character Dummy/Models/HumanCharacterDummy_M.fbx";
    const string ClipPath = "Assets/Silat/Training/SilatFoundations_DummyComparison.anim";

    [MenuItem("Tools/Silat/Try Human Character Dummy Coach")]
    public static void TryDummy()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open the Silat scene in Edit mode before trying the Dummy coach.");
        if (UnityEngine.Object.FindObjectOfType<SilatDummyComparisonState>())
            throw new InvalidOperationException("The Dummy comparison is already active. Restore the original coach first.");

        var station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.coach || !station.training || !station.training.routine)
            throw new InvalidOperationException("The Silat station, coach and training routine must be set up first.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab) throw new FileNotFoundException("Imported Human Character Dummy male prefab was not found.", PrefabPath);

        string backup = "Library/SilatBeforeDummyCoachTrial-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), backup, true);
        var dummy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, EditorSceneManager.GetActiveScene());
        dummy.name = "SilatCoach_DummyTrial";
        try
        {
            var animator = dummy.GetComponent<Animator>();
            if (!animator) animator = Undo.AddComponent<Animator>(dummy);
            var avatar = animator.avatar;
            if (!avatar) avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isHuman || !avatar.isValid)
                throw new InvalidOperationException("The Dummy's Humanoid Avatar is invalid. Original coach remains unchanged.");
            animator.avatar = avatar;
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            RequireBone(animator, HumanBodyBones.Hips);
            RequireBone(animator, HumanBodyBones.Head);
            RequireBone(animator, HumanBodyBones.LeftHand);
            RequireBone(animator, HumanBodyBones.RightHand);
            RequireBone(animator, HumanBodyBones.LeftFoot);
            RequireBone(animator, HumanBodyBones.RightFoot);

            var original = station.coach;
            var originalRoot = original.gameObject;
            dummy.transform.SetPositionAndRotation(originalRoot.transform.position, originalRoot.transform.rotation);
            Bounds oldBounds = BoundsOf(originalRoot), newBounds = BoundsOf(dummy);
            if (newBounds.size.y <= .01f) throw new InvalidOperationException("Dummy renderer bounds are too small to scale safely.");
            dummy.transform.localScale *= oldBounds.size.y / newBounds.size.y;
            newBounds = BoundsOf(dummy);
            dummy.transform.position += Vector3.up * (oldBounds.min.y - newBounds.min.y);

            float floorY = GetFloorY();
            var clip = SilatFoundationAnimationBuilder.Generate(animator, floorY, ClipPath);
            var trialRoutine = UnityEngine.Object.Instantiate(station.training.routine);
            trialRoutine.name = "Silat Foundations - Dummy Trial";
            trialRoutine.animation = clip;
            string routinePath = AssetDatabase.GenerateUniqueAssetPath("Assets/Silat/Training/SilatFoundations_DummyComparison.asset");
            AssetDatabase.CreateAsset(trialRoutine, routinePath);

            var playback = dummy.GetComponent<SilatCoachPlayback>() ?? Undo.AddComponent<SilatCoachPlayback>(dummy);
            playback.demonstration = original.demonstration;
            var state = Undo.AddComponent<SilatDummyComparisonState>(station.gameObject);
            state.originalCoach = original;
            state.originalRoutine = station.training.routine;
            state.trialCoach = playback;

            Undo.RecordObject(station, "Use Dummy coach for comparison");
            Undo.RecordObject(station.training, "Use Dummy comparison routine");
            station.coach = playback;
            station.training.station = station;
            station.training.routine = trialRoutine;
            originalRoot.SetActive(false);
            Undo.RegisterCreatedObjectUndo(dummy, "Add Dummy coach trial");
            EditorUtility.SetDirty(station);
            EditorUtility.SetDirty(station.training);
            EditorUtility.SetDirty(state);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = dummy;
            Debug.Log($"Dummy coach trial installed: Humanoid Avatar valid; key bones found; height matched to {oldBounds.size.y:0.00}m. Original coach retained inactive. Backup: {backup}");
        }
        catch
        {
            if (dummy) UnityEngine.Object.DestroyImmediate(dummy);
            throw;
        }
    }

    [MenuItem("Tools/Silat/Restore Original Coach After Dummy Trial")]
    public static void RestoreOriginal()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open the Silat scene in Edit mode to restore the original coach.");
        var state = UnityEngine.Object.FindObjectOfType<SilatDummyComparisonState>();
        if (!state) throw new InvalidOperationException("No Dummy comparison is active.");
        var station = state.GetComponent<SilatActivation>();
        var dummy = state.trialCoach ? state.trialCoach.gameObject : null;
        Undo.RecordObject(station, "Restore original Silat coach");
        Undo.RecordObject(station.training, "Restore original Silat routine");
        station.coach = state.originalCoach;
        station.training.routine = state.originalRoutine;
        if (state.originalCoach) state.originalCoach.gameObject.SetActive(true);
        if (dummy) Undo.DestroyObjectImmediate(dummy);
        Undo.DestroyObjectImmediate(state);
        EditorUtility.SetDirty(station);
        EditorUtility.SetDirty(station.training);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Original Silat coach and training routine restored. Dummy trial assets are retained for review.");
    }

    static void RequireBone(Animator animator, HumanBodyBones bone)
    {
        if (!animator.GetBoneTransform(bone)) throw new InvalidOperationException($"Dummy Avatar is missing {bone}; original coach remains unchanged.");
    }
    static float GetFloorY()
    {
        var floor = GameObject.Find("floor");
        if (!floor) return 0;
        var colliders = floor.GetComponentsInChildren<Collider>();
        if (colliders.Length > 0) return colliders.Max(c => c.bounds.max.y);
        var renderers = floor.GetComponentsInChildren<Renderer>();
        return renderers.Length > 0 ? renderers.Max(r => r.bounds.max.y) : 0;
    }
    static Bounds BoundsOf(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length == 0) throw new InvalidOperationException(root.name + " has no enabled renderers.");
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
}
