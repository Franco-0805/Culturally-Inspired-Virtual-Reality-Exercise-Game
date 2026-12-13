using System.Linq;
using UnityEngine;
namespace FYP2.Dragon
{
    public sealed class DragonCrewRowing:MonoBehaviour
    {
        public DragonBoatFestival race;
        // Seats use +1 at local +Z (left when facing the +X bow), -1 at -Z.
        public int side=1;
        public float phaseOffset;
        public Transform paddle;
        public Vector3 TopGrip{get;private set;}
        public Vector3 LowerGrip{get;private set;}
        public float GripError{get;private set;}
        public float BladeOutboardDistance{get;private set;}
        Transform ownBoat,hips,spine,chest,head,leftShoulder,rightShoulder,leftUpper,leftFore,leftHand,rightUpper,rightFore,rightHand;
        Transform[] bones;Quaternion[] restRotations;Vector3 hipsRest;
        readonly Transform[] thighs=new Transform[2],shins=new Transform[2],feet=new Transform[2];
        readonly Vector3[] plantedFeet=new Vector3[2];readonly Quaternion[] plantedRotations=new Quaternion[2];
        void Start()
        {
            bones=GetComponentsInChildren<Transform>(true).Where(t=>t!=transform).ToArray();
            restRotations=bones.Select(t=>t.localRotation).ToArray();
            Transform Bone(string name)=>bones.FirstOrDefault(t=>t.name==name);
            ownBoat=GetComponentsInParent<Transform>().FirstOrDefault(t=>t.name.StartsWith("Rival team ")||t.name=="Player racing dragon boat");
            hips=Bone("Hips");spine=Bone("Spine");chest=Bone("Chest");head=Bone("Head");
            leftShoulder=Bone("Shoulder_L");rightShoulder=Bone("Shoulder_R");
            leftUpper=Bone("UpperArm_L");leftFore=Bone("Forearm_L");leftHand=Bone("Hand_L");
            rightUpper=Bone("UpperArm_R");rightFore=Bone("Forearm_R");rightHand=Bone("Hand_R");
            if(!hips||!ownBoat)return;
            hipsRest=hips.localPosition;
            for(int i=0;i<2;i++)
            {
                string suffix=i==0?"L":"R";thighs[i]=Bone("Thigh_"+suffix);shins[i]=Bone("Shin_"+suffix);feet[i]=Bone("Foot_"+suffix);
                if(!feet[i])continue;
                plantedFeet[i]=ownBoat.InverseTransformPoint(feet[i].position);
                plantedRotations[i]=Quaternion.Inverse(ownBoat.rotation)*feet[i].rotation;
            }
        }
        void LateUpdate()
        {
            if(!hips||!ownBoat||!race||!leftHand||!rightHand||!paddle)return;
            // Start from the authored seated pose so IK never accumulates twist.
            for(int i=0;i<bones.Length;i++)bones[i].localRotation=restRotations[i];
            hips.localPosition=hipsRest;
            float angle=Mathf.Repeat(race.CrewBeatPhase+phaseOffset,1)*Mathf.PI*2;
            float reach=Mathf.Cos(angle),recovery=Mathf.Max(0,-Mathf.Sin(angle));
            Vector3 forward=ownBoat.right,up=ownBoat.up,lateral=ownBoat.forward,outward=lateral*side;
            // Hinge at the catch, open the trunk on the drive, then recover above water.
            hips.position+=forward*(reach*.022f)+up*(recovery*.004f);
            Rotate(hips,lateral,-(2+reach*5));
            Rotate(spine,lateral,-(3+reach*7));
            Rotate(chest,lateral,-(1+reach*3));
            Rotate(chest,up,side*(3+Mathf.Sin(angle)*6));
            Rotate(head,lateral,(2+reach*5));
            Protract(leftShoulder,leftUpper,forward,up,5+reach*3);
            Protract(rightShoulder,rightUpper,forward,up,5+reach*3);
            TopGrip=hips.position+forward*(.34f+reach*.16f)+outward*.18f+up*(.59f+recovery*.14f);
            LowerGrip=TopGrip+outward*.24f-up*.34f;
            Vector3 shaft=(TopGrip-LowerGrip).normalized;
            paddle.SetPositionAndRotation(TopGrip-shaft*.28f,Quaternion.LookRotation(Vector3.ProjectOnPlane(forward,shaft).normalized,shaft));
            bool leftOutside=Vector3.Dot(leftUpper.position-rightUpper.position,outward)>0;
            Vector3 outsidePole=hips.position+outward*.68f+forward*.22f+up*.46f;
            Vector3 insidePole=hips.position-outward*.28f+forward*.42f+up*.61f;
            const float palmOffset=.065f;
            Vector3 lowerWrist=LowerGrip-shaft*palmOffset,topWrist=TopGrip+shaft*palmOffset;
            Solve(leftUpper,leftFore,leftHand,leftOutside?lowerWrist:topWrist,leftOutside?outsidePole:insidePole);
            Solve(rightUpper,rightFore,rightHand,leftOutside?topWrist:lowerWrist,leftOutside?insidePole:outsidePole);
            OrientPalm(leftHand,leftOutside?shaft:-shaft,forward);OrientPalm(rightHand,leftOutside?-shaft:shaft,forward);
            // Counter-solve the legs to keep the fitted shoes planted inside the hull.
            for(int i=0;i<2;i++)if(feet[i])
            {
                Solve(thighs[i],shins[i],feet[i],ownBoat.TransformPoint(plantedFeet[i]),thighs[i].position+forward+up*.3f);
                feet[i].rotation=ownBoat.rotation*plantedRotations[i];
            }
            GripError=Mathf.Max(Vector3.Distance(leftHand.position+(leftOutside?shaft:-shaft)*palmOffset,leftOutside?LowerGrip:TopGrip),Vector3.Distance(rightHand.position+(leftOutside?-shaft:shaft)*palmOffset,leftOutside?TopGrip:LowerGrip));
            BladeOutboardDistance=Vector3.Dot(paddle.TransformPoint(new Vector3(0,-.86f,0))-ownBoat.position,outward);
        }
        static void Rotate(Transform bone,Vector3 axis,float degrees){if(bone)bone.rotation=Quaternion.AngleAxis(degrees,axis)*bone.rotation;}
        static void Protract(Transform shoulder,Transform upper,Vector3 forward,Vector3 up,float degrees)
        {
            if(!shoulder||!upper)return;
            float sign=Mathf.Sign(Vector3.Dot(Vector3.Cross(up,upper.position-shoulder.position),forward));
            Rotate(shoulder,up,degrees*sign);
        }
        static void OrientPalm(Transform hand,Vector3 fingers,Vector3 forward){hand.rotation=Quaternion.LookRotation(forward,fingers);}
        static void Solve(Transform upper,Transform fore,Transform hand,Vector3 target,Vector3 pole)
        {
            if(!upper||!fore||!hand)return;
            float a=Vector3.Distance(upper.position,fore.position),b=Vector3.Distance(fore.position,hand.position);
            Vector3 delta=target-upper.position;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);Vector3 direction=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(pole-upper.position,direction).normalized;if(bend.sqrMagnitude<.01f)bend=Vector3.up;
            float along=(a*a-b*b+distance*distance)/(2*distance),across=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 elbow=upper.position+direction*along+bend*across;
            upper.rotation=Quaternion.FromToRotation(fore.position-upper.position,elbow-upper.position)*upper.rotation;
            fore.rotation=Quaternion.FromToRotation(hand.position-fore.position,upper.position+direction*distance-fore.position)*fore.rotation;
        }
    }
}
