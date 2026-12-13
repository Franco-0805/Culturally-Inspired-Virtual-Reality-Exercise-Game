using System;
using System.Linq;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.Hub
{
    public sealed class HubWristMenu : MonoBehaviour
    {
        static readonly string[][] Routes =
        {
            new[] { "dragonboat", "lantern_riddle", "tai_chi" },
            new[] { SceneTravel.CulturalRoamingPortalId, "wau_flying", "silat" }
        };

        CulturalHubController hub;
        ActionBasedController left;
        XRRayInteractor leftRay;
        XRInteractorLineVisual leftLine;
        bool restoreLeftUi, restoreLeftLine;
        InputAction menuAction;
        HubWristView view;
        readonly CulturalPortal[,] portals = new CulturalPortal[2, 3];
        int page;
        string profileKey;
        bool openedBefore, canReadButton, wasPressed;
        Renderer menuButton;
        float nextModelCheck;

        public bool IsOpen => view != null && view.Panel.gameObject.activeSelf;

        public void Initialize(CulturalHubController owner)
        {
            hub = owner;
            var controllers = hub.rig.GetComponentsInChildren<ActionBasedController>(true);
            left = controllers.FirstOrDefault(c => c.name == "Left Controller");
            var right = controllers.FirstOrDefault(c => c.name == "Right Controller");
            if (!left || !right) return;
            leftRay = left.GetComponentsInChildren<XRRayInteractor>(true).FirstOrDefault(r => r.enableUIInteraction);
            if (leftRay) leftLine = leftRay.GetComponent<XRInteractorLineVisual>();

            for (int p = 0; p < Routes.Length; p++)
                for (int i = 0; i < Routes[p].Length; i++)
                    portals[p, i] = Array.Find(hub.portals, portal => portal && portal.gameId == Routes[p][i]);

            var actions = Resources.Load<InputActionAsset>("XRI Default Input Actions");
            menuAction = actions ? actions.FindAction("XRI LeftHand/Park Menu") : null;
            view = new HubWristView(transform, hub.head.GetComponent<Camera>(), hub.font, right, TurnPage, Select);
            SessionLanguage.Changed += Redraw;
            LocalGameDatabase.Changed += ReadPlayer;
            ReadPlayer();
            Redraw();
        }

        void ReadPlayer()
        {
            try
            {
                string key = "hub_wrist_hint_" + LocalGameDatabase.ActiveProfile.id;
                if (profileKey == key) return;
                var seen = (bool?)LocalGameDatabase.Config(key)["opened"] ?? false;
                profileKey = key;
                openedBefore = seen;
                page = 0;
                Close();
                Redraw();
            }
            catch (Exception e) { Debug.LogWarning("Could not read the park menu preference. " + e.Message); }
        }

        void Redraw()
        {
            if (view == null) return;
            view.SetPage(page);
            for (int i = 0; i < 3; i++)
            {
                var portal = portals[page, i];
                view.SetDestination(i, portal ? SessionLanguage.Text(portal.titleEn, portal.titleZh)
                    : SessionLanguage.Text("Unavailable", "暂未开放"), portal && portal.IsAvailable);
            }
        }

        void TurnPage(int offset)
        {
            if (!IsOpen || hub.HasParkPanel || SceneTravel.IsBusy) return;
            page = (page + offset + Routes.Length) % Routes.Length;
            Redraw();
        }

        void Select(int index)
        {
            if (!IsOpen || hub.HasParkPanel || SceneTravel.IsBusy) return;
            var portal = portals[page, index];
            if (!portal || !portal.IsAvailable) return;
            Close();
            portal.EnterExperience();
        }

        void LateUpdate()
        {
            if (view == null) return;
            var state = left.currentControllerState;
            bool tracked = left.isActiveAndEnabled && state != null && state.isTracked &&
                (state.inputTrackingState & InputTrackingState.Position) != 0;
            if (!tracked || hub.HasParkPanel || SceneTravel.IsBusy)
            {
                Close();
                canReadButton = false;
                return;
            }

            bool down;
            if (menuAction != null && menuAction.enabled && menuAction.controls.Count > 0) down = menuAction.IsPressed();
            else
            {
                var device = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                down = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out bool nativeDown) && nativeDown;
            }
            bool press = canReadButton && down && !wasPressed;
            wasPressed = down;
            canReadButton = true;

            var head = hub.head;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.Cross(head.right, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            Vector3 hand = left.transform.position;
            if (press)
            {
                if (IsOpen) Close();
                else if (hand.y >= head.position.y - .52f && Vector3.Dot(hand - head.position, forward) > .035f)
                    Open();
            }

            if (IsOpen)
            {
                var panel = view.Panel.transform;
                panel.position = hand + Vector3.up * .145f + right * .036f + forward * .030f;
                FacePlayer(panel, head, forward);
            }
            bool showHint = !IsOpen && !openedBefore;
            view.Hint.gameObject.SetActive(showHint);
            if (showHint)
            {
                if (!menuButton && Time.unscaledTime >= nextModelCheck)
                {
                    nextModelCheck = Time.unscaledTime + .5f;
                    menuButton = left.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Button_Home");
                }
                var anchor = menuButton ? menuButton.bounds.center : left.transform.TransformPoint(new Vector3(.018f, .018f, -.02f));
                var hint = view.Hint.transform;
                hint.position = anchor + (head.position - anchor).normalized * .007f;
                FacePlayer(hint, head, forward);
                view.Pulse(Time.unscaledTime);
            }
        }

        static void FacePlayer(Transform surface, Transform head, Vector3 fallback)
        {
            var direction = surface.position - head.position;
            if (direction.sqrMagnitude < .001f || Vector3.Cross(direction.normalized, Vector3.up).sqrMagnitude < .01f)
                direction = fallback;
            surface.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        void Open()
        {
            view.Hint.gameObject.SetActive(false);
            view.Panel.gameObject.SetActive(true);
            restoreLeftUi = leftRay && leftRay.enableUIInteraction;
            restoreLeftLine = leftLine && leftLine.enabled;
            if (restoreLeftUi) leftRay.enableUIInteraction = false;
            if (restoreLeftLine) leftLine.enabled = false;
            foreach (var portal in hub.portals)
                if (portal && portal.IsOpen) portal.confirmation.gameObject.SetActive(false);
            if (openedBefore) return;
            openedBefore = true;
            if (profileKey == null) return;
            try { LocalGameDatabase.SetConfig(profileKey, new JObject { ["opened"] = true }); }
            catch (Exception e) { Debug.LogWarning("Could not save the park menu preference. " + e.Message); }
        }

        public void Close()
        {
            if (view == null) return;
            if (restoreLeftLine && leftLine) leftLine.enabled = true;
            if (restoreLeftUi && leftRay) leftRay.enableUIInteraction = true;
            restoreLeftUi = restoreLeftLine = false;
            view.Panel.gameObject.SetActive(false);
            view.Hint.gameObject.SetActive(false);
        }

        void OnDisable() { Close(); canReadButton = false; }
        void OnApplicationFocus(bool focused) { if (!focused) { Close(); canReadButton = false; } }
        void OnDestroy()
        {
            SessionLanguage.Changed -= Redraw;
            LocalGameDatabase.Changed -= ReadPlayer;
        }
    }
}
