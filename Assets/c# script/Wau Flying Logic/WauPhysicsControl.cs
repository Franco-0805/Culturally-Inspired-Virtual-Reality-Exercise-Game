using UnityEngine;
using System.Collections; // 🚨 必须引入，支持丝滑动画协程
using TMPro;

public class WauPhysicsControl : MonoBehaviour
{
    [Header("飞行核心设置")]
    public float followSpeed = 6.0f;      
    public float windStrength = 0.7f;     


    [Header("风筝线风吹特效设置")]
    [Range(5, 30)] public int lineSegments = 15; 
    public float lineSag = 0.5f;                
    public float lineWaveSpeed = 3.0f;          
    public float lineWaveAmount = 0.15f;        


    [Header("游戏得分统计")]
    public int score = 0; 

    [Header("仪表盘 UI 设置")]
    public GameObject flightPane;       
    public TextMeshProUGUI dataText;    
    public float groundLevelY = 0.87f;   

    [Header("✨ 回航动画设置")]
    public float returnDuration = 2.5f; // 回航总耗时（秒），数值越小飞得越快

    private Rigidbody rb;
    private Collider kiteCollider;
    private bool groundedColliderIsTrigger;
    private LineRenderer lineRenderer;

    private enum FlightState { Grounded, Flying, Returning }
    private FlightState flightState;
    private Transform handTransform;
    private Transform lineTie;
    private float noiseTimer = 0f;

    private Vector3 lastPosition;        
    private float calculatedSpeed = 0f;  

    // 🌟 核心新增：用来秘密记录桌子（meja）上的出生点位置和角度
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool hasTriggeredReturn = false; // 防止重复触发回航

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        kiteCollider = GetComponent<Collider>();
        groundedColliderIsTrigger = kiteCollider.isTrigger;
        lineRenderer = GetComponent<LineRenderer>();

        // 🌟 刚开局时，雷打不动地记住风筝在桌子上的完美初始姿态
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        ResetToGroundPhysics();
    }

    public bool IsReadyToLaunch => flightState == FlightState.Grounded;
    public float Altitude => Mathf.Max(0f, transform.position.y - groundLevelY);
    public float FlightSpeed => calculatedSpeed;

    public bool IsFlightPaused =>
#if UNITY_EDITOR
        UnityEngine.InputSystem.Keyboard.current?.gKey.isPressed == true;
#else
        false;
