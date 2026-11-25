using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming
{
    /// <summary>Defeat presentation on the camera offset and hand visuals; tracked device poses stay intact.</summary>
    [DefaultExecutionOrder(12000)]
    public sealed class ArenaPlayerDefeat : MonoBehaviour
    {
        CulturalRoamingModule module;Transform offset; Vector3 offsetPosition,anchor,standingEye;Quaternion offsetRotation,yaw;
        Behaviour[] controls;bool[] states;Transform[] hands;Vector3[] handPositions;Quaternion[] handRotations;
        LineRenderer[] lines;bool[] lineStates;float amount;bool recovering;
        public bool IsDowned {get;private set;}
        public float FallAmount=>amount;
        public void Initialize(CulturalRoamingModule owner){module=owner;offset=owner.origin.CameraFloorOffsetObject.transform;}
        public void Begin(float ground)
        {
            if(IsDowned||!module||!offset)return;
            offsetPosition=offset.localPosition;offsetRotation=offset.localRotation;standingEye=module.origin.Camera.transform.position;
            anchor=new Vector3(standingEye.x,ground+.32f,standingEye.z);
            var forward=Vector3.ProjectOnPlane(module.origin.Camera.transform.forward,Vector3.up);yaw=Quaternion.LookRotation(forward.sqrMagnitude>.01f?forward:Vector3.forward,Vector3.up);
            controls=module.origin.GetComponentsInChildren<Behaviour>(true).Where(x=>x is LocomotionProvider || x is XRBaseInteractor || x is XRInteractorLineVisual || x.GetType().Name=="CharacterControllerDriver").ToArray();
            states=controls.Select(x=>x.enabled).ToArray();foreach(var c in controls)c.enabled=false;
            lines=module.origin.GetComponentsInChildren<LineRenderer>(true);lineStates=lines.Select(x=>x.enabled).ToArray();foreach(var l in lines)l.enabled=false;
            hands=module.origin.GetComponentsInChildren<Transform>(true).Where(x=>x.name=="Left Virtual Hand"||x.name=="Right Virtual Hand").ToArray();
            handPositions=hands.Select(x=>x.localPosition).ToArray();handRotations=hands.Select(x=>x.localRotation).ToArray();
            IsDowned=true;recovering=false;amount=0;
        }
        public void Recover(){if(IsDowned)recovering=true;}
        public void Cancel()
        {
            if(!IsDowned)return;IsDowned=false;recovering=false;amount=0;
            if(offset){offset.localPosition=offsetPosition;offset.localRotation=offsetRotation;}
            for(int i=0;i<controls.Length;i++)if(controls[i])controls[i].enabled=states[i];
            for(int i=0;i<lines.Length;i++)if(lines[i])lines[i].enabled=lineStates[i];
            for(int i=0;i<hands.Length;i++)if(hands[i]){hands[i].localPosition=handPositions[i];hands[i].localRotation=handRotations[i];}
        }
        void Update(){if(IsDowned&&(!module||!module.InChinese||module.IsTravelling))Cancel();}
        void LateUpdate()
        {
            if(!IsDowned||!offset)return;
            amount=Mathf.MoveTowards(amount,recovering?0:1,Time.unscaledDeltaTime/.85f);
            float t=Mathf.SmoothStep(0,1,amount);
            offset.localPosition=offsetPosition;offset.localRotation=offsetRotation;
            var view=module.origin.Camera.transform;
            offset.rotation=yaw*Quaternion.Euler(20*t,0,65*t);
            offset.position+=Vector3.Lerp(standingEye,anchor,t)-view.position;
            for(int i=0;i<hands.Length;i++)if(hands[i]){
                bool left=hands[i].name.StartsWith("Left");var side=left?-1f:1f;
                hands[i].localPosition=handPositions[i];hands[i].localRotation=handRotations[i];
                var target=anchor+yaw*new Vector3(side*.25f,-.21f,.45f);
                hands[i].position=Vector3.Lerp(hands[i].position,target,t);
                hands[i].rotation=Quaternion.Slerp(hands[i].rotation,yaw*Quaternion.Euler(75,side*12,side*18),t);
            }
            if(recovering&&amount<=0)Cancel();
        }
        void OnDisable(){Cancel();}
        void OnDestroy(){Cancel();}
    }
}
