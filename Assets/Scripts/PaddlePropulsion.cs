using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PaddlePropulsion : MonoBehaviour
{
    public enum BoatForwardAxis
    {
        LocalPositiveX,
        LocalNegativeX,
        LocalPositiveZ,
        LocalNegativeZ
    }

    [Header("Boat")]
    public Rigidbody boatRigidbody;
    public BoatForwardAxis boatForwardAxis = BoatForwardAxis.LocalPositiveX;
    public bool useInitialWorldForward = true;
    public Vector3 initialWorldForward = Vector3.right;
    public Transform waterTransform;
    public float waterSurfaceY = 10f;

    [Header("Stroke Detection")]
    public bool useWaterHeightFallback = true;
    public float waterEnterTolerance = 0.08f;
    public float minPullSpeed = 0.15f;
    public float maxPullSpeed = 3.5f;

    [Header("Force")]
    public float forcePerPullSpeed = 220f;

    public bool inputEnabled = true;
    public float forceMultiplier = 1f;
    public event System.Action<float> StrokeStarted;
    private bool _strokeActive;
    private Vector3 _previousPosition;
    private bool _hasPreviousPosition;
    private bool _isInsideWaterTrigger;
    private int _waterLayer;
    private Quaternion _boatStartRotation = Quaternion.identity;
    private bool _hasBoatStartRotation;

    private void Awake()
    {
        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;

        _waterLayer = LayerMask.NameToLayer("Water");
        FindBoatAndWaterIfNeeded();
        CacheBoatStartRotation();
    }

    private void OnEnable()
    {
        _previousPosition = transform.position;
        _hasPreviousPosition = true;
    }

    private void FixedUpdate()
    {
        FindBoatAndWaterIfNeeded();
        CacheBoatStartRotation();

        Vector3 currentPosition = transform.position;
        if (!_hasPreviousPosition)
        {
            _previousPosition = currentPosition;
            _hasPreviousPosition = true;
            return;
        }

        if (inputEnabled && boatRigidbody != null && IsPaddleInWater(currentPosition))
        {
            ApplyStrokeForce(currentPosition);
        }
        else _strokeActive=false;

        _previousPosition = currentPosition;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsWaterCollider(other))
            _isInsideWaterTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (IsWaterCollider(other))
            _isInsideWaterTrigger = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsWaterCollider(other))
            _isInsideWaterTrigger = false;
    }

    private void ApplyStrokeForce(Vector3 currentPosition)
    {
        Vector3 bladeVelocity = (currentPosition - _previousPosition) / Time.fixedDeltaTime;
        Vector3 boatVelocity = boatRigidbody.GetPointVelocity(currentPosition);
        Vector3 relativeVelocity = bladeVelocity - boatVelocity;
        Vector3 boatForward = GetBoatForward();

        float pullSpeed = Vector3.Dot(-relativeVelocity, boatForward);
        if (pullSpeed < minPullSpeed){_strokeActive=false;return;}
        if(!_strokeActive){_strokeActive=true;StrokeStarted?.Invoke(pullSpeed);}

        float effectivePullSpeed = Mathf.Clamp(pullSpeed, minPullSpeed, maxPullSpeed) - minPullSpeed;
        Vector3 force = boatForward * (effectivePullSpeed * forcePerPullSpeed);
        if(!boatRigidbody.isKinematic && forceMultiplier>0)boatRigidbody.AddForce(force*forceMultiplier, ForceMode.Force);
    }

    private bool IsPaddleInWater(Vector3 currentPosition)
    {
        if (_isInsideWaterTrigger)
            return true;

        if (!useWaterHeightFallback)
            return false;

        float surfaceY = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        return currentPosition.y <= surfaceY + waterEnterTolerance;
    }

    private bool IsWaterCollider(Collider other)
    {
        if (other == null)
            return false;

        if (_waterLayer >= 0 && other.gameObject.layer == _waterLayer)
            return true;

        if (waterTransform != null && other.transform == waterTransform)
            return true;

        return other.name.IndexOf("Water", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void FindBoatAndWaterIfNeeded()
    {
        if (boatRigidbody == null)
        {
            GameObject boat = GameObject.Find("Boat_1");
            if (boat != null)
                boatRigidbody = boat.GetComponent<Rigidbody>();
        }

        if (boatRigidbody != null && waterTransform == null)
        {
            BoatBuoyancy buoyancy = boatRigidbody.GetComponent<BoatBuoyancy>();
            if (buoyancy != null)
            {
                waterTransform = buoyancy.waterTransform;
                waterSurfaceY = buoyancy.waterTransform != null
                    ? buoyancy.waterTransform.position.y
                    : buoyancy.waterSurfaceY;
            }
        }
    }

    private Vector3 GetBoatForward()
    {
        if (boatRigidbody == null)
            return Vector3.forward;

        Transform t = boatRigidbody.transform;
        if (useInitialWorldForward)
        {
            if (!_hasBoatStartRotation)
                CacheBoatStartRotation();

            Vector3 startForward = Vector3.ProjectOnPlane(initialWorldForward, Vector3.up);
            if (startForward.sqrMagnitude < 0.001f)
                startForward = Vector3.right;

            Quaternion rotationDelta = t.rotation * Quaternion.Inverse(_boatStartRotation);
            Vector3 worldForward = rotationDelta * startForward.normalized;
            worldForward = Vector3.ProjectOnPlane(worldForward, Vector3.up);
            if (worldForward.sqrMagnitude >= 0.001f)
                return worldForward.normalized;
        }

        Vector3 forward;
        switch (boatForwardAxis)
        {
            case BoatForwardAxis.LocalNegativeX:
                forward = -t.right;
                break;
            case BoatForwardAxis.LocalPositiveZ:
                forward = t.forward;
                break;
            case BoatForwardAxis.LocalNegativeZ:
                forward = -t.forward;
                break;
            default:
                forward = t.right;
                break;
        }

        forward = Vector3.ProjectOnPlane(forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f)
            return Vector3.forward;

        return forward.normalized;
    }

    private void CacheBoatStartRotation()
    {
        if (_hasBoatStartRotation || boatRigidbody == null)
            return;

        _boatStartRotation = boatRigidbody.transform.rotation;
        _hasBoatStartRotation = true;
    }
}
