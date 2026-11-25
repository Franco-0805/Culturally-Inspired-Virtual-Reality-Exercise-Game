using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Routes simulated headset walking through the player's collider on both cultural tracks.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class ChineseSimulatorGrounding : MonoBehaviour
    {
        CulturalRoamingModule module; CharacterController controller; Transform cameraTransform, rig;
        Vector3 lastCamera, lastRig; bool initialized, simulated; float verticalSpeed; GuidedPrayerPresentation guidedPrayer; ArenaPlayerDefeat arenaDefeat; BuddhistPrayerZone buddhistPrayer;PagodaFortuneInteraction pagodaFortune;
        public void Initialize(CulturalRoamingModule owner)
        {
            module=owner; rig=owner.origin.transform; cameraTransform=owner.origin.Camera.transform;
            controller=owner.origin.GetComponent<CharacterController>();
            guidedPrayer=owner.GetComponent<GuidedPrayerPresentation>();buddhistPrayer=FindObjectOfType<BuddhistPrayerZone>();pagodaFortune=FindObjectOfType<PagodaFortuneInteraction>();
#if UNITY_EDITOR
            simulated=GameObject.Find("XR Device Simulator (Editor Only)")!=null;
#endif
        }
        void LateUpdate()
        {
            if(!simulated || !module || (!module.InChinese && !module.InMalay) || (guidedPrayer && guidedPrayer.IsActive) || (buddhistPrayer && buddhistPrayer.GestureActive) || (pagodaFortune && pagodaFortune.PrayerActive) || module.IsTravelling || !controller || !controller.enabled || !cameraTransform)
            {initialized=false;verticalSpeed=0;return;}
            if(!arenaDefeat)arenaDefeat=module.GetComponent<ArenaPlayerDefeat>();
            if(arenaDefeat&&arenaDefeat.IsDowned){initialized=false;verticalSpeed=0;return;}
            var currentCamera=cameraTransform.position;var currentRig=rig.position;
            if(!initialized){lastCamera=currentCamera;lastRig=currentRig;initialized=true;return;}
            // Simulator FPS input moves the tracked headset directly, so cancel that movement and
            // reapply it through CharacterController.Move. Other rig movement, e.g. knockback, stays intact.
            var trackedDelta=(currentCamera-lastCamera)-(currentRig-lastRig);trackedDelta.y=0;
            if(trackedDelta.sqrMagnitude>4f){lastCamera=currentCamera;lastRig=currentRig;return;}
            rig.position-=trackedDelta;
            var relative=rig.InverseTransformPoint(cameraTransform.position);
            controller.center=new Vector3(relative.x,controller.height*.5f+controller.skinWidth,relative.z);
            if(module.InMalay) controller.stepOffset=.25f;
            else {controller.slopeLimit=50f;controller.stepOffset=.35f;}
            verticalSpeed=controller.isGrounded ? -2f : Mathf.Max(verticalSpeed+Physics.gravity.y*Time.deltaTime,-20f);
            Physics.SyncTransforms();
            // The Malay move provider already applies gravity. Only route headset walking here.
            controller.Move(trackedDelta+(module.InChinese?Vector3.up*verticalSpeed*Time.deltaTime:Vector3.zero));
            lastCamera=cameraTransform.position;lastRig=rig.position;
        }
    }
}
