using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Silat;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Hand-authored visual study of Aktipis22's Jurus 1 reference. These are
// interpreted poses, not extracted motion capture or an authenticated syllabus.
public static class SilatJurusOneAnimationBuilder
{
    const string ClipPath = "Assets/Silat/Training/SilatJurus1Study.anim";
    const string Request = "Library/SilatJurus1Preview/generate.request";
    const string Output = "Library/SilatJurus1Preview";
    const float Duration = 28f;
    const int Fps = 30;
    const int PreviewFps = 12;

    internal struct Pose
    {
        public float t, lower, yaw, chest, leftCurl, rightCurl;
        public Vector3 hip, lf, rf, lh, rh, ln, rn;
    }
    sealed class HandState
    {
        public float armSpeed=150,wristSpeed=120,rollSpeed=90;
        public float roll;
        public Quaternion local;
        public bool initialized;
        public bool armInitialized;
        public Quaternion upperLocal, forearmLocal;
    }
    struct FingerShape
    {
        public Transform bone;
        public Quaternion open, closed;
        public bool left;
    }
    static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
    internal static Pose P(float t, float lower, Vector3 hip, Vector3 lf, Vector3 rf,
        Vector3 lh, Vector3 rh, float yaw=0, float chest=0, float lc=0, float rc=0,
        Vector3? ln=null, Vector3? rn=null)
    {
        return new Pose {t=t, lower=lower, hip=hip, lf=lf, rf=rf, lh=lh, rh=rh,
            yaw=yaw, chest=chest, leftCurl=lc, rightCurl=rc,
            ln=ln ?? Vector3.forward, rn=rn ?? Vector3.forward};
    }

