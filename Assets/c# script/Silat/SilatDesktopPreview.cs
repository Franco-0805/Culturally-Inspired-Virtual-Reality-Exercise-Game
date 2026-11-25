using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace Silat
{
    // Editor-only convenience input. Android always uses the real XR rig.
    [DefaultExecutionOrder(1000)]
    public sealed class SilatDesktopPreview : MonoBehaviour
    {
        public bool useMousePreview = true;
        public SilatActivation activation;
        public Camera viewCamera;
        public Transform rig;
#if UNITY_EDITOR
        Vector3 leftPosition, rightPosition;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        float leftDepth, rightDepth;

        void Start()
        {
            if (!useMousePreview) { enabled = false; return; }
            activation.DesktopPreview = true;
            foreach (var simulator in FindObjectsOfType<XRDeviceSimulator>()) simulator.gameObject.SetActive(false);
            foreach(var behaviour in FindObjectsOfType<MonoBehaviour>())if(behaviour.GetType().Name=="XRInputModalityManager")behaviour.enabled=false;
            activation.leftController.gameObject.SetActive(true);activation.rightController.gameObject.SetActive(true);
            foreach (var pose in rig.GetComponentsInChildren<TrackedPoseDriver>()) pose.enabled = false;
            foreach (var locomotion in rig.GetComponentsInChildren<LocomotionProvider>()) locomotion.enabled = false;
            foreach (var controller in rig.GetComponentsInChildren<ActionBasedController>()){controller.enableInputTracking = false;controller.currentControllerState.inputTrackingState=UnityEngine.XR.InputTrackingState.None;}
            foreach (var renderer in rig.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            cameraPosition = rig.position + Vector3.up * 1.65f;
            cameraRotation = rig.rotation;
            leftPosition = cameraPosition + cameraRotation * new Vector3(-.34f, -.12f, .65f);
            rightPosition = cameraPosition + cameraRotation * new Vector3(.34f, -.12f, .65f);
            SetPose();
        }

        void LateUpdate()
        {
            if (!useMousePreview || Keyboard.current == null || Mouse.current == null) return;
            // Q/E select a hand; mouse positions it on the reach plane, without snapping.
            // Releasing a key leaves that hand in place, so one mouse can position both hands.
            if (Keyboard.current.qKey.isPressed) MoveHand(ref leftPosition, ref leftDepth, activation.leftOffset.z);
            if (Keyboard.current.eKey.isPressed) MoveHand(ref rightPosition, ref rightDepth, activation.rightOffset.z);
            SetPose();
        }

        void MoveHand(ref Vector3 position, ref float depth, float reach)
        {
            depth = Mathf.Clamp(depth + Mouse.current.scroll.ReadValue().y * .0008f, -.3f, .3f);
            Vector3 normal = cameraRotation * Vector3.forward;
            Plane plane = new Plane(normal, cameraPosition + normal * (reach + depth));
            Ray ray = viewCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (plane.Raycast(ray, out float distance)) position = ray.GetPoint(distance);
        }

        void SetPose()
        {
            viewCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            activation.leftController.transform.SetPositionAndRotation(leftPosition, cameraRotation);
            activation.rightController.transform.SetPositionAndRotation(rightPosition, cameraRotation);
        }
#endif
    }
}
