using System.Linq;
using System.Collections.Generic;
using CulturalRoaming;
using UnityEngine;

/// <summary>Tracked hands push the paired mosque doors open or closed.</summary>
[DefaultExecutionOrder(10000)]
public sealed class MosqueAutoDoor : MonoBehaviour
{
    [SerializeField] Transform firstHinge;
    [SerializeField] Transform secondHinge;
    [SerializeField] float firstOpenAngle = -82f;
    [SerializeField] float secondOpenAngle = 82f;
    [SerializeField] float speedDegreesPerSecond = 145f;
    [SerializeField] float handReach = .34f;
    [SerializeField] float minimumPushSpeed = .12f;
    [SerializeField] Camera playerCamera;

    Quaternion firstClosed;
    Quaternion secondClosed;
    Renderer firstPanel;
    Renderer secondPanel;
    Transform leftHand;
    Transform rightHand;
    Vector3 lastLeftPosition;
    Vector3 lastRightPosition;
    Vector3 lastCameraPosition;
    bool hasCameraSample;
    float lastPushTime = -100f;
    CulturalRoamingModule module;
    bool isOpen;
    public bool IsOpen => isOpen;
    const float HeadRadius = .2f;
    Vector3 previousHeadPosition;
    bool hasPreviousHeadPosition;
    Collider[] mosqueColliders;
    HashSet<Collider> mosqueSet;
    Bounds contactRegion;
    SphereCollider headProbe;
    readonly RaycastHit[] headHits = new RaycastHit[64];

    void Awake()
    {
        if (firstHinge) firstClosed = firstHinge.localRotation;
        if (secondHinge) secondClosed = secondHinge.localRotation;
        firstPanel = firstHinge ? firstHinge.GetComponentInChildren<Renderer>() : null;
        secondPanel = secondHinge ? secondHinge.GetComponentInChildren<Renderer>() : null;
        module = FindObjectOfType<CulturalRoamingModule>();
        mosqueColliders = GetComponentsInChildren<Collider>(true);
        mosqueSet = new HashSet<Collider>(mosqueColliders);
        // This building is stationary. Include the full door swing and a 2 m
        // swept-head segment so entering the region cannot skip a collision.
        contactRegion = new Bounds(transform.position, Vector3.zero);
        foreach (var c in mosqueColliders)
            if (c.enabled && !c.isTrigger) contactRegion.Encapsulate(c.bounds);
        contactRegion.Expand(2f * (2f + HeadRadius + 1f));
        var probe = new GameObject("Mosque Head Probe (Runtime)");
        probe.layer = 2; // Ignore Raycast
        probe.transform.position = Vector3.down * 1000f;
        headProbe = probe.AddComponent<SphereCollider>();
        headProbe.radius = HeadRadius;
        headProbe.isTrigger = true;
        FindHands();
    }

    void OnEnable() { Application.onBeforeRender += KeepHeadOutsideMosque; }
    void OnDisable() { Application.onBeforeRender -= KeepHeadOutsideMosque; hasPreviousHeadPosition = false; }
    void OnDestroy() { if (headProbe) Destroy(headProbe.gameObject); }

    void LateUpdate() { KeepHeadOutsideMosque(); }

    void KeepHeadOutsideMosque()
    {
        if (!module || !module.InMalay || !playerCamera || !playerCamera.isActiveAndEnabled)
        {
            hasPreviousHeadPosition = false;
            return;
        }

        Vector3 current = playerCamera.transform.position;
        if (!contactRegion.Contains(current))
        {
            previousHeadPosition = current;
            hasPreviousHeadPosition = true;
            return;
        }
        if (ResolveHeadOverlap(ref current))
        {
            previousHeadPosition = current;
            hasPreviousHeadPosition = true;
            return;
        }
        if (!hasPreviousHeadPosition || (current - previousHeadPosition).sqrMagnitude > 4f)
        {
            previousHeadPosition = current;
            hasPreviousHeadPosition = true;
            return;
        }

        Vector3 travel = current - previousHeadPosition;
        if (travel.sqrMagnitude > .000001f)
        {
            Physics.SyncTransforms();
            int count = Physics.SphereCastNonAlloc(previousHeadPosition, HeadRadius,
                travel.normalized, headHits, travel.magnitude, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Vector3 correction = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = headHits[i];
                if (!IsMosqueCollider(hit.collider) || hit.distance >= nearest) continue;
                nearest = hit.distance;
                correction = previousHeadPosition + travel.normalized * Mathf.Max(0f, hit.distance - .015f) - current;
            }
            if (nearest < float.PositiveInfinity)
            {
                module.origin.transform.position += correction;
                current = playerCamera.transform.position;
            }
        }
        previousHeadPosition = current;
    }

    bool ResolveHeadOverlap(ref Vector3 current)
    {
        if (!headProbe || mosqueColliders == null) return false;
        bool corrected = false;
        for (int pass = 0; pass < 4; pass++)
        {
            Vector3 correction = Vector3.zero;
            float greatestDistance = 0f;
            foreach (var collider in mosqueColliders)
            {
                if (!collider || !collider.enabled || collider.isTrigger) continue;
                var near = collider.bounds;
                near.Expand(HeadRadius * 2f + .04f);
                if (!near.Contains(current)) continue;
                if (!Physics.ComputePenetration(headProbe, current, Quaternion.identity,
                        collider, collider.transform.position, collider.transform.rotation,
                        out var direction, out var distance) || distance <= greatestDistance) continue;
                greatestDistance = distance;
                correction = direction * (distance + .015f);
            }
            if (greatestDistance <= 0f) break;
            module.origin.transform.position += correction;
            Physics.SyncTransforms();
            current = playerCamera.transform.position;
            corrected = true;
        }
        return corrected;
    }

