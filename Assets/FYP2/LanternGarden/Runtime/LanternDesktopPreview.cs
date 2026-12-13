using System.Collections;
using FYP2.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;

namespace FYP2.Lantern
{
    public sealed class LanternDesktopPreview : MonoBehaviour
    {
        public LanternGardenGame game;
        public Camera viewCamera;
        [Tooltip("Optional simplified debugging controls. Keep off to use the same XR controllers and Device Simulator as the other scenes.")]
        public bool enableKeyboardFallback;
        public float movementSpeed = 2.2f;
        public bool Active { get; private set; }
        float pitch;
        CharacterController controller;
        IEnumerator Start()
        {
            yield return null;
            if (!enableKeyboardFallback)
            {
                var simulator = FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
                if (XRSettings.isDeviceActive && !simulator) yield break;
                var origin = game.playerRig.GetComponent<XROrigin>();
                if (origin)
                {
                    origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
                    origin.CameraYOffset = 1.65f;
                    // An Input System simulator has no XRInputSubsystem to report
                    // Device mode, so XROrigin cannot apply this offset itself.
                    if (origin.CameraFloorOffsetObject)
                    {
                        var offset = origin.CameraFloorOffsetObject.transform.localPosition;
                        offset.y = 1.65f;
                        origin.CameraFloorOffsetObject.transform.localPosition = offset;
                    }
                }
                yield return null;
                game.sessionPanel.RecenterVisiblePanel();
                yield break;
            }
            if (XRSettings.isDeviceActive) yield break;
            Active = true;
            foreach (var driver in game.playerRig.GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            foreach (var provider in game.playerRig.GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
            foreach (var input in game.playerRig.GetComponentsInChildren<ActionBasedController>(true)) input.gameObject.SetActive(false);
            // Disable the project's auto-spawned simulator in this scene only.
            foreach (var simulator in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>(true)) simulator.gameObject.SetActive(false);
            if (viewCamera.transform.parent != game.playerRig) viewCamera.transform.parent.localPosition = Vector3.zero;
            viewCamera.transform.localPosition = new Vector3(0, 1.65f, 0); viewCamera.transform.localRotation = Quaternion.identity;
            controller = game.playerRig.GetComponent<CharacterController>();
            if (!controller) controller = game.playerRig.gameObject.AddComponent<CharacterController>();
            controller.height = 1.7f; controller.center = new Vector3(0, .85f, 0); controller.radius = .22f;
            var eventSystem = EventSystem.current;
            if (eventSystem)
            {
                var module = eventSystem.GetComponent<XRUIInputModule>();
                if (module) module.enableMouseInput = true;
            }
        }
        void Update()
        {
            if (!Active || !game || !game.flow.AcceptsGameplay) return;
            var keys = Keyboard.current; var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                game.playerRig.Rotate(0, delta.x * .12f, 0);
                pitch = Mathf.Clamp(pitch - delta.y * .12f, -65, 65);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            if (keys == null) return;
            Vector2 move = new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            Vector3 velocity = (game.playerRig.right * move.x + game.playerRig.forward * move.y).normalized * movementSpeed;
            controller.Move((velocity + Vector3.down * 2) * Time.unscaledDeltaTime);
            if (keys.eKey.wasPressedThisFrame) TouchNearestWick();
#if UNITY_EDITOR
            if (keys.digit1Key.wasPressedThisFrame) Approach(0);
            if (keys.digit2Key.wasPressedThisFrame) Approach(1);
            if (keys.digit3Key.wasPressedThisFrame) Approach(2);
#endif
        }
        void TouchNearestWick()
        {
            LanternStation closest = null;
            float nearest = 1.9f;
            foreach (var station in game.stations)
            {
                float distance = game.DistanceTo(station);
                if (distance >= nearest) continue;
                closest = station;
                nearest = distance;
            }
            if (!closest) return;
            Vector3 wick = closest.WickPosition;
            Vector3 movement = Vector3.up * .3f;
            game.TryOpenFromTorchSweep(wick - movement, wick + movement);
        }

        public void Approach(int index)
        {
            if (!Active || index < 0 || index >= game.stations.Length) return;
            bool enabled = controller && controller.enabled; if (enabled) controller.enabled = false;
            game.playerRig.SetPositionAndRotation(game.stations[index].transform.position + Vector3.back * 1.75f + Vector3.up * .04f, Quaternion.identity);
            if (enabled) controller.enabled = true;
            ResetView();
        }
        public void ResetView()
        {
            if (!Active) return;
            pitch = 0; viewCamera.transform.localRotation = Quaternion.identity;
        }
        void OnGUI()
        {
            if (!Active) return;
            GUI.color = new Color(1, .93f, .77f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            if (game.font && game.font.sourceFontFile) style.font = game.font.sourceFontFile;
            GUI.Label(new Rect(20, Screen.height - 35, Screen.width - 40, 25),
                SessionLanguage.Text("DESKTOP PREVIEW   WASD: move   Hold right mouse: look   Left click: select   E: touch wick   Esc: menu   1/2/3: visit lantern (Editor)",
                    "键鼠预览   WASD 移动   按住鼠标右键转向   左键选择   E 碰灯芯   Esc 菜单   1/2/3 快速到灯笼（编辑器）"), style);
        }
    }
}
