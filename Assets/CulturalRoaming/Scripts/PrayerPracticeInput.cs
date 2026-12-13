using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace CulturalRoaming
{
    // Reading the player's pose never changes the XR origin or tracked transforms.
    internal sealed class PrayerPracticeInput
    {
        bool lastPrimary, lastSecondary;

        public void Read(out bool confirm, out bool cancel, bool includeSimulatedControllers = false)
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary);
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool secondary);
            if (includeSimulatedControllers)
            {
                var right = XRController.rightHand;
                primary |= right?.TryGetChildControl<ButtonControl>("primaryButton")?.isPressed == true;
                secondary |= right?.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed == true;
            }
            confirm = primary && !lastPrimary;
            cancel = secondary && !lastSecondary;
            lastPrimary = primary;
            lastSecondary = secondary;
            if (Keyboard.current == null) return;
            confirm |= Keyboard.current.pKey.wasPressedThisFrame;
            cancel |= Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        public static bool TryHands(out Vector3 left, out Vector3 right)
        {
            bool hasLeft = TryPosition(XRController.leftHand, XRNode.LeftHand, out left);
            bool hasRight = TryPosition(XRController.rightHand, XRNode.RightHand, out right);
            return hasLeft && hasRight;
        }

        static bool TryPosition(XRController controller, XRNode node, out Vector3 position)
        {
            if (controller != null && controller.isTracked.isPressed &&
                (controller.trackingState.ReadValue() & (int)InputTrackingState.Position) != 0)
            {
                position = controller.devicePosition.ReadValue();
                return true;
            }
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out position) &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked;
        }

        public static bool TryWorldHands(CulturalRoamingModule module, out Vector3 left, out Vector3 right)
        {
            if (!TryHands(out left, out right)) return false;
            var space = module.origin.CameraFloorOffsetObject.transform;
            left = space.TransformPoint(left);
            right = space.TransformPoint(right);
            return true;
        }

        public static Vector3 Head(CulturalRoamingModule module)
        {
            var view = module.origin.Camera.transform;
            return module.origin.CameraFloorOffsetObject.transform.InverseTransformPoint(view.position);
        }

        public static float HeadPitch(CulturalRoamingModule module) =>
            Vector3.Angle(module.origin.Camera.transform.forward, Vector3.up) - 90f;
    }
}
