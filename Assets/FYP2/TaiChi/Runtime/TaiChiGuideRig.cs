using System.Collections.Generic;
using FYP2.Shared;
using UnityEngine;

namespace FYP2.TaiChi
{
    // Procedural mirrored teaching motion. It demonstrates the body; only hands are scored.
    public sealed class TaiChiGuideRig : MonoBehaviour
    {
        public Transform viewLeftUpperArm,viewLeftForearm,viewLeftHand;
        public Transform viewRightUpperArm,viewRightForearm,viewRightHand;
        public float referenceHeight=1.55f,demonstrationScale=1;
        public bool IsConfigured=>viewLeftUpperArm&&viewLeftForearm&&viewLeftHand&&viewRightUpperArm&&viewRightForearm&&viewRightHand;
        public bool BodyConfigured=>bodyReady;
        public float CurrentWeightShift=>shift;
        public Transform DemonstrationLeftFoot=>leftFoot;
        public Transform DemonstrationRightFoot=>rightFoot;
        public bool LeftFootPlanted=>appliedFrame.leftPlanted;
        public bool RightFootPlanted=>appliedFrame.rightPlanted;
        public TaiChiRoutine.Frame AppliedFrame=>appliedFrame;
        public Vector3 LeftFootGoal=>FootTarget(appliedFrame.leftFoot,leftFootRest,appliedFrame.leftFootPitch);
        public Vector3 RightFootGoal=>FootTarget(appliedFrame.rightFoot,rightFootRest,appliedFrame.rightFootPitch);
        public float KneeFlexionDegrees=>bodyReady?Mathf.Max(KneeBend(leftThigh,leftShin,leftFoot),KneeBend(rightThigh,rightShin,rightFoot)):0;
        TaiChiPose pose;
        Vector3 leftGoal,rightGoal;
        float shift,drop,armRise;
        bool dynamicMotion,initialized,bodyReady;
        Transform hips,spine,chest,neck,head,leftShoulder,rightShoulder,leftThigh,leftShin,leftFoot,rightThigh,rightShin,rightFoot;
        Vector3 hipsRest,leftFootRest,rightFootRest;
        Quaternion leftFootRestRotation,rightFootRestRotation;
        SessionFlow flow;
        TaiChiRoutine.Frame requestedFrame,appliedFrame,preparationFrom;
        bool hasFrame,preparing,wasPreparing;
        int lesson=-1;
        float preparationProgress,lastPreparationProgress,bodyYaw;
        LineRenderer leftFootCue,rightFootCue;
        Material footCueMaterial;
        struct RestBone {public Transform bone;public Vector3 position;public Quaternion rotation;}
        readonly List<RestBone> rest=new List<RestBone>();
        public void ShowPose(TaiChiPose value){pose=value;dynamicMotion=false;}
        public void ShowMotion(Vector3 left,Vector3 right,float weightShift)
        {var f=TaiChiRoutine.Sample(0,1);f.left=left;f.right=right;f.pelvis.x=weightShift*.12f;ShowMotion(f,0,false,0);}
        public void ShowMotion(TaiChiRoutine.Frame frame,int lessonIndex,bool isPreparing,float progress)
        {
            if(isPreparing&&(!wasPreparing||lesson!=lessonIndex||progress<lastPreparationProgress))preparationFrom=hasFrame?appliedFrame:TaiChiRoutine.Sample(0,0);
            requestedFrame=frame;hasFrame=true;dynamicMotion=true;preparing=isPreparing;lesson=lessonIndex;preparationProgress=progress;
            wasPreparing=isPreparing;lastPreparationProgress=progress;
        }
        void Start()
        {
            if(!IsConfigured)return;
            Prepare();requestedFrame=appliedFrame=TaiChiRoutine.Sample(0,0);hasFrame=true;dynamicMotion=true;
            ApplyFrame(1);
        }
        Transform Bone(string name){foreach(var t in GetComponentsInChildren<Transform>())if(t.name==name)return t;return null;}
        void Prepare()
        {
            hips=Bone("Hips");spine=Bone("Spine");chest=Bone("Chest");neck=Bone("Neck");head=Bone("Head");
            leftShoulder=viewLeftUpperArm.parent;rightShoulder=viewRightUpperArm.parent;
            leftThigh=Bone("Thigh_L");leftShin=Bone("Shin_L");leftFoot=Bone("Foot_L");rightThigh=Bone("Thigh_R");rightShin=Bone("Shin_R");rightFoot=Bone("Foot_R");
            if(leftFoot&&rightFoot&&leftFoot.position.x>rightFoot.position.x)
            {var a=leftThigh;leftThigh=rightThigh;rightThigh=a;a=leftShin;leftShin=rightShin;rightShin=a;a=leftFoot;leftFoot=rightFoot;rightFoot=a;}
            bodyReady=hips&&spine&&chest&&neck&&head&&leftThigh&&leftShin&&leftFoot&&rightThigh&&rightShin&&rightFoot;
            if(bodyReady)
            {
                foreach(var t in new[]{hips,spine,chest,neck,head,leftShoulder,rightShoulder,viewLeftUpperArm,viewLeftForearm,viewLeftHand,viewRightUpperArm,viewRightForearm,viewRightHand,leftThigh,leftShin,leftFoot,rightThigh,rightShin,rightFoot})
                    rest.Add(new RestBone{bone=t,position=t.localPosition,rotation=t.localRotation});
                hipsRest=transform.InverseTransformPoint(hips.position);
                leftFootRest=transform.InverseTransformPoint(leftFoot.position);rightFootRest=transform.InverseTransformPoint(rightFoot.position);
                leftFootRestRotation=Quaternion.Inverse(transform.rotation)*leftFoot.rotation;
                rightFootRestRotation=Quaternion.Inverse(transform.rotation)*rightFoot.rotation;
            }
            var game=FindObjectOfType<TaiChiPracticeGame>();if(game)flow=game.flow;
            leftGoal=viewLeftHand.position;rightGoal=viewRightHand.position;initialized=true;
            footCueMaterial=new Material(Shader.Find("Sprites/Default"));leftFootCue=FootCue("Left step cue");rightFootCue=FootCue("Right step cue");
        }
        void LateUpdate()
        {
            if((!pose&&!dynamicMotion)||!IsConfigured)return;
            if(!initialized)Prepare();
            if(flow&&!flow.AcceptsGameplay)return;
            ApplyFrame(1-Mathf.Exp(-Time.deltaTime*4));
        }
        void ApplyFrame(float blend)
        {
            var f=hasFrame?requestedFrame:TaiChiRoutine.Sample(0,0);
            if(preparing)
            {
                float p=Mathf.Clamp01(preparationProgress);var destination=f;
                f.left=Vector3.Lerp(preparationFrom.left,destination.left,Mathf.SmoothStep(0,1,p));
                f.right=Vector3.Lerp(preparationFrom.right,destination.right,Mathf.SmoothStep(0,1,p));
                f.pelvis=Vector3.Lerp(preparationFrom.pelvis,destination.pelvis,Mathf.SmoothStep(0,1,p));
                f.drop=Mathf.Max(.06f,Mathf.Lerp(preparationFrom.drop,destination.drop,p));
                f.leftFootYaw=Mathf.Lerp(preparationFrom.leftFootYaw,destination.leftFootYaw,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.43f,p)));
                f.rightFootYaw=Mathf.Lerp(preparationFrom.rightFootYaw,destination.rightFootYaw,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.93f,p)));
                if(Vector3.Distance(preparationFrom.leftFoot,destination.leftFoot)>.015f||Mathf.Abs(preparationFrom.leftFootYaw-destination.leftFootYaw)>1)
                    TaiChiRoutine.MoveFoot(ref f,true,preparationFrom.leftFoot,destination.leftFoot,(preparationFrom.leftFoot+destination.leftFoot)*.5f,p,0,.48f,false);
                if(Vector3.Distance(preparationFrom.rightFoot,destination.rightFoot)>.015f||Mathf.Abs(preparationFrom.rightFootYaw-destination.rightFootYaw)>1)
                    TaiChiRoutine.MoveFoot(ref f,false,preparationFrom.rightFoot,destination.rightFoot,(preparationFrom.rightFoot+destination.rightFoot)*.5f,p,.50f,1,false);
            }
            appliedFrame=f;
            Vector3 left=dynamicMotion?f.left:pose.leftHand,right=dynamicMotion?f.right:pose.rightHand;
            shift=Mathf.Lerp(shift,f.weightShift,blend);
            armRise=Mathf.Lerp(armRise,Mathf.InverseLerp(-.62f,-.20f,(left.y+right.y)*.5f),blend);
            drop=Mathf.Lerp(drop,f.drop,blend);bodyYaw=Mathf.Lerp(bodyYaw,f.torsoYaw,blend);
            if(bodyReady)
            {
                // Reset the bind transforms before solving: no accumulated twisting or bone drift.
                foreach(var r in rest){r.bone.localPosition=r.position;r.bone.localRotation=r.rotation;}
                hips.position=transform.TransformPoint(hipsRest+new Vector3(f.pelvis.x,-drop,-f.pelvis.z));
                Rotate(hips,bodyYaw*.25f,transform.up);Rotate(spine,bodyYaw*.45f,transform.up);Rotate(chest,bodyYaw*.30f,transform.up);
                Rotate(neck,-bodyYaw*.15f,transform.up);Rotate(head,-bodyYaw*.20f,transform.up);
                // Shoulder blades support the rounded arms rather than a locked torso.
                Rotate(leftShoulder,armRise*3.5f,transform.forward);
                Rotate(rightShoulder,-armRise*3.5f,transform.forward);
                SolveLimb(leftThigh,leftShin,leftFoot,FootTarget(f.leftFoot,leftFootRest,f.leftFootPitch),-transform.forward);
                SolveLimb(rightThigh,rightShin,rightFoot,FootTarget(f.rightFoot,rightFootRest,f.rightFootPitch),-transform.forward);
                leftFoot.rotation=FootRotation(f.leftFootYaw,f.leftFootPitch,leftFootRestRotation);
                rightFoot.rotation=FootRotation(f.rightFootYaw,f.rightFootPitch,rightFootRestRotation);
                DrawFootCue(leftFootCue,leftFoot,f.leftPlanted);DrawFootCue(rightFootCue,rightFoot,f.rightPlanted);
            }
            leftGoal=Vector3.Lerp(leftGoal,Target(left),blend);rightGoal=Vector3.Lerp(rightGoal,Target(right),blend);
            SolveLimb(viewLeftUpperArm,viewLeftForearm,viewLeftHand,leftGoal,transform.TransformDirection(new Vector3(-.2f,-1,-.16f)));
            SolveLimb(viewRightUpperArm,viewRightForearm,viewRightHand,rightGoal,transform.TransformDirection(new Vector3(.2f,-1,-.16f)));
            // Small wrist articulation keeps the palms from looking welded to the forearms.
            Rotate(viewLeftHand,8f-armRise*15,transform.right);Rotate(viewRightHand,8f-armRise*15,transform.right);
            Rotate(viewLeftHand,-shift*9,viewLeftHand.position-viewLeftForearm.position);
            Rotate(viewRightHand,-shift*9,viewRightHand.position-viewRightForearm.position);
        }
        Vector3 FootTarget(Vector3 foot,Vector3 baseline,float pitch)
        {
            float s=Mathf.Sin(pitch*Mathf.Deg2Rad),roll=Mathf.Max(0,s*.10f,-s*.18f);
            return transform.TransformPoint(new Vector3(foot.x,baseline.y+foot.y+roll,baseline.z-foot.z));
        }
        Quaternion FootRotation(float yaw,float pitch,Quaternion restRotation)=>Quaternion.AngleAxis(yaw,transform.up)*Quaternion.AngleAxis(pitch,transform.right)*transform.rotation*restRotation;
        LineRenderer FootCue(string name)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.positionCount=32;line.widthMultiplier=.004f;line.sharedMaterial=footCueMaterial;return line;
        }
        void DrawFootCue(LineRenderer cue,Transform foot,bool planted)
        {
            var center=foot.position-transform.forward*.045f;center.y=transform.position.y+.012f;
            for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32;cue.SetPosition(i,center+transform.right*(Mathf.Cos(a)*.085f)+transform.forward*(Mathf.Sin(a)*.14f));}
            cue.startColor=cue.endColor=planted?new Color(.32f,.72f,.62f,.45f):new Color(1,.72f,.20f,.95f);
        }
        void OnDestroy(){if(footCueMaterial)Destroy(footCueMaterial);}
        void Rotate(Transform bone,float angle,Vector3 axis){bone.rotation=Quaternion.AngleAxis(angle,axis)*bone.rotation;}
        Vector3 Target(Vector3 relative)=>transform.position+new Vector3(relative.x,referenceHeight+relative.y,-relative.z)*demonstrationScale;
        static float KneeBend(Transform thigh,Transform shin,Transform foot)=>180-Vector3.Angle(thigh.position-shin.position,foot.position-shin.position);
        internal static void SolveLimb(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 bendDirection)
        {
            Vector3 root=upper.position,direction=target-root;
            float a=Vector3.Distance(root,lower.position),b=Vector3.Distance(lower.position,end.position);
            if(a<.001f||b<.001f)return;
            float length=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);
            direction=direction.sqrMagnitude>.000001f?direction.normalized:(end.position-root).normalized;
            if(direction.sqrMagnitude<.001f)direction=upper.forward;
            target=root+direction*length;
            float along=(a*a-b*b+length*length)/(2*length),bend=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 pole=Vector3.ProjectOnPlane(bendDirection,direction).normalized;
            if(pole.sqrMagnitude<.001f)
                pole=Vector3.ProjectOnPlane(Mathf.Abs(direction.y)<.8f?Vector3.up:Vector3.right,direction).normalized;
            Vector3 joint=root+direction*along+pole*bend;
            upper.rotation=Quaternion.FromToRotation(lower.position-root,joint-root)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
    }
}
