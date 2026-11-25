using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Rigidbody))]
public class BoatDriving : MonoBehaviour
{
    [Header("Player")]
    public XROrigin xrOrigin;
    public float seatedCameraHeight = 0.85f;

    [Header("Seat")]
    public Transform seatAnchor;
    public bool useFixedWorldSeatPosition = true;
    public Vector3 fixedWorldSeatPosition = new Vector3(26.119f, 10.00161f, -25.51f);
    public Vector3 initialWorldSeatForward = Vector3.right;
    public Vector3 worldSeatOffset = Vector3.zero;

    [Header("Board Button")]
    public GameObject boardButtonObject;

    private Vector3 _lastSeatedBoatPosition;
    private Quaternion _lastSeatedBoatRotation;
    private Rigidbody _rb;
    private bool _isBoarded;
    private Transform _seatAnchor;
    private Transform _originalXRParent;
    private Vector3 _boatStartPosition;
    private Quaternion _boatStartRotation;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (xrOrigin == null)
            xrOrigin = FindObjectOfType<XROrigin>();

        _boatStartPosition = transform.position;
        _boatStartRotation = transform.rotation;
        _seatAnchor = EnsureSeatAnchor();
        SyncSeatAnchor();
    }

    private void LateUpdate()
    {
        SyncSeatAnchor();

        if (_isBoarded)
        {
            // Follow the boat while retaining the headset's physical translation and rotation.
            Quaternion turn=transform.rotation*Quaternion.Inverse(_lastSeatedBoatRotation);
            xrOrigin.transform.position=transform.position+turn*(xrOrigin.transform.position-_lastSeatedBoatPosition);
            xrOrigin.transform.rotation=turn*xrOrigin.transform.rotation;
            _lastSeatedBoatPosition=transform.position;_lastSeatedBoatRotation=transform.rotation;
        }
    }

    public void Board()
    {
        if (_isBoarded || xrOrigin == null)
            return;

        _isBoarded = true;

        if (boardButtonObject != null)
            boardButtonObject.SetActive(false);

        if (_rb != null)
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        _originalXRParent = xrOrigin.transform.parent;
        xrOrigin.transform.SetParent(_originalXRParent, true);
        xrOrigin.CameraYOffset = seatedCameraHeight;

        SetLocomotion(false);
        RecenterSeat();

        if (DragonBoatRaceManager.Instance != null)
            DragonBoatRaceManager.Instance.StartRace();

        Debug.Log("[BoatDriving] Boarded. Seat world position: " + _seatAnchor.position);
    }

    public void RecenterSeat()
    {
        SyncSeatAnchor();LockPlayerCameraToSeat();
        _lastSeatedBoatPosition=transform.position;_lastSeatedBoatRotation=transform.rotation;
    }

    public void Disembark()
    {
        if (!_isBoarded || xrOrigin == null)
            return;

        _isBoarded = false;

        if (_rb != null)
            _rb.constraints = RigidbodyConstraints.FreezeRotation;

        xrOrigin.transform.SetParent(_originalXRParent, true);
        SetLocomotion(true);

        if (boardButtonObject != null)
            boardButtonObject.SetActive(true);
    }

    public bool IsBoarded
    {
        get { return _isBoarded; }
    }

    private Transform EnsureSeatAnchor()
    {
        if (seatAnchor != null)
            return seatAnchor;

        Transform existing = transform.Find("BoatSeatAnchor");
        if (existing != null)
            return existing;

        GameObject go = new GameObject("BoatSeatAnchor");
        go.hideFlags = HideFlags.DontSave;
        return go.transform;
    }

    private void SyncSeatAnchor()
    {
        if (_seatAnchor == null)
            return;

        _seatAnchor.position = GetSeatWorldPosition();
        _seatAnchor.rotation = GetSeatWorldRotation();
    }

    private Vector3 GetSeatWorldPosition()
    {
        if (!useFixedWorldSeatPosition)
            return transform.position + worldSeatOffset;

        Vector3 boatDelta = transform.position - _boatStartPosition;
        return fixedWorldSeatPosition + boatDelta + worldSeatOffset;
    }

    private Quaternion GetSeatWorldRotation()
    {
        Quaternion boatDelta = transform.rotation * Quaternion.Inverse(_boatStartRotation);
        Vector3 startForward = Vector3.ProjectOnPlane(initialWorldSeatForward, Vector3.up);
        if (startForward.sqrMagnitude < 0.001f)
            startForward = Vector3.right;

        Vector3 forward = boatDelta * startForward.normalized;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up);

        if (forward.sqrMagnitude < 0.001f)
            forward = GetHorizontalForward();

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    private void LockPlayerCameraToSeat()
    {
        if (xrOrigin == null || xrOrigin.Camera == null || _seatAnchor == null)
            return;

        xrOrigin.transform.rotation = _seatAnchor.rotation;

        Vector3 desiredCameraPosition = _seatAnchor.position + Vector3.up * seatedCameraHeight;
        Vector3 delta = desiredCameraPosition - xrOrigin.Camera.transform.position;
        xrOrigin.transform.position += delta;
    }

    private Vector3 GetHorizontalForward()
    {
        Transform t = transform;
        Vector3[] axes = { t.forward, t.up, t.right, -t.forward, -t.up, -t.right };
        Vector3 best = Vector3.forward;
        float bestSqr = 0f;

        for (int i = 0; i < axes.Length; i++)
        {
            Vector3 h = Vector3.ProjectOnPlane(axes[i], Vector3.up);
            if (h.sqrMagnitude > bestSqr)
            {
                bestSqr = h.sqrMagnitude;
                best = h.normalized;
            }
        }

        return best;
    }

    private void SetLocomotion(bool enable)
    {
        if (xrOrigin == null)
            return;

        GameObject go = xrOrigin.gameObject;

        LocomotionProvider[] providers = go.GetComponentsInChildren<LocomotionProvider>(true);
        for (int i = 0; i < providers.Length; i++)
        {
            if (providers[i] != null)
                providers[i].enabled = enable;
        }

        CharacterController cc = go.GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = enable;

        CharacterControllerDriver ccd = go.GetComponent<CharacterControllerDriver>();
        if (ccd != null)
            ccd.enabled = enable;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (_seatAnchor == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(_seatAnchor.position, 0.25f);
        Gizmos.DrawRay(_seatAnchor.position, _seatAnchor.forward * 0.6f);
    }
#endif
}