    bool IsMosqueCollider(Collider candidate)
    {
        return candidate && candidate.enabled && !candidate.isTrigger && mosqueSet.Contains(candidate);
    }

    void FindHands()
    {
        if (!module || !module.origin) return;
        var controls = module.origin.GetComponentsInChildren<Transform>(true);
        leftHand = controls.FirstOrDefault(t => t.name == "Left Controller");
        rightHand = controls.FirstOrDefault(t => t.name == "Right Controller");
        if (leftHand) lastLeftPosition = leftHand.position;
        if (rightHand) lastRightPosition = rightHand.position;
        if (playerCamera) { lastCameraPosition = playerCamera.transform.position; hasCameraSample = true; }
    }

    void Update()
    {
        if (!firstHinge || !secondHinge || !firstPanel || !secondPanel) return;
        if (!module) module = FindObjectOfType<CulturalRoamingModule>();
        if (!playerCamera && module && module.origin) playerCamera = module.origin.Camera;
        if (!leftHand && !rightHand) FindHands();

        Vector3 cameraPosition = playerCamera ? playerCamera.transform.position : Vector3.zero;
        Vector3 bodyMovement = hasCameraSample ? cameraPosition - lastCameraPosition : Vector3.zero;
        lastCameraPosition = cameraPosition;
        hasCameraSample = playerCamera;

        // Let a player leave from inside without having to push the doors again.
        // The entrance still supports the existing tracked-hand interaction.
        bool leaving = IsApproachingExit(cameraPosition);
        if (leaving)
        {
            isOpen = true;
            lastPushTime = Time.time;
        }

        // Use hand movement relative to the head, so walking up to the door
        // does not count as pushing it.
        bool pushed = CheckPush(leftHand, ref lastLeftPosition, bodyMovement);
        pushed |= CheckPush(rightHand, ref lastRightPosition, bodyMovement);
        if (!leaving && pushed && Time.time - lastPushTime > .8f)
        {
            if (!isOpen || !PlayerInDoorway())
            {
                isOpen = !isOpen;
                lastPushTime = Time.time;
            }
        }

        float step = speedDegreesPerSecond * Time.deltaTime;
        TurnHinge(firstHinge, firstClosed, firstOpenAngle, step);
        TurnHinge(secondHinge, secondClosed, secondOpenAngle, step);
    }

    void TurnHinge(Transform hinge, Quaternion closed, float angle, float step)
    {
        var goal = isOpen ? closed * Quaternion.Euler(0f, angle, 0f) : closed;
        var current = hinge.localRotation;
        if (current != goal) hinge.localRotation = Quaternion.RotateTowards(current, goal, step);
    }

    bool IsApproachingExit(Vector3 head)
    {
        if (!module || !module.InMalay || !playerCamera) return false;
        Vector3 center = (firstHinge.position + secondHinge.position) * .5f;
        // The mosque's interior lies on the positive world-X side of this doorway.
        Vector3 delta = head - center;
        return delta.x >= -.25f && delta.x < 2.5f &&
               Mathf.Abs(delta.z) < 1.05f && delta.y > .35f && delta.y < 2.8f;
    }

    bool CheckPush(Transform hand, ref Vector3 previous, Vector3 bodyMovement)
    {
        if (!hand || !hand.gameObject.activeInHierarchy) return false;
        Vector3 current = hand.position;
        Vector3 movement = current - previous - bodyMovement;
        previous = current;
        if (Time.deltaTime <= 0f || movement.sqrMagnitude < .000001f) return false;

        float firstDistance = Vector3.Distance(current, firstPanel.bounds.ClosestPoint(current));
        float secondDistance = Vector3.Distance(current, secondPanel.bounds.ClosestPoint(current));
        var panel = firstDistance < secondDistance ? firstPanel : secondPanel;
        if (Mathf.Min(firstDistance, secondDistance) > handReach) return false;
        Vector3 normal = panel.transform.right.normalized;
        float side = Mathf.Sign(Vector3.Dot(current - panel.bounds.center, normal));
        if (side == 0f) side = 1f;
        return Vector3.Dot(movement / Time.deltaTime, -normal * side) >= minimumPushSpeed;
    }

    bool PlayerInDoorway()
    {
        if (!playerCamera || !playerCamera.isActiveAndEnabled) return false;
        Vector3 center = (firstHinge.position + secondHinge.position) * .5f;
        Vector3 normal = Vector3.Cross(Vector3.up, secondHinge.position - firstHinge.position).normalized;
        Vector3 delta = playerCamera.transform.position - center;
        delta.y = 0f;
        return Mathf.Abs(Vector3.Dot(delta, normal)) < .45f &&
               Vector3.ProjectOnPlane(delta, normal).magnitude < 1f;
    }

#if UNITY_EDITOR
    public void Configure(Transform first, Transform second)
    {
        firstHinge = first;
        secondHinge = second;
    }

    public void ConfigurePlayer(Camera camera) { playerCamera = camera; }
#endif
}
