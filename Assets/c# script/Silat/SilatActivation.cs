using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace Silat
{
    public sealed class SilatActivation : MonoBehaviour
    {
        public enum Phase { Ready, Countdown, Holding, Complete, WarmingUp }
        [Header("Tracking")]
        public Transform head;
        public ActionBasedController leftController;
        public ActionBasedController rightController;
        public Transform leftPalmContact, rightPalmContact;
        public SilatPracticeArea practiceArea;
        public bool HasFocus => focused;
        public bool UsesBareHands => !DesktopPreview && handTracking != null && handTracking.UsesBareHands;
        public Vector3 LeftHandPosition => HandPosition(true);
        public Vector3 RightHandPosition => HandPosition(false);
        internal SilatHandSample BareHand(bool left) => handTracking?.GetHand(left) ?? default;
        public bool HandTracked(bool left) => UsesBareHands ? BareHand(left).HasPosition : ControllerTracked(left);

        Vector3 HandPosition(bool left)
        {
            if (UsesBareHands) return BareHand(left).Position;
            var palm = left ? leftPalmContact : rightPalmContact;
            return palm && handVisuals && handVisuals.ShowingHands ? palm.position :
                (left ? leftController.transform.position : rightController.transform.position);
        }
        public bool ControllerTracked(bool left)
        {
            if (DesktopPreview) return true;
            var controller = left ? leftController : rightController;
            if (!controller) return false;
            if (controller.currentControllerState.isTracked) return true;
            var action=controller.isTrackedAction.action;
            if(action!=null&&action.enabled&&action.ReadValue<float>()>.5f)return true;
            var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand);
            return device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked;
        }

        readonly List<UnityEngine.XR.InputDevice> devicesAtHand = new List<UnityEngine.XR.InputDevice>();

        bool PhysicalControllerTracked(UnityEngine.XR.XRNode node)
        {
            UnityEngine.XR.InputDevices.GetDevicesAtXRNode(node, devicesAtHand);
            foreach (var device in devicesAtHand)
                if ((device.characteristics & UnityEngine.XR.InputDeviceCharacteristics.Controller) != 0 &&
                    device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked)
                    return true;
            return false;
        }
        [Header("Activation")]
        [Min(.1f)] public float holdSeconds = 2;
        [Min(.02f)] public float targetRadius = .12f;
        public Vector3 leftOffset = new Vector3(-.24f, -.22f, .65f);
        public Vector3 rightOffset = new Vector3(.24f, -.22f, .65f);
        [Header("Warm-up")]
        public SilatCoachPlayback coach;
        public SilatHandVisuals handVisuals;
        [Range(.1f, 1)] public float warmupSpeed = .65f;
        public UnityEvent onWarmupCompleted = new UnityEvent();
        public SilatTrainingSession training;
        [Header("Scene UI")]
        public Transform panel;
        public SilatReticleGraphic leftTarget;
        public SilatReticleGraphic rightTarget;
        public TMP_Text title;
        public TMP_Text instruction;
        public TMP_Text progressLabel;
        public TMP_Text buttonLabel;
        public Image progressFill;
        public Button startButton;
        public UnityEvent onActivated = new UnityEvent();

        public Phase CurrentPhase { get; private set; }
        public float HoldProgress => Mathf.Clamp01(held / Mathf.Max(.1f, holdSeconds));
        public bool DesktopPreview { get; set; }
        float held, countdown;
        bool focused = true;
        SilatHandTracking handTracking;
        bool wasUsingBareHands;
        Transform leftControllerCursor, rightControllerCursor;
        bool savedLeftCursorVisible, savedRightCursorVisible, controllerCursorsHidden;

        void Start()
        {
            handTracking = new SilatHandTracking(head);
            if (leftController) leftControllerCursor = leftController.transform.Find("Left Hand Cursor");
            if (rightController) rightControllerCursor = rightController.transform.Find("Right Hand Cursor");
            if (!coach) coach = FindObjectOfType<SilatCoachPlayback>();
            if (!handVisuals) handVisuals = GetComponent<SilatHandVisuals>();
            startButton.onClick.AddListener(Begin);
            leftTarget.onContact.AddListener(LeftTouched);
            rightTarget.onContact.AddListener(RightTouched);
            ResetSession();
        }

        internal void HideControllerCursors(bool hide)
        {
            if (controllerCursorsHidden == hide) return;
            controllerCursorsHidden = hide;
            SetCursorVisibility(leftControllerCursor, hide, ref savedLeftCursorVisible);
            SetCursorVisibility(rightControllerCursor, hide, ref savedRightCursorVisible);
        }

        static void SetCursorVisibility(Transform cursor, bool hide, ref bool wasVisible)
        {
            if (!cursor) return;
            if (hide) wasVisible = cursor.gameObject.activeSelf;
            cursor.gameObject.SetActive(!hide && wasVisible);
        }
        void OnDestroy() { if (startButton) startButton.onClick.RemoveListener(Begin); if(leftTarget)leftTarget.onContact.RemoveListener(LeftTouched);if(rightTarget)rightTarget.onContact.RemoveListener(RightTouched); }
        void LeftTouched(){if(!DesktopPreview && !UsesBareHands)leftController.SendHapticImpulse(.25f,.06f);}
        void RightTouched(){if(!DesktopPreview && !UsesBareHands)rightController.SendHapticImpulse(.25f,.06f);}
        void OnApplicationFocus(bool value)
        {
            focused = value;
            if (!value)
            {
                held = 0;
                handTracking?.Stop();
            }
            if (coach) coach.Paused = !value || (practiceArea && practiceArea.IsPaused);
            if (training) training.SetFocus(value);
        }
        void OnApplicationPause(bool value) { OnApplicationFocus(!value); }
        void OnDisable() { held = 0; handTracking?.Stop(); if (coach) coach.StopDemonstration(); }

        public void ResetSession()
        {
            if (training) training.ResetTraining();
            if (coach) coach.StopDemonstration();
            if (handVisuals) handVisuals.SetHandsVisible(false);
            CurrentPhase = Phase.Ready;
            held = 0;
            SetTargetsVisible(false);
            startButton.gameObject.SetActive(true);
            buttonLabel.text = "START";
            title.text = "SILAT";
            ShowStartInstructions();
            ShowProgress(0, "READY TO BEGIN");
        }
        public void Begin()
        {
            if(practiceArea && !practiceArea.Contains(head.position)){practiceArea.ShowPrompt();return;}
            if (training && training.IsRunning) return;
            if (training && training.TryBegin()) return;
            if (CurrentPhase != Phase.Ready && CurrentPhase != Phase.Complete) return;
            if (!head || !leftController || !rightController) return;
            ResetSession();
            Quaternion yaw = Quaternion.Euler(0, head.eulerAngles.y, 0);
            leftTarget.transform.SetPositionAndRotation(head.position + yaw * leftOffset, yaw);
            rightTarget.transform.SetPositionAndRotation(head.position + yaw * rightOffset, yaw);
            countdown = 3;
            CurrentPhase = Phase.Countdown;
            startButton.gameObject.SetActive(false);
            title.text = "3";
            instruction.text = "Get ready";
            ShowProgress(0, "WARM-UP STARTS IN");
        }
        void Update()
        {
            if (!focused) return;
            if (!DesktopPreview)
                handTracking?.Update(this, UsesBareHands && !HandTracked(true) && !HandTracked(false) &&
                    PhysicalControllerTracked(UnityEngine.XR.XRNode.LeftHand) &&
                    PhysicalControllerTracked(UnityEngine.XR.XRNode.RightHand));
            if (wasUsingBareHands != UsesBareHands)
            {
                wasUsingBareHands = UsesBareHands;
                held = 0;
                if (CurrentPhase == Phase.Ready) ShowStartInstructions();
            }
            if(practiceArea && practiceArea.IsPaused){held=0;practiceArea.ShowPrompt();return;}
            if (CurrentPhase == Phase.Countdown)
            {
                countdown -= Time.deltaTime;
                title.text = Mathf.Max(1, Mathf.CeilToInt(countdown)).ToString();
                if (countdown > 0) return;
                CurrentPhase = Phase.Holding;
                SetTargetsVisible(true);
            }
            if (CurrentPhase == Phase.WarmingUp)
            {
                ShowProgress(coach.Progress, $"WARM-UP  /  {coach.Progress * 100:0}%  /  {warmupSpeed:0.##}x SPEED");
                if (coach.HasFinished) CompleteWarmup();
                return;
            }
            if (CurrentPhase != Phase.Holding) return;
            bool tracked = HandTracked(true) && HandTracked(false);
            bool left = tracked && Vector3.Distance(LeftHandPosition, leftTarget.transform.position) <= targetRadius;
            bool right = tracked && Vector3.Distance(RightHandPosition, rightTarget.transform.position) <= targetRadius;
            held = left && right ? held + Time.deltaTime : 0;
            leftTarget.SetContact(left, HoldProgress);
            rightTarget.SetContact(right, HoldProgress);
            title.text = "ACTIVATE";
            instruction.text = !tracked ? "Tracking lost. Bring both hands into view." :
                left && right ? "Hold steady. You're almost there." : "Move both palms into the rings.";
            ShowProgress(HoldProgress, $"HOLD {holdSeconds:0.#} SECONDS  /  {HoldProgress * 100:0}%");
            if (HoldProgress < 1) return;
            BeginWarmup();
        }
        void ShowStartInstructions()
        {
            instruction.text = UsesBareHands
                ? "Hands detected. Look at START and pinch your thumb and index finger."
                : "Bare hands recommended. Raise both hands to enable tracking, or select START with a controller.";
        }
        void BeginWarmup()
        {
            leftTarget.PlaySuccessBurst();
            rightTarget.PlaySuccessBurst();
            if (handVisuals) handVisuals.SetHandsVisible(true);
            // Set the phase before notifying listeners to prevent repeated activation.
            CurrentPhase = Phase.WarmingUp;
            onActivated.Invoke();
            if (!coach || !coach.demonstration)
            {
                CurrentPhase = Phase.Complete;
                title.text = "COACH NOT READY";
                instruction.text = "Assign a coach animation, then try again.";
                ShowProgress(0, "WARM-UP UNAVAILABLE");
                startButton.gameObject.SetActive(true);
                buttonLabel.text = "TRY AGAIN";
                return;
            }
            coach.PlayWarmup(warmupSpeed);
            coach.Paused = !focused;
            title.text = "WARM-UP";
            instruction.text = "Move freely on the mat. Try a few gentle arm movements before training begins.";
            ShowProgress(0, "WARM-UP IN PROGRESS");
        }
        void CompleteWarmup()
        {
            CurrentPhase = Phase.Complete;
            SetTargetsVisible(false);
            title.text = "WARM-UP COMPLETE";
            instruction.text = "Well done. Your warm-up is complete.";
            ShowProgress(1, "WARM-UP FINISHED  /  100%");
            buttonLabel.text = "RESTART WARM-UP";
            startButton.gameObject.SetActive(true);
            onWarmupCompleted.Invoke();
            if (training) training.Prepare();
        }
        void SetTargetsVisible(bool value)
        {
            leftTarget.ResetBurst();
            rightTarget.ResetBurst();
            leftTarget.gameObject.SetActive(value);
            rightTarget.gameObject.SetActive(value);
            leftTarget.SetState(false, 0);
            rightTarget.SetState(false, 0);
        }
        void ShowProgress(float value, string label)
        {
            progressFill.rectTransform.anchorMax = new Vector2(value, 1);
            progressLabel.text = label;
        }
    }
}
