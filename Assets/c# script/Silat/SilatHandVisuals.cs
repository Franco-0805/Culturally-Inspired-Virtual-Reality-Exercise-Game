using UnityEngine;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit;

namespace Silat
{
    // Controller-driven visual hands. Finger tracking is deliberately not required.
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
            if (!showingHands || !station) return;
            // XRI can instantiate its controller model at runtime, after scene setup.
            HideController(station.leftController,leftHand);
            HideController(station.rightController,rightHand);
            bool leftTracked = station.ControllerTracked(true);
            bool rightTracked = station.ControllerTracked(false);
            foreach (var r in leftRenderers) if (r) r.enabled = leftTracked;
            foreach (var r in rightRenderers) if (r) r.enabled = rightTracked;
        }
        void OnDisable() { SetHandsVisible(false); }
    }
}
