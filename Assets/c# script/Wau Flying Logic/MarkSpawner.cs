using FYP2.LocalData;
using UnityEngine;
using System;
using System.Collections;

public class MarkSpawner : MonoBehaviour
{
    [Header("🚀 Prefab & Range")]
    public GameObject markPrefab;    
    [Tooltip("Default spawn interval in seconds (Will be updated dynamically by Firebase)")]
    public float spawnInterval = 3f; 
    public Vector3 spawnRange = new Vector3(30f, 15f, 30f); 

    private bool isSpawning = false;
    private LocalDocumentDatabase db;
    private LocalListener speedListenerRegistration;
    private Coroutine spawnCoroutine;

    void Awake()
    {
        // 1. 建立与后台完全一致的 Firebase 连接配置


        db = LocalDocumentDatabase.DefaultInstance;
    }

    void OnEnable()
    {
        // 2. 只要物体被激活，就开启长连接实时追踪本地难度
        StartRealtimeSpeedListener();
    }

    void OnDisable()
    {
        // 3. 熄火时务必断开长连接，防止切换场景时断线崩溃
        if (speedListenerRegistration != null)
        {
            speedListenerRegistration.Stop();
            Debug.Log($"[Spawner Receiver] [{gameObject.name}] Firestore live stream closed.");
        }

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
    }

    // 📡 实时监听本地的生成间隔时间
    private void StartRealtimeSpeedListener()
    {
        if (db == null) return;

        LocalDocument globalConfigRef = db.Collection("game_configs").Document("global_settings");

        speedListenerRegistration = globalConfigRef.Listen(snapshot =>
        {
            if (snapshot != null && snapshot.Exists)
            {
                if (snapshot.ContainsField("spawn_interval"))
                {
                    try
                    {
                        double cloudInterval = snapshot.GetValue<double>("spawn_interval");
                        
                        // 动态改写物理时间间隔（限幅最低 0.5s，防止手抖设为0导致游戏卡死）
                        spawnInterval = Convert.ToSingle(cloudInterval);
                        if (spawnInterval < 0.5f) spawnInterval = 0.5f;

                        Debug.Log($"[Spawner Receiver] 本地难度信号已同步！当前每 {spawnInterval} 秒在区域内生成一个标记。");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[Spawner Receiver] 解析本地速度出错: {ex.Message}");
                    }
                }
            }
        });
    }

    // 🔑 留给账本跨空调用的开工大闸
    public void StartSpawningGame()
    {
        if (!isSpawning)
        {
            isSpawning = true;
            
            // 升级为更加丝滑的协程时钟，从而支持运行中实时变快、变慢
            if (spawnCoroutine != null) StopCoroutine(spawnCoroutine);
            spawnCoroutine = StartCoroutine(SpawnLoopRoutine());

            Debug.Log($"🚀 [{gameObject.name}] receive！Start spawning marks via Coroutine！");
        }
    }

    // 🛑 核心保留：留给账本在 Game Over 时调用的熄火闸门
    public void StopSpawningGame()
    {
        if (isSpawning)
        {
            isSpawning = false;
            
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
            
            Debug.Log($"🛑 [{gameObject.name}] 收到终场哨声，停止生成！");
        }
    }

    // 🔄 动态时间循环时钟
    private IEnumerator SpawnLoopRoutine()
{
    // Brief initial buffer delay of 0.5s before the first spawn cycle begins
    yield return new WaitForSeconds(0.5f);

    while (isSpawning)
    {
        // Execute the algorithmic coordinate-randomized target generation
        SpawnMark();

        /* 
         * [CORE DESIGN]: Dynamic Interval Evaluation.
         * Unlike a rigid InvokeRepeating timer, this coroutine fetches the latest 'spawnInterval' 
         * value from Firebase on every single iteration. 
         * This allows the gameplay speed to instantly scale mid-game when shifted via the Admin Module.
         */
        yield return new WaitForSeconds(spawnInterval);
    }
}

    void SpawnMark()
    {
        if (markPrefab == null) return;

        // 🛠️ 核心修复处：在 Random 前面明确加上 UnityEngine. 前缀，彻底打消编译器的顾虑
        float randomX = UnityEngine.Random.Range(-spawnRange.x / 2, spawnRange.x / 2);
        float randomY = UnityEngine.Random.Range(-spawnRange.y / 2, spawnRange.y / 2);
        float randomZ = UnityEngine.Random.Range(-spawnRange.z / 2, spawnRange.z / 2);

        Vector3 randomLocalPos = new Vector3(randomX, randomY, randomZ);
        Vector3 spawnPosition = transform.TransformPoint(randomLocalPos);

        // 克隆球体
        GameObject newBall = Instantiate(markPrefab, spawnPosition, Quaternion.identity);

        // 生出来的球第一时间去总账本那里“上户口”报备！
        if (WauGameStats.Instance != null)
        {
            WauGameStats.Instance.RegisterBall(newBall);
        }
    }

    private void OnDrawGizmos()
    {
        // 绿色的边界预览框
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, spawnRange);
    }
}