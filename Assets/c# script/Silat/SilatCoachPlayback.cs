using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Silat
{
    [RequireComponent(typeof(Animator))]
    public sealed class SilatCoachPlayback : MonoBehaviour
    {
        public AnimationClip demonstration;
        public AnimationClip idlePose;
        PlayableGraph graph;
        AnimationClipPlayable clip;
        RuntimeAnimatorController idleController;
        Avatar originalAvatar;
        bool avatarChanged;
        AnimationClip activeClip;
        SilatTrainingRoutine timedRoutine;
        float elapsed, speed = 1;
        bool loopClip;
        Transform[] blendBones;
        Vector3[] blendPositions;
        Quaternion[] blendRotations;
        float blendElapsed, blendDuration;
        bool blending, capturedForNextClip;
        const float MinimumBlendSeconds = .30f;
        const float MaximumBlendSeconds = .90f;
        Transform leftWrist, rightWrist;
        Pose leftWristStart, rightWristStart;
        Transform nodHead;
        float nodElapsed;
        const float NodDuration = .65f;

        void CaptureTransition()
        {
            if (blendBones == null)
            {
                blendBones = GetComponentsInChildren<Transform>();
                blendPositions = new Vector3[blendBones.Length];
                blendRotations = new Quaternion[blendBones.Length];
                var animator = GetComponent<Animator>();
                if (animator.isHuman)
                {
                    leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
                }
            }
            for (int i = 0; i < blendBones.Length; i++)
            {
                var bone = blendBones[i];
                if (!bone || bone == transform) continue;
                blendPositions[i] = bone.localPosition;
                blendRotations[i] = bone.localRotation;
            }
            if (leftWrist) leftWristStart = new Pose(leftWrist.position, leftWrist.rotation);
            if (rightWrist) rightWristStart = new Pose(rightWrist.position, rightWrist.rotation);
        }

        static float WristBlendSeconds(Transform wrist, Pose from)
        {
            if (!wrist) return MinimumBlendSeconds;
            // The quintic blend moves fastest at its midpoint, at 1.875 times the average speed.
            float distance = Vector3.Distance(from.position, wrist.position);
            float turn = Quaternion.Angle(from.rotation, wrist.rotation);
            return 1.875f * Mathf.Max(distance / 1.8f, turn / 330f);
        }

        void ApplyTransitionPose(float weight)
        {
            for (int i = 0; i < blendBones.Length; i++)
            {
                var bone = blendBones[i];
                if (!bone || bone == transform) continue;
                bone.SetLocalPositionAndRotation(
                    Vector3.Lerp(blendPositions[i], bone.localPosition, weight),
                    Quaternion.Slerp(blendRotations[i], bone.localRotation, weight));
            }
        }

        void BlendTransition(float deltaTime)
        {
            if (!blending) return;
            blendElapsed += deltaTime;
            float time = Mathf.Clamp01(blendElapsed / blendDuration);
            // Ease acceleration as well as speed at both ends of the blend.
            float weight = time * time * time * (time * (6f * time - 15f) + 10f);
            ApplyTransitionPose(weight);
            blending = time < 1f;
        }
        public bool Paused { get; set; }
        public bool HasFinished { get; private set; }
        public bool IsHoldingPose { get; private set; }
        public AnimationClip CurrentClip => activeClip ? activeClip : demonstration;
        public float Progress => CurrentClip ? Mathf.Clamp01(elapsed / CurrentClip.length) : 0;
        public float Duration => CurrentClip ? CurrentClip.length / speed : 0;
        public float ClipTime => elapsed;

        void Start()
        {
            if (idlePose) PlayClipInternal(idlePose, 1, true);
        }

        public void PlayDemonstration() { PlayWarmup(1); }
        public void PlayWarmup(float playbackSpeed)
        {
            PlayClip(demonstration, playbackSpeed);
        }
        public void PlayClip(AnimationClip animation, float playbackSpeed)
        {
            PlayClipInternal(animation, playbackSpeed, false);
        }
        public void PlayRoutine(SilatTrainingRoutine routine)
        {
            PlayClipInternal(routine.animation, routine.playbackSpeed, false, routine);
        }

        void PlayClipInternal(AnimationClip animation, float playbackSpeed, bool loop, SilatTrainingRoutine timing = null)
        {
            if (!capturedForNextClip) CaptureTransition();
            capturedForNextClip = false;
            StopPlayback();
            if (!animation || animation.length <= 0) return;
            activeClip = animation;
            timedRoutine = timing;
            loopClip = loop;
            speed = Mathf.Clamp(playbackSpeed, .1f, 1);
            blendElapsed = 0f;
            blending = true;
            elapsed = 0;
            HasFinished = false;
            IsHoldingPose = false;
            Paused = false;
            var animator = GetComponent<Animator>();
            idleController = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = null;
            if (!animation.isHumanMotion && animator.avatar)
            {
                originalAvatar = animator.avatar;
                avatarChanged = true;
                animator.avatar = null;
            }
            animator.applyRootMotion = false;
            graph = PlayableGraph.Create("Silat Coach Playback");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            clip = AnimationClipPlayable.Create(graph, activeClip);
            clip.SetSpeed(0);
            var output = AnimationPlayableOutput.Create(graph, "Coach", animator);
            output.SetSourcePlayable(clip);
            graph.Play();
            graph.Evaluate(0);
            float wristBlend = Mathf.Max(WristBlendSeconds(leftWrist, leftWristStart),
                WristBlendSeconds(rightWrist, rightWristStart));
            blendDuration = Mathf.Clamp(wristBlend, MinimumBlendSeconds, MaximumBlendSeconds);
            if (!loop) blendDuration = Mathf.Min(blendDuration, animation.length / speed * .5f);
            BlendTransition(0);
        }
        void Update()
        {
            if (!graph.IsValid() || Paused || HasFinished || IsHoldingPose) return;
            float nextTime = elapsed + Time.deltaTime * speed;
            elapsed = loopClip ? Mathf.Repeat(nextTime, activeClip.length) : Mathf.Min(nextTime, activeClip.length);
            // Sample only this clip once, even when its import settings enable looping.
            float sourceTime = timedRoutine ? timedRoutine.SourceTime(elapsed) : elapsed;
            clip.SetTime(Mathf.Min(sourceTime, Mathf.Max(0, activeClip.length - .001f)));
            graph.Evaluate(0);
            BlendTransition(Time.deltaTime);
            UpdateCalibrationNod(Time.deltaTime);
            if (elapsed < activeClip.length) return;
            HasFinished = true;
            IsHoldingPose = true;
        }
        public void HoldPose(float seconds)
        {
            if (!graph.IsValid()) PlayDemonstration();
            if (!graph.IsValid()) return;
            elapsed = Mathf.Clamp(seconds, 0, activeClip.length);
            clip.SetTime(timedRoutine ? timedRoutine.SourceTime(elapsed) : elapsed);
            graph.Evaluate(0);
            blending = false;
            IsHoldingPose = true;
        }
        public void StopDemonstration()
        {
            if (idlePose && isActiveAndEnabled) PlayClipInternal(idlePose, 1, true);
            else StopPlayback();
        }

        public void PlayCalibrationIdle(Transform head)
        {
            StopDemonstration();
            if (!loopClip) return;
            nodHead = head;
            nodElapsed = -blendDuration;
        }

        void UpdateCalibrationNod(float deltaTime)
        {
            if (!nodHead) return;
            nodElapsed += deltaTime;
            if (nodElapsed >= NodDuration)
            {
                nodHead = null;
                return;
            }
            float nod = Mathf.Sin(Mathf.PI * Mathf.Clamp01(nodElapsed / NodDuration));
            nodHead.Rotate(transform.right, 7f * nod * nod, Space.World);
        }

        public void StopForTransition()
        {
            // Stop a generic warm-up/idle clip and restore the Humanoid Avatar before
            // the training session queries its bone transforms. Keep the pose that was on screen.
            CaptureTransition();
            StopPlayback();
            ApplyTransitionPose(0f);
            capturedForNextClip = true;
        }
        void StopPlayback()
        {
            if (graph.IsValid()) graph.Destroy();
            activeClip = null;
            timedRoutine = null;
            loopClip = false;
            blending = false;
            nodHead = null;
            if (avatarChanged)
            {
                GetComponent<Animator>().avatar = originalAvatar;
                originalAvatar = null;
                avatarChanged = false;
            }
            if (idleController)
            {
                GetComponent<Animator>().runtimeAnimatorController = idleController;
                idleController = null;
            }
            HasFinished = IsHoldingPose = false;
            elapsed = 0;
        }
        void OnDisable()
        {
            capturedForNextClip = false;
            StopPlayback();
        }
    }
}
