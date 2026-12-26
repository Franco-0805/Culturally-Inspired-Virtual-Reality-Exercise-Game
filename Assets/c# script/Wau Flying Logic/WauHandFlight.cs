using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

[DisallowMultipleComponent]
public sealed class WauHandFlight : MonoBehaviour
{
    [SerializeField] private Transform trackingSpace;
    [SerializeField] private Transform head;
    [SerializeField] private WauPhysicsControl kite;
    [SerializeField] private WauGameStats round;
    [SerializeField] private MarkSpawner targets;
    [SerializeField] private ReturnToMainMenuButton exit;
    [SerializeField] private TMP_Text instructions;
    [SerializeField] private TMP_Text flightHud;
    [SerializeField] private TMP_Text guideHud;
    [SerializeField] private TMP_Text npcGuide;
    [SerializeField] private WauGameFlowManager grandmother;
    [SerializeField] private Button closeDialogue;
    [SerializeField] private XRBaseController simulationLeft;
    [SerializeField] private XRBaseController simulationRight;
    [SerializeField] private CulturalRoaming.ControllerHandVisuals simulationHands;
    [SerializeField] private GameObject trackedHandMeshes;
    [SerializeField] private GameObject lineReel;
    [SerializeField] private Transform assemblyBench;
    [SerializeField] private Transform outdoorLaunchStand;
    [SerializeField] private Material assemblyWood;
    [SerializeField] private Material assemblySail;
    [SerializeField] private Material assemblyCord;
    [SerializeField] private GameObject[] opponentPilotModels;
    [SerializeField] private GameObject guideRobotModel;
    [SerializeField] private AnimationClip guideRobotIdle;
    [SerializeField] private AnimationClip guideRobotWalk;

    private const float PinchDistance = 0.026f;
    private const float ReleaseDistance = 0.043f;
    private readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
    private readonly Grip left = new Grip();
    private readonly Grip right = new Grip();
    private XRHandSubsystem hands;
    private Grip activeGrip;
    private Grip assemblyGrip;
    private const float TrackingGrace = .18f;
    private float reacquireUntil = -1f;
    private float nextAlignmentPulse;
    private Transform lineAnchor;
    private Material pointerMaterial;
    private LineRenderer leftPointer;
    private LineRenderer rightPointer;
    private static readonly Color PointerColor = new Color(.66f, .68f, .70f, .83f);
    private static readonly Color TargetColor = new Color(.13f, .63f, 1f, 1f);
    private Vector3 previousLocalGrip;
    private Vector3 previousLocalAim;
    private Vector3 flightOffset;
    private Vector3 fieldForward;
    private Vector3 fieldRight;
    private bool awaitingKite;
    private bool hasPlayed;
    private WauGuideCompanion guideRobot;
    private WauGroundPreparation preparation;
    private WauGuidanceAgent.Stage? answeredStage;
    private bool controllerMode;

    private sealed class Grip
    {
        public bool Tracked;
        public bool Pinched;
        public bool JustPinched;
        public Vector3 LocalPosition;
        public Vector3 PointDirection;
        public Quaternion Rotation = Quaternion.identity;

        public void Read(XRHand hand)
        {
            JustPinched = false;
            Pose thumb = default;
            Pose index = default;
            Tracked = hand.isTracked &&
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out thumb) &&
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out index);
            if (!Tracked)
            {
                Pinched = false;
                return;
            }

