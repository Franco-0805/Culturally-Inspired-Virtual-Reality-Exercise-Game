using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>World-space presentation and selection for the Wau guidance agent.</summary>
public sealed class WauGuideCompanion : MonoBehaviour
{
    // Prefer space to the left, with nearer positions for the pavilion and kite stand.
    private static readonly Vector2[] FollowOffsets =
    {
        new Vector2(.96f, 2.35f), new Vector2(1.30f, 1.65f), new Vector2(.66f, 1.35f)
    };
    private const float ModelHeight = 1.15f;
    private const float FollowTime = .26f;
    private Transform head;
    private Vector3 velocity;
    private Vector3 previousHeadPosition;
    private const float BodyRadius = .18f;
    private const float BodyHeight = 1.06f;
    private readonly RaycastHit[] sweepHits = new RaycastHit[12];
    private CapsuleCollider selectBody;
    private Animator animator;
    private Transform cargo;
    private Vector3? lastDeliveryWaypoint;
    private Vector3? avoidancePoint;
    private Transform leftUpperArm, leftForearm, leftHand;
    private Transform rightUpperArm, rightForearm, rightHand;
    private Transform speechCanvas;
    private GameObject prompt;
    private GameObject bubble;
    private TMP_Text answer;
    private PlayableGraph animationGraph;
    private AnimationMixerPlayable locomotion;
    private AnimationClipPlayable walkCycle;
    private float walkWeight;
    private bool interactive;

    public Transform CarryMount { get; private set; }
    public Vector3 CarryPosition => CarryMount.position;
    public Quaternion CarryRotation => CarryMount.rotation;

    public void Initialize(Transform playerHead, GameObject model, AnimationClip idle, AnimationClip walk,
        TMP_FontAsset font)
    {
        head = playerHead;
        var character = Instantiate(model, transform, false);
        var renderers = character.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        float scale = ModelHeight / bounds.size.y;
        character.transform.localScale *= scale;
        character.transform.localPosition = -bounds.center * scale;
        // Separate the guide's precise ray target from the swept space used for walking.
        var selection = new GameObject("Kyle body selection");
        selection.layer = LayerMask.NameToLayer("Ignore Raycast");
        selection.transform.SetParent(transform, false);
        selectBody = selection.AddComponent<CapsuleCollider>();
        selectBody.height = BodyHeight;
        selectBody.radius = BodyRadius;
        selectBody.isTrigger = true;
        CarryMount = new GameObject("Kyle two-hand carry mount").transform;
        CarryMount.SetParent(transform, false);
        CarryMount.SetLocalPositionAndRotation(new Vector3(0,.120f,.306f), Quaternion.Euler(9f,180f,0f));

        animator = character.GetComponent<Animator>();
        if (idle != null && walk != null && animator != null && animator.isHuman)
        {
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftForearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightForearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.fireEvents = false;
            animationGraph = PlayableGraph.Create("Kyle locomotion");
            var idlePlayable = AnimationClipPlayable.Create(animationGraph, idle);
            walkCycle = AnimationClipPlayable.Create(animationGraph, walk);
            idlePlayable.SetApplyFootIK(true);
            walkCycle.SetApplyFootIK(true);
            locomotion = AnimationMixerPlayable.Create(animationGraph, 2);
            animationGraph.Connect(idlePlayable, 0, locomotion, 0);
            animationGraph.Connect(walkCycle, 0, locomotion, 1);
            locomotion.SetInputWeight(0, 1);
            AnimationPlayableOutput.Create(animationGraph, "Kyle animation", animator).SetSourcePlayable(locomotion);
            animationGraph.Play();
        }

        var canvas = GardenUI.Canvas("Kyle Speech Bubble", transform, new Vector2(450, 440), .00185f,
            head.GetComponent<Camera>(), font);
        speechCanvas = canvas.transform;
        canvas.sortingOrder = 330;
        var promptBox = GardenUI.Box("Kyle prompt", canvas.transform, new Vector2(0, 30),
            new Vector2(176, 40), GardenUI.Ink);
        prompt = promptBox.gameObject;
        GardenUI.Text("Kyle prompt label", prompt.transform, "ASK KYLE", Vector2.zero,
            new Vector2(162, 36), 22, font, GardenUI.Gold);
        bubble = GardenUI.Box("Kyle answer panel", canvas.transform, new Vector2(0, 59),
            new Vector2(442, 98), GardenUI.Ink).gameObject;
        var tail = GardenUI.Box("Speech tail", bubble.transform, new Vector2(0, -48),
            new Vector2(16, 16), GardenUI.Ink);
        tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        GardenUI.Box("Speech accent", bubble.transform, new Vector2(0, 47),
            new Vector2(442, 4), GardenUI.Gold);
        answer = GardenUI.Text("Wau Guide Answer", bubble.transform, "", Vector2.zero,
            new Vector2(410, 84), 25, font, GardenUI.Paper);
        bubble.SetActive(false);
        gameObject.SetActive(false);
    }

