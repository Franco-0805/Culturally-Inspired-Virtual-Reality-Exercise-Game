using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace CulturalRoaming
{
    // Samples the authored skeletal clips. ArenaDuel remains the sole movement/damage authority.
    internal sealed class GuardianMotion
    {
        internal enum Action { Guard, Salute, Run, Mountain, Wind, Awakened, Recoil, Fall, Rise, Walk, Palm, Cross, Sweep, Kick, Shift, StepLeft, StepRight }
        public const float FallSeconds=1.65f, RiseSeconds=2.25f, RecoilSeconds=.28f;
        internal enum Hand { Left, Right, Both }
        internal readonly struct Strike
        {
            public readonly Hand hand;
            public readonly float start,peak,end;
            public Strike(Hand hand,float start,float peak,float end)
            {this.hand=hand;this.start=start;this.peak=peak;this.end=end;}
        }
        // Normalized times in the authored clips. Only the active limb can score.
        internal readonly struct Attack
        {
            public readonly float seconds,commit;
            public readonly Strike first,second;
            public Attack(float seconds,Strike first,float commit=.28f,Strike second=default)
            {this.seconds=seconds;this.first=first;this.commit=commit;this.second=second;}
        }
        internal static Attack Timing(Action move)
        {
            switch(move)
            {
                case Action.Mountain:return new Attack(.85f,new Strike(Hand.Right,.34f,.45f,.53f));
                case Action.Wind:return new Attack(.78f,new Strike(Hand.Left,.34f,.45f,.53f));
                case Action.Awakened:return new Attack(.82f,new Strike(Hand.Both,.34f,.45f,.53f));
                case Action.Kick:return new Attack(1.30f,new Strike(Hand.Right,.395f,.49f,.565f),.29f);
                case Action.Shift:return new Attack(1.25f,new Strike(Hand.Left,.425f,.535f,.62f),.30f);
                case Action.Palm:return new Attack(1f,new Strike(Hand.Right,.37f,.48f,.56f));
                case Action.Cross:return new Attack(1.20f,new Strike(Hand.Left,.22f,.30f,.36f),.18f,new Strike(Hand.Right,.50f,.59f,.67f));
                case Action.Sweep:return new Attack(1.10f,new Strike(Hand.Left,.37f,.49f,.59f));
                default:throw new ArgumentOutOfRangeException(nameof(move));
            }
        }
        public event System.Action PoseSampled;
        readonly Transform root, model, head, left, right;
        readonly Transform[] bones;
        readonly Vector3[] fromPosition;
        readonly Quaternion[] fromRotation;
        readonly Vector3[] gaitPosition;
        readonly Quaternion[] gaitRotation;
        readonly Dictionary<Action,AnimationClip> clips=new Dictionary<Action,AnimationClip>();
        readonly Dictionary<string,Transform> joints;
        Action action;
        float age,duration,blendLength,stepCycle,moveSpeed,runBlend;
        // Measured from the baked, grounded foot trajectories (metres/cycle).
        const float WalkCycleDistance=2.21381f, RunCycleDistance=2.00054f;
        Vector3 previousPosition;
        public GuardianMotion(Transform owner, Transform visual)
        {
            root=owner;model=visual;
            bones=visual.GetComponentsInChildren<Transform>();
            joints=bones.GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            head=joints["Head"];left=joints["Hand.L"];right=joints["Hand.R"];
            fromPosition=new Vector3[bones.Length];fromRotation=new Quaternion[bones.Length];
            gaitPosition=new Vector3[bones.Length];gaitRotation=new Quaternion[bones.Length];
            foreach(var clip in Resources.LoadAll<AnimationClip>("ArenaCombat/ShaolinGuardian"))
            {
                int start=clip.name.IndexOf("SG_");
                if(start>=0 && Enum.TryParse(clip.name.Substring(start+3),out Action key))clips[key]=clip;
            }
            foreach(Action key in Enum.GetValues(typeof(Action)))
                if(!clips.ContainsKey(key))throw new InvalidOperationException("Missing authored guardian clip: "+key);
            previousPosition=root.position;
            clips[Action.Guard].SampleAnimation(model.gameObject,0);
            Play(Action.Guard,0,0,true);
        }
        public IReadOnlyDictionary<string,Transform> Joints=>joints;
        public Action CurrentAction=>action;
        public float Nod=>0;
        public float HandGap=>Vector3.Distance(left.position,right.position);
        public Vector3 HeadPosition=>head.position;
        public float RemainingSeconds=>Mathf.Max(0,duration-age);
        public float NormalizedTime=>Mathf.Clamp01(age/Mathf.Max(.01f,duration));
        public Vector3 StrikeCenter(bool leftHand)
        {
            // A kick sweeps the actual ankle rather than either guard hand.
            if(action==Action.Kick&&!leftHand)return joints["Foot.R"].position;
            string side=leftHand?".L":".R";
            // MCP/PIP joints follow the actual baked fist or palm, including wrist turn.
            bool palm=action==Action.Shift||action==Action.Awakened||action==Action.Palm||action==Action.Sweep;
            string joint=palm?"Finger3_1":"Finger3_2";
            return joints.TryGetValue(joint+side,out var knuckle)?knuckle.position:(leftHand?left:right).position;
        }
        public static float AttackSeconds(Action move)=>Timing(move).seconds;
        public void SetImpactDirection(Vector3 direction) { /* Authored recoil preserves the planted stance. */ }
        public void Play(Action next,float blend=.12f,float seconds=0,bool restart=false)
        {
            if(action==next&&!restart)return;
            for(int i=0;i<bones.Length;i++){fromPosition[i]=bones[i].localPosition;fromRotation[i]=bones[i].localRotation;}
            action=next;age=0;blendLength=blend;duration=seconds>0?seconds:clips[next].length;
        }
        public void Update(float delta)
        {
            float distance=Vector3.ProjectOnPlane(root.position-previousPosition,Vector3.up).magnitude;
            previousPosition=root.position;age+=delta;
            float speed=delta>.00001f?distance/delta:0;
            moveSpeed=Mathf.Lerp(moveSpeed,speed,1-Mathf.Exp(-12f*delta));
            if(action==Action.Salute&&age>=duration)Play(Action.Guard,.12f);
            var clip=clips[action];
            float sample;
            if(action==Action.Run)
            {
                runBlend=Mathf.MoveTowards(runBlend,Mathf.InverseLerp(1.5f,2.6f,moveSpeed),delta*5f);
                stepCycle=Mathf.Repeat(stepCycle+distance/Mathf.Lerp(WalkCycleDistance,RunCycleDistance,runBlend),1);
                clips[Action.Walk].SampleAnimation(model.gameObject,stepCycle*clips[Action.Walk].length);
                CaptureGait();
                clip.SampleAnimation(model.gameObject,stepCycle*clip.length);
                BlendGait(runBlend);
                // A blocked or stopped actor settles into guard instead of
                // freezing with one leg hanging in the swing phase.
                if(moveSpeed<.24f)
                {
                    CaptureGait();clips[Action.Guard].SampleAnimation(model.gameObject,Mathf.Repeat(age,clips[Action.Guard].length));
                    BlendGait(1-Mathf.InverseLerp(.04f,.24f,moveSpeed));
                }
                sample=-1;
            }
            else if(action==Action.Guard)sample=Mathf.Repeat(age,clip.length);
            else sample=Mathf.Clamp01(age/Mathf.Max(.01f,duration))*clip.length;
            if(sample>=0)clip.SampleAnimation(model.gameObject,sample);
            float t=blendLength>0?Mathf.SmoothStep(0,1,age/blendLength):1;
            if(t<1)for(int i=0;i<bones.Length;i++)
            {
                bones[i].localPosition=Vector3.Lerp(fromPosition[i],bones[i].localPosition,t);
                bones[i].localRotation=Quaternion.Slerp(fromRotation[i],bones[i].localRotation,t);
            }
            PoseSampled?.Invoke();
        }
        void CaptureGait()
        {
            for(int i=0;i<bones.Length;i++){gaitPosition[i]=bones[i].localPosition;gaitRotation[i]=bones[i].localRotation;}
        }
        void BlendGait(float weight)
        {
            for(int i=0;i<bones.Length;i++)
            {
                bones[i].localPosition=Vector3.Lerp(gaitPosition[i],bones[i].localPosition,weight);
                bones[i].localRotation=Quaternion.Slerp(gaitRotation[i],bones[i].localRotation,weight);
            }
        }
        public void Dispose() { PoseSampled=null; }
    }
}
