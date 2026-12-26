using FYP2.LocalData;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI; 
using System.Collections.Generic; // 👈 确保引入了字典命名空间

public class WauGameFlowManager : MonoBehaviour
{
    [Header("UI 元素连线")]
    public GameObject dialogPanel;     
    public Text dialogText;            

    [Header("NPC 自动走路设置")]
    public NavMeshAgent historianAgent;       
    public Transform historianTargetPos;      

    [Header("NPC 动画设置")]
    public Animator historianAnimator;        

    private string cloudEnglishText = "Loading text from cloud...";
    private string cloudMalayText = "Loading text from cloud...";

    private bool hasArrived = false;
    private LocalDocumentDatabase db;
    [SerializeField] private Transform historyHost;
    private bool roundGuidance;
    private bool reviewing;
    private Vector3? reviewSideSpot;
    private bool greeted;
    private float leadAt = float.PositiveInfinity;
    private float nextRepath;
    private WauHistoryBoard historyBoard;

    public bool HistoryOpen => historyBoard != null && historyBoard.IsOpen;

    public void OfferHistory(Transform head, TMP_FontAsset font)
    {
        if (historyBoard == null) historyBoard = new WauHistoryBoard(head, font);
    }

    public bool TryGetHistoryButton(Ray ray, float maxDistance, out Button button, out float distance)
    {
        if (historyBoard != null) return historyBoard.TryGetButton(ray, maxDistance, out button, out distance);
        button = null;
        distance = maxDistance;
        return false;
    }

    public void EnableRoundGuidance()
    {
        roundGuidance = true;
        if (dialogPanel) dialogPanel.SetActive(false);
    }

    public void GuidePlayer(Transform player, bool entered, bool flying, bool roundComplete)
    {
        if (!roundGuidance || historianAgent == null || !historianAgent.isOnNavMesh) return;

        if (reviewing != roundComplete)
        {
            reviewing = roundComplete;
            reviewSideSpot = null;
            leadAt = float.PositiveInfinity;
            nextRepath = 0f;
            historianAgent.ResetPath();
        }

        if (!entered || flying)
        {
            if (historianAgent.hasPath) historianAgent.ResetPath();
            SetWalking(false);
            return;
        }

        Vector3 feet = player.position;
        feet.y = historianAgent.transform.position.y;
        Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up);
        if (forward.sqrMagnitude < .03f)
            forward = Vector3.ProjectOnPlane(historianAgent.transform.position - feet, Vector3.up);
        forward.Normalize();

        Vector3 destination = feet + forward * 1.8f + Vector3.Cross(Vector3.up, forward) * 1.15f;
        bool leading = reviewing && Time.time >= leadAt && historyHost != null;
        if (leading)
        {
            if (!reviewSideSpot.HasValue)
            {
                Vector3 approach = Vector3.ProjectOnPlane(feet - historyHost.position, Vector3.up).normalized;
                Vector3 side = Vector3.Cross(approach, Vector3.up);
                reviewSideSpot = historyHost.position + approach * .4f + side * 2.35f;
            }
            destination = reviewSideSpot.Value;
        }

        if (Time.time >= nextRepath)
        {
            nextRepath = Time.time + .28f;
            if (NavMesh.SamplePosition(destination, out NavMeshHit point, 2.0f, historianAgent.areaMask))
            {
                bool needsPath = Vector3.Distance(historianAgent.transform.position, point.position) >
                    historianAgent.stoppingDistance + .10f;
                if (needsPath && (!historianAgent.hasPath || Vector3.Distance(historianAgent.destination, point.position) > .45f))
                    historianAgent.SetDestination(point.position);
                else if (!needsPath && historianAgent.hasPath)
                    historianAgent.ResetPath();
            }
        }

        bool walking = historianAgent.velocity.sqrMagnitude > .025f;
        SetWalking(walking);
        if (!walking && !historianAgent.pathPending)
        {
            Vector3 facing = feet - historianAgent.transform.position;
            if (facing.sqrMagnitude > .05f)
                historianAgent.transform.rotation = Quaternion.RotateTowards(historianAgent.transform.rotation,
                    Quaternion.LookRotation(facing), Time.deltaTime * 360f);
        }

        if (!greeted && !walking && Vector3.Distance(historianAgent.transform.position, feet) < 3f)
        {
            greeted = true;
            if (historianAnimator != null) historianAnimator.SetTrigger("Talk");
        }

        if (reviewing && float.IsPositiveInfinity(leadAt) && !walking &&
            Vector3.Distance(historianAgent.transform.position, feet) < 3f)
        {
            leadAt = Time.time + 2.2f;
            if (historianAnimator != null) historianAnimator.SetTrigger("Talk");
        }
    }

    private void SetWalking(bool walking)
    {
        if (historianAnimator != null && historianAnimator.GetBool("IsWalking") != walking)
            historianAnimator.SetBool("IsWalking", walking);
    }

    void Start()
    {
        db = LocalDocumentDatabase.DefaultInstance;

        // 📡 【核心控制机制】立刻隔空去读取当前哪个节日被 Admin 激活了
        FetchActiveTextFromAdmin();

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }

        if (!roundGuidance)
        {
            if (historianAgent != null && historianTargetPos != null && historianAgent.isOnNavMesh)
            {
                historianAgent.SetDestination(historianTargetPos.position);
            }

            if (historianAnimator != null)
            {
                historianAnimator.SetBool("IsWalking", true);
            }
        }
        else if (historianAnimator != null)
        {
            historianAnimator.SetBool("IsWalking", false);
        }
    }

    // 📡 【终极稳健两步拉取】
    private void FetchActiveTextFromAdmin()
    {
        try
        {
            var settings = LocalGameDatabase.Config("global_settings");
            string id = (string)settings["current_active_festival"] ?? "wau_introduction";
            var content = LocalGameDatabase.Config(id);
            cloudEnglishText = (string)content["active_EN"] ?? "Wau Bulan is a traditional Malaysian crescent-moon kite from Kelantan, crafted from bamboo, vibrant paper motifs, and a humming bow.";
            cloudMalayText = (string)content["active_MY"] ?? "Wau Bulan ialah layang-layang tradisional Malaysia dari Kelantan, diperbuat daripada buluh, corak kertas berwarna-warni, dan busur berdengung.";
        }
        catch (System.Exception)
        {
            cloudEnglishText = "Wau Bulan is a traditional Malaysian crescent-moon kite from Kelantan, crafted from bamboo, vibrant paper motifs, and a humming bow.";
            cloudMalayText = "Wau Bulan ialah layang-layang tradisional Malaysia dari Kelantan, diperbuat daripada buluh, corak kertas berwarna-warni, dan busur berdengung.";
        }

        RefreshDialogueText();
    }

    private void RefreshDialogueText()
    {
        if (dialogText != null)
        {
            dialogText.text = cloudEnglishText + "\n\n" + "=========================" + "\n\n" + cloudMalayText;
        }
    }

    void Update()
    {
        if (roundGuidance)
        {
            return;
        }

        if (!hasArrived && historianAgent != null && historianAgent.isOnNavMesh && !historianAgent.pathPending)
        {
            if (historianAgent.remainingDistance <= historianAgent.stoppingDistance)
            {
                OnNPCArrived();
            }
        }
    }

    void OnNPCArrived()
    {
        hasArrived = true;
        
        if (historianAnimator != null)
        {
            historianAnimator.SetBool("IsWalking", false);
            historianAnimator.SetTrigger("Talk");
        }
        
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            RefreshDialogueText(); 
        }
    }

    public void CloseDialogue()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }
    }
}