    public void Follow(bool visible, bool canAsk, Vector3? waypoint = null)
    {
        if (!visible)
        {
            interactive = false;
            gameObject.SetActive(false);
            return;
        }

        Vector3 right = Vector3.Cross(Vector3.up, head.forward).normalized;
        if (right.sqrMagnitude < .001f) right = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        Vector3 target;
        if (waypoint.HasValue && Physics.Raycast(waypoint.Value + Vector3.up, Vector3.down,
            out RaycastHit trail, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            target = trail.point + Vector3.up * (ModelHeight * .5f);
        else if (!TryFindFollowPosition(right, forward, out target))
        {
            interactive = false;
            gameObject.SetActive(false);
            return;
        }

        bool reposition = !gameObject.activeSelf && CanStandAt(target);
        if (!gameObject.activeSelf && !reposition) return;
        if ((head.position - previousHeadPosition).sqrMagnitude > 4f) velocity = Vector3.zero;
        previousHeadPosition = head.position;
        interactive = canAsk;
        gameObject.SetActive(true);
        prompt.SetActive(interactive && !bubble.activeSelf);
        float delta = Time.deltaTime;
        Vector3 moved = Vector3.zero;
        if (reposition)
        {
            transform.position = target;
            velocity = Vector3.zero;
        }
        else
        {
            Vector3 eased = Vector3.SmoothDamp(transform.position, target, ref velocity, FollowTime, 2.1f, delta);
            moved = MoveOnGround(eased);
        }
        UpdatePose(moved, head.position, reposition);
    }

    public bool WalkForDelivery(Vector3 waypoint, Vector3 lookAt)
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            // The workbench route normally starts from Kyle's current guide position.
            // If a modal hid him before he first appeared, start at the clear gate approach.
            if (transform.position == Vector3.zero)
            {
                transform.position = Grounded(new Vector3(287.08f, .575f, 158.65f));
                transform.rotation = Quaternion.LookRotation(Vector3.forward);
            }
        }
        interactive = false;
        prompt.SetActive(false);
        bubble.SetActive(false);
        Vector3 position = transform.position;
        Vector3 goal = new Vector3(waypoint.x, position.y, waypoint.z);
        if (lastDeliveryWaypoint != waypoint)
        {
            avoidancePoint = null;
            lastDeliveryWaypoint = waypoint;
        }
        if (avoidancePoint.HasValue && Vector3.ProjectOnPlane(avoidancePoint.Value - position, Vector3.up).sqrMagnitude < .01f)
            avoidancePoint = null;

        Vector3 aim = avoidancePoint ?? goal;
        aim.y = position.y;
        Vector3 step = Vector3.MoveTowards(position, aim, Time.deltaTime * 1.36f);
        Vector3 moved = MoveOnGround(step);
        if (!avoidancePoint.HasValue && (goal - position).sqrMagnitude > .033f &&
            moved.sqrMagnitude < (step - position).sqrMagnitude * .22f)
            ChooseSideStep(position, goal);
        UpdatePose(moved, lookAt, false);
        return Vector3.ProjectOnPlane(goal - transform.position, Vector3.up).sqrMagnitude < .033f;
    }

    public bool FaceForDelivery(Vector3 point)
    {
        UpdatePose(Vector3.zero, point, false);
        Vector3 direction = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
        return direction.sqrMagnitude < .001f || Vector3.Angle(transform.forward, direction) < 8f;
    }

    public void SetCarryPose(Transform wau) => cargo = wau;

    private void ChooseSideStep(Vector3 position, Vector3 goal)
    {
        Vector3 forward = (goal - position).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        if (Vector3.Dot(head.position - position, side) > 0f) side = -side;
        for (int i = 0; i < 2; i++, side = -side)
        {
            Vector3 offset = side * .67f - forward * .065f;
            if (ClearStride(position, offset) < offset.magnitude - .012f ||
                !CanStandAt(Grounded(position + offset))) continue;
            avoidancePoint = position + offset;
            return;
        }
    }

    private Vector3 MoveOnGround(Vector3 target)
    {
        Vector3 before = transform.position;
        Vector3 step = Vector3.ProjectOnPlane(target - before, Vector3.up);
        if (step.sqrMagnitude < .0000001f) return Vector3.zero;
        transform.position = Grounded(before + step.normalized * ClearStride(before, step));
        return Vector3.ProjectOnPlane(transform.position - before, Vector3.up);
    }

