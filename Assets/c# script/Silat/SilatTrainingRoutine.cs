using System;
using UnityEngine;

namespace Silat
{
    [CreateAssetMenu(menuName = "Silat/Training Routine")]
    public sealed class SilatTrainingRoutine : ScriptableObject
    {
        public string displayName = "Silat Foundations";
        [TextArea] public string provenance;
        public AnimationClip animation;
        [Range(.1f, 1)] public float playbackSpeed = .8f;
        public Cue[] cues;
        [SerializeField] TimingAccent[] timingAccents;
        [Tooltip("Clip time where scored practice begins. Negative uses the first cue after READY.")]
        public float scoringStartTime=-1;
        [Tooltip("Clip time where scored practice ends. Negative excludes RETURN TO STANDING.")]
        public float scoringEndTime=-1;
        public Vector2 ScoringWindow
        {
            get
            {
                float start=scoringStartTime, end=scoringEndTime;
                if(start<0){start=0;if(cues!=null)foreach(var cue in cues)if(cue.time>0){start=cue.time;break;}}
                if(end<0){end=animation?animation.length:0;if(cues!=null)foreach(var cue in cues)if(cue.title=="RETURN TO STANDING"){end=cue.time;break;}}
                return new Vector2(start,Mathf.Max(start,end));
            }
        }

        [Serializable]
        public struct Cue
        {
            public float time;
            public string title;
            [TextArea] public string instruction;
        }

        [Serializable]
        struct TimingAccent
        {
            public float start;
            public float end;
            public float offset;
        }

        internal float SourceTime(float timelineTime)
        {
            if (timingAccents == null) return timelineTime;
            foreach (var accent in timingAccents)
            {
                if (timelineTime <= accent.start || timelineTime >= accent.end) continue;
                float span = accent.end - accent.start;
                float phase = (timelineTime - accent.start) / span;
                float envelope = Mathf.Sin(Mathf.PI * phase);
                envelope *= envelope;
                // Ease to the original time and speed at each cue, and keep the clip moving forward.
                float offset = Mathf.Clamp(accent.offset, -.20f * span, .20f * span);
                return timelineTime + offset * envelope * envelope;
            }
            return timelineTime;
        }

        public Cue At(float time)
        {
            Cue result = new Cue { title = displayName, instruction = "Mirror your coach. Move gently and keep your balance." };
            if (cues != null)
                foreach (var cue in cues)
                    if (cue.time <= time) result = cue;
            return result;
        }
    }
}
