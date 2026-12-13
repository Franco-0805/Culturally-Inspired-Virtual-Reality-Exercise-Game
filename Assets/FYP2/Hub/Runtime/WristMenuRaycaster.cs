using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace FYP2.Hub
{
    // Only the opposite controller can operate the palette attached to the left hand.
    public sealed class WristMenuRaycaster : TrackedDeviceGraphicRaycaster
    {
        public ActionBasedController rightController;

        public override void Raycast(PointerEventData data, List<RaycastResult> hits)
        {
            if (data is TrackedDeviceEventData tracked && tracked.interactor is XRRayInteractor ray &&
                rightController && ray.xrController == rightController)
                base.Raycast(data, hits);
        }
    }
}
