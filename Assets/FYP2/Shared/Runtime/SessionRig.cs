using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FYP2.Shared
{
    public static class SessionRig
    {
        public static IEnumerator PrepareSimulator(Transform rig, SharedSessionPanel panel)
        {
            yield return null;
            var simulator = Object.FindObjectOfType<XRDeviceSimulator>();
            if (XRSettings.isDeviceActive && !simulator) yield break;
            var origin = rig.GetComponent<XROrigin>();
            if (origin)
            {
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
                origin.CameraYOffset = 1.65f;
                if (origin.CameraFloorOffsetObject)
                {
                    var offset = origin.CameraFloorOffsetObject.transform.localPosition;
                    offset.y = 1.65f;
                    origin.CameraFloorOffsetObject.transform.localPosition = offset;
                }
            }
            yield return null;
            if (panel) panel.RecenterVisiblePanel();
        }

        public static void Recenter(Transform rig, Transform head, Vector3 spawn, float yaw = 0)
        {
            if (!rig || !head) return;
            var controller = rig.GetComponent<CharacterController>();
            bool enabled = controller && controller.enabled;
            if (enabled) controller.enabled = false;
            rig.rotation = Quaternion.Euler(0, yaw - head.eulerAngles.y, 0) * rig.rotation;
            Vector3 offset = head.position - rig.position; offset.y = 0;
            rig.position = spawn - offset;
            if (enabled) controller.enabled = true;
        }
    }

}
