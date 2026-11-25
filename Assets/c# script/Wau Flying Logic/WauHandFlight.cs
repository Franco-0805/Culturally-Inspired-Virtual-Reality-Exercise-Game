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

    private const float PinchDistance = 0.026f;
    private const float ReleaseDistance = 0.043f;
    private readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
    private readonly Grip left = new Grip();
    private readonly Grip right = new Grip();
    private XRHandSubsystem hands;
    private Grip activeGrip;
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

    private sealed class Grip
    {
        public bool Tracked;
        public bool Pinched;
        public bool JustPinched;
        public Vector3 LocalPosition;
        public Vector3 PointDirection;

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
#if UNITY_EDITOR
        if (simulationHands == null || simulationLeft == null || simulationRight == null) return;
        if (trackedHandMeshes != null) trackedHandMeshes.SetActive(false);
        foreach (var controller in new[] { simulationLeft, simulationRight })
        {
            foreach (var interactor in controller.GetComponentsInChildren<XRBaseInteractor>(true))
                interactor.enabled = false;
            foreach (var line in controller.GetComponentsInChildren<LineRenderer>(true))
                line.enabled = false;
            controller.gameObject.SetActive(true);
        }
#else
        if (simulationHands != null) simulationHands.enabled = false;
#endif
    }

#if UNITY_EDITOR
    private void ReadSimulatedGrip(Grip grip, XRBaseController controller)
    {
        bool wasPinched = grip.Pinched;
        grip.Tracked = controller.currentControllerState.isTracked;
        grip.Pinched = grip.Tracked && controller.activateInteractionState.active;
        grip.JustPinched = grip.Pinched && !wasPinched;
        Transform pose = controller.transform;
        grip.LocalPosition = trackingSpace.InverseTransformPoint(pose.position + pose.forward * .065f);
        grip.PointDirection = trackingSpace.InverseTransformDirection(pose.forward);
        simulationHands.SetHoldingObject(pose, grip.Pinched || (round.IsGameActive() && activeGrip == grip));
    }
#endif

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
        gameObject.AddComponent<WauOpponentFlight>().Configure(kite, round, targets);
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
    }

    private void OnDestroy()
    {
        if (lineAnchor != null) Destroy(lineAnchor.gameObject);
        if (pointerMaterial != null) Destroy(pointerMaterial);
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (simulationHands != null && simulationLeft != null && simulationRight != null)
        {
            ReadSimulatedGrip(left, simulationLeft);
            ReadSimulatedGrip(right, simulationRight);
        }
        else
#endif
        {
            if (hands == null || !hands.running)
            {
                SubsystemManager.GetSubsystems(subsystems);
                hands = subsystems.Find(subsystem => subsystem.running);
            }

            left.Read(hands != null ? hands.leftHand : default);
            right.Read(hands != null ? hands.rightHand : default);
        }

        bool clickedLeft = UpdatePointer(left, leftPointer);
        if (clickedLeft || UpdatePointer(right, rightPointer)) return;

        bool inFlight = round.IsGameActive();
        if (!inFlight) activeGrip = null;
        bool releaseFlight = inFlight && activeGrip != null && !activeGrip.Pinched;
#if UNITY_EDITOR
        if (simulationHands != null) releaseFlight = false;
#endif
        if (activeGrip != null && (!activeGrip.Tracked || releaseFlight))
            activeGrip = null;

        if (inFlight && activeGrip == null)
        {
            if (right.JustPinched) activeGrip = right;
            else if (left.JustPinched) activeGrip = left;
            if (activeGrip != null) CaptureGripReference(activeGrip);
        }

        if (lineReel != null) lineReel.SetActive(inFlight && activeGrip != null);
        if (inFlight && activeGrip != null) UpdateGrip();
        UpdateGuidance(inFlight);
    }

    private void UpdateGuidance(bool inFlight)
    {
        bool entered = head.position.z > 157.3f;
        bool roundComplete = hasPlayed && !inFlight && !awaitingKite;
        if (grandmother != null)
        {
            if (entered && !hasPlayed && !inFlight)
                grandmother.OfferHistory(head, instructions ? instructions.font : TMP_Settings.defaultFontAsset);
            grandmother.GuidePlayer(head, entered, inFlight, roundComplete);
        }

        string message;
        if (inFlight)
        {
#if UNITY_EDITOR
            message = kite.IsFlightPaused ? "Wau paused. Release G to continue." :
                "Steer with your hand. Cross opponent lines quickly for +30. Hold G to pause.";
#else
            message = "Pinch the line and move your hand to hit the sky markers.";
#endif
        }
        else if (grandmother != null && grandmother.HistoryOpen) message = "Read about Wau Bulan, or select Skip to go straight to play.";
        else if (awaitingKite) message = "Select the Wau on its stand to launch.";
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
            guideHud.transform.parent.gameObject.SetActive((entered || hasPlayed) && (grandmother == null || !grandmother.HistoryOpen));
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
        if (!aiming) return false;

        const float maxDistance = 6f;
        var ray = new Ray(trackingSpace.TransformPoint(grip.LocalPosition),
            trackingSpace.TransformDirection(grip.PointDirection));
        bool hitScene = Physics.Raycast(ray, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Collide);
        float length = hitScene ? hit.distance : maxDistance;
        bool historyOpen = grandmother != null && grandmother.HistoryOpen;
        bool canClick = !round.IsGameActive() && !historyOpen;
        bool exitHit = canClick && exit != null && hitScene && hit.distance <= 4f &&
            hit.collider.GetComponentInParent<ReturnToMainMenuButton>() == exit;
        bool playHit = canClick && !awaitingKite && kite.IsReadyToLaunch && hitScene &&
            hit.transform.IsChildOf(round.floatingStartObject.transform);
        bool kiteHit = canClick && awaitingKite && activeGrip == null && kite.IsReadyToLaunch &&
            hitScene && hit.transform.IsChildOf(kite.transform);
        Button dialogueButton = null;
        if (historyOpen && grandmother.TryGetHistoryButton(ray, length, out Button hitButton, out float historyDistance))
        {
            length = historyDistance;
            dialogueButton = hitButton;
        }
        if (canClick && closeDialogue != null && closeDialogue.isActiveAndEnabled && closeDialogue.IsInteractable())
        {
            var rect = (RectTransform)closeDialogue.transform;
            var plane = new Plane(rect.forward, rect.position);
            if (plane.Raycast(ray, out float distance) && distance <= length &&
                rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance))))
            {
                length = distance;
                dialogueButton = closeDialogue;
            }
        }

        if (pointer != null)
        {
            Color color = dialogueButton != null || exitHit || playHit || kiteHit ? TargetColor : PointerColor;
            pointer.startColor = color;
            pointer.endColor = color;
            pointer.SetPosition(0, ray.origin);
            pointer.SetPosition(1, ray.GetPoint(length));
        }

        if (!grip.JustPinched) return false;
        if (dialogueButton != null) dialogueButton.onClick.Invoke();
        else if (exitHit) exit.GoBackToMainMenu();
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
            CaptureGripReference(grip);
            flightOffset = Vector3.zero;
            awaitingKite = false;
            hasPlayed = true;
            round.StartGameStats();
        }
        return dialogueButton != null || exitHit || playHit || kiteHit;
    }
}
