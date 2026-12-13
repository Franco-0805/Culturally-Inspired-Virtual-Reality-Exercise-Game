using FYP2.Dragon;
using UnityEngine;

/// <summary>
/// 4-Point Gerstner Wave Hydrodynamic Buoyancy System with VR Comfort Clamping (NFR-04).
/// Computes heave force from bow/stern/port/starboard wave samples and smoothly applies
/// comfort-clamped pitch and roll to the visual racing hull without disturbing XR seating.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BoatBuoyancy : MonoBehaviour
{
    [Header("水面参数")]
    [Tooltip("水面的世界坐标 Y 值")]
    public float waterSurfaceY = 0f;
    [Tooltip("可选：拖入水面对象，脚本自动读取其世界 Y 坐标")]
    public Transform waterTransform;

    [Header("浮力弹簧")]
    [Tooltip("弹簧硬度 (N/m)，值越大船浮得越快越稳")]
    public float buoyancySpring = 600f;
    [Tooltip("阻尼系数，约 2*sqrt(mass*spring) 时为临界阻尼")]
    public float buoyancyDamping = 430f;

    [Header("刚体初始设置")]
    public float mass = 300f;
    public float linearDrag = 1.5f;
    public float angularDrag = 5f;
    [Tooltip("冻结旋转，防止船体侧翻（推荐开启）")]
    public bool freezeRotation = true;

    [Header("手动覆盖 (解决 bounds 初始化问题)")]
    public bool useManualPivotY = false;
    public float manualPivotY = 0f;

    [Header("四点 Gerstner 波浪与 VR 防晕设置 (NFR-04)")]
    public bool enableWaveHydrodynamics = true;
    public bool comfortMode = true;

    public DragonRiverProfile ActiveRiverProfile { get; set; }
    public float WaveClock { get; set; }
    public float CurrentPitchDeg { get; private set; }
    public float CurrentRollDeg { get; private set; }
    public float CurrentWaveOffset { get; private set; }

    private Rigidbody _rb;
    private float _targetPivotY;
    private float _initialWaterSurfaceY;
    private bool _ready;
    private Transform _visualHull;
    private Quaternion _visualHullRest = Quaternion.identity;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _initialWaterSurfaceY = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        SetupRigidbody();
    }

    private void Start()
    {
        _targetPivotY = useManualPivotY ? manualPivotY : ComputeTargetPivotY(_initialWaterSurfaceY);
        _visualHull = transform.Find("Player racing dragon boat");
        if (_visualHull != null) _visualHullRest = _visualHull.localRotation;
        if (ActiveRiverProfile == null) ActiveRiverProfile = DragonRiverProfile.ForStage(0);
        _ready = true;
    }

    private void SetupRigidbody()
    {
        _rb.useGravity = false;
        _rb.isKinematic = false;
        _rb.mass = mass;
        _rb.drag = linearDrag;
        _rb.angularDrag = angularDrag;
        if (freezeRotation)
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    public void ResetWaveAttitude()
    {
        CurrentPitchDeg = 0f;
        CurrentRollDeg = 0f;
        CurrentWaveOffset = 0f;
        if (_visualHull != null) _visualHull.localRotation = _visualHullRest;
    }

    private void FixedUpdate()
    {
        if (!_ready || _rb == null || _rb.isKinematic) return;

        float currentSurface = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        float surfaceDelta = currentSurface - _initialWaterSurfaceY;
        float nominalTarget = _targetPivotY + surfaceDelta;

        if (enableWaveHydrodynamics && ActiveRiverProfile != null)
        {
            var sol = DragonHydrodynamics.EvaluateFourPointBuoyancy(
                transform.position, nominalTarget, _rb.velocity.y,
                buoyancySpring, buoyancyDamping, WaveClock, ActiveRiverProfile, comfortMode);
            _rb.AddForce(Vector3.up * sol.heaveForceNewtons, ForceMode.Force);
            CurrentWaveOffset = sol.meanWaveOffsetMetres;
            float smooth = 1f - Mathf.Exp(-Time.fixedDeltaTime * 6f);
            CurrentPitchDeg = Mathf.Lerp(CurrentPitchDeg, sol.pitchDegrees, smooth);
            CurrentRollDeg = Mathf.Lerp(CurrentRollDeg, sol.rollDegrees, smooth);
            if (_visualHull == null) _visualHull = transform.Find("Player racing dragon boat");
            if (_visualHull != null)
                _visualHull.localRotation = _visualHullRest * Quaternion.Euler(CurrentRollDeg, 0f, CurrentPitchDeg);
        }
        else
        {
            float error = nominalTarget - transform.position.y;
            float force = error * buoyancySpring - _rb.velocity.y * buoyancyDamping;
            _rb.AddForce(Vector3.up * force, ForceMode.Force);
        }
    }

    private float ComputeTargetPivotY(float surfaceY)
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r == null) return transform.position.y;
        Bounds b = r.bounds;
        if (b.size == Vector3.zero) return transform.position.y;
        float hullBottomOffset = b.min.y - transform.position.y;
        return surfaceY - hullBottomOffset;
    }
}
