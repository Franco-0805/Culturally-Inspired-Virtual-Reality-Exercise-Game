using System.Collections.Generic;
using System.Linq;
using FYP2.Dragon;
using FYP2.Lantern;
using FYP2.TaiChi;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.Shared
{
    /// <summary>
    /// Drives realistic 26-bone VR hands (LeftHand / RightHand from XR Hands) attached directly as the
    /// ActionBasedController modelPrefab, smoothly blending 5 independent fingers across Relaxed Idle,
    /// UI Ray Pointing, Contextual Prop Grip (Torch / Paddle / Drumstick), and Tai Chi Open Palm.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class ArticulatedVrHandVisuals : MonoBehaviour
    {
        [SerializeField] bool isLeftHand;
        [SerializeField] float blendSpeed = 11f;
        [SerializeField] Vector3 palmOffset = new Vector3(0f, -0.012f, 0.016f);
        [SerializeField] float ergonomicPronationDeg = 22f;

        struct FingerJoint
        {
            public Transform bone;
            public Quaternion rest;
            public Vector3 localAxis;
            public float maxAngle;
            public int fingerIndex; // 0=Thumb, 1=Index, 2=Middle, 3=Ring, 4=Little
        }

        readonly List<FingerJoint> joints = new List<FingerJoint>(18);
        readonly float[] currentCurls = new float[5];
        readonly float[] targetCurls = new float[5];

        // 0=Thumb, 1=Index, 2=Middle, 3=Ring, 4=Little
        static readonly float[] IdlePose   = { 0.24f, 0.26f, 0.34f, 0.42f, 0.48f };
        static readonly float[] PointPose  = { 0.56f, 0.02f, 0.86f, 0.92f, 0.95f };
        static readonly float[] GripPose   = { 0.52f, 0.86f, 0.92f, 0.95f, 0.97f };
        static readonly float[] TaiChiPose = { 0.08f, 0.09f, 0.13f, 0.16f, 0.19f };

        ActionBasedController controller;
        XRBaseInteractor[] interactors;
        XRRayInteractor[] rayInteractors;
        Transform handMeshRoot;
        Quaternion baseRootLocalRot;
        float currentTaiChiRoll;
        bool initialized;

        // Cached scene gameplay context (discovered once on Start; zero per-frame FindObjectOfType!)
        FestivalTorch lanternTorch;
        DragonBoatFestival dragonBoat;
        TaiChiPracticeGame taiChiGame;

        public bool IsLeftHand
        {
            get => isLeftHand;
            set => isLeftHand = value;
        }

        void Start()
        {
            Initialize();
        }

        void Initialize()
        {
            if (initialized) return;
            initialized = true;

            controller = GetComponentInParent<ActionBasedController>();
            if (controller)
            {
                string n = controller.name.ToLowerInvariant();
                if (n.Contains("left")) isLeftHand = true;
                else if (n.Contains("right")) isLeftHand = false;
                interactors = controller.GetComponentsInChildren<XRBaseInteractor>(true);
                rayInteractors = controller.GetComponentsInChildren<XRRayInteractor>(true);
            }

            lanternTorch = FindObjectOfType<FestivalTorch>();
            dragonBoat = FindObjectOfType<DragonBoatFestival>();
            taiChiGame = FindObjectOfType<TaiChiPracticeGame>();

            // Align the child FBX mesh root cleanly inside this controller model root
            handMeshRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            string prefix = isLeftHand ? "L_" : "R_";
            var bones = GetComponentsInChildren<Transform>(true);
            Transform FindBone(string suffix) => bones.FirstOrDefault(t => t.name == prefix + suffix);

            var wrist = FindBone("Wrist");
            var palm = FindBone("Palm");
            var indexProx = FindBone("IndexProximal");
            var middleProx = FindBone("MiddleProximal");
            var littleProx = FindBone("LittleProximal");
            var thumbProx = FindBone("ThumbProximal");
            var middleTip = FindBone("MiddleTip");

            if (wrist && indexProx && middleProx && littleProx && thumbProx)
            {
                if (handMeshRoot != transform)
                {
                    // Align bone forward (wrist -> middle knuckle) to local +Z and radial edge (little -> index) to local +Y
                    Vector3 curFwd = (middleProx.position - wrist.position).normalized;
                    Vector3 curUp = Vector3.ProjectOnPlane(indexProx.position - littleProx.position, curFwd).normalized;
                    if (curFwd.sqrMagnitude > 0.001f && curUp.sqrMagnitude > 0.001f)
                    {
                        Quaternion currentWorldBasis = Quaternion.LookRotation(curFwd, curUp);
                        float rollDeg = isLeftHand ? -ergonomicPronationDeg : ergonomicPronationDeg;
                        Quaternion targetWorldBasis = transform.rotation * Quaternion.Euler(0f, 0f, rollDeg);
                        handMeshRoot.rotation = targetWorldBasis * Quaternion.Inverse(currentWorldBasis) * handMeshRoot.rotation;
                    }

                    // Anchor palm grip cavity cleanly at controller origin (+ small palmOffset)
                    Vector3 anchorWorld = palm
                        ? Vector3.Lerp(palm.position, middleProx.position, 0.25f)
                        : Vector3.Lerp(wrist.position, middleProx.position, 0.58f);
                    Vector3 desiredWorld = transform.TransformPoint(palmOffset);
                    handMeshRoot.position += desiredWorld - anchorWorld;
                }

                baseRootLocalRot = handMeshRoot.localRotation;

                // Compute anatomical palm normal pointing INTO the curled-finger cavity
                Vector3 palmNormal = Vector3.Cross(indexProx.position - wrist.position, littleProx.position - wrist.position).normalized;
                Vector3 curlReference = middleTip
                    ? (middleTip.position - middleProx.position) + (thumbProx.position - wrist.position) * 0.5f
                    : (thumbProx.position - wrist.position);
                if (Vector3.Dot(palmNormal, curlReference) < 0f)
                    palmNormal = -palmNormal;

                string[] fingerNames = { "Index", "Middle", "Ring", "Little" };
                for (int f = 0; f < fingerNames.Length; f++)
                {
                    int fingerIdx = f + 1;
                    var prox = FindBone(fingerNames[f] + "Proximal");
                    var inter = FindBone(fingerNames[f] + "Intermediate");
                    var dist = FindBone(fingerNames[f] + "Distal");
                    var tip = FindBone(fingerNames[f] + "Tip");
                    if (!prox || !inter || !dist || !tip) continue;

                    Vector3 fDir = (tip.position - prox.position).normalized;
                    Vector3 worldAxis = Vector3.Cross(fDir, palmNormal).normalized;
                    // Self-verify flexion direction guarantees fingers ALWAYS curl into palm, never backward
                    Vector3 testCurl = Quaternion.AngleAxis(18f, worldAxis) * fDir;
                    if (Vector3.Dot(testCurl, palmNormal) < Vector3.Dot(fDir, palmNormal))
                        worldAxis = -worldAxis;

                    AddJoint(prox, worldAxis, 62f, fingerIdx);
                    AddJoint(inter, worldAxis, 76f, fingerIdx);
                    AddJoint(dist, worldAxis, 46f, fingerIdx);
                }

                var thumbMeta = FindBone("ThumbMetacarpal");
                var thumbDist = FindBone("ThumbDistal");
                var thumbTip = FindBone("ThumbTip");
                Vector3 tDir = ((thumbTip ? thumbTip.position : (thumbDist ? thumbDist.position : thumbProx.position)) - thumbProx.position).normalized;
                Vector3 tTowardPalm = (middleProx.position - thumbProx.position).normalized;
                if (tDir.sqrMagnitude > 0.001f && tTowardPalm.sqrMagnitude > 0.001f)
                {
                    Vector3 thumbAxis = Vector3.Cross(tDir, tTowardPalm).normalized;
                    Vector3 testThumb = Quaternion.AngleAxis(18f, thumbAxis) * tDir;
                    if (Vector3.Dot(testThumb, tTowardPalm) < Vector3.Dot(tDir, tTowardPalm))
                        thumbAxis = -thumbAxis;

                    AddJoint(thumbMeta, thumbAxis, 26f, 0);
                    AddJoint(thumbProx, thumbAxis, 32f, 0);
                    AddJoint(thumbDist, thumbAxis, 26f, 0);
                }
            }

            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;

            for (int i = 0; i < 5; i++)
                currentCurls[i] = targetCurls[i] = IdlePose[i];
            ApplyPose();
        }

        void AddJoint(Transform bone, Vector3 worldAxis, float maxAngle, int fingerIndex)
        {
            if (!bone || worldAxis.sqrMagnitude < 0.01f) return;
            joints.Add(new FingerJoint
            {
                bone = bone,
                rest = bone.localRotation,
                localAxis = bone.InverseTransformDirection(worldAxis).normalized,
                maxAngle = maxAngle,
                fingerIndex = fingerIndex
            });
        }

        void LateUpdate()
        {
            if (!initialized) Initialize();

            ReadLiveInputs(out float gripAxis, out float triggerAxis);
            bool pointingUi = IsHoveringUi();
            bool holdingProp = IsHoldingSceneProp(gripAxis);
            bool taiChiOpen = !holdingProp && !pointingUi && IsTaiChiPracticing();

            float targetRoll = 0f;
            if (holdingProp)
            {
                for (int i = 0; i < 5; i++) targetCurls[i] = GripPose[i];
            }
            else if (pointingUi || (triggerAxis > 0.15f && gripAxis < 0.35f))
            {
                for (int i = 0; i < 5; i++) targetCurls[i] = PointPose[i];
                // Subtle index trigger pull feedback while clicking UI
                targetCurls[1] = Mathf.Lerp(PointPose[1], 0.32f, triggerAxis);
            }
            else if (taiChiOpen)
            {
                for (int i = 0; i < 5; i++)
                    targetCurls[i] = Mathf.Lerp(TaiChiPose[i], GripPose[i], gripAxis);
                // Graceful Tai Chi palm softening pronation when fingers are open
                targetRoll = (isLeftHand ? -14f : 14f) * (1f - gripAxis);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                    targetCurls[i] = Mathf.Lerp(IdlePose[i], GripPose[i], gripAxis);
                // Light index squeeze when pulling trigger in idle
                if (triggerAxis > 0.05f && gripAxis < 0.3f)
                    targetCurls[1] = Mathf.Lerp(targetCurls[1], 0.68f, triggerAxis);
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float step = 1f - Mathf.Exp(-blendSpeed * dt);
            for (int i = 0; i < 5; i++)
                currentCurls[i] = Mathf.Lerp(currentCurls[i], targetCurls[i], step);

            currentTaiChiRoll = Mathf.Lerp(currentTaiChiRoll, targetRoll, step);
            if (handMeshRoot && handMeshRoot != transform)
                handMeshRoot.localRotation = Quaternion.Euler(0f, 0f, currentTaiChiRoll) * baseRootLocalRot;

            ApplyPose();
        }

        void ApplyPose()
        {
            for (int i = 0; i < joints.Count; i++)
            {
                var j = joints[i];
                if (j.bone)
                    j.bone.localRotation = j.rest * Quaternion.AngleAxis(j.maxAngle * currentCurls[j.fingerIndex], j.localAxis);
            }
        }

        void ReadLiveInputs(out float grip, out float trigger)
        {
            grip = 0f;
            trigger = 0f;

            if (controller)
            {
                if (controller.selectActionValue.action != null)
                    grip = Mathf.Max(grip, controller.selectActionValue.action.ReadValue<float>());
                else if (controller.selectAction.action != null && controller.selectAction.action.IsPressed())
                    grip = 1f;

                if (controller.activateActionValue.action != null)
                    trigger = Mathf.Max(trigger, controller.activateActionValue.action.ReadValue<float>());
                else if (controller.activateAction.action != null && controller.activateAction.action.IsPressed())
                    trigger = 1f;
            }

            var device = InputDevices.GetDeviceAtXRNode(isLeftHand ? XRNode.LeftHand : XRNode.RightHand);
            if (device.isValid)
            {
                if (device.TryGetFeatureValue(CommonUsages.grip, out float hwGrip))
                    grip = Mathf.Max(grip, hwGrip);
                if (device.TryGetFeatureValue(CommonUsages.trigger, out float hwTrigger))
                    trigger = Mathf.Max(trigger, hwTrigger);
            }

            grip = Mathf.Clamp01(grip);
            trigger = Mathf.Clamp01(trigger);
        }

        bool IsHoveringUi()
        {
            if (rayInteractors == null) return false;
            for (int i = 0; i < rayInteractors.Length; i++)
            {
                var ray = rayInteractors[i];
                if (ray && ray.isActiveAndEnabled && ray.enableUIInteraction &&
                    ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject != null)
                {
                    return true;
                }
            }
            return false;
        }

        bool IsHoldingSceneProp(float gripAxis)
        {
            // 1. Direct XRI Grab Interactor selection (works across any grab interactable!)
            if (interactors != null)
            {
                for (int i = 0; i < interactors.Length; i++)
                {
                    if (interactors[i] && interactors[i].hasSelection)
                        return true;
                }
            }

            // 2. Lantern Riddles ceremonial torch (equipped onto controller without XRGrab selection)
            if (lanternTorch && lanternTorch.IsCarried)
            {
                float d = Vector3.Distance(lanternTorch.transform.position, transform.position);
                if (d < 0.22f) return true;
            }

            // 3. Dragon Boat active drumsticks or paddle
            if (dragonBoat)
            {
                bool inPlay = dragonBoat.Phase == DragonRacePhase.Practice || dragonBoat.Phase == DragonRacePhase.Racing;
                if (inPlay)
                {
                    if (dragonBoat.Mode == DragonRaceMode.Drumming)
                    {
                        var stick = isLeftHand ? dragonBoat.leftStick : dragonBoat.rightStick;
                        if (stick && stick.gameObject.activeInHierarchy) return true;
                    }
                    else if (dragonBoat.Mode == DragonRaceMode.Rowing)
                    {
                        if (dragonBoat.playerPaddle && dragonBoat.playerPaddle.gameObject.activeInHierarchy && gripAxis > 0.35f)
                            return true;
                    }
                }
            }

            return false;
        }

        bool IsTaiChiPracticing()
        {
            return taiChiGame && taiChiGame.flow && taiChiGame.flow.Phase == SessionPhase.Playing;
        }
    }
}
