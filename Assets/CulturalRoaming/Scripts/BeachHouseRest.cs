using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    [DefaultExecutionOrder(14000)]
    public sealed class BeachHouseRest : MonoBehaviour
    {
        enum Phase { Exploring, LyingDown, Sleeping, AwaitingWake, Refocusing, StandingUp }

        const int MealsBeforeRest = 3;
        const float SleepyNoticeSeconds = 18f;
        const float ApproachSeconds = 1f;
        const float LaySeconds = 1.65f;
        const float SleepSeconds = 5f;
        const float FocusSeconds = 1.85f;
        const float StandSeconds = 1.55f;
        const string WakeReminder = "<size=30>Sudah tiba masa untuk bangun</size>\n<b>A / Enter</b>  ·  Bangun";

        CulturalRoamingModule module;
        BeachHouseBed bed;
        BeachHouseWakeFocus wakeFocus;
        Transform house, eye, offset;
        GameObject overlay;
        TMP_Text message;
        Image curtain;
        Behaviour[] controls;
        bool[] controlsWereEnabled;
        CharacterController[] capsules;
        bool[] capsulesWereEnabled;
        Transform[] hands;
        Pose[] handPoses;
        Pose savedOffset;
        Vector3 entryEye;
        Quaternion restRotation;
        Phase phase;
        int meals;
        float elapsed, dwell, notice;
        bool wasWakeButtonDown;

        public bool IsActive => phase != Phase.Exploring;
        public bool IsSleepy => meals >= MealsBeforeRest;
        public bool WaitingForWake => phase == Phase.AwaitingWake;

        internal void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            house = owner.malayArea.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Beach House");
            if (!house) return;
            bed = new GameObject("Beach House · Rest bed").AddComponent<BeachHouseBed>();
            bed.Build(house);
            eye = owner.origin.Camera.transform;
            offset = owner.origin.CameraFloorOffsetObject.transform;
            wakeFocus = eye.gameObject.AddComponent<BeachHouseWakeFocus>();
            wakeFocus.SetAmount(0);
            BuildOverlay();
        }

        internal void RegisterMeal()
        {
            if (!bed || IsSleepy || IsActive) return;
            if (++meals == MealsBeforeRest) notice = SleepyNoticeSeconds;
        }

        internal void ResetSession()
        {
            Finish();
            meals = 0;
        }

        void LateUpdate()
        {
            if (!bed) return;
            var controller = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool aDown);
            bool wakePressed = aDown && !wasWakeButtonDown ||
                Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame);
            wasWakeButtonDown = aDown;

            if (!module.InMalay || module.IsTravelling || !house.gameObject.activeInHierarchy)
            {
                Finish();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (!IsActive)
            {
                UpdateApproach(dt);
                return;
            }

            elapsed += dt;
            switch (phase)
            {
                case Phase.LyingDown:
                    float laying = Smooth(elapsed / LaySeconds);
                    ApplyPose(laying);
                    ShowOverlay(Smooth(elapsed / (LaySeconds * .78f)), "");
                    if (elapsed >= LaySeconds)
                    {
                        phase = Phase.Sleeping;
                        elapsed = 0;
                    }
                    break;
                case Phase.Sleeping:
                    ApplyPose(1);
                    if (elapsed >= SleepSeconds)
                    {
                        phase = Phase.AwaitingWake;
                        ShowOverlay(1f, WakeReminder);
                    }
                    else ShowOverlay(1f, "<size=64>Zzz</size>", .7f + Mathf.Sin(elapsed * 2.7f) * .2f);
                    break;
                case Phase.AwaitingWake:
                    ApplyPose(1);
                    ShowOverlay(1f, WakeReminder);
                    if (wakePressed)
                    {
                        phase = Phase.Refocusing;
                        elapsed = 0;
                    }
                    break;
                case Phase.Refocusing:
                    float focus = Smooth(elapsed / FocusSeconds);
                    ApplyPose(1);
                    wakeFocus.SetAmount(1f - focus);
                    ShowOverlay(1f - Smooth(elapsed / .8f), "");
                    if (elapsed >= FocusSeconds)
                    {
                        phase = Phase.StandingUp;
                        elapsed = 0;
                    }
                    break;
                case Phase.StandingUp:
                    ApplyPose(1f - Smooth(elapsed / StandSeconds));
                    if (elapsed >= StandSeconds) Finish();
                    break;
            }
        }

        void UpdateApproach(float dt)
        {
            Vector3 inside = house.InverseTransformPoint(eye.position);
            bool atBedside = Mathf.Abs(inside.x) < 3.8f && Mathf.Abs(inside.z) < 3.3f &&
                Vector3.ProjectOnPlane(eye.position - bed.Approach, Vector3.up).sqrMagnitude < .64f;
            dwell = IsSleepy && atBedside ? dwell + dt : 0;
            if (dwell >= ApproachSeconds)
            {
                Begin();
                return;
            }
            notice = Mathf.Max(0, notice - dt);
            if (IsSleepy && atBedside)
                ShowOverlay(0, "Berehat di sini…", 1, -.21f);
            else if (notice > 0)
                ShowOverlay(0, "<b>Rasa mengantuk</b>\nPergerakan lebih perlahan.\nBerehat di Beach House.", 1, -.21f);
            else if (overlay.activeSelf) overlay.SetActive(false);
        }

        void Begin()
        {
            savedOffset = new Pose(offset.localPosition, offset.localRotation);
            entryEye = eye.position;
            var bedGaze = Quaternion.LookRotation(-bed.transform.forward + Vector3.up * .37f, Vector3.up);
            restRotation = bedGaze * Quaternion.Inverse(eye.rotation);
            var rig = module.origin;
            controls = rig.GetComponentsInChildren<Behaviour>(true).Where(c =>
                c is LocomotionProvider || c is XRBaseInteractor || c is CharacterControllerDriver).ToArray();
            controlsWereEnabled = controls.Select(c => c.enabled).ToArray();
            capsules = rig.GetComponentsInChildren<CharacterController>(true);
            capsulesWereEnabled = capsules.Select(c => c.enabled).ToArray();
            hands = rig.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "Left Virtual Hand" || t.name == "Right Virtual Hand").ToArray();
            handPoses = hands.Select(t => new Pose(t.localPosition, t.localRotation)).ToArray();
            foreach (var control in controls) control.enabled = false;
            foreach (var capsule in capsules) capsule.enabled = false;
            elapsed = 0;
            notice = dwell = 0;
            phase = Phase.LyingDown;
            ShowOverlay(0, "");
        }

        void ApplyPose(float weight)
        {
            offset.SetLocalPositionAndRotation(savedOffset.position, savedOffset.rotation);
            Vector3 currentEye = eye.position;
            // Apply the bed pose to the camera offset so the camera keeps receiving head tracking.
            Quaternion rotation = Quaternion.Slerp(Quaternion.identity, restRotation, weight);
            offset.rotation = rotation * offset.rotation;
            offset.position += currentEye + (bed.RestingEye - entryEye) * weight - eye.position;

            for (int i = 0; i < hands.Length; i++)
            {
                var hand = hands[i];
                if (!hand || !hand.parent) continue;
                float side = hand.name.StartsWith("Left") ? 1f : -1f;
                var position = bed.transform.TransformPoint(new Vector3(side * .31f, .73f, -.02f));
                var relaxed = Quaternion.LookRotation(-bed.transform.forward, Vector3.up) * Quaternion.Euler(12f, 0, side * 12f);
                hand.SetPositionAndRotation(Vector3.Lerp(hand.parent.TransformPoint(handPoses[i].position), position, weight),
                    Quaternion.Slerp(hand.parent.rotation * handPoses[i].rotation, relaxed, weight));
            }
        }

        void Finish()
        {
            if (IsActive)
            {
                if (offset) offset.SetLocalPositionAndRotation(savedOffset.position, savedOffset.rotation);
                for (int i = 0; i < hands.Length; i++)
                    if (hands[i]) hands[i].SetLocalPositionAndRotation(handPoses[i].position, handPoses[i].rotation);
                for (int i = 0; i < controls.Length; i++)
                    if (controls[i]) controls[i].enabled = controlsWereEnabled[i];
                for (int i = 0; i < capsules.Length; i++)
                    if (capsules[i]) capsules[i].enabled = capsulesWereEnabled[i];
                meals = 0;
            }
            phase = Phase.Exploring;
            elapsed = dwell = notice = 0;
            if (wakeFocus) wakeFocus.SetAmount(0);
            if (overlay) overlay.SetActive(false);
        }

        static float Smooth(float fraction) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));

        void BuildOverlay()
        {
            overlay = new GameObject("Beach House rest overlay", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)overlay.transform;
            rect.SetParent(eye, false);
            rect.localPosition = Vector3.forward * .48f;
            rect.localScale = Vector3.one * .001f;
            rect.sizeDelta = Vector2.one * 4600f;
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = module.origin.Camera;
            canvas.sortingOrder = 520;
            curtain = new GameObject("Closed eyes", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            curtain.transform.SetParent(rect, false);
            curtain.rectTransform.sizeDelta = rect.sizeDelta;
            curtain.raycastTarget = false;
            message = new GameObject("Sleep and wake reminder", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            message.transform.SetParent(rect, false);
            message.rectTransform.sizeDelta = new Vector2(525, 155);
            message.fontSize = 25;
            message.alignment = TextAlignmentOptions.Center;
            message.enableWordWrapping = true;
            message.overflowMode = TextOverflowModes.Truncate;
            message.raycastTarget = false;
            overlay.SetActive(false);
        }

        void ShowOverlay(float black, string text, float alpha = 1f, float y = 0f)
        {
            curtain.color = new Color(0, 0, 0, black);
            curtain.enabled = black > .001f;
            message.rectTransform.anchoredPosition = new Vector2(0, y * 1000f);
            message.color = new Color(1, .93f, .77f, alpha);
            message.text = text;
            overlay.SetActive(black > .001f || text.Length != 0);
        }

        void OnDisable() => Finish();

        void OnDestroy()
        {
            Finish();
            if (overlay) Destroy(overlay);
            if (wakeFocus) Destroy(wakeFocus);
            if (bed) Destroy(bed.gameObject);
        }
    }
}
