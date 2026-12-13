using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
namespace FYP2.Lantern
{
    public sealed class FestivalTorch:MonoBehaviour
    {
        public XRGrabInteractable grab;
        public Light fireLight;
        public Transform flame;
        Transform carriedHand;
        Vector3 homePosition;Quaternion homeRotation;
        float droppedAt;
        public bool IsCarried=>carriedHand|| (grab&&grab.isSelected);
        public Vector3 TipPosition => flame ? flame.position : transform.TransformPoint(Vector3.up * .60f);
        public Vector3 GripPosition
        {
            get
            {
                var controller = HoldingController;
                return controller ? controller.transform.position : transform.position;
            }
        }

        XRBaseController HoldingController
        {
            get
            {
                if (carriedHand) return carriedHand.GetComponentInParent<XRBaseController>();
                if (grab && grab.interactorsSelecting.Count > 0)
                    return grab.interactorsSelecting[0].transform.GetComponentInParent<XRBaseController>();
                return null;
            }
        }

        public bool TryGetTrackedTip(out Vector3 tip)
        {
            tip = TipPosition;
            if (!IsCarried) return false;
            var controller = HoldingController;
            return !XRSettings.isDeviceActive || (controller && controller.currentControllerState.isTracked);
        }

        public void PulseContact()
        {
            var controller = HoldingController;
            if (controller) controller.SendHapticImpulse(.40f, .095f);
        }

        void Awake(){homePosition=transform.position;homeRotation=transform.rotation;droppedAt=Time.time;}
        void Update()
        {
            if(carriedHand)transform.SetPositionAndRotation(carriedHand.position+carriedHand.rotation*new Vector3(0,-.025f,.055f),carriedHand.rotation*Quaternion.Euler(25,0,0));
            if(IsCarried)droppedAt=Time.time;
            else if(transform.position.y<-.3f||(Vector3.Distance(transform.position,homePosition)>.3f&&Time.time-droppedAt>8))ReturnToStand();
            if(fireLight)fireLight.intensity=1.4f+Mathf.PerlinNoise(Time.time*8,2)*.45f;
            if(flame)flame.localScale=new Vector3(1,.9f+Mathf.PerlinNoise(4,Time.time*9)*.25f,1);
        }
        public void Equip(Transform hand)
        {
            if(!hand||IsCarried)return;
            if(grab)grab.enabled=false;carriedHand=hand;
            var body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        }
        public void ReturnToStand()
        {
            carriedHand=null;
            if(grab&&grab.isSelected&&grab.interactionManager)
                foreach(var interactor in grab.interactorsSelecting.ToArray())grab.interactionManager.SelectCancel(interactor,grab);
            var body=GetComponent<Rigidbody>();if(!body.isKinematic){body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;}body.isKinematic=true;body.useGravity=false;
            transform.SetPositionAndRotation(homePosition,homeRotation);if(grab)grab.enabled=true;droppedAt=Time.time;
        }
    }
}
