using FYP2.LocalData;
using Newtonsoft.Json.Linq;
using UnityEngine;
using System.Collections.Generic; // 引入列表支持
using TMPro;

public class WauGameStats : MonoBehaviour
{
    public static WauGameStats Instance;

    [Header("游戏核心数据")]
    public int currentScore = 0;
    public float FlightDistance { get; private set; }       
    public float roundTime = 0f;       

    [Header("🔁 重玩机制设置")]
    public GameObject floatingStartObject; // 用来存放那个开局点击的浮空物体

    [Header("⏳ 限时赛逻辑设置")]
    public float totalGameTime = 60f;  
    private float timeLeft = 60f;      

    [Header("UI 绑定")]
    public TextMeshProUGUI scoreText;  

    private bool isGameRunning = false;
    private float startTime;
    private string runSessionId;
    private string saveMessage="";

    // 性能大调优：用两个列表在内存中直接记住生成点和球体，坚决拒绝全局搜索，消灭卡顿！
    private List<MarkSpawner> activeSpawners = new List<MarkSpawner>();
    private List<GameObject> spawnedBalls = new List<GameObject>();

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (isGameRunning)
        {
            roundTime = Time.time - startTime;
            timeLeft = totalGameTime - roundTime;

            if (timeLeft <= 0)
            {
                timeLeft = 0f;
                StopGameStats(); 
            }
        }
    }

    public void StartGameStats()
    {
        runSessionId=System.Guid.NewGuid().ToString("N");saveMessage="";
        currentScore = 0;
        FlightDistance = 0f;
        roundTime = 0f;
        timeLeft = totalGameTime; 
        startTime = Time.time;
        
        // 清空旧的缓存
        activeSpawners.Clear();
        spawnedBalls.Clear();

        isGameRunning = true;
        Debug.Log("🎮 [限时赛] 1分钟倒计时启动！");

        // 首次启动时记录一次，之后就再也不需要全局搜索了
        MarkSpawner[] allSpawners = FindObjectsByType<MarkSpawner>(FindObjectsSortMode.None);
        foreach (MarkSpawner spawner in allSpawners)
        {
            activeSpawners.Add(spawner);
            spawner.StartSpawningGame(); 
        }
    }

    // 关键公开接口：让你的 MarkSpawner 脚本在每次生成球时报备
    public void RegisterBall(GameObject ball)
    {
        if (ball != null && !spawnedBalls.Contains(ball))
        {
            spawnedBalls.Add(ball);
        }
    }

    // 关键公开接口：当球体被吃掉时移除，防止出现僵尸 Null 引用
    public void UnregisterBall(GameObject ball)
    {
        if (spawnedBalls.Contains(ball))
        {
            spawnedBalls.Remove(ball);
        }
    }

    // 🛑 结束游戏时调用
    public void StopGameStats()
    {
        if (!isGameRunning) return;
        isGameRunning = false;
        
        Debug.Log($"🛑 游戏结束！最终得分：{currentScore}");

        // 1. 让天空中所有的生成点立刻优雅停工
        foreach (MarkSpawner spawner in activeSpawners)
        {
            if (spawner != null) 
            {
                spawner.StopSpawningGame(); 
            }
        }

        // 2. 球体瞬间人间蒸发
        foreach (GameObject ball in spawnedBalls)
        {
            if (ball != null)
            {
                Destroy(ball);
            }
        }
        
        // 彻底清空列表释放内存
        spawnedBalls.Clear();
        activeSpawners.Clear();

        // 保存本局成绩和用时。
        int finalTimeUsed = Mathf.RoundToInt(roundTime);
        SaveCurrentRun(currentScore, finalTimeUsed);

        // 把开局的漂浮物体变回来
        if (floatingStartObject != null)
        {
            floatingStartObject.SetActive(true);
            Debug.Log("🔄 [重玩机制] 游戏结束，漂浮物体已重新激活，玩家可以开始下一轮了！");
        }
    }

    // Save the result under the current local player profile.
    private void SaveCurrentRun(int score,int time)
    {
        try {
            LocalGameDatabase.Save(new GameRecord{sessionId=runSessionId??(runSessionId=System.Guid.NewGuid().ToString("N")),gameId="wau_flying",culture="Malay",score=score,durationSeconds=time,completionRate=1,completedStages=1,totalStages=1,details=new JObject{{"mode","timed_targets"},{"flightDistanceMeters",FlightDistance}}});
            saveMessage="Saved on this device.";
        } catch(System.Exception) {saveMessage="Result shown. Local saving was unavailable.";}
    }

    // 🎯 升级版加分接口：算分的同时，自动在生死簿里把这个吃掉的球注销掉
    public void AddScore(int points, GameObject ball)
    {
        if (isGameRunning)
        {
            currentScore += points;
            if (ball != null)
            {
                UnregisterBall(ball);
            }
        }
    }

    public string GetFormattedFlightData(string status, float alt, float spd)
    {
        if (timeLeft <= 0)
        {
            return $"💥 GAME OVER 💥\n" +
                   $"FINAL SCORE: {currentScore}\nDIST: {FlightDistance:F1} m\n{saveMessage}";
        }

        int secondsLeft = Mathf.CeilToInt(timeLeft);
        string timeDisplay = $"TIME: {secondsLeft} s";

        if (secondsLeft <= 10)
        {
            timeDisplay = $"⚠️ TIME: {secondsLeft} s ⚠️";
        }

        return $"STATUS: {status}\n" +
               $"{timeDisplay}\n" +
               $"ALT: {alt.ToString("F1")} m\n" +
               $"SPD: {spd.ToString("F1")} m/s\n" +
               $"SCORE: {currentScore}\nDIST: {FlightDistance:F1} m";
    }

    public void RecordFlightMovement(float meters)
    {
        if (isGameRunning) FlightDistance += meters;
    }

    public int SecondsRemaining => Mathf.CeilToInt(Mathf.Max(0f, timeLeft));

    public bool IsGameActive()
    {
        return isGameRunning;
    }
}