    private float ClearStride(Vector3 position, Vector3 step)
    {
        int count = Physics.CapsuleCastNonAlloc(position + Vector3.up * -.30f, position + Vector3.up * .34f,
            BodyRadius, step.normalized, sweepHits, step.magnitude + .032f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        float stride = step.magnitude;
        for (int i = 0; i < count; i++)
        {
            if (sweepHits[i].normal.y > .62f) continue;
            stride = Mathf.Min(stride, Mathf.Max(0, sweepHits[i].distance - .031f));
        }
        return stride;
    }

    private static bool CanStandAt(Vector3 point)
    {
        return !Physics.CheckCapsule(point + Vector3.down * .30f, point + Vector3.up * .34f,
            BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private static Vector3 Grounded(Vector3 point)
    {
        if (Physics.Raycast(point - Vector3.up * .25f, Vector3.down, out RaycastHit ground, 1.2f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && ground.normal.y > .64f)
            point.y = ground.point.y + ModelHeight * .5f;
        return point;
    }

    private void UpdatePose(Vector3 moved, Vector3 lookAt, bool reposition)
    {
        float delta = Time.deltaTime;
        float speed = delta > Mathf.Epsilon ? moved.magnitude / delta : 0f;
        Vector3 look = speed > .12f ? moved : Vector3.ProjectOnPlane(lookAt - transform.position, Vector3.up);
        if (look.sqrMagnitude > .001f)
        {
            Quaternion rotation = Quaternion.LookRotation(look);
            transform.rotation = reposition ? rotation : Quaternion.RotateTowards(transform.rotation, rotation, 390f * delta);
        }

        if (locomotion.IsValid())
        {
            walkWeight = Mathf.MoveTowards(walkWeight, Mathf.InverseLerp(.07f, .49f, speed), 5f * delta);
            locomotion.SetInputWeight(0, 1f - walkWeight);
            locomotion.SetInputWeight(1, walkWeight);
            walkCycle.SetSpeed(Mathf.Clamp(speed, .53f, 1.55f));
        }

        Vector3 crown = transform.position + Vector3.up * (ModelHeight * .5f);
        speechCanvas.position = crown + (head.position - crown).normalized * .12f;
        speechCanvas.rotation = Quaternion.LookRotation(head.forward, head.up);
    }

    private void LateUpdate()
    {
        if (cargo == null) return;
        PoseArm(leftUpperArm, leftForearm, leftHand, -1);
        PoseArm(rightUpperArm, rightForearm, rightHand, 1);
    }

    private void PoseArm(Transform upper, Transform lower, Transform hand, int side)
    {
        if (upper == null || lower == null || hand == null) return;
        // Let his palms support the rear of the wings on either side of the spine.
        Vector3 grip = cargo.TransformPoint(new Vector3(-side * .165f,.119f,.058f));
        Vector3 desired = grip - transform.forward * .025f;
        Vector3 direction = (desired - upper.position).normalized;
        float upperLength = Vector3.Distance(upper.position, lower.position);
        float lowerLength = Vector3.Distance(lower.position, hand.position);
        float reach = Mathf.Clamp(Vector3.Distance(upper.position, desired),
            Mathf.Abs(upperLength - lowerLength) + .001f, upperLength + lowerLength - .001f);
        float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2f * reach);
        float bend = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
        Vector3 pole = Vector3.ProjectOnPlane(-Vector3.up + transform.right * (.45f * side), direction).normalized;
        Vector3 elbowDirection = direction * along + pole * bend;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbowDirection) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position,
            upper.position + direction * reach - lower.position) * lower.rotation;
    }

    private bool TryFindFollowPosition(Vector3 right, Vector3 forward, out Vector3 placement)
    {
        foreach (Vector2 offset in FollowOffsets)
        {
            Vector3 candidate = head.position - right * offset.x + forward * offset.y;
            if (!Physics.Raycast(candidate, Vector3.down, out RaycastHit floor, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < .65f || floor.distance < .68f)
                continue;

            candidate.y = floor.point.y + ModelHeight * .5f;
            Vector3 ray = candidate + Vector3.up * .13f - head.position;
            if (Physics.Raycast(head.position, ray.normalized, ray.magnitude - .10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                continue;

            if (!CanStandAt(candidate)) continue;
            placement = candidate;
            return true;
        }
        placement = default;
        return false;
    }

    public bool TryHit(Ray ray, float maxDistance, out float distance)
    {
        distance = maxDistance;
        if (!interactive || !isActiveAndEnabled) return false;
        if (!selectBody.Raycast(ray, out RaycastHit hit, maxDistance)) return false;
        distance = hit.distance;
        return true;
    }

    public void ShowAnswer(string text)
    {
        if (answer.text != text) answer.text = text;
        bubble.SetActive(true);
        prompt.SetActive(false);
    }

    public void ClearAnswer() => bubble.SetActive(false);

    private void OnDestroy()
    {
        if (animationGraph.IsValid()) animationGraph.Destroy();
    }
}
