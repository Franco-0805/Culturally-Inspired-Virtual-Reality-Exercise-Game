using System.Linq;
using UnityEngine;
namespace FYP2.Dragon
{
    public sealed class DragonCrewRowing:MonoBehaviour
    {
        public DragonBoatFestival race;
        // Setup seats use +1 at local +Z (left when facing the +X bow), -1 at -Z.
        public int side=1;
        public float phaseOffset;
        public Transform paddle;
        public Vector3 TopGrip{get;private set;}
        public Vector3 LowerGrip{get;private set;}
        public float GripError{get;private set;}
        public float BladeOutboardDistance{get;private set;}
        Transform ownBoat,hips,spine,leftUpper,leftFore,leftHand,rightUpper,rightFore,rightHand;
        Quaternion spineRest;
        void Start()
        {
            Transform Bone(string name)=>GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
            ownBoat=GetComponentsInParent<Transform>().FirstOrDefault(t=>t.name.StartsWith("Rival team ")||t.name=="Player racing dragon boat");
            hips=Bone("Hips");spine=Bone("Spine");leftUpper=Bone("UpperArm_L");leftFore=Bone("Forearm_L");leftHand=Bone("Hand_L");rightUpper=Bone("UpperArm_R");rightFore=Bone("Forearm_R");rightHand=Bone("Hand_R");if(spine)spineRest=spine.localRotation;
        }
        void LateUpdate()
        {
            if(!hips||!race||!leftHand||!rightHand||!paddle)return;
            float phase=Mathf.Repeat(race.CrewBeatPhase+phaseOffset,1);float reach=Mathf.Cos(phase*Mathf.PI*2)*.24f;
            float lift=Mathf.Max(0,-Mathf.Sin(phase*Mathf.PI*2))*.23f;
            Vector3 forward=Vector3.right,outward=Vector3.forward*side;
            if(spine)spine.localRotation=spineRest*Quaternion.Euler(Mathf.Cos(phase*Mathf.PI*2)*4,side*2,0);
            TopGrip=hips.position+forward*(.12f+reach)+outward*.24f+Vector3.up*(.59f+lift);
            LowerGrip=TopGrip+outward*.24f-Vector3.up*.34f;
            Vector3 shaft=(TopGrip-LowerGrip).normalized;
            var rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(forward,shaft).normalized,shaft);
            // The authored paddle's T grip is at local Y=+.28; both hands now lie on its actual shaft.
            paddle.SetPositionAndRotation(TopGrip-shaft*.28f,rotation);
            bool leftOutside=Vector3.Dot(leftUpper.position-rightUpper.position,outward)>0;
            Vector3 leftTarget=leftOutside?LowerGrip:TopGrip,rightTarget=leftOutside?TopGrip:LowerGrip;
            Solve(leftUpper,leftFore,leftHand,leftTarget,hips.position+outward*.7f-forward*.22f+Vector3.up*.35f);
            Solve(rightUpper,rightFore,rightHand,rightTarget,hips.position+outward*.7f-forward*.22f+Vector3.up*.35f);
            OrientPalm(leftHand,shaft,forward);OrientPalm(rightHand,shaft,forward);
            GripError=Mathf.Max(Vector3.Distance(leftHand.position,leftTarget),Vector3.Distance(rightHand.position,rightTarget));
            var center=ownBoat?ownBoat.position:race.boat.transform.position;
            BladeOutboardDistance=Vector3.Dot(paddle.TransformPoint(new Vector3(0,-.86f,0))-center,outward);
        }
        static void OrientPalm(Transform hand,Vector3 shaft,Vector3 forward)
        {
            // This source rig has rigid hands without finger bones; align the palm around the shaft.
            hand.rotation=Quaternion.LookRotation(forward,shaft)*Quaternion.Euler(0,0,90);
        }
        static void Solve(Transform upper,Transform fore,Transform hand,Vector3 target,Vector3 pole)
        {
            if(!upper||!fore||!hand)return;
            float a=Vector3.Distance(upper.position,fore.position),b=Vector3.Distance(fore.position,hand.position);
            Vector3 delta=target-upper.position;float distance=Mathf.Clamp(delta.magnitude,.03f,a+b-.001f);Vector3 direction=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(pole-upper.position,direction).normalized;if(bend.sqrMagnitude<.01f)bend=Vector3.up;
            float along=(a*a-b*b+distance*distance)/(2*distance);float across=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 elbow=upper.position+direction*along+bend*across;
            upper.rotation=Quaternion.FromToRotation(fore.position-upper.position,elbow-upper.position)*upper.rotation;
            fore.rotation=Quaternion.FromToRotation(hand.position-fore.position,target-fore.position)*fore.rotation;
        }
    }
}
