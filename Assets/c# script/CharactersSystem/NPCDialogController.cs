using FYP2.LocalData;
using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System;

public class NPCDialogController : MonoBehaviour
{
    [Header("🎮 UI 状态物体绑定")]
    [Tooltip("拖入悬浮在 NPC 头顶的招呼语文字物体（远距离显示，近距离隐藏）")]
    public GameObject greetingObject; 

    [Tooltip("拖入原本装载战绩的大面板 Canvas 或 Scroll View（远距离隐藏，近距离显示）")]
    public GameObject historyCanvasObject; 

    [Header("📝 战绩文本组件")]
    [Tooltip("原本大面板里面的 Text (TMP) 文本组件，用来塞入战绩表格")]
    public TextMeshProUGUI dialogText; 

    [Header("👣 玩家距离设置")]
    public Transform playerTransform;   
    public float detectRadius = 4.0f; // 💡 建议改成 4 米，给双显隐切换留出舒适的踩圈空间

    private bool isPlayerNear = false;

    // 原生线程锁机制
    private string pendingUiText = ""; 
    private bool shouldUpdateUi = false; 

    void Start()
    {
        // 尝试进行首次动态寻找，防止在单独运行场景时面板没拖拽
        FindRequiredObjects();

        // 🌟 游戏刚启动时初始化状态：头顶招呼语亮起，战绩大屏幕彻底隐藏消失
        if (greetingObject != null) greetingObject.SetActive(true);
        if (historyCanvasObject != null) historyCanvasObject.SetActive(false);
    }

    void Update()
    {
        // 🌟 核心防断线：每帧检查。如果跳转场景导致引用丢失，自动在全场景动态抓取
        FindRequiredObjects();

        if (shouldUpdateUi)
        {
            if (dialogText != null) dialogText.text = pendingUiText;
            shouldUpdateUi = false; 
        }

        // 如果动态寻找后依然没有玩家，则退出等待（防止报错卡死）
        if (playerTransform == null) return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);

        if (distance <= detectRadius)
        {
            if (!isPlayerNear)
            {
                isPlayerNear = true;

                // 🌟【关键动作一：走近】招呼语功成身退，战绩大面板炫酷呈现
                if (greetingObject != null) greetingObject.SetActive(false);
                if (historyCanvasObject != null) historyCanvasObject.SetActive(true);

                FetchAllHistoryFromFirestore(); 
            }
        }
        else
        {
            if (isPlayerNear)
            {
                isPlayerNear = false;

                // 🌟【关键动作二：远离】大面板收起消失，头顶招呼语重新亮起召唤玩家
                if (greetingObject != null) greetingObject.SetActive(true);
                if (historyCanvasObject != null) historyCanvasObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 自动寻找和恢复由于跳转场景而丢失的物体连线
    /// </summary>
    private void FindRequiredObjects()
    {
        // 1. 动态找玩家 (根据你 Hierarchy 中的真实名字)
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.Find("XR Origin (XR Rig)");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        // 2. 动态找大面板
        if (historyCanvasObject == null)
        {
            // 如果你把脚本挂在 OKP CAKAP 上，从它子物体里找 Canvas_OKP 或者 NPC_Canvas
            historyCanvasObject = GameObject.Find("Canvas_OKP"); 
            if (historyCanvasObject == null)
            {
                // 备用名寻找
                historyCanvasObject = GameObject.Find("NPC_Canvas");
            }
        }

        // 3. 动态找大面板里的文字组件
        if (dialogText == null)
        {
            GameObject textObj = GameObject.Find("Text (TMP)");
            if (textObj != null)
            {
                dialogText = textObj.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    private void FetchAllHistoryFromFirestore()
    {
        if(dialogText==null)return;
        try {
            var rows=LocalGameDatabase.History("wau_flying",20);
            string text="<b>LOCAL PERFORMANCE RECORDS</b>\nPlayer: "+LocalGameDatabase.ActiveProfile.name+"\n\n";
            for (int i = 0; i < rows.Count; i++)
            {
                var record = rows[i];
                text += $"Run #{i + 1}   {record.score} pts   {Mathf.RoundToInt(record.durationSeconds)} s";
                if (record.details?["flightDistanceMeters"] is Newtonsoft.Json.Linq.JValue meters)
                    text += $"   {(float)meters:F1} m";
                text += "\n";
            }
            if(rows.Count==0)text+="No Wau records for this player yet.";
            pendingUiText=text;shouldUpdateUi=true;
        } catch(Exception) {pendingUiText="Local records are temporarily unavailable.";shouldUpdateUi=true;}
    }

    private string TintText(string text, string hexColor)
    {
        return $"<color={hexColor}>{text}</color>";
    }
}