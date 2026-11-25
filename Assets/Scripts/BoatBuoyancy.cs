using UnityEngine;

/// <summary>
/// PD 弹簧-阻尼浮力系统：让船体自然漂浮在水面，带真实的起伏感。
/// 挂载到含有 Rigidbody 的船体 GameObject 上。
///
/// 修复：targetPivotY 改在 Start() 而非 Awake() 中计算，
/// 避免 Awake 时 Renderer.bounds 尚未初始化（min.y=0）导致目标高度严重偏差。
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
    [Tooltip("勾选后使用下方手动填写的 pivotY，而不是自动计算")]
    public bool useManualPivotY = false;
    [Tooltip("手动指定：船底恰好在水面时，本物体 pivot 的世界 Y 值")]
    public float manualPivotY = 0f;

    private Rigidbody _rb;
    private float _targetPivotY;
    private float _initialWaterSurfaceY;
    private bool _ready;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _initialWaterSurfaceY = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        SetupRigidbody();
        // 不在 Awake 计算 bounds，等 Start() 保证渲染器已初始化
    }

    private void Start()
    {
        if (useManualPivotY)
        {
            _targetPivotY = manualPivotY;
        }
        else
        {
            _targetPivotY = ComputeTargetPivotY(_initialWaterSurfaceY);
            // 打印供调试，确认计算是否合理
            Debug.Log($"[BoatBuoyancy] targetPivotY = {_targetPivotY:F3}  (waterSurface={_initialWaterSurfaceY:F3})");
        }
        _ready = true;
    }

    private void SetupRigidbody()
    {
        _rb.useGravity  = false;
        _rb.isKinematic = false;
        _rb.mass        = mass;
        _rb.drag        = linearDrag;
        _rb.angularDrag = angularDrag;
        if (freezeRotation)
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    private void FixedUpdate()
    {
        if (!_ready || _rb == null || _rb.isKinematic) return;

        float currentSurface = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        float surfaceDelta   = currentSurface - _initialWaterSurfaceY;
        float target         = _targetPivotY + surfaceDelta;

        float error = target - transform.position.y;
        float velY  = _rb.velocity.y;
        float force = error * buoyancySpring - velY * buoyancyDamping;
        _rb.AddForce(Vector3.up * force, ForceMode.Force);
    }

    private float ComputeTargetPivotY(float surfaceY)
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r == null)
        {
            Debug.LogWarning("[BoatBuoyancy] 未找到 Renderer，将使用当前 Y 作为漂浮目标。");
            return transform.position.y;
        }

        Bounds b = r.bounds;
        // 安全检查：若 bounds 还是默认零值则不能使用
        if (b.size == Vector3.zero)
        {
            Debug.LogWarning("[BoatBuoyancy] Renderer.bounds 为零，请勾选 useManualPivotY 并手动填写 pivotY。");
            return transform.position.y;
        }

        float hullBottomOffset = b.min.y - transform.position.y;
        float result = surfaceY - hullBottomOffset;
        return result;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        float sy = waterTransform != null ? waterTransform.position.y : waterSurfaceY;
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.4f);
        Gizmos.DrawCube(new Vector3(transform.position.x, sy, transform.position.z),
                        new Vector3(5f, 0.02f, 5f));
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(new Vector3(transform.position.x, _targetPivotY, transform.position.z), 0.3f);
        }
    }
#endif
}
