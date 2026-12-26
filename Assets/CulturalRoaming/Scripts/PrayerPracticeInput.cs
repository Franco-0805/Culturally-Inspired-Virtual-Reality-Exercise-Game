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
        bool lastPrimary, lastSecondary, lastBothTriggers;

        // A squeeze must start inside the zone. Holding it while walking in or cancelling
        // must not start another practice on the following frame.
        public bool ReadDevotionStart(out bool cancel)
        {
            Read(out bool confirm, out cancel, includeSimulatedControllers: true);
            bool held = BothTriggersHeld;
            bool pressed = held && !lastBothTriggers;
            lastBothTriggers = held;
            return !cancel && (confirm || pressed);
        }

        public static bool BothTriggersHeld => TriggerHeld(XRController.leftHand) && TriggerHeld(XRController.rightHand);

        static bool TriggerHeld(XRController hand) => hand != null &&
            (hand.TryGetChildControl<AxisControl>("trigger")?.ReadValue() >= .45f ||
             hand.TryGetChildControl<ButtonControl>("triggerPressed")?.isPressed == true);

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

        public static bool TryWorldHand(CulturalRoamingModule module, bool isLeft, out Vector3 hand)
        {
            var input = isLeft ? XRController.leftHand : XRController.rightHand;
            if (!TryPosition(input, isLeft ? XRNode.LeftHand : XRNode.RightHand, out hand)) return false;
            hand = module.origin.CameraFloorOffsetObject.transform.TransformPoint(hand);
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
