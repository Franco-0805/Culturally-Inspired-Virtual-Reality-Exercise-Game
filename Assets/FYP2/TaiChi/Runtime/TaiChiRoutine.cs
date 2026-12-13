using FYP2.Shared;
using UnityEngine;
namespace FYP2.TaiChi
{
    // Abridged drills from the 24-form teaching references in teaching-sources.md.
    // Key phases reconstruct stepping principles; they are not captured/certified form animation.
    public static class TaiChiRoutine
    {
        public const int Count=6;
        public const float PositioningSeconds=2,DemonstrationSeconds=7,MovementSeconds=17,FeedbackSeconds=2;
        public const float NominalSeconds=Count*(2*PositioningSeconds+DemonstrationSeconds+MovementSeconds+FeedbackSeconds);
        // X follows the player's left/right. Positive foot/pelvis Z is toward the viewer.
        public struct Frame
        {
            public Vector3 left,right,leftFoot,rightFoot,pelvis;
            public float weightShift,drop,torsoYaw,leftFootPitch,rightFootPitch,leftFootYaw,rightFootYaw;
            public bool leftPlanted,rightPlanted;
        }
        static float S(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static Vector3 V(Vector3 a,Vector3 b,float t,float from,float to)=>Vector3.Lerp(a,b,S(t,from,to));
        static Vector3 Q(Vector3 a,Vector3 control,Vector3 b,float u)=>(1-u)*(1-u)*a+2*(1-u)*u*control+u*u*b;
        public static Frame Sample(int index,float normalized)
        {
            float t=Mathf.Clamp01(normalized);
            var f=new Frame{left=new Vector3(-.18f,-.62f,.22f),right=new Vector3(.18f,-.62f,.22f),leftFoot=new Vector3(-.11f,0,0),rightFoot=new Vector3(.11f,0,0),drop=.015f,leftPlanted=true,rightPlanted=true};
            switch(index)
            {
                case 0:
                    // Opening: Grand Cloud Embrace (wide sweeping arc lifting & settling arms with grounded step-out)
                    MoveFoot(ref f,true,new Vector3(-.11f,0,0),new Vector3(-.30f,0,0),new Vector3(-.21f,0,.018f),t,.10f,.40f,false);
                    f.pelvis.x=Mathf.Lerp(.078f,-.10f,S(t,.42f,.60f));
                    float rise=S(t,.38f,.68f),settle=S(t,.70f,1);
                    Vector3 openArc=Q(new Vector3(-.18f,-.62f,.22f),new Vector3(-.40f,-.34f,.38f),new Vector3(-.34f,-.12f,.44f),rise);
                    f.left=Vector3.Lerp(openArc,new Vector3(-.28f,-.46f,.36f),settle);
                    f.right=new Vector3(-f.left.x,f.left.y,f.left.z);
                    f.drop=Mathf.Lerp(.020f,.085f,S(t,.18f,.94f));break;
                case 1:
                case 2:
                    // Expansive Bow-Stance Brush Knee & Wide Driving Palm Push (大开弓步搂膝拗步)
                    f.leftFoot=new Vector3(-.27f,0,0);f.rightFoot=new Vector3(.14f,0,0);
                    f.rightFootYaw=-22;f.drop=Mathf.Lerp(.075f,.120f,S(t,.56f,.94f));
                    MoveFoot(ref f,true,f.leftFoot,new Vector3(-.26f,0,.30f),new Vector3(-.07f,0,.035f),t,.13f,.59f,true);
                    f.leftFootYaw=12*S(t,.20f,.52f);
                    f.pelvis=V(new Vector3(.085f,0,0),new Vector3(-.11f,0,.13f),t,.62f,.96f);
                    f.torsoYaw=Mathf.Lerp(-24,26,S(t,.52f,.94f));
                    f.left=Q(new Vector3(-.08f,-.24f,.38f),new Vector3(-.34f,-.58f,.38f),new Vector3(-.44f,-.52f,.26f),S(t,.54f,.95f));
                    f.right=Q(new Vector3(.40f,-.08f,.20f),new Vector3(.30f,-.14f,.44f),new Vector3(.18f,-.16f,.56f),S(t,.54f,.95f));
                    if(index==2)f=Mirror(f);break;
                case 3:
                    // Single Whip & Grand Cloud Sweep Side-Step (单鞭舒展·大云手侧开步 — wide heroic martial-arts wingspan!)
                    f.leftFoot=new Vector3(-.13f,0,0);f.rightFoot=new Vector3(.14f,0,0);
                    f.rightFootYaw=-24;f.leftFootYaw=18*S(t,.20f,.54f);
                    f.drop=Mathf.Lerp(.080f,.125f,S(t,.54f,.96f));
                    MoveFoot(ref f,true,f.leftFoot,new Vector3(-.39f,0,.02f),new Vector3(-.25f,0,.03f),t,.16f,.54f,false);
                    f.pelvis.x=Mathf.Lerp(.085f,-.21f,S(t,.60f,.96f));f.torsoYaw=Mathf.Lerp(-26,28,S(t,.46f,.96f));
                    f.left=Q(new Vector3(.06f,-.38f,.38f),new Vector3(-.14f,-.06f,.46f),new Vector3(-.48f,-.09f,.36f),S(t,.38f,.96f));
                    f.right=Q(new Vector3(.18f,-.24f,.42f),new Vector3(.38f,-.18f,.34f),new Vector3(.44f,-.10f,.22f),S(t,.38f,.96f));break;
                case 4:
                    // Grand Reverse Cloud Sweep & Closing Step (返身大云手跟进并步 — sweeping interlocking Yin-Yang arcs!)
                    f.leftFoot=new Vector3(-.39f,0,.02f);f.rightFoot=new Vector3(.14f,0,0);
                    f.drop=Mathf.Lerp(.125f,.075f,S(t,.55f,1));
                    MoveFoot(ref f,false,f.rightFoot,new Vector3(-.15f,0,0),new Vector3(-.02f,0,.025f),t,.16f,.58f,false);
                    f.pelvis.x=Mathf.Lerp(-.21f,-.26f,S(t,.65f,1));f.torsoYaw=Mathf.Lerp(28,-24,S(t,.40f,.96f));
                    f.left=Q(new Vector3(-.48f,-.09f,.36f),new Vector3(-.40f,-.54f,.42f),new Vector3(-.17f,-.46f,.38f),S(t,.36f,.96f));
                    f.right=Q(new Vector3(.44f,-.10f,.22f),new Vector3(.18f,-.05f,.48f),new Vector3(.38f,-.14f,.40f),S(t,.36f,.96f));break;
                default:
                    // Grand Embrace & Closing Gather (抱元归气收势并步)
                    f.leftFoot=new Vector3(-.28f,0,0);f.rightFoot=new Vector3(.13f,0,0);
                    f.left=Q(new Vector3(-.38f,-.20f,.38f),new Vector3(-.44f,-.44f,.36f),new Vector3(-.18f,-.62f,.22f),S(t,.05f,.62f));
                    f.right=new Vector3(-f.left.x,f.left.y,f.left.z);
                    f.drop=Mathf.Lerp(.075f,.015f,S(t,.08f,.64f));f.pelvis.x=Mathf.Lerp(-.07f,.095f,S(t,.50f,.68f));
                    MoveFoot(ref f,true,f.leftFoot,new Vector3(-.08f,0,0),new Vector3(-.18f,0,.015f),t,.68f,.96f,false);
                    f.pelvis.x=Mathf.Lerp(f.pelvis.x,.03f,S(t,.96f,1));break;
            }
            f.weightShift=Mathf.Clamp(f.pelvis.x/.23f,-1,1);return f;
        }
        public static void MoveFoot(ref Frame f,bool left,Vector3 from,Vector3 to,Vector3 via,float t,float start,float end,bool heelFirst)
        {
            float u=Mathf.InverseLerp(start,end,t),horizontal=S(u,.12f,.82f);
            Vector3 p=horizontal<.5f?Vector3.Lerp(from,via,Mathf.SmoothStep(0,1,horizontal*2)):Vector3.Lerp(via,to,Mathf.SmoothStep(0,1,(horizontal-.5f)*2));
            p.y=u>0&&u<.82f?Mathf.Sin(u/.82f*Mathf.PI)*.085f:0;
            float pitch=u<=0||u>=1?0:u<.16f?Mathf.Lerp(0,-10,u/.16f):u<.70f?Mathf.Lerp(-10,heelFirst?12:-8,S(u,.16f,.70f)):Mathf.Lerp(heelFirst?12:-8,0,S(u,.82f,1));
            bool planted=u<=0||u>=.82f;
            if(left){f.leftFoot=p;f.leftFootPitch=pitch;f.leftPlanted=planted;}else{f.rightFoot=p;f.rightFootPitch=pitch;f.rightPlanted=planted;}
        }
        public static Frame Mirror(Frame a)
        {
            Vector3 X(Vector3 p)=>new Vector3(-p.x,p.y,p.z);
            return new Frame{left=X(a.right),right=X(a.left),leftFoot=X(a.rightFoot),rightFoot=X(a.leftFoot),pelvis=X(a.pelvis),drop=a.drop,torsoYaw=-a.torsoYaw,leftFootPitch=a.rightFootPitch,rightFootPitch=a.leftFootPitch,leftFootYaw=-a.rightFootYaw,rightFootYaw=-a.leftFootYaw,leftPlanted=a.rightPlanted,rightPlanted=a.leftPlanted,weightShift=-a.weightShift};
        }
        static readonly string[] TitlesEn={"Opening: cloud embrace","Brush knee: left bow","Brush knee: right bow","Single whip: wide sweep","Cloud hands: closing step","Closing: gather & settle"};
        static readonly string[] TitlesZh={"起势：开怀展臂","左弓步搂膝推掌","右弓步搂膝推掌","单鞭云手：大开步","大云手：跟进并步","收势：抱元并步"};
        public static string Title(int i)=>SessionLanguage.IsChinese?TitlesZh[i]:TitlesEn[i];
        static readonly string[] InstructionsEn={"Shift onto your right leg before lifting the left foot. Step sideways, then raise and settle both hands.","Empty the left leg, collect the foot and step forward. Set the heel down before transferring weight and brushing/pushing.","Repeat on the right: transfer, lift, step and set the heel down. Then brush with the right hand and push with the left.","Turn from the waist. Empty the left foot and step sideways. Transfer weight only after the foot has landed.","Keep weight on the left while the right foot follows. Leave a small gap; keep the feet parallel and turn the hands with the waist.","Let the hands settle and straighten gently. Shift onto the right, lift the left foot and bring it in without dragging."};
        static readonly string[] InstructionsZh={"先将重心移到右腿，再提左脚侧开。脚落稳后双手缓缓抬起、下落。","左腿放虚，收脚、向前出步。脚跟先落，再移重心，配合左手搂膝、右掌前推。","换右侧练习：移重心、提脚、出步，脚跟先落。右手搂膝，左掌前推。","以腰带手转动。左脚放虚后侧开，脚落稳后再移重心，保持身体高度平稳。","重心留在左腿，右脚提起跟进。两脚保留小间距、平行向前，双手随腰转动。","双手缓缓下落、轻轻伸膝。重心移到右腿，提左脚收回，不拖着脚滑动。"};
        public static string Instruction(int i)=>SessionLanguage.IsChinese?InstructionsZh[i]:InstructionsEn[i];
        public static string Cue(int i,float t)
        {
            if(i==0)return t<.1f?T("Weight on RIGHT","重心到右腿"):t<.4f?T("Lift LEFT · step sideways","提左脚 · 向左侧开步"):t<.7f?T("Land softly · raise hands","轻落脚 · 双手抬起"):T("Settle hands and knees","落手 · 松膝");
            if(i==1||i==2){bool l=i==1;return t<.13f?T("Empty the stepping leg","迈步腿先放虚"):t<.59f?T(l?"Lift LEFT · collect · heel down":"Lift RIGHT · collect · heel down",l?"提左脚 · 收脚出步 · 脚跟先落":"提右脚 · 收脚出步 · 脚跟先落"):t<.64f?T("Set the foot before moving weight","先落稳脚，再移重心"):T("Transfer weight · brush and push","移重心 · 搂膝推掌");}
            if(i==3)return t<.16f?T("Weight on RIGHT","重心到右腿"):t<.54f?T("Lift LEFT · step sideways","提左脚 · 侧开步"):T("Land · transfer · turn the waist","落脚 · 移重心 · 转腰云手");
            if(i==4)return t<.16f?T("Weight on LEFT","重心留在左腿"):t<.58f?T("Lift RIGHT · bring it in","提右脚 · 跟进并步"):T("Feet parallel · keep a small gap","双脚朝前 · 保留小开步");
            return t<.6f?T("Lower hands · straighten gently","落手 · 轻轻伸膝"):t<.96f?T("Weight RIGHT · lift LEFT to close","重心到右腿 · 提左脚收回"):T("Stand quietly · finish","自然站立 · 收势完成");
        }
        static string T(string en,string zh)=>SessionLanguage.Text(en,zh);
        static readonly string[] FactsEn={"Opening teaches a clear order: empty a leg, step, settle, then coordinate the arms.","The forward step distinguishes heel placement from the later transfer of body weight.","Left and right brush-knee drills pair a stepping leg with the opposite pushing palm.","Cloud hands coordinates the waist, circular hands and a lateral stepping pattern.","Cloud-hands joining uses a small parallel stance, rather than pressing both feet together.","These are selected learning drills from 24-form teaching, rather than a complete 24-form performance."};
        static readonly string[] FactsZh={"起势先分清虚实，再开步落稳，随后协调手臂动作。","向前迈步应区分脚跟落地与随后的身体重心前移。","左右搂膝拗步将迈步腿、搂膝手与对侧推掌协调起来。","云手将转腰、双手画圆和侧行步法连接为一体。","云手并步保留小开步，两脚平行，并不紧紧并拢。","本局节选二十四式教学中的基础动作分段练习，并非完整的二十四式演练。"};
        public static string Fact(int i)=>SessionLanguage.IsChinese?FactsZh[i]:FactsEn[i];
    }
}