            LocalPosition = (index.position + thumb.position) * 0.5f;
            PointDirection = Vector3.zero;
            if (hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out Pose wrist))
            {
                PointDirection = (index.position - wrist.position).normalized;
                Rotation = wrist.rotation;
            }
            bool wasPinched = Pinched;
            Pinched = Vector3.Distance(index.position, thumb.position)
                < (wasPinched ? ReleaseDistance : PinchDistance);
            JustPinched = Pinched && !wasPinched;
        }
    }

    private void Awake()
    {
        if (grandmother != null) grandmother.EnableRoundGuidance();
        if (simulationHands == null || simulationLeft == null || simulationRight == null) return;
#if UNITY_EDITOR
        if (trackedHandMeshes != null) trackedHandMeshes.SetActive(false);
#endif
        foreach (var controller in new[] { simulationLeft, simulationRight })
        {
            foreach (var interactor in controller.GetComponentsInChildren<XRBaseInteractor>(true))
                interactor.enabled = false;
            foreach (var line in controller.GetComponentsInChildren<LineRenderer>(true))
                line.enabled = false;
#if UNITY_EDITOR
            controller.gameObject.SetActive(true);
#endif
        }
    }

    private void ReadControllerGrip(Grip grip, XRBaseController controller)
    {
        bool wasPinched = grip.Pinched;
        grip.Tracked = controller.currentControllerState.isTracked;
        grip.Pinched = grip.Tracked && controller.activateInteractionState.active;
        grip.JustPinched = grip.Pinched && !wasPinched;
        Transform pose = controller.transform;
        grip.LocalPosition = trackingSpace.InverseTransformPoint(pose.position + pose.forward * .065f);
        grip.PointDirection = trackingSpace.InverseTransformDirection(pose.forward);
        grip.Rotation = Quaternion.Inverse(trackingSpace.rotation) * pose.rotation;
        simulationHands.SetHoldingObject(pose, grip.Pinched || (round.IsGameActive() && activeGrip == grip));
    }

    static bool ControllerAvailable(UnityEngine.XR.XRNode node)
    {
        var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        return device.isValid && (device.characteristics & UnityEngine.XR.InputDeviceCharacteristics.Controller) != 0 &&
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out var tracked) && tracked;
    }

    private void Start()
    {
        lineAnchor = new GameObject("Wau line grip").transform;
        lineAnchor.SetParent(trackingSpace, false);
        if (lineReel != null) lineReel.transform.SetParent(lineAnchor, false);
        var pointerShader = Shader.Find("Sprites/Default");
        if (pointerShader != null)
        {
            pointerMaterial = new Material(pointerShader);
            leftPointer = CreatePointer("Left Hand Aim Ray");
            rightPointer = CreatePointer("Right Hand Aim Ray");
        }
        fieldForward = Vector3.ProjectOnPlane(targets.transform.position - kite.transform.position, Vector3.up).normalized;
        fieldRight = Vector3.Cross(Vector3.up, fieldForward);
        var font = instructions ? instructions.font : TMP_Settings.defaultFontAsset;
        gameObject.AddComponent<WauOpponentFlight>().Configure(kite, round, targets, opponentPilotModels,
            head.GetComponent<Camera>(), font);
        if (guideRobotModel != null)
        {
            guideRobot = new GameObject("Kyle Wau Guide").AddComponent<WauGuideCompanion>();
            guideRobot.Initialize(head, guideRobotModel, guideRobotIdle, guideRobotWalk, font);
        }

        if (assemblyBench != null && outdoorLaunchStand != null)
        {
            preparation = gameObject.AddComponent<WauGroundPreparation>();
            preparation.Configure(assemblyBench, outdoorLaunchStand, kite, round.floatingStartObject,
                font, assemblyWood, assemblySail, assemblyCord, guideRobot);
        }
    }

    private LineRenderer CreatePointer(string objectName)
    {
        var pointer = new GameObject(objectName).AddComponent<LineRenderer>();
        pointer.transform.SetParent(lineAnchor, false);
        pointer.sharedMaterial = pointerMaterial;
        pointer.positionCount = 2;
        pointer.startWidth = .009f;
        pointer.endWidth = .004f;
        pointer.numCapVertices = 4;
        pointer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pointer.receiveShadows = false;
        pointer.enabled = false;
        return pointer;
    }

    private void OnDisable()
    {
        if (leftPointer != null) leftPointer.enabled = false;
        if (rightPointer != null) rightPointer.enabled = false;
        if (guideRobot != null) guideRobot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (lineAnchor != null) Destroy(lineAnchor.gameObject);
        if (pointerMaterial != null) Destroy(pointerMaterial);
        if (guideRobot != null) Destroy(guideRobot.gameObject);
    }

    private void Update()
    {
        bool previousMode = controllerMode;
#if UNITY_EDITOR
        controllerMode = simulationHands != null && simulationLeft != null && simulationRight != null;
#else
        bool useControllers = simulationHands && simulationLeft && simulationRight &&
            (ControllerAvailable(UnityEngine.XR.XRNode.LeftHand) || ControllerAvailable(UnityEngine.XR.XRNode.RightHand));
        if (useControllers != controllerMode)
        {
            controllerMode = useControllers;
            if (trackedHandMeshes) trackedHandMeshes.SetActive(!controllerMode);
            simulationLeft.gameObject.SetActive(controllerMode);
            simulationRight.gameObject.SetActive(controllerMode);
        }
#endif
        if (controllerMode)
        {
            ReadControllerGrip(left, simulationLeft);
            ReadControllerGrip(right, simulationRight);
        }
        else
        {
            if (hands == null || !hands.running)
            {
                SubsystemManager.GetSubsystems(subsystems);
                hands = subsystems.Find(subsystem => subsystem.running);
            }

            left.Read(hands != null ? hands.leftHand : default);
            right.Read(hands != null ? hands.rightHand : default);
        }

        bool inFlight = round.IsGameActive();
        if (inFlight)
        {
            // The kite string is the only aim cue during flight. Menu rays and
            // their physics queries are only needed on the ground.
            HideAimRays();
            bool requirePinch = true;
#if UNITY_EDITOR
            if (simulationHands != null) requirePinch = false;
#endif
            UpdateFlightGrip(previousMode != controllerMode, requirePinch, Time.unscaledTime);
        }
        else
        {
            activeGrip = null;
            reacquireUntil = -1f;
            if (UpdatePointer(left, leftPointer) || UpdatePointer(right, rightPointer)) return;
        }
        if (lineReel != null) lineReel.SetActive(inFlight && activeGrip != null);
        UpdateGuidance(inFlight);
    }

    private void HideAimRays()
    {
        if (leftPointer != null && leftPointer.enabled) leftPointer.enabled = false;
        if (rightPointer != null && rightPointer.enabled) rightPointer.enabled = false;
    }

    private void UpdateFlightGrip(bool sourceChanged, bool requirePinch, float now)
    {
        if (activeGrip != null && !activeGrip.Tracked)
        {
            // Freeze the line at its last valid pose during a brief occlusion.
            // An intentional pinch with the other hand can always take over.
            if (reacquireUntil < 0f) reacquireUntil = now + TrackingGrace;
            if (now < reacquireUntil && !left.JustPinched && !right.JustPinched) return;
            activeGrip = null;
        }
        if (activeGrip != null && requirePinch && !activeGrip.Pinched)
            activeGrip = null;

        bool resetPose = sourceChanged || reacquireUntil >= 0f || activeGrip == null;
        reacquireUntil = -1f;
        if (activeGrip == null)
            activeGrip = right.JustPinched ? right : left.JustPinched ? left : null;
        if (activeGrip == null) return;
        // Wrist and controller aim axes differ. Their first pair of poses
        // must never be interpreted as a steering movement.
        if (resetPose) CaptureGripReference(activeGrip);
        UpdateGrip();
    }

    private void UpdateGuidance(bool inFlight)
    {
        bool entered = head.position.z > 157.3f;
        bool roundComplete = hasPlayed && !inFlight && !awaitingKite;
        bool assembled = preparation == null || preparation.IsAssembled;
        bool delivering = preparation != null && preparation.IsBeingDelivered;
        bool leadOutside = assembled && !hasPlayed && !inFlight && !AtLaunchStand && outdoorLaunchStand != null;
        if (grandmother != null)
        {
            if (entered && assembled && !delivering && !hasPlayed && !inFlight)
                grandmother.OfferHistory(head, instructions ? instructions.font : TMP_Settings.defaultFontAsset);
            grandmother.GuidePlayer(head, entered || roundComplete, inFlight || leadOutside || delivering, roundComplete);
        }

        if (guideRobot != null && !delivering)
        {
            bool historyOpen = grandmother != null && grandmother.HistoryOpen;
            Vector3? waypoint = null;
            if (leadOutside)
                waypoint = new Vector3(287.1f, head.position.y, head.position.z > 159f ? 158.25f : 153.45f);
            else if (!assembled && head.position.z < 160.2f)
                waypoint = new Vector3(287.1f, head.position.y, entered ? 160.7f : 158.5f);
            guideRobot.Follow(!historyOpen, !inFlight, waypoint);
            if (answeredStage.HasValue && (historyOpen || inFlight || answeredStage.Value != CurrentGuideStage()))
            {
                answeredStage = null;
                guideRobot.ClearAnswer();
            }
            else if (answeredStage == WauGuidanceAgent.Stage.Assembly)
                guideRobot.ShowAnswer(preparation.Instruction);
        }

        string message;
        if (inFlight && activeGrip == null)
            message = controllerMode ? "Squeeze either trigger to take the line." : "Pinch with either hand to take the line.";
        else if (inFlight)
        {
#if UNITY_EDITOR
            message = kite.IsFlightPaused ? "Wau paused. Release G to continue." :
                "Steer with your hand. Cross opponent lines quickly for +30. Hold G to pause.";
#else
            message = controllerMode ? "Hold the trigger and move your controller to hit the sky markers." :
                "Pinch the line and move your hand to hit the sky markers.";
#endif
        }
        else if (grandmother != null && grandmother.HistoryOpen) message = "Read about Wau Bulan, or select Skip to continue.";
        else if (!assembled) message = entered ? preparation.Instruction : "Follow the stone path into the courtyard to build your Wau.";
        else if (delivering) message = preparation.Instruction;
        else if (awaitingKite) message = AtLaunchStand ? "Select the assembled Wau on the outdoor stand to launch." : "Return to the launch stand outside the wall.";
        else if (leadOutside) message = "Wau assembled. Follow Kyle through the gate to the outdoor stand.";
        else if (roundComplete) message = "Well done! Follow me to the woman by the pavilion for your score history.";
        else message = "Welcome! Aim at the floating Play button and select it.";

        if (instructions != null && instructions.text != message) instructions.text = message;
        if (npcGuide != null)
        {
            var label = npcGuide.transform.parent;
            label.gameObject.SetActive(entered && !inFlight && (grandmother == null || !grandmother.HistoryOpen));
            var facing = label.position - head.position;
            if (facing.sqrMagnitude > .01f) label.rotation = Quaternion.LookRotation(facing);
            if (npcGuide.text != message) npcGuide.text = message;
        }
        if (guideHud != null)
        {
            guideHud.transform.parent.gameObject.SetActive((entered || hasPlayed || preparation != null) && (grandmother == null || !grandmother.HistoryOpen));
            if (guideHud.text != message) guideHud.text = message;
        }
        if (flightHud != null)
        {
            flightHud.transform.parent.gameObject.SetActive(hasPlayed);
            if (hasPlayed)
            {
                int seconds = round.SecondsRemaining;
                string state = inFlight ? (kite.IsFlightPaused ? "PAUSED" : "FLY") : "COMPLETE";
                string status = $"{state}   |   TIME {seconds / 60:00}:{seconds % 60:00}   |   DIST {round.FlightDistance:F1} m\n" +
                    $"ALT {kite.Altitude:F1} m   |   SPD {kite.FlightSpeed:F1} m/s   |   SCORE {round.currentScore}";
                if (flightHud.text != status) flightHud.text = status;
            }
        }
    }

    private bool AtLaunchStand => outdoorLaunchStand == null ||
        (head.position.z < 157f && Vector3.ProjectOnPlane(head.position - outdoorLaunchStand.position,
            Vector3.up).sqrMagnitude <= 3.2f * 3.2f);

    private WauGuidanceAgent.Stage CurrentGuideStage()
    {
        if (preparation != null && !preparation.IsAssembled)
            return head.position.z > 157.3f ? WauGuidanceAgent.Stage.Assembly : WauGuidanceAgent.Stage.Arrival;
        if (!hasPlayed && (!AtLaunchStand || (preparation != null && !preparation.IsAtLaunchStand)))
            return WauGuidanceAgent.Stage.Outside;
        if (awaitingKite) return WauGuidanceAgent.Stage.Launch;
        if (!hasPlayed) return WauGuidanceAgent.Stage.Ready;
        return kite.IsReadyToLaunch ? WauGuidanceAgent.Stage.RoundFinished : WauGuidanceAgent.Stage.Landing;
    }

    private void AskGuide()
    {
        var stage = CurrentGuideStage();
        answeredStage = stage;
        guideRobot.ShowAnswer(stage == WauGuidanceAgent.Stage.Assembly ? preparation.Instruction : WauGuidanceAgent.NextStep(stage));
    }

    private void CaptureGripReference(Grip grip)
    {
        previousLocalGrip = grip.LocalPosition;
        previousLocalAim = grip.PointDirection;
    }

    private void UpdateGrip()
    {
        Vector3 localAim = activeGrip.PointDirection;
        lineAnchor.localPosition = activeGrip.LocalPosition;
        if (localAim.sqrMagnitude > .001f)
            lineAnchor.localRotation = Quaternion.LookRotation(localAim);

        Vector3 movement = trackingSpace.TransformVector(activeGrip.LocalPosition - previousLocalGrip);
        Vector3 oldAim = trackingSpace.TransformDirection(previousLocalAim);
        Vector3 newAim = trackingSpace.TransformDirection(localAim);
        CaptureGripReference(activeGrip);
        if (kite.IsFlightPaused) return;

        var steering = new Vector3(Vector3.Dot(movement, fieldRight) * 17.5f, movement.y * 12f,
            Vector3.Dot(movement, fieldForward) * 8.5f);
        if (oldAim.sqrMagnitude > .001f && newAim.sqrMagnitude > .001f)
        {
            float yaw = Mathf.DeltaAngle(Mathf.Atan2(oldAim.x, oldAim.z) * Mathf.Rad2Deg,
                Mathf.Atan2(newAim.x, newAim.z) * Mathf.Rad2Deg);
            float pitch = (Mathf.Asin(Mathf.Clamp(newAim.y, -1f, 1f)) -
                Mathf.Asin(Mathf.Clamp(oldAim.y, -1f, 1f))) * Mathf.Rad2Deg;
            steering.x += yaw * .22f;
            steering.y += pitch * .19f;
        }

        Vector3 limits = targets.spawnRange * .5f;
        flightOffset = Vector3.Min(Vector3.Max(flightOffset + steering, -limits), limits);
        kite.SetHandFlightTarget(targets.transform.position + fieldRight * flightOffset.x
            + Vector3.up * flightOffset.y + fieldForward * flightOffset.z);
    }

    private bool UpdatePointer(Grip grip, LineRenderer pointer)
    {
        bool aiming = grip.Tracked && grip.PointDirection.sqrMagnitude > 0.001f;
        if (pointer != null) pointer.enabled = aiming;
        Vector3 pinch = trackingSpace.TransformPoint(grip.LocalPosition);
        Quaternion handRotation = trackingSpace.rotation * grip.Rotation;
        if (assemblyGrip == grip && preparation != null)
        {
            if (pointer != null) pointer.enabled = false;
            if (grip.Tracked)
            {
                // Sample the release frame too. A quick move into or out of the
                // outline should use the visible pose rather than the previous frame.
                bool wasReady = preparation.ReadyToFit;
                preparation.MoveHeld(new Ray(pinch, trackingSpace.TransformDirection(grip.PointDirection)), handRotation);
                if (controllerMode && !wasReady && preparation.ReadyToFit && Time.unscaledTime >= nextAlignmentPulse)
                {
                    (grip == left ? simulationLeft : simulationRight).SendHapticImpulse(.25f, .045f);
                    nextAlignmentPulse = Time.unscaledTime + .25f;
                }
            }
            if (!grip.Tracked || !grip.Pinched)
            {
                preparation.Release(grip.Tracked);
                assemblyGrip = null;
            }
            return false;
        }
        if (!aiming && (!grip.Tracked || !grip.JustPinched)) return false;

        const float maxDistance = 6f;
        var ray = new Ray(trackingSpace.TransformPoint(grip.LocalPosition),
            trackingSpace.TransformDirection(grip.PointDirection));
        bool hitScene = Physics.Raycast(ray, out RaycastHit hit, maxDistance, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);
        float length = hitScene ? hit.distance : maxDistance;
        bool historyOpen = grandmother != null && grandmother.HistoryOpen;
        bool canClick = !round.IsGameActive() && !historyOpen;
        bool exitHit = canClick && exit != null && hitScene && hit.distance <= 4f &&
            hit.collider.GetComponentInParent<ReturnToMainMenuButton>() == exit;
        bool partHit = canClick && preparation != null && preparation.CanSelect(hitScene ? hit.transform : null, pinch);
        bool ready = canClick && AtLaunchStand && (preparation == null || preparation.IsAtLaunchStand);
        bool playHit = ready && !awaitingKite && kite.IsReadyToLaunch && hitScene &&
            hit.transform.IsChildOf(round.floatingStartObject.transform);
        bool kiteHit = ready && awaitingKite && activeGrip == null && kite.IsReadyToLaunch &&
            hitScene && hit.transform.IsChildOf(kite.transform);
        Button dialogueButton = null;
        if (historyOpen && grandmother.TryGetHistoryButton(ray, length, out Button hitButton, out float historyDistance))
        {
            length = historyDistance;
            dialogueButton = hitButton;
        }
        if (canClick && TryHitButton(closeDialogue, ray, length, out float closeDistance))
        {
            length = closeDistance;
            dialogueButton = closeDialogue;
        }
        float guideDistance = length;
        bool guideHit = canClick && !partHit && !kiteHit && !playHit && guideRobot != null && guideRobot.TryHit(ray, length, out guideDistance);
        if (guideHit)
        {
            length = guideDistance;
            dialogueButton = null;
        }

        if (pointer != null)
        {
            Color color = guideHit || dialogueButton != null || exitHit || partHit || playHit || kiteHit ? TargetColor : PointerColor;
            pointer.startColor = color;
            pointer.endColor = color;
            pointer.SetPosition(0, ray.origin);
            pointer.SetPosition(1, ray.GetPoint(length));
        }

        if (!grip.JustPinched) return false;
        if (guideHit) AskGuide();
        else if (dialogueButton != null) dialogueButton.onClick.Invoke();
        else if (exitHit) exit.GoBackToMainMenu();
        else if (partHit)
        {
            assemblyGrip = grip;
            preparation.Grab(ray, handRotation, controllerMode || !preparation.CanSelect(null, pinch));
        }
        else if (playHit)
        {
            awaitingKite = true;
            activeGrip = null;
            round.floatingStartObject.SetActive(false);
        }
        else if (kiteHit)
        {
            lineAnchor.position = ray.origin;
            if (!kite.LaunchFromHand(lineAnchor, targets.transform.position)) return false;

            activeGrip = grip;
            HideAimRays();
            CaptureGripReference(grip);
            flightOffset = Vector3.zero;
            awaitingKite = false;
            hasPlayed = true;
            round.StartGameStats();
        }
        return guideHit || dialogueButton != null || exitHit || partHit || playHit || kiteHit;
    }

    private static bool TryHitButton(Button button, Ray ray, float maxDistance, out float distance)
    {
        distance = maxDistance;
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable()) return false;
        var rect = (RectTransform)button.transform;
        return new Plane(rect.forward, rect.position).Raycast(ray, out distance) &&
            distance <= maxDistance && rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance)));
    }
}
