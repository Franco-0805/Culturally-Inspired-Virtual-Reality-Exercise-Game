using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class SilatNaturalStanceBuilder
{
    const string ScenePath = "Assets/Scenes_dst/Silat scene.unity";
    const string IdlePath = "Assets/Silat/Training/SilatNaturalIdle.anim";
    const string WarmupPath = "Assets/Silat/Training/SilatWarmupTransition.anim";
    const string SourceWarmupPath = "Assets/Silat/Coach/WarmupHumanoid.fbx";
    const float TransitionSeconds = 1.2f;
    const int Fps = 20;

    [MenuItem("Tools/Silat/Generate Natural Coach Stance")]
    public static void GenerateAndInstall()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before generating the coach stance.");
        if (EditorSceneManager.GetActiveScene().path != ScenePath) throw new InvalidOperationException("Open the Silat scene first.");
        var station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        var playback = station ? station.coach : null;
        var source = AssetDatabase.LoadAllAssetsAtPath(SourceWarmupPath).OfType<AnimationClip>().FirstOrDefault(c => c.isHumanMotion);
        if (!source && playback && playback.demonstration && playback.demonstration.isHumanMotion) source = playback.demonstration;
        if (!playback || !source) throw new InvalidOperationException("The Silat coach and original warm-up clip must be assigned.");

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Library/SilatBeforeNaturalStance-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity", true);
        Directory.CreateDirectory(Path.GetDirectoryName(IdlePath));
        var idle = Build(source, playback.GetComponent<Animator>(), out var warmup);
        idle.name = "SilatNaturalIdle";
        warmup.name = "SilatWarmupTransition";
        idle = SaveAsset(idle, IdlePath);
        warmup = SaveAsset(warmup, WarmupPath);
        playback.idlePose = idle;
        playback.demonstration = warmup;
        ApplyNaturalPoseToScene(playback, idle);
        EditorUtility.SetDirty(playback);
        PrefabUtility.RecordPrefabInstancePropertyModifications(playback);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Selection.activeObject = idle;
        Debug.Log($"Silat natural stance installed. Idle={idle.length:0.0}s; warm-up eases from relaxed arms-down stance over {TransitionSeconds:0.0}s; warm-up source continues afterward at its original speed.");
    }

    static AnimationClip SaveAsset(AnimationClip generated, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(generated, existing);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(generated, path);
        return generated;
    }

    static void ApplyNaturalPoseToScene(SilatCoachPlayback playback, AnimationClip idle)
    {
        var animator = playback.GetComponent<Animator>();
        var avatar = animator.avatar;
        var controller = animator.runtimeAnimatorController;
        var transforms = playback.GetComponentsInChildren<Transform>(true);
        Undo.RecordObjects(transforms, "Set natural Silat coach pose");
        animator.avatar = null;
        animator.runtimeAnimatorController = null;
        idle.SampleAnimation(playback.gameObject, 0);
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        foreach (var transform in transforms) PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
    }

    static AnimationClip Build(AnimationClip source, Animator original, out AnimationClip warmup)
    {
        if (!original || !original.avatar || !original.avatar.isHuman || !source.isHumanMotion)
            throw new InvalidOperationException("The coach Avatar and source warm-up must both be Humanoid.");

        var clone = UnityEngine.Object.Instantiate(original.gameObject);
        clone.name = "Silat Natural Stance Authoring Rig";
        clone.hideFlags = HideFlags.HideAndDontSave;
        clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        clone.transform.localScale = Vector3.one;
        foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
        var animator = clone.GetComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.Rebind();
        var graph = default(PlayableGraph);
        try
        {
            var bones = clone.GetComponentsInChildren<Transform>().Where(t => t != clone.transform).ToArray();
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hips || !head || !leftFoot || !rightFoot || !leftHand || !rightHand)
                throw new InvalidOperationException("The coach Avatar is missing a required Humanoid bone.");

            var restPositions = bones.Select(t => t.localPosition).ToArray();
            var restRotations = bones.Select(t => t.localRotation).ToArray();
            float floor = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
            Vector3 armPoleLeft = animator.transform.TransformPoint(new Vector3(-.32f, floor + 1.08f, .06f));
            Vector3 armPoleRight = animator.transform.TransformPoint(new Vector3(.32f, floor + 1.08f, .06f));
            Vector3 handLeftTarget = animator.transform.TransformPoint(new Vector3(-.22f, floor + .72f, -.015f));
            Vector3 handRightTarget = animator.transform.TransformPoint(new Vector3(.22f, floor + .72f, -.015f));
            Solve(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, handLeftTarget, armPoleLeft);
            Solve(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, handRightTarget, armPoleRight);
            OrientRelaxedHand(animator, HumanBodyBones.LeftHand, true);
            OrientRelaxedHand(animator, HumanBodyBones.RightHand, false);
            Vector3[] idlePositions = bones.Select(t => t.localPosition).ToArray();
            Quaternion[] idleRotations = bones.Select(t => t.localRotation).ToArray();

            graph = PlayableGraph.Create("Bake Retargeted Silat Warm-up");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, source);
            playable.SetSpeed(0);
            var output = AnimationPlayableOutput.Create(graph, "Retargeted Warm-up", animator);
            output.SetSourcePlayable(playable);
            graph.Play();

            playable.SetTime(0);
            graph.Evaluate(0);
            Vector3[] firstWarmupPositions = bones.Select(t => t.localPosition).ToArray();
            Quaternion[] firstWarmupRotations = bones.Select(t => t.localRotation).ToArray();

            var idleFrames = new List<Frame> { new Frame(0, idlePositions, idleRotations), new Frame(1, idlePositions, idleRotations) };
            var warmFrames = new List<Frame>();
            int lastFrame = Mathf.CeilToInt((source.length + TransitionSeconds) * Fps);
            for (int frame = 0; frame <= lastFrame; frame++)
            {
                float time = frame / (float)Fps;
                if (time <= TransitionSeconds + .0001f)
                {
                    float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / TransitionSeconds));
                    var positions = new Vector3[bones.Length];
                    var rotations = new Quaternion[bones.Length];
                    for (int i = 0; i < bones.Length; i++)
                    {
                        positions[i] = Vector3.Lerp(idlePositions[i], firstWarmupPositions[i], blend);
                        rotations[i] = Quaternion.Slerp(idleRotations[i], firstWarmupRotations[i], blend);
                    }
                    warmFrames.Add(new Frame(time, positions, rotations));
                    continue;
                }
                float sourceTime = Mathf.Min(source.length - .001f, time - TransitionSeconds);
                playable.SetTime(Mathf.Max(0, sourceTime));
                graph.Evaluate(0);
                warmFrames.Add(new Frame(time, bones.Select(t => t.localPosition).ToArray(), bones.Select(t => t.localRotation).ToArray()));
            }
            var idleClip = CreateClip("SilatNaturalIdle", bones, idleFrames, true);
            warmup = CreateClip("SilatWarmupTransition", bones, warmFrames, false);
            return idleClip;
        }
        finally
        {
            if (graph.IsValid()) graph.Destroy();
            UnityEngine.Object.DestroyImmediate(clone);
        }
    }

    sealed class Frame
    {
        public readonly float time;
        public readonly Vector3[] positions;
        public readonly Quaternion[] rotations;
        public Frame(float t, Vector3[] p, Quaternion[] r) { time = t; positions = p; rotations = r; }
    }

    static AnimationClip CreateClip(string name, Transform[] bones, List<Frame> frames, bool loop)
    {
        var bindings = new List<EditorCurveBinding>();
        var curves = new List<AnimationCurve>();
        for (int i = 0; i < bones.Length; i++)
        {
            string path = AnimationUtility.CalculateTransformPath(bones[i], bones[0].root);
            AddCurve(bindings, curves, path, "m_LocalPosition.x", frames.Select(f => new Keyframe(f.time, f.positions[i].x)).ToList());
            AddCurve(bindings, curves, path, "m_LocalPosition.y", frames.Select(f => new Keyframe(f.time, f.positions[i].y)).ToList());
            AddCurve(bindings, curves, path, "m_LocalPosition.z", frames.Select(f => new Keyframe(f.time, f.positions[i].z)).ToList());
            AddCurve(bindings, curves, path, "m_LocalRotation.x", frames.Select(f => new Keyframe(f.time, f.rotations[i].x)).ToList());
            AddCurve(bindings, curves, path, "m_LocalRotation.y", frames.Select(f => new Keyframe(f.time, f.rotations[i].y)).ToList());
            AddCurve(bindings, curves, path, "m_LocalRotation.z", frames.Select(f => new Keyframe(f.time, f.rotations[i].z)).ToList());
            AddCurve(bindings, curves, path, "m_LocalRotation.w", frames.Select(f => new Keyframe(f.time, f.rotations[i].w)).ToList());
        }
        var clip = new AnimationClip { name = name, frameRate = Fps, legacy = false, wrapMode = loop ? WrapMode.Loop : WrapMode.Once };
        AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
        clip.EnsureQuaternionContinuity();
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    static void AddCurve(List<EditorCurveBinding> bindings, List<AnimationCurve> curves, string path, string property, List<Keyframe> keys)
    {
        var curve = new AnimationCurve(Reduce(keys).ToArray());
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        bindings.Add(EditorCurveBinding.FloatCurve(path, typeof(Transform), property));
        curves.Add(curve);
    }

    static List<Keyframe> Reduce(List<Keyframe> keys)
    {
        if (keys.Count <= 2) return keys;
        var keep = new SortedSet<int> { 0, keys.Count - 1 };
        ReduceSegment(keys, 0, keys.Count - 1, keep);
        return keep.Select(i => keys[i]).ToList();
    }

    static void ReduceSegment(List<Keyframe> keys, int first, int last, SortedSet<int> keep)
    {
        float maxError = .0005f;
        int split = -1;
        for (int i = first + 1; i < last; i++)
        {
            float u = Mathf.InverseLerp(keys[first].time, keys[last].time, keys[i].time);
            float expected = Mathf.Lerp(keys[first].value, keys[last].value, u);
            float error = Mathf.Abs(keys[i].value - expected);
            if (error > maxError) { maxError = error; split = i; }
        }
        if (split < 0) return;
        keep.Add(split);
        ReduceSegment(keys, first, split, keep);
        ReduceSegment(keys, split, last, keep);
    }

    static void OrientRelaxedHand(Animator animator, HumanBodyBones bone, bool left)
    {
        Transform hand = animator.GetBoneTransform(bone);
        Transform middle = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        Transform index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
        Transform little = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        if (!hand || !middle || !index || !little) return;
        Vector3 fingers = (middle.position - hand.position).normalized;
        Vector3 normal = Vector3.Cross(fingers, index.position - little.position).normalized * (left ? 1 : -1);
        Vector3 inward = animator.transform.right * (left ? 1 : -1);
        hand.rotation = Quaternion.LookRotation((inward + Vector3.down * .25f).normalized, Vector3.up) *
            Quaternion.Inverse(Quaternion.LookRotation(normal, fingers)) * hand.rotation;
    }

    static void Solve(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, Vector3 target, Vector3 pole)
    {
        var a = animator.GetBoneTransform(upper);
        var b = animator.GetBoneTransform(lower);
        var c = animator.GetBoneTransform(end);
        float lengthA = Vector3.Distance(a.position, b.position), lengthB = Vector3.Distance(b.position, c.position);
        Vector3 direction = target - a.position;
        float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(lengthA - lengthB) + .001f, lengthA + lengthB - .001f);
        direction.Normalize();
        Vector3 bend = Vector3.ProjectOnPlane(pole - a.position, direction).normalized;
        if (bend.sqrMagnitude < .001f) bend = Vector3.ProjectOnPlane(Vector3.forward, direction).normalized;
        float along = (lengthA * lengthA - lengthB * lengthB + distance * distance) / (2 * distance);
        float height = Mathf.Sqrt(Mathf.Max(0, lengthA * lengthA - along * along));
        Vector3 joint = a.position + direction * along + bend * height;
        a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, target - b.position) * b.rotation;
    }
}
