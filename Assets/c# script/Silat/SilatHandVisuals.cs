using UnityEngine;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit;

namespace Silat
{
    // Controller-driven hands and minimal palm markers for real hand tracking.
    [DefaultExecutionOrder(1100)]
    public sealed class SilatHandVisuals : MonoBehaviour
    {
        public SilatActivation station;
        public GameObject leftHand, rightHand;
        public SilatHandTrails trails;
        public Renderer[] leftControllerMeshes = new Renderer[0], rightControllerMeshes = new Renderer[0];
        bool showingHands;
        bool savedLeftModelHidden, savedRightModelHidden;
        Renderer[] leftRenderers, rightRenderers;
        LineRenderer leftPalmMarker, rightPalmMarker;
        readonly Dictionary<Renderer,bool> hiddenControllerRenderers=new Dictionary<Renderer,bool>();
        void HideController(ActionBasedController controller,GameObject hand)
        {
            // Some XRI setups adopt an existing hand as controller.model.
            // Hiding that whole model also hides the hand and its palm contact.
            var model=controller.model;
            bool containsHand=model&&hand&&hand.transform.IsChildOf(model);
            controller.hideControllerModel=!containsHand;
            foreach(var renderer in controller.GetComponentsInChildren<Renderer>(true))
            {
                if(hand&&renderer.transform.IsChildOf(hand.transform))continue;
                if(!hiddenControllerRenderers.ContainsKey(renderer))hiddenControllerRenderers.Add(renderer,renderer.enabled);
                renderer.enabled=false;
            }
            if(hand)hand.SetActive(true);
        }
        public bool ShowingHands => showingHands;

        void Awake()
        {
            leftRenderers = leftHand ? leftHand.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            rightRenderers = rightHand ? rightHand.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (leftHand) leftHand.SetActive(false);
            if (rightHand) rightHand.SetActive(false);
        }
        public void SetHandsVisible(bool value)
        {
            if (showingHands == value)
            {
                if (!value && trails) trails.EndSession();
                return;
            }
            showingHands = value;
            if (trails) trails.SetActive(value);
            if (value)
            {
                savedLeftModelHidden = station.leftController.hideControllerModel;
                savedRightModelHidden = station.rightController.hideControllerModel;
                HideController(station.leftController,leftHand);
                HideController(station.rightController,rightHand);
            }
            else
            {
                if (station)
                {
                    station.leftController.hideControllerModel = savedLeftModelHidden;
                    station.rightController.hideControllerModel = savedRightModelHidden;
                }
                foreach(var entry in hiddenControllerRenderers)if(entry.Key)entry.Key.enabled=entry.Value;
                hiddenControllerRenderers.Clear();
            }
            if (leftHand) leftHand.SetActive(value);
            if (rightHand) rightHand.SetActive(value);
        }
        void LateUpdate()
        {
            if (!station) return;
            UpdatePalmMarkers();
            if (!showingHands) return;
            // XRI can instantiate its controller model at runtime, after scene setup.
            HideController(station.leftController,leftHand);
            HideController(station.rightController,rightHand);
            bool leftTracked = !station.UsesBareHands && station.ControllerTracked(true);
            bool rightTracked = !station.UsesBareHands && station.ControllerTracked(false);
            foreach (var r in leftRenderers) if (r) r.enabled = leftTracked;
            foreach (var r in rightRenderers) if (r) r.enabled = rightTracked;
        }

        void UpdatePalmMarkers()
        {
            bool visible = station.UsesBareHands && station.HasFocus;
            if (visible && !leftPalmMarker && trails && trails.leftTrail && trails.leftTrail.sharedMaterial)
            {
                Material material = trails.leftTrail.sharedMaterial;
                leftPalmMarker = CreatePalmMarker("Left tracked palm", material, new Color(.35f, .85f, 1f));
                rightPalmMarker = CreatePalmMarker("Right tracked palm", material, new Color(.75f, .65f, 1f));
            }
            if (!leftPalmMarker || !rightPalmMarker) return;
            MovePalmMarker(leftPalmMarker, station.BareHand(true), visible);
            MovePalmMarker(rightPalmMarker, station.BareHand(false), visible);
        }

        LineRenderer CreatePalmMarker(string label, Material material, Color color)
        {
            var marker = new GameObject(label).AddComponent<LineRenderer>();
            marker.transform.SetParent(transform, false);
            marker.sharedMaterial = material;
            marker.useWorldSpace = false;
            marker.loop = true;
            marker.widthMultiplier = .004f;
            marker.startColor = marker.endColor = color;
            marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.receiveShadows = false;
            marker.positionCount = 20;
            for (int i = 0; i < marker.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / marker.positionCount;
                marker.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .024f);
            }
            return marker;
        }

        void MovePalmMarker(LineRenderer marker, SilatHandSample hand, bool visible)
        {
            marker.enabled = visible && hand.HasPosition;
            if (marker.enabled) marker.transform.SetPositionAndRotation(hand.Position, station.head.rotation);
        }

        void OnDisable()
        {
            SetHandsVisible(false);
            if (leftPalmMarker) leftPalmMarker.enabled = false;
            if (rightPalmMarker) rightPalmMarker.enabled = false;
        }
    }
}
