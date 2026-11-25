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
        float elapsed, speed = 1;
        bool loopClip;
        Transform[] blendBones;
        Vector3[] blendPositions;
        Quaternion[] blendRotations;
        float blendElapsed;
        const float BlendSeconds=.22f;
        void CaptureTransition()
        {
            blendBones=GetComponentsInChildren<Transform>();
            blendPositions=new Vector3[blendBones.Length];blendRotations=new Quaternion[blendBones.Length];
            for(int i=0;i<blendBones.Length;i++){blendPositions[i]=blendBones[i].localPosition;blendRotations[i]=blendBones[i].localRotation;}
            blendElapsed=0;
        }
        void BlendTransition(float dt)
        {
            if(blendBones==null)return;
            blendElapsed+=dt;float u=Mathf.SmoothStep(0,1,blendElapsed/BlendSeconds);
            for(int i=0;i<blendBones.Length;i++)if(blendBones[i]&&blendBones[i]!=transform){blendBones[i].localPosition=Vector3.Lerp(blendPositions[i],blendBones[i].localPosition,u);blendBones[i].localRotation=Quaternion.Slerp(blendRotations[i],blendBones[i].localRotation,u);}
            if(blendElapsed>=BlendSeconds)blendBones=null;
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
        void PlayClipInternal(AnimationClip animation, float playbackSpeed, bool loop)
        {
            CaptureTransition();
            StopPlayback();
            if (!animation || animation.length <= 0) return;
            activeClip = animation;
            loopClip = loop;
            speed = Mathf.Clamp(playbackSpeed, .1f, 1);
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
            BlendTransition(0);
        }
        void Update()
        {
            if (!graph.IsValid() || Paused || HasFinished || IsHoldingPose) return;
            elapsed = Mathf.Min(activeClip.length, elapsed + Time.deltaTime * speed);
            if (loopClip && elapsed >= activeClip.length) elapsed = 0;
            // Sample only this clip once, even when its import settings enable looping.
            clip.SetTime(Mathf.Min(elapsed, Mathf.Max(0, activeClip.length - .001f)));
            graph.Evaluate(0);
            BlendTransition(Time.deltaTime);
            if (elapsed < activeClip.length) return;
            HasFinished = true;
            IsHoldingPose = true;
        }
        public void HoldPose(float seconds)
        {
            if (!graph.IsValid()) PlayDemonstration();
            if (!graph.IsValid()) return;
            elapsed = Mathf.Clamp(seconds, 0, activeClip.length);
            clip.SetTime(elapsed);
            graph.Evaluate(0);
            IsHoldingPose = true;
        }
        public void StopDemonstration()
        {
            StopPlayback();
            if (idlePose && isActiveAndEnabled) PlayClipInternal(idlePose, 1, true);
        }
        public void StopForTransition()
        {
            // Stop a generic warm-up/idle clip and restore the Humanoid Avatar before
            // the training session queries its bone transforms.
            StopPlayback();
        }
        void StopPlayback()
        {
            if (graph.IsValid()) graph.Destroy();
            activeClip = null;
            loopClip = false;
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
        void OnDisable() { StopDemonstration(); }
    }
}
