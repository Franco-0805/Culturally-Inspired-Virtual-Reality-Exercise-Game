using UnityEngine;
namespace FYP2.Lantern
{
    public sealed class FestivalNpcIdle:MonoBehaviour
    {
        public Transform head,spine,rightArm,player;
        Quaternion headRest,spineRest,armRest;
        void Start(){if(head)headRest=head.localRotation;if(spine)spineRest=spine.localRotation;if(rightArm)armRest=rightArm.localRotation;}
        void LateUpdate()
        {
            float t=Time.time;
            if(spine)spine.localRotation=spineRest*Quaternion.Euler(Mathf.Sin(t*1.4f)*.8f,0,Mathf.Sin(t*.6f)*.5f);
            if(rightArm)rightArm.localRotation=armRest*Quaternion.Euler(0,Mathf.Sin(t*.9f)*2,Mathf.Sin(t*.9f)*2);
            if(head&&player){var local=transform.InverseTransformDirection(player.position-head.position);float yaw=Mathf.Clamp(Mathf.Atan2(local.x,-local.z)*Mathf.Rad2Deg,-22,22);head.rotation=Quaternion.AngleAxis(-yaw*.6f,Vector3.up)*(head.parent.rotation*headRest);}
        }
    }
}