    // Times include a relaxed lead-in and a return to standing. Reference poses
    // were inspected at 0, 2, 4, 6, 8, 10, 12, 14, 16, 18 and 19 seconds.
    static readonly Pose[] Poses =
    {
        P(0,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(1.2f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(2.6f,.12f,V(.04f,0,.04f),V(-.13f,0,-.22f),V(.13f,0,.28f),V(-.20f,.96f,.12f),V(.08f,1.63f,.38f)),
        P(4.0f,.21f,V(.04f,0,.05f),V(-.17f,0,-.24f),V(.17f,0,.32f),V(.17f,1.17f,.32f),V(.12f,1.44f,.50f),rc:1,rn:Vector3.down),
        P(5.1f,.20f,V(.03f,0,.05f),V(-.17f,0,-.24f),V(.17f,0,.32f),V(.17f,1.17f,.32f),V(.12f,1.44f,.50f),rc:1,rn:Vector3.down),
        P(6.4f,.02f,V(-.10f,0,-.06f),V(-.13f,0,-.10f),V(.13f,.47f,.29f),V(-.06f,1.66f,.22f),V(.09f,1.59f,.36f)),
        P(7.2f,.12f,V(.03f,0,.08f),V(-.15f,0,-.18f),V(.15f,0,.40f),V(-.21f,1.39f,.60f),V(.21f,1.39f,.60f)),
        P(8.8f,.16f,V(.03f,0,.08f),V(-.15f,0,-.18f),V(.15f,0,.40f),V(-.21f,1.39f,.60f),V(.21f,1.39f,.60f)),
        P(10.2f,.16f,V(.02f,0,.06f),V(-.15f,0,-.18f),V(.15f,0,.35f),V(.10f,1.24f,.25f),V(-.08f,.99f,.30f),chest:-10,rc:1,ln:Vector3.right,rn:Vector3.up),
        P(11.1f,.16f,V(.02f,0,.06f),V(-.15f,0,-.18f),V(.15f,0,.35f),V(.10f,1.24f,.25f),V(-.08f,.99f,.30f),chest:-10,rc:1,ln:Vector3.right,rn:Vector3.up),
        P(12.7f,.01f,V(.10f,0,0),V(-.13f,.52f,.30f),V(.13f,0,0),V(-.20f,1.00f,.28f),V(.20f,1.00f,.28f),lc:1,rc:1,ln:Vector3.up,rn:Vector3.up),
        P(15.0f,.01f,V(.10f,0,0),V(-.13f,.52f,.30f),V(.13f,0,0),V(-.20f,1.00f,.28f),V(.20f,1.00f,.28f),lc:1,rc:1,ln:Vector3.up,rn:Vector3.up),
        // Land before changing the support foot; no teleport between knee lifts.
        P(15.8f,.09f,V(0,0,0),V(-.14f,0,.03f),V(.14f,0,.03f),V(-.15f,1.18f,.20f),V(.17f,1.01f,.20f),rc:1,ln:Vector3.right),
        P(17.1f,.01f,V(-.10f,0,0),V(-.13f,0,0),V(.13f,.50f,.30f),V(.03f,1.30f,.21f),V(.23f,.96f,.29f),chest:8,rc:1,ln:Vector3.right,rn:Vector3.up),
        P(18.1f,.01f,V(-.10f,0,0),V(-.13f,0,0),V(.13f,.50f,.30f),V(.03f,1.30f,.21f),V(.23f,.96f,.29f),chest:8,rc:1,ln:Vector3.right,rn:Vector3.up),
        P(19.0f,.23f,V(-.08f,0,0),V(-.43f,0,.05f),V(.43f,0,-.08f),V(-.16f,1.26f,.25f),V(.19f,1.06f,.22f),yaw:-35,chest:-10,rc:1),
        P(20.0f,.22f,V(-.14f,0,0),V(-.47f,0,.04f),V(.47f,0,-.09f),V(-.22f,1.43f,.17f),V(-.64f,1.36f,.18f),yaw:-65,chest:-12,rc:1,ln:Vector3.left,rn:Vector3.down),
        P(21.4f,.22f,V(-.14f,0,0),V(-.47f,0,.04f),V(.47f,0,-.09f),V(-.22f,1.43f,.17f),V(-.64f,1.36f,.18f),yaw:-65,chest:-12,rc:1,ln:Vector3.left,rn:Vector3.down),
        P(22.2f,.25f,V(0,0,0),V(-.48f,0,.03f),V(.48f,0,-.04f),V(-.60f,1.34f,.18f),V(.23f,1.02f,.17f),yaw:-10,chest:-25,rc:1,ln:Vector3.left,rn:Vector3.up),
        P(24.0f,.25f,V(0,0,0),V(-.48f,0,.03f),V(.48f,0,-.04f),V(-.60f,1.34f,.18f),V(.23f,1.02f,.17f),yaw:-10,chest:-25,rc:1,ln:Vector3.left,rn:Vector3.up),
        P(25.1f,.12f,V(0,0,0),V(-.35f,0,0),V(.35f,0,0),V(-.24f,1.17f,.24f),V(.24f,1.17f,.24f)),
        P(26.5f,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left),
        P(28,0,V(0,0,0),V(-.13f,0,0),V(.13f,0,0),V(-.27f,.79f,.06f),V(.27f,.79f,.06f),ln:Vector3.right,rn:Vector3.left)
    };

    [InitializeOnLoadMethod]
    static void ProcessPendingRequest()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Request)) return;
            File.Delete(Request);
            try { GeneratePreview(); }
            catch(Exception e) { File.WriteAllText(Output+"/status.txt",e.ToString()); Debug.LogException(e); }
        };
    }

    [MenuItem("Tools/Silat/Generate Jurus 1 Reference Study Preview")]
    public static void GeneratePreview() => GenerateStudy(ClipPath, Output, Duration, Poses, "SilatJurus1Study", null);

    internal static void GenerateStudy(string clipPath, string output, float duration, Pose[] poses, string clipName, string sourceText)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before authoring an animation.");
        var station = Object.FindObjectOfType<SilatActivation>();
        if (!station || !station.coach) throw new InvalidOperationException("Open the Silat scene with its current coach.");
        var source = station.coach.GetComponent<Animator>();
        if (!source || !source.avatar || !source.avatar.isHuman || !source.avatar.isValid)
            throw new InvalidOperationException("Current coach requires a valid Humanoid Avatar.");
        Directory.CreateDirectory(output);
        File.WriteAllText(output+"/status.txt","Generating reference-study clip...");
        var root = Object.Instantiate(source.gameObject);
        root.name = "Jurus1 Authoring Preview";
        root.hideFlags = HideFlags.HideAndDontSave;
        root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        root.transform.localScale = Vector3.one;
        foreach(var b in root.GetComponentsInChildren<MonoBehaviour>()) b.enabled=false;
        var animator = root.GetComponent<Animator>();
        animator.runtimeAnimatorController=null;
        animator.Rebind();
        RestoreBindPose(root);
        try
        {
            var bones=root.GetComponentsInChildren<Transform>().Where(t=>t!=root.transform).ToArray();
            var positions=bones.Select(t=>t.localPosition).ToArray();
            var rotations=bones.Select(t=>t.localRotation).ToArray();
            var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            var lf=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rf=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            float ankleY=Mathf.Min(lf.position.y,rf.position.y);
            float scale=(animator.GetBoneTransform(HumanBodyBones.Head).position.y-ankleY+.12f)/1.78f;
            Vector3 hipBase=hips.position;
            Quaternion hipRot=hips.rotation, chestRot=chest.rotation;
            Quaternion lfRot=lf.rotation, rfRot=rf.rotation;
            Quaternion lo=SilatFoundationAnimationBuilder.PalmOffset(animator,true);
            Quaternion ro=SilatFoundationAnimationBuilder.PalmOffset(animator,false);
            Quaternion leftNeutral=NeutralHand(animator,true), rightNeutral=NeutralHand(animator,false);
            bool rhythmic=clipName=="SilatJurus5VRStudy";
            var leftState=new HandState{armSpeed=rhythmic?210:150,wristSpeed=rhythmic?150:120,rollSpeed=rhythmic?120:90};
            var rightState=new HandState{armSpeed=rhythmic?210:150,wristSpeed=rhythmic?150:120,rollSpeed=rhythmic?120:90};
            var fingerShapes=BuildFingerShapes(animator,(clipName=="SilatJurus4VRStudy"||clipName=="SilatJurus5VRStudy"));
            float maxWristBend=0, maxWristTwist=0, maxBoneStep=0, maxKneeFlexion=0;
            Quaternion[] previous=null;
            var jumps=new List<string>();
            var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name.Contains("Skin"));
            var groundMesh=new Mesh();var groundVertices=new List<Vector3>();
            var keys=Enumerable.Range(0,bones.Length*7).Select(_=>new List<Keyframe>()).ToArray();
            for(int f=0;f<=duration*Fps;f++)
            {
                float t=f/(float)Fps;
                bool flow=clipName=="SilatJurus5VRStudy";
                Pose p=flow?FlowPose(t,poses):At(t,poses);
                for(int i=0;i<bones.Length;i++){bones[i].localPosition=positions[i];bones[i].localRotation=rotations[i];}
                if(flow)
                {
                    // Feet, pelvis and hands share the same turning frame. The old
                    // world-fixed targets counter-rotated against the moving hips.
                    Pose body=FlowPose(t+.055f,poses), hands=FlowPose(Mathf.Max(0,t-.025f),poses);
                    FlowFeet(t+.035f,poses,out Vector3 footL,out Vector3 footR,out float yawL,out float yawR);
                    Quaternion pelvisFrame=Quaternion.AngleAxis(body.yaw,Vector3.up);
                    Quaternion upperFrame=Quaternion.AngleAxis(p.yaw+p.chest*.65f,Vector3.up);
                    float supportBias=Mathf.Clamp((footL.y-footR.y)*3.5f,-.22f,.22f);
                    Vector3 support=Vector3.Lerp(footL,footR,.5f+supportBias);support.y=0;
                    hips.position=hipBase+(support+pelvisFrame*body.hip+Vector3.down*body.lower)*scale;
                    hips.rotation=pelvisFrame*Quaternion.Euler(0,0,(footR.y-footL.y)*20f)*hipRot;
                    var spine=animator.GetBoneTransform(HumanBodyBones.Spine);
                    if(spine)
                    {
                        int index=Array.IndexOf(bones,spine);
                        // Spread the small torso turn rather than hinging it all at the waist.
                        spine.localRotation=rotations[index]*Quaternion.Euler(body.lower*12f,p.chest*.4f,0);
                    }
                    chest.rotation=Quaternion.AngleAxis(p.yaw+p.chest,Vector3.up)*Quaternion.Euler(p.lower*8f,0,0)*chestRot;
                    Vector3 leftFoot=footL*scale+Vector3.up*ankleY,rightFoot=footR*scale+Vector3.up*ankleY;
                    Solve(animator,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,leftFoot,leftFoot+Quaternion.AngleAxis(yawL,Vector3.up)*Vector3.forward*.7f+Vector3.up*.35f);
                    Solve(animator,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,rightFoot,rightFoot+Quaternion.AngleAxis(yawR,Vector3.up)*Vector3.forward*.7f+Vector3.up*.35f);
                    lf.rotation=Quaternion.AngleAxis(yawL,Vector3.up)*lfRot;rf.rotation=Quaternion.AngleAxis(yawR,Vector3.up)*rfRot;
                    Vector3 bodyShift=support+pelvisFrame*body.hip+Vector3.down*body.lower*.6f;
                    Vector3 leftHand=(bodyShift+upperFrame*hands.lh)*scale,rightHand=(bodyShift+upperFrame*hands.rh)*scale;
                    Solve(animator,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,leftHand,(bodyShift+upperFrame*V(-.55f,.90f,-.1f))*scale);
                    Solve(animator,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,rightHand,(bodyShift+upperFrame*V(.55f,.90f,-.1f))*scale);
                    p.ln=upperFrame*hands.ln;p.rn=upperFrame*hands.rn;
                    p.leftCurl=hands.leftCurl;p.rightCurl=hands.rightCurl;
                }
                else
                {
                    hips.position=hipBase+(p.hip+Vector3.down*p.lower)*scale;
                    hips.rotation=Quaternion.AngleAxis(p.yaw,Vector3.up)*hipRot;
                    chest.rotation=Quaternion.AngleAxis(p.yaw+p.chest,Vector3.up)*chestRot;
                    Vector3 a=p.lf*scale+Vector3.up*ankleY, b=p.rf*scale+Vector3.up*ankleY;
                    Vector3 facing=Quaternion.AngleAxis(p.yaw,Vector3.up)*Vector3.forward;
                    Solve(animator,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,a,a+facing*.7f+Vector3.up*.35f);
                    Solve(animator,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,b,b+facing*.7f+Vector3.up*.35f);
                    lf.rotation=Quaternion.AngleAxis(p.yaw*.7f,Vector3.up)*lfRot;
                    rf.rotation=Quaternion.AngleAxis(p.yaw*.7f,Vector3.up)*rfRot;
                    Solve(animator,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,p.lh*scale,V(-.55f,.90f,-.10f)*scale);
                    Solve(animator,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,p.rh*scale,V(.55f,.90f,-.10f)*scale);
                }
                SmoothUpperArm(animator,true,leftState);
                SmoothUpperArm(animator,false,rightState);
                SetHand(animator,true,p.ln,p.leftCurl,lo,leftNeutral,leftState,ref maxWristBend,ref maxWristTwist);
                SetHand(animator,false,p.rn,p.rightCurl,ro,rightNeutral,rightState,ref maxWristBend,ref maxWristTwist);
                foreach(var finger in fingerShapes)
                    finger.bone.localRotation=Quaternion.Slerp(finger.open,finger.closed,finger.left?p.leftCurl:p.rightCurl);
                foreach(bool isLeft in new[]{true,false})
                {
                    var thigh=animator.GetBoneTransform(isLeft?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
                    var knee=animator.GetBoneTransform(isLeft?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                    var ankle=animator.GetBoneTransform(isLeft?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                    maxKneeFlexion=Mathf.Max(maxKneeFlexion,Vector3.Angle(knee.position-thigh.position,ankle.position-knee.position));
                }
                skin.BakeMesh(groundMesh);groundMesh.GetVertices(groundVertices);
                float sole=float.PositiveInfinity;var matrix=skin.transform.localToWorldMatrix;
                foreach(var vertex in groundVertices)sole=Mathf.Min(sole,matrix.MultiplyPoint3x4(vertex).y);
                hips.position+=Vector3.up*(.004f-sole);
                if(previous!=null)
                    for(int i=0;i<bones.Length;i++)
                    {
                        float delta=Quaternion.Angle(previous[i],bones[i].localRotation);
                        maxBoneStep=Mathf.Max(maxBoneStep,delta);
                        if(delta>15)jumps.Add($"{t:F3}s {bones[i].name}: {delta:F2} degrees");
                    }
                previous=bones.Select(bone=>bone.localRotation).ToArray();
                for(int i=0;i<bones.Length;i++)
                {
                    Vector3 pos=bones[i].localPosition; Quaternion q=bones[i].localRotation;
                    float[] values={pos.x,pos.y,pos.z,q.x,q.y,q.z,q.w};
                    for(int j=0;j<7;j++)keys[i*7+j].Add(new Keyframe(t,values[j]));
                }
            }
            Object.DestroyImmediate(groundMesh);
            var clip=new AnimationClip{name=clipName,frameRate=Fps,wrapMode=WrapMode.Once};
            string[] props={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            var bindings=new List<EditorCurveBinding>(); var curves=new List<AnimationCurve>();
            for(int i=0;i<keys.Length;i++)
            {
                bool constant=keys[i].All(k=>Mathf.Abs(k.value-keys[i][0].value)<.00001f);
                var values=constant?new[]{keys[i][0],keys[i][keys[i].Count-1]}:SilatFoundationAnimationBuilder.Reduce(keys[i]).ToArray();
                var curve=new AnimationCurve(values);
                for(int k=0;k<curve.length;k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
                }
                bindings.Add(EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(bones[i/7],root.transform),typeof(Transform),props[i%7]));
                curves.Add(curve);
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            clip.EnsureQuaternionContinuity();
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(existing){EditorUtility.CopySerialized(clip,existing);Object.DestroyImmediate(clip);clip=existing;EditorUtility.SetDirty(clip);}
            else AssetDatabase.CreateAsset(clip,clipPath);
            AssetDatabase.SaveAssets();
            File.WriteAllText(output+"/validation.txt",$"Samples: {duration*Fps+1}\nMaximum wrist bend from anatomical neutral: {maxWristBend:F2} degrees (limit 55 open / 22 fist)\nMaximum wrist axial twist from neutral: {maxWristTwist:F2} degrees (limit 45)\nMaximum local joint change in one 30fps sample: {maxBoneStep:F2} degrees\nMaximum knee flexion (0 = straight): {maxKneeFlexion:F2} degrees\nVisual review of hands, feet and self-intersections still required.\n");
            File.WriteAllLines(output+"/jumps.txt",jumps);
            File.WriteAllText(output+"/source.txt","Visual study: Tutorial Jurus Tunggal IPSI | Jurus 1, Aktipis22\nhttps://www.youtube.com/watch?v=YkBll6QF1_s\nHand-authored approximation for the current coach. Not motion capture.\n28 seconds including standing lead-in/out; 30 fps bone animation.\nOriginal training routine is retained pending preview review.\n");
            if(sourceText!=null)File.WriteAllText(output+"/source.txt",sourceText);
            StartRender(root,animator,clip,output,duration);
            Selection.activeObject=clip;
        }
        catch {Object.DestroyImmediate(root);throw;}
    }

    static Pose At(float t,Pose[] poses)
    {
        for(int i=1;i<poses.Length;i++)
        {
            if(t>poses[i].t)continue;
            Pose a=poses[i-1], b=poses[i];
            float u=Mathf.InverseLerp(a.t,b.t,t);
            u=u*u*u*(u*(u*6-15)+10); // zero acceleration at held key poses
            return P(t,Mathf.Lerp(a.lower,b.lower,u),Vector3.Lerp(a.hip,b.hip,u),
                Vector3.Lerp(a.lf,b.lf,u),Vector3.Lerp(a.rf,b.rf,u),Vector3.Lerp(a.lh,b.lh,u),Vector3.Lerp(a.rh,b.rh,u),
                Mathf.LerpAngle(a.yaw,b.yaw,u),Mathf.LerpAngle(a.chest,b.chest,u),Mathf.Lerp(a.leftCurl,b.leftCurl,u),Mathf.Lerp(a.rightCurl,b.rightCurl,u),
                Vector3.Slerp(a.ln,b.ln,u),Vector3.Slerp(a.rn,b.rn,u));
        }
        return poses[poses.Length-1];
    }
    // Monotone cubic tangents preserve flow through intermediate key poses,
    // without overshooting limb targets or forcing a stop at every waypoint.
    static float FlowValue(float previous,float a,float b,float next,float previousTime,float ta,float tb,float nextTime,float u)
    {
        float slope=(b-a)/Mathf.Max(.001f,tb-ta);
        float before=(a-previous)/Mathf.Max(.001f,ta-previousTime),after=(next-b)/Mathf.Max(.001f,nextTime-tb);
        float m0=before*slope>0?Mathf.Sign(slope)*Mathf.Min(Mathf.Abs((before+slope)*.5f),3*Mathf.Abs(slope)):0;
        float m1=after*slope>0?Mathf.Sign(slope)*Mathf.Min(Mathf.Abs((after+slope)*.5f),3*Mathf.Abs(slope)):0;
        float u2=u*u,u3=u2*u,dt=tb-ta;
        return (2*u3-3*u2+1)*a+(u3-2*u2+u)*dt*m0+(-2*u3+3*u2)*b+(u3-u2)*dt*m1;
    }
    static Vector3 FlowVector(Vector3 prev,Vector3 a,Vector3 b,Vector3 next,float tp,float ta,float tb,float tn,float u)
        =>new Vector3(FlowValue(prev.x,a.x,b.x,next.x,tp,ta,tb,tn,u),FlowValue(prev.y,a.y,b.y,next.y,tp,ta,tb,tn,u),FlowValue(prev.z,a.z,b.z,next.z,tp,ta,tb,tn,u));
    static Pose FlowPose(float t,Pose[] poses)
    {
        for(int i=1;i<poses.Length;i++)
        {
            if(t>poses[i].t)continue;
            Pose a=poses[i-1],b=poses[i],prev=poses[Mathf.Max(0,i-2)],next=poses[Mathf.Min(poses.Length-1,i+1)];
            float u=Mathf.InverseLerp(a.t,b.t,t),ease=Mathf.SmoothStep(0,1,u);
            return P(t,FlowValue(prev.lower,a.lower,b.lower,next.lower,prev.t,a.t,b.t,next.t,u),
                FlowVector(prev.hip,a.hip,b.hip,next.hip,prev.t,a.t,b.t,next.t,u),Vector3.Lerp(a.lf,b.lf,ease),Vector3.Lerp(a.rf,b.rf,ease),
                FlowVector(prev.lh,a.lh,b.lh,next.lh,prev.t,a.t,b.t,next.t,u),FlowVector(prev.rh,a.rh,b.rh,next.rh,prev.t,a.t,b.t,next.t,u),
                FlowValue(prev.yaw,a.yaw,b.yaw,next.yaw,prev.t,a.t,b.t,next.t,u),FlowValue(prev.chest,a.chest,b.chest,next.chest,prev.t,a.t,b.t,next.t,u),
                Mathf.Lerp(a.leftCurl,b.leftCurl,ease),Mathf.Lerp(a.rightCurl,b.rightCurl,ease),Vector3.Slerp(a.ln,b.ln,ease),Vector3.Slerp(a.rn,b.rn,ease));
        }
        return poses[poses.Length-1];
    }
    static void FlowFeet(float t,Pose[] poses,out Vector3 left,out Vector3 right,out float leftYaw,out float rightYaw)
    {
        int i=1;while(i<poses.Length-1&&t>poses[i].t)i++;
        Pose a=poses[i-1],b=poses[i];float u=Mathf.InverseLerp(a.t,b.t,t);
        Vector3 al=Quaternion.Euler(0,a.yaw,0)*a.lf,ar=Quaternion.Euler(0,a.yaw,0)*a.rf;
        Vector3 bl=Quaternion.Euler(0,b.yaw,0)*b.lf,br=Quaternion.Euler(0,b.yaw,0)*b.rf;
        bool leftFirst=Vector3.Distance(al,bl)>Vector3.Distance(ar,br);
        // One foot moves while the other supports, with brief double support.
        float lp=Mathf.Clamp01((u-(leftFirst?0:.45f))/.55f),rp=Mathf.Clamp01((u-(leftFirst?.45f:0))/.55f);
        float le=Mathf.SmoothStep(0,1,lp),re=Mathf.SmoothStep(0,1,rp);
        left=Vector3.Lerp(al,bl,le);right=Vector3.Lerp(ar,br,re);
        left.y+=Mathf.Pow(Mathf.Sin(lp*Mathf.PI),2)*Mathf.Min(.065f,Vector3.Distance(al,bl)*.22f);
        right.y+=Mathf.Pow(Mathf.Sin(rp*Mathf.PI),2)*Mathf.Min(.065f,Vector3.Distance(ar,br)*.22f);
        leftYaw=Mathf.LerpAngle(a.yaw,b.yaw,le);rightYaw=Mathf.LerpAngle(a.yaw,b.yaw,re);
    }
    static void Solve(Animator a,HumanBodyBones u,HumanBodyBones l,HumanBodyBones e,Vector3 target,Vector3 pole)
        =>SilatFoundationAnimationBuilder.Solve(a,u,l,e,target,pole);
    static Quaternion NeutralHand(Animator a,bool left)
    {
        var hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var arm=a.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
        return Quaternion.Inverse(arm.rotation)*hand.rotation;
    }
    static void RestoreBindPose(GameObject root)
    {
        var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name.Contains("Skin"));
        var matrices=new Dictionary<Transform,Matrix4x4>();
        var bindings=skin.sharedMesh.bindposes;
        for(int i=0;i<skin.bones.Length;i++)
            if(skin.bones[i])matrices[skin.bones[i]]=skin.transform.localToWorldMatrix*bindings[i].inverse;
        foreach(var pair in matrices)
        {
            Matrix4x4 parent=pair.Key.parent && matrices.ContainsKey(pair.Key.parent)?matrices[pair.Key.parent]:pair.Key.parent.localToWorldMatrix;
            Matrix4x4 local=parent.inverse*pair.Value;
            pair.Key.localPosition=local.GetColumn(3);
            pair.Key.localRotation=local.rotation;
        }
    }
    static void SmoothUpperArm(Animator a,bool left,HandState state)
    {
        var arm=a.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
        if(state.armInitialized)arm.localRotation=Quaternion.RotateTowards(state.upperLocal,arm.localRotation,state.armSpeed/Fps);
        state.upperLocal=arm.localRotation;
    }
    static FingerShape[] BuildFingerShapes(Animator animator,bool explicitFist=false)
    {
        var fingers=new List<FingerShape>();
        foreach(HumanBodyBones id in Enum.GetValues(typeof(HumanBodyBones)))
        {
            string name=id.ToString();
            if(!new[]{"Thumb","Index","Middle","Ring","Little"}.Any(name.Contains))continue;
            var bone=animator.GetBoneTransform(id);if(!bone)continue;
            fingers.Add(new FingerShape{bone=bone,open=bone.localRotation,left=name.StartsWith("Left")});
        }
        // Let the configured Humanoid Avatar define each finger's flexion and
        // thumb opposition axes instead of guessing a shared world rotation axis.
        using(var handler=new HumanPoseHandler(animator.avatar,animator.transform))
        {
            var pose=new HumanPose();handler.GetHumanPose(ref pose);
            // Ambiguous gestures use a relaxed, fingers-together open palm.
            // Keep only fists that are unambiguous in the reference frames.
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                string name=HumanTrait.MuscleName[i];
                if(!new[]{"Thumb","Index","Middle","Ring","Little"}.Any(name.Contains))continue;
                if(name.Contains("Stretched"))pose.muscles[i]=name.Contains("Thumb")?.35f:1f;
                if(name.Contains("Spread"))pose.muscles[i]=name.Contains("Thumb")?-.1f:-.35f;
            }
            handler.SetHumanPose(ref pose);
            for(int i=0;i<fingers.Count;i++)
            {
                var finger=fingers[i];finger.open=finger.bone.localRotation;fingers[i]=finger;
            }
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                string name=HumanTrait.MuscleName[i];
                if(!new[]{"Thumb","Index","Middle","Ring","Little"}.Any(name.Contains))continue;
                if(name.Contains("Stretched"))pose.muscles[i]=name.Contains("Thumb")?(explicitFist?-.8f:-.55f):-.85f;
                if(name.Contains("Spread"))pose.muscles[i]=0;
            }
            handler.SetHumanPose(ref pose);
            for(int i=0;i<fingers.Count;i++)
            {
                var finger=fingers[i];finger.closed=finger.bone.localRotation;fingers[i]=finger;
            }
        }
        if(explicitFist)
        {
            // Build the four-finger fist from the open shape on this skeleton.
            // Avatar muscle minima alone left the distal joints visibly extended.
            foreach(bool left in new[]{true,false})
            {
                foreach(var finger in fingers)if(finger.left==left)finger.bone.localRotation=finger.open;
                var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                var middle=animator.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
                var offset=SilatFoundationAnimationBuilder.PalmOffset(animator,left);
                Vector3 normal=(hand.rotation*Quaternion.Inverse(offset))*Vector3.forward;
                Vector3 direction=(middle.position-hand.position).normalized;
                Vector3 axis=Vector3.Cross(direction,normal).normalized;
                foreach(string digit in new[]{"Index","Middle","Ring","Little"})
                {
                    var chain=new[]{"Proximal","Intermediate","Distal"};float[] angles={80,95,65};
                    for(int j=0;j<3;j++)
                    {
                        var id=(HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),(left?"Left":"Right")+digit+chain[j]);
                        var bone=animator.GetBoneTransform(id);if(!bone)continue;
                        bone.rotation=Quaternion.AngleAxis(angles[j],axis)*bone.rotation;
                    }
                }
                for(int i=0;i<fingers.Count;i++)
                {
                    var finger=fingers[i];if(finger.left!=left||finger.bone.name.ToLowerInvariant().Contains("thumb"))continue;
                    finger.closed=finger.bone.localRotation;fingers[i]=finger;
                }
            }
        }
        return fingers.ToArray();
    }
    static void SetHand(Animator a,bool left,Vector3 normal,float curl,Quaternion offset,Quaternion bindRelative,HandState state,
        ref float maxBend,ref float maxTwist)
    {
        var hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var forearm=a.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
        Vector3 axis=(hand.position-forearm.position).normalized;
        Quaternion neutral=forearm.rotation*bindRelative;
        Vector3 neutralNormal=neutral*Quaternion.Inverse(offset)*Vector3.forward;
        Vector3 requestedNormal=Vector3.ProjectOnPlane(normal,axis);
        if(requestedNormal.sqrMagnitude>.001f)
        {
            // Palm turnover belongs mainly to forearm pronation/supination.
            float roll=Vector3.SignedAngle(Vector3.ProjectOnPlane(neutralNormal,axis),requestedNormal,axis);
            state.roll=Mathf.MoveTowards(state.roll,Mathf.Clamp(roll*.8f,-75,75),state.rollSpeed/Fps);
        }
        forearm.rotation=Quaternion.AngleAxis(state.roll,axis)*forearm.rotation;
        if(state.armInitialized)forearm.localRotation=Quaternion.RotateTowards(state.forearmLocal,forearm.localRotation,state.armSpeed/Fps);
        state.forearmLocal=forearm.localRotation;state.armInitialized=true;
        axis=(hand.position-forearm.position).normalized;
        neutral=forearm.rotation*bindRelative;
        float bendLimit=Mathf.Lerp(55,22,curl);
        float raise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1.10f,hand.position.y));
        Vector3 desiredFingers=Vector3.Slerp(axis,Vector3.up,raise);
        Vector3 fingers=Vector3.RotateTowards(axis,Vector3.Slerp(desiredFingers,axis,curl),bendLimit*Mathf.Deg2Rad,0).normalized;
        Vector3 palmNormal=Vector3.ProjectOnPlane(normal,fingers).normalized;
        if(palmNormal.sqrMagnitude<.001f)palmNormal=Vector3.ProjectOnPlane(neutralNormal,fingers).normalized;
        Quaternion desired=Quaternion.LookRotation(palmNormal,fingers)*offset;
        Quaternion delta=Quaternion.Inverse(neutral)*desired;
        Vector3 localFingerAxis=Quaternion.Inverse(offset)*Vector3.up;
        Quaternion constrained=LimitWrist(delta,localFingerAxis,bendLimit);
        Quaternion desiredLocal=bindRelative*constrained;
        if(!state.initialized){state.local=bindRelative;state.initialized=true;}
        // Frame continuity takes precedence when the requested palm frame passes
        // a singularity; limit the transition as well as the anatomical angle.
        state.local=Quaternion.RotateTowards(state.local,desiredLocal,state.wristSpeed/Fps);
        constrained=LimitWrist(Quaternion.Inverse(bindRelative)*state.local,localFingerAxis,bendLimit);
        state.local=bindRelative*constrained;
        hand.localRotation=state.local;
        DecomposeWrist(constrained,localFingerAxis,out var finalSwing,out float finalTwist);
        maxBend=Mathf.Max(maxBend,Quaternion.Angle(Quaternion.identity,finalSwing));
        maxTwist=Mathf.Max(maxTwist,Mathf.Abs(finalTwist));
    }
    static void DecomposeWrist(Quaternion delta,Vector3 localFingerAxis,out Quaternion swing,out float angle)
    {
        Vector3 vector=Vector3.Project(new Vector3(delta.x,delta.y,delta.z),localFingerAxis);
        Quaternion twist=new Quaternion(vector.x,vector.y,vector.z,delta.w).normalized;
        swing=delta*Quaternion.Inverse(twist);
        angle=Mathf.DeltaAngle(0,2*Mathf.Atan2(Vector3.Dot(new Vector3(twist.x,twist.y,twist.z),localFingerAxis),twist.w)*Mathf.Rad2Deg);
    }
    static Quaternion LimitWrist(Quaternion delta,Vector3 axis,float bendLimit)
    {
        DecomposeWrist(delta,axis,out var swing,out float angle);
        return Quaternion.RotateTowards(Quaternion.identity,swing,bendLimit)*Quaternion.AngleAxis(Mathf.Clamp(angle,-45,45),axis);
    }

    static void StartRender(GameObject root,Animator animator,AnimationClip clip,string output,float duration)
    {
        const int layer=31, width=640,height=640;
        foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
        foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
        // Edit-mode skinned renderers can retain the previous GPU skinning pose.
        // Bake explicit mesh snapshots so the preview shows the sampled clip.
        var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>();
        var meshes=new List<Mesh>();
        foreach(var skin in skins)
        {
            var proxy=new GameObject("Baked motion preview");proxy.transform.SetParent(skin.transform,false);proxy.layer=layer;
            var mesh=new Mesh();meshes.Add(mesh);
            proxy.AddComponent<MeshFilter>().sharedMesh=mesh;
            proxy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
            skin.enabled=false;
        }
        animator.runtimeAnimatorController=null;animator.avatar=null;animator.enabled=false;
        var cameraObject=new GameObject("Jurus Preview Camera"){hideFlags=HideFlags.HideAndDontSave};
        var camera=cameraObject.AddComponent<Camera>();camera.cullingMask=1<<layer;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.055f,.075f);
        camera.transform.position=V(2.8f,1.8f,5.3f);camera.transform.LookAt(V(0,.95f,0));
        camera.orthographic=true;camera.orthographicSize=1.3f;camera.enabled=false;
        var lightObject=new GameObject("Jurus Preview Key Light"){hideFlags=HideFlags.HideAndDontSave};
        var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.cullingMask=1<<layer;
        light.transform.rotation=Quaternion.Euler(35,-25,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.hideFlags=HideFlags.HideAndDontSave;floor.layer=layer;floor.transform.localScale=Vector3.one*.5f;
        var mat=new Material(Shader.Find("Standard")){color=new Color(.14f,.18f,.20f)};
        floor.GetComponent<Renderer>().sharedMaterial=mat;
        var target=new RenderTexture(width,height,24); camera.targetTexture=target;
        var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
        var closeTarget=new RenderTexture(320,320,24);
        var closePixels=new Texture2D(320,320,TextureFormat.RGB24,false);
        var composite=new Texture2D(960,640,TextureFormat.RGB24,false);
        var hands=new[]{root.GetComponentsInChildren<Transform>().First(t=>t.name=="LeftHand"),root.GetComponentsInChildren<Transform>().First(t=>t.name=="RightHand")};
        int frame=0;
        EditorApplication.CallbackFunction render=null;
        Action cleanup=()=>
        {
            EditorApplication.update-=render;
            camera.targetTexture=null;
            foreach(var o in new Object[]{pixels,target,closeTarget,closePixels,composite,mat,floor,lightObject,cameraObject,root})if(o)Object.DestroyImmediate(o);
            foreach(var mesh in meshes)Object.DestroyImmediate(mesh);
        };
        render=()=>
        {
            try
            {
                // Bound work per editor update so Unity continues to repaint.
                for(int batch=0;batch<3 && frame<=duration*PreviewFps;batch++,frame++)
                {
                    clip.SampleAnimation(root,frame/(float)PreviewFps);
                    for(int i=0;i<skins.Length;i++)skins[i].BakeMesh(meshes[i]);
                    camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();RenderTexture.active=old;
                    composite.SetPixels(0,0,width,height,pixels.GetPixels());
                    Vector3 mainPosition=camera.transform.position;Quaternion mainRotation=camera.transform.rotation;
                    camera.targetTexture=closeTarget;camera.orthographicSize=.24f;
                    for(int h=0;h<hands.Length;h++)
                    {
                        Vector3 focus=hands[h].position;
                        camera.transform.position=focus+V(.30f,.16f,.60f);camera.transform.LookAt(focus);
                        camera.Render();RenderTexture.active=closeTarget;
                        closePixels.ReadPixels(new Rect(0,0,320,320),0,0);closePixels.Apply();RenderTexture.active=old;
                        composite.SetPixels(640,h==0?320:0,320,320,closePixels.GetPixels());
                    }
                    camera.targetTexture=target;camera.orthographicSize=1.3f;camera.transform.SetPositionAndRotation(mainPosition,mainRotation);
                    composite.Apply();
                    File.WriteAllBytes(output+"/frame_"+frame.ToString("D4")+".png",composite.EncodeToPNG());
                }
                if(frame<=duration*PreviewFps)return;
                File.WriteAllText(output+"/status.txt",$"SUCCESS: {duration:0.0}s AnimationClip and {frame} preview frames generated. No scene or training routine changed.");
                Debug.Log($"{clip.name} generated. Preview frames: {output}. Original routine retained.");
                cleanup();
            }
            catch(Exception e){File.WriteAllText(output+"/status.txt",e.ToString());cleanup();Debug.LogException(e);}
        };
        File.WriteAllText(output+"/status.txt","Rendering preview frames...");
        EditorApplication.update+=render;
    }
}
