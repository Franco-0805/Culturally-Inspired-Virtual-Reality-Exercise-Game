using System;
using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SilatCoachReplacement
{
    const string ScenePath = "Assets/Scenes_dst/Silat scene.unity";
    const string Source = "Assets/Colour and texture/TOK JANGGUT SILAT.fbx";
    const string Motion = "Assets/Silat/Coach/WarmupHumanoid.fbx";

    [MenuItem("Tools/Silat/Verify Replacement Motion")]
    public static void VerifyMotion()
    {
        if (!EditorApplication.isPlaying) return;
        var playback = UnityEngine.Object.FindObjectOfType<SilatActivation>().coach;
        playback.PlayDemonstration();
        playback.HoldPose(0);
        var bones = playback.GetComponentsInChildren<Transform>();
        var before = bones.Select(x => x.localRotation).ToArray();
        playback.HoldPose(2);
        var count = bones.Where((x, i) => Quaternion.Angle(before[i], x.localRotation) > .1f).Count();
        var result = $"{(count > 0 ? "PASS" : "FAIL")}: {playback.name}, {count} bones changed between animation samples.";
        File.WriteAllText("Library/SilatReplacementMotionVerification.txt", result);
        Debug.Log(result);
    }

    [MenuItem("Tools/Silat/Replace Old Coach With SilatCoach")]
    public static void Replace()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != ScenePath) return;
        var old = GameObject.Find("TOK JANGGUT SILAT");
        var replacement = GameObject.Find("SilatCoach");
        var station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        if (!old || !replacement || !station) throw new InvalidOperationException("Expected old coach, SilatCoach and activation station in the open Silat scene.");
        var animator = replacement.GetComponent<Animator>();
        if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
            throw new InvalidOperationException("Replacement coach needs a valid Humanoid Avatar.");
        string backup = "Library/SilatBeforeCoachReplacement-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), backup, true);
        if (!File.Exists(Motion) && !AssetDatabase.CopyAsset(Source, Motion)) throw new IOException("Could not create an isolated warm-up animation source.");
        var importer = (ModelImporter)AssetImporter.GetAtPath(Motion);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.importCameras = importer.importLights = false;
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Motion).OfType<Avatar>().FirstOrDefault();
        var clip = AssetDatabase.LoadAllAssetsAtPath(Motion).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (!avatar || !avatar.isValid || !avatar.isHuman || !clip || !clip.isHumanMotion)
            throw new InvalidOperationException("Warm-up Humanoid conversion failed. Original coach remains active.");
        Undo.RecordObject(replacement.transform, "Move replacement coach into training position");
        float floorY = BoundsOf(old).min.y;
        replacement.transform.position = old.transform.position;
        var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var leftToe = animator.GetBoneTransform(HumanBodyBones.LeftToes);
        var rightToe = animator.GetBoneTransform(HumanBodyBones.RightToes);
        if (leftFoot && rightFoot && leftToe && rightToe)
        {
            var forward = Vector3.ProjectOnPlane(leftToe.position - leftFoot.position + rightToe.position - rightFoot.position, Vector3.up);
            var toward = Vector3.ProjectOnPlane(station.head.position - replacement.transform.position, Vector3.up);
            if (forward.sqrMagnitude > .0001f && toward.sqrMagnitude > .0001f)
                replacement.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward, toward, Vector3.up), Vector3.up) * replacement.transform.rotation;
        }
        replacement.transform.position += Vector3.up * (floorY - BoundsOf(replacement).min.y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(replacement.transform);
        Undo.RecordObject(animator, "Configure replacement coach animation");
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        var playback = replacement.GetComponent<SilatCoachPlayback>();
        if (!playback) playback = Undo.AddComponent<SilatCoachPlayback>(replacement);
        Undo.RecordObject(playback, "Assign retargetable warm-up");
        playback.demonstration = clip;
        Undo.RecordObject(station, "Connect replacement coach");
        var oldPlayback = old.GetComponent<SilatCoachPlayback>();
        for (int i = station.onActivated.GetPersistentEventCount()-1; i >= 0; i--)
            if (station.onActivated.GetPersistentTarget(i) == oldPlayback)
                UnityEventTools.RemovePersistentListener(station.onActivated, i);
        station.coach = playback;
        Undo.RecordObject(old, "Retire old coach");
        old.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(old);
        EditorUtility.SetDirty(station); EditorUtility.SetDirty(playback);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = replacement;
        Debug.Log($"Coach replaced. New coach={replacement.name}, Humanoid clip={clip.name}, duration={clip.length}, foot height={BoundsOf(replacement).min.y}. Backup={backup}");
    }
    static Bounds BoundsOf(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        if (renderers.Length == 0) throw new InvalidOperationException("Coach has no visible renderers.");
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
