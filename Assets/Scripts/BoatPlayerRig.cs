using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Seats the player on the boat and applies buoyancy physics so the boat
/// floats at the water surface instead of being hard-locked to a fixed Y.
/// </summary>
[DefaultExecutionOrder(1000)]
public class BoatPlayerRig : MonoBehaviour
{
    [Header("Player / Seat")]
    public XROrigin xrOrigin;
    public Transform seatAnchor;
    public float heightAboveDeck = 0.02f;
    public float seatedCameraHeight = 0.85f;

    [Header("Water & Buoyancy")]
    [Tooltip("World-space Y of the water surface")]
    public float waterSurfaceY = 1f;
    [Tooltip("Spring constant for buoyancy (N/m). Higher = stiffer float.")]
    public float buoyancySpring = 600f;
    [Tooltip("Damping to stop oscillation. ~2*sqrt(mass*spring) for critical damping.")]
    public float buoyancyDamping = 430f;
    [Tooltip("When enabled, use the value below as the boat pivot's float target instead of auto-calculating from mesh bounds.\nUseful when the boat has unusual rotation/scale that breaks the auto-calculation.")]
    public bool useManualPivotY = false;
    [Tooltip("Manual float target (world Y of this object's pivot when hull bottom is at water surface).")]
    public float manualPivotY = 0f;

    [Header("Locomotion")]
    public bool disableLocomotion = true;
    public bool disablePlayerGravityScripts = true;

    private Transform _seatTransform;
    private Rigidbody _rb;
    private float _targetPivotY;   // pivot Y so hull bottom sits at waterSurfaceY

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        ConfigureRigidbody();
        _targetPivotY = useManualPivotY ? manualPivotY : CalculateTargetPivotY();

        if (xrOrigin == null)
            xrOrigin = FindObjectOfType<XROrigin>();

        if (xrOrigin == null) return;

        _seatTransform = EnsureSeatAnchor();

        if (disableLocomotion)
            DisableLocomotion(xrOrigin.gameObject);

        if (disablePlayerGravityScripts)
            DisablePlayerGravityScripts(xrOrigin.gameObject);

        xrOrigin.CameraYOffset = seatedCameraHeight;
        AttachPlayerToSeat();
    }

    private void ConfigureRigidbody()
    {
        if (_rb == null) return;
        _rb.useGravity = false;          // gravity replaced by PD spring below
        _rb.isKinematic = false;         // allow physics forces (propulsion + buoyancy)
        _rb.drag = 1.5f;                 // horizontal water resistance
        _rb.angularDrag = 5f;
        // Freeze rotation so the boat doesn't tip from paddle asymmetry
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    private void FixedUpdate()
    {
        ApplyBuoyancy();
    }

    /// <summary>
    /// PD spring-damper: pulls the boat toward its natural float height without
    /// hard-locking Y. Replaces both gravity and the old StabilizeBoat() lock.
    /// </summary>
    private void ApplyBuoyancy()
    {
        if (_rb == null || _rb.isKinematic) return;

        float error = _targetPivotY - transform.position.y;   // +ve = boat is too low
        float velY  = _rb.velocity.y;

        float force = error * buoyancySpring - velY * buoyancyDamping;
        _rb.AddForce(Vector3.up * force, ForceMode.Force);
    }

    private void LateUpdate()
    {
        if (xrOrigin == null || _seatTransform == null) return;
        LockPlayerToSeat();
    }

    // ──────────────────────────── seat helpers ────────────────────────────

    private Transform EnsureSeatAnchor()
    {
        if (seatAnchor != null)
        {
            UpdateSeatWorldPosition(seatAnchor);
            return seatAnchor;
        }

        // Re-use BoatSeat created in a prior session, or PlayerSeat from Awake
        foreach (string candidateName in new[] { "BoatSeat", "PlayerSeat" })
        {
            Transform existing = transform.Find(candidateName);
            if (existing != null)
            {
                UpdateSeatWorldPosition(existing);
                return existing;
            }
        }

        GameObject seatGo = new GameObject("PlayerSeat");
        Transform seat = seatGo.transform;
        seat.SetParent(transform, false);
        UpdateSeatWorldPosition(seat);

        Vector3 parentScale = transform.lossyScale;
        seat.localScale = new Vector3(
            SafeInverse(parentScale.x),
            SafeInverse(parentScale.y),
            SafeInverse(parentScale.z));

        return seat;
    }

    private void UpdateSeatWorldPosition(Transform seat)
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r == null) return;

        Bounds b = r.bounds;
        seat.position = new Vector3(b.center.x, b.min.y + heightAboveDeck, b.center.z);
        seat.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    private void AttachPlayerToSeat()
    {
        xrOrigin.transform.SetParent(_seatTransform, false);
        LockPlayerToSeat();
    }

    private void LockPlayerToSeat()
    {
        Transform t = xrOrigin.transform;
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale    = Vector3.one;
    }

    // ────────────────────────── float height ──────────────────────────────

    private float CalculateTargetPivotY()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r == null) return transform.position.y;

        // hullBottomOffset: world-Y distance from pivot to mesh bottom edge
        float hullBottomOffset = r.bounds.min.y - transform.position.y;
        return waterSurfaceY - hullBottomOffset;
    }

    // ─────────────────────────── statics ──────────────────────────────────

    private static float SafeInverse(float s) =>
        Mathf.Approximately(s, 0f) ? 1f : 1f / s;

    private static void DisableLocomotion(GameObject xrGo)
    {
        LocomotionSystem ls = xrGo.GetComponent<LocomotionSystem>();
        if (ls != null) ls.enabled = false;

        foreach (LocomotionProvider lp in xrGo.GetComponentsInChildren<LocomotionProvider>(true))
            lp.enabled = false;

        foreach (ActionBasedContinuousMoveProvider m in xrGo.GetComponents<ActionBasedContinuousMoveProvider>())
        {
            m.enabled = false;
            Disable(m.leftHandMoveAction);
            Disable(m.rightHandMoveAction);
        }

        foreach (ActionBasedContinuousTurnProvider t in xrGo.GetComponents<ActionBasedContinuousTurnProvider>())
        {
            t.enabled = false;
            Disable(t.leftHandTurnAction);
            Disable(t.rightHandTurnAction);
        }

        foreach (ActionBasedSnapTurnProvider s in xrGo.GetComponents<ActionBasedSnapTurnProvider>())
        {
            s.enabled = false;
            Disable(s.leftHandSnapTurnAction);
            Disable(s.rightHandSnapTurnAction);
        }

        CharacterController cc = xrGo.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        CharacterControllerDriver ccd = xrGo.GetComponent<CharacterControllerDriver>();
        if (ccd != null) ccd.enabled = false;
    }

    private static void Disable(InputActionProperty p) => p.action?.Disable();

    private static void DisablePlayerGravityScripts(GameObject xrGo)
    {
        foreach (XRPlayerJump j in xrGo.GetComponents<XRPlayerJump>())
            j.enabled = false;

        foreach (XRWallAntiGlitch a in xrGo.GetComponents<XRWallAntiGlitch>())
            a.enabled = false;

        foreach (XRCharacterControllerAligner al in xrGo.GetComponents<XRCharacterControllerAligner>())
            al.enabled = false;
    }
}