#endif
    private Vector3 handFlightTarget;
    private Vector3 impactOffset;
    private Vector3 impactVelocity;

    public void ApplyOpponentImpact(Vector3 velocity)
    {
        if (flightState == FlightState.Flying)
            impactVelocity = Vector3.ClampMagnitude(impactVelocity + velocity, 10f);
    }

    public void SetLaunchStand(Vector3 position, Quaternion rotation)
    {
        spawnPosition = position;
        spawnRotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        rb.position = position;
        rb.rotation = rotation;
    }

    public void SetLineTie(Transform tie) => lineTie = tie;

    public bool LaunchFromHand(Transform grip, Vector3 target)
    {
        if (!IsReadyToLaunch || grip == null) return false;

        handTransform = grip;
        handFlightTarget = target;
        flightState = FlightState.Flying;
        kiteCollider.isTrigger = true;
        kiteCollider.enabled = true;
        hasTriggeredReturn = false;
        lastPosition = rb.position;
        rb.isKinematic = true;
        rb.useGravity = false;
        lineRenderer.positionCount = lineSegments;
        lineRenderer.enabled = true;
        DrawWindyLine();
        if (flightPane != null) flightPane.SetActive(true);
        return true;
    }

    public void SetHandFlightTarget(Vector3 target)
    {
        handFlightTarget = target;
    }

    void Update()
    {
        // 🌟 核心修改：一旦总裁判宣布 Game Over，且我们还没触发过回航
        if (flightState == FlightState.Flying && WauGameStats.Instance != null && !WauGameStats.Instance.IsGameActive())
        {
            if (!hasTriggeredReturn)
            {
                hasTriggeredReturn = true;
                // 开启华丽的空中转圈并丝滑回航的独立协程动画！
                StartCoroutine(SmoothReturnToMejaRoutine());
            }
        }

        if (flightState == FlightState.Flying && lineRenderer != null && handTransform != null)
        {
            DrawWindyLine();
        }

        UpdateFlightUI();
    }

    // 🌟 核心全新动画协程：控制风筝火箭转圈，并丝滑飞回桌子
    private IEnumerator SmoothReturnToMejaRoutine()
    {
        flightState = FlightState.Returning;
        
        if (lineRenderer != null) lineRenderer.enabled = false; // 断开风筝线
        if (rb != null)
        {
            rb.isKinematic = true; // 暂时关闭物理引擎控制，改由代码接管位移
            rb.useGravity = false;
        }

        Vector3 startAnimPos = transform.position;
        Quaternion startAnimRot = transform.rotation;
        float elapsedTime = 0f;

        Debug.Log("🚀 [华丽回航] 风筝开始特技转圈并飞回 meja！");

        while (elapsedTime < returnDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / returnDuration;

            // 平滑插值曲线（让动画有淡入淡出的高级质感）
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // 1. 终点基本轨迹：从当前高空位置，丝滑移动到桌子（spawnPosition）
            Vector3 basePosition = Vector3.Lerp(startAnimPos, spawnPosition, smoothT);

            // 2. 🔥 注入特技转圈灵魂：利用正弦波，在飞行前半段强行让风筝在空中甩出一个3D大圆弧
            // 在 X 轴和 Y 轴叠加正弦余弦偏移，形成像火箭一样的盘旋环绕路径
            float rollAngle = t * Mathf.PI * 2f * 2f; // 让它在回程中一共自转公转圈数
            Vector3 orbitOffset = new Vector3(Mathf.Sin(rollAngle), Mathf.Cos(rollAngle) * 0.5f, 0f) * (2f * Mathf.Sin(t * Mathf.PI));
            
            // 最终位置 = 基础直线路径 + 盘旋圈圈偏移
            transform.position = basePosition + orbitOffset;

            // 3. ✨ 旋转动画：让风筝在空中像战斗机一样，边滚转自转（和上面圈圈同步），边最终对齐桌子的初始角度
            Quaternion spinRotation = Quaternion.Euler(0f, 0f, rollAngle * Mathf.Rad2Deg);
            transform.rotation = Quaternion.Lerp(startAnimRot, spawnRotation, smoothT) * Quaternion.Lerp(spinRotation, Quaternion.identity, smoothT);

            yield return null; // 等待下一帧，实现绝对丝滑
        }

        // 4. 到达终点，安稳着陆
        transform.position = spawnPosition;
        transform.rotation = spawnRotation;
        
        Debug.Log("✨ [回航达成] 风筝已安全且完美优雅地停回 meja 表面！");
        ResetToGroundPhysics();
    }

    private void UpdateFlightUI()
    {
        if (flightState != FlightState.Grounded && dataText != null)
        {
            // 动画状态下显示 LANDING 状态
            float currentHeight = Altitude;

            if (WauGameStats.Instance != null)
            {
                score = WauGameStats.Instance.currentScore;
            }

            if (WauGameStats.Instance != null)
            {
                string currentStatus = "FREE FLY";
                
                if (flightState == FlightState.Returning) currentStatus = "LANDING"; // 🌟 显示正在降落

                dataText.text = WauGameStats.Instance.GetFormattedFlightData(currentStatus, currentHeight, calculatedSpeed);
            }
        }
    }

    void FixedUpdate()
    {
        // Follow the target set by the tracked grip.
        if (flightState == FlightState.Flying && handTransform != null)
        {
            Vector3 position = rb.position;
            float distance = Vector3.Distance(position, lastPosition);
            lastPosition = position;
            WauGameStats.Instance?.RecordFlightMovement(distance);

            if (IsFlightPaused)
            {
                calculatedSpeed = 0f;
                return;
            }
            float step = Time.fixedDeltaTime;
            impactVelocity += (-impactOffset * 25f - impactVelocity * 5f) * step;
            impactOffset += impactVelocity * step;
            Vector3 targetPosition = handFlightTarget + impactOffset;

            noiseTimer += Time.fixedDeltaTime * 1.5f;
            float windX = (Mathf.PerlinNoise(noiseTimer, 0f) - 0.5f) * windStrength;
            float windZ = (Mathf.PerlinNoise(0f, noiseTimer) - 0.5f) * windStrength;
            targetPosition += new Vector3(windX, 0, windZ);

            rb.MovePosition(Vector3.Lerp(transform.position, targetPosition, Time.fixedDeltaTime * followSpeed));

            calculatedSpeed = distance / step;
        }
    }

    private void DrawWindyLine()
    {
        Vector3 startPos = handTransform.position;
        Vector3 endPos = lineTie != null ? lineTie.position : transform.position;
        Vector3 sagDirection = Vector3.down; 

        for (int i = 0; i < lineSegments; i++)
        {
            float t = (float)i / (lineSegments - 1);
            Vector3 segmentPos = Vector3.Lerp(startPos, endPos, t);
            float sagOffset = Mathf.Sin(t * Mathf.PI) * lineSag;
            segmentPos += sagDirection * sagOffset;

            if (t > 0f && t < 1f) 
            {
                float wave = Mathf.Sin(t * Mathf.PI * 3f + Time.time * lineWaveSpeed);
                float perlinNoise = Mathf.PerlinNoise(Time.time * 2f, t * 10f) - 0.5f;
                segmentPos.x += (wave + perlinNoise) * lineWaveAmount;
                segmentPos.z += (perlinNoise) * lineWaveAmount;
            }
            lineRenderer.SetPosition(i, segmentPos);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.name == "SkyTarget" && WauGameStats.Instance != null && WauGameStats.Instance.IsGameActive())
        {
            WauGameStats.Instance.AddScore(10, other.gameObject); 
            Destroy(other.gameObject);
        }
        else if (other.name == "SkyTarget")
        {
            Destroy(other.gameObject);
        }
    }

    private void ResetToGroundPhysics()
    {
        flightState = FlightState.Grounded;
        kiteCollider.isTrigger = groundedColliderIsTrigger;
        kiteCollider.enabled = true;
        handTransform = null;
        calculatedSpeed = 0f;
        impactOffset = Vector3.zero;
        impactVelocity = Vector3.zero;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;   
        }
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (flightPane != null) flightPane.SetActive(false);
    }
}
