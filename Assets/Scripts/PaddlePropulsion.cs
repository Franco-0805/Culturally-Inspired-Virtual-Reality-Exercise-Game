using FYP2.Dragon;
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
    public bool dragonSurgeActive;
    public float LastBladeEfficiency { get; private set; } = 0.85f;
    public event System.Action<float> StrokeStarted;
    public event System.Action<Vector3, float> StrokeSplash;

    private bool _strokeActive;
    private Vector3 _previousPosition;
    private bool _hasPreviousPosition;
    private bool _isInsideWaterTrigger;
    private int _waterLayer;
    private Quaternion _boatStartRotation = Quaternion.identity;
    private bool _hasBoatStartRotation;
    private float _lastSplashAt = -10f;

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

    public void ResetStrokeSample()
    {
        _hasPreviousPosition = false;
        _strokeActive = false;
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
            ApplyStrokeForce(currentPosition);
        else
            _strokeActive = false;

        _previousPosition = currentPosition;
    }

    private void OnTriggerEnter(Collider other) { if (IsWaterCollider(other)) _isInsideWaterTrigger = true; }
    private void OnTriggerStay(Collider other) { if (IsWaterCollider(other)) _isInsideWaterTrigger = true; }
    private void OnTriggerExit(Collider other) { if (IsWaterCollider(other)) _isInsideWaterTrigger = false; }

    private void ApplyStrokeForce(Vector3 currentPosition)
    {
        Vector3 bladeVelocity = (currentPosition - _previousPosition) / Time.fixedDeltaTime;
        Vector3 boatVelocity = boatRigidbody.GetPointVelocity(currentPosition);
        Vector3 relativeVelocity = bladeVelocity - boatVelocity;
        Vector3 boatForward = GetBoatForward();

        float pullSpeed = Vector3.Dot(-relativeVelocity, boatForward);
        if (pullSpeed < minPullSpeed) { _strokeActive = false; return; }
        if (!_strokeActive)
        {
            _strokeActive = true;
            StrokeStarted?.Invoke(pullSpeed);
        }

        float surfaceY = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        float immersion = Mathf.Max(0.04f, surfaceY + waterEnterTolerance - currentPosition.y);
        // Blade broadside face alignment relative to pull direction (supports both Blender contoured blade and legacy blade)
        float faceAlign = Mathf.Max(
            Mathf.Abs(Vector3.Dot(transform.forward, boatForward)),
            Mathf.Abs(Vector3.Dot(transform.right, boatForward)));

        float thrust = DragonHydrodynamics.ComputeBladeThrust(
            pullSpeed, minPullSpeed, maxPullSpeed, forcePerPullSpeed,
            immersion, faceAlign, forceMultiplier, dragonSurgeActive, out float eff);
        LastBladeEfficiency = eff;

        if (!boatRigidbody.isKinematic && forceMultiplier > 0f && thrust > 0f)
            boatRigidbody.AddForce(boatForward * thrust, ForceMode.Force);

        if (Time.unscaledTime - _lastSplashAt > 0.14f)
        {
            _lastSplashAt = Time.unscaledTime;
            StrokeSplash?.Invoke(new Vector3(currentPosition.x, surfaceY + 0.04f, currentPosition.z),
                Mathf.Clamp01(pullSpeed / maxPullSpeed));
        }
    }

    private bool IsPaddleInWater(Vector3 currentPosition)
    {
        if (_isInsideWaterTrigger) return true;
        if (!useWaterHeightFallback) return false;
        float surfaceY = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        return currentPosition.y <= surfaceY + waterEnterTolerance;
    }

    private bool IsWaterCollider(Collider other)
    {
        if (other == null) return false;
        if (_waterLayer >= 0 && other.gameObject.layer == _waterLayer) return true;
        if (waterTransform != null && other.transform == waterTransform) return true;
        return other.name.IndexOf("Water", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void FindBoatAndWaterIfNeeded()
    {
        if (boatRigidbody == null)
        {
            GameObject boat = GameObject.Find("Boat_1");
            if (boat != null) boatRigidbody = boat.GetComponent<Rigidbody>();
        }
        if (boatRigidbody != null && waterTransform == null)
        {
            BoatBuoyancy buoyancy = boatRigidbody.GetComponent<BoatBuoyancy>();
            if (buoyancy != null)
            {
                waterTransform = buoyancy.waterTransform;
                waterSurfaceY = buoyancy.waterTransform != null ? buoyancy.waterTransform.position.y : buoyancy.waterSurfaceY;
            }
        }
    }

    private Vector3 GetBoatForward()
    {
        if (boatRigidbody == null) return Vector3.forward;
        Transform t = boatRigidbody.transform;
        if (useInitialWorldForward)
        {
            if (!_hasBoatStartRotation) CacheBoatStartRotation();
            Vector3 startForward = Vector3.ProjectOnPlane(initialWorldForward, Vector3.up);
            if (startForward.sqrMagnitude < 0.001f) startForward = Vector3.right;
            Quaternion rotationDelta = t.rotation * Quaternion.Inverse(_boatStartRotation);
            Vector3 worldForward = Vector3.ProjectOnPlane(rotationDelta * startForward.normalized, Vector3.up);
            if (worldForward.sqrMagnitude >= 0.001f) return worldForward.normalized;
        }
        Vector3 forward = boatForwardAxis == BoatForwardAxis.LocalNegativeX ? -t.right
            : boatForwardAxis == BoatForwardAxis.LocalPositiveZ ? t.forward
            : boatForwardAxis == BoatForwardAxis.LocalNegativeZ ? -t.forward : t.right;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up);
        return forward.sqrMagnitude >= 0.001f ? forward.normalized : Vector3.forward;
    }

    private void CacheBoatStartRotation()
    {
        if (_hasBoatStartRotation || boatRigidbody == null) return;
        _boatStartRotation = boatRigidbody.transform.rotation;
        _hasBoatStartRotation = true;
    }
}
