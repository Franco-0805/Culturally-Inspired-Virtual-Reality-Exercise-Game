using UnityEngine;

public class GuideArrowController : MonoBehaviour
{
    [Header("👣 玩家绑定")]
    public Transform playerTransform;

    [Header("📏 触发距离")]
    [Tooltip("玩家距离某个子箭头多少米时，该箭头会消失")]
    public float destroyRadius = 1.8f; 

    void Start()
    {
        // 🌟 自动抓取 VR 玩家
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.Find("XR Origin (XR Rig)");
            if (playerObj != null) playerTransform = playerObj.transform;
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        // 🌟 核心：遍历我肚子里的所有子物体（那四个箭头）
        foreach (Transform child in transform)
        {
            // 如果这个子箭头已经被踩灭隐形了，直接跳过
            if (!child.gameObject.activeSelf) continue;

            // 计算玩家到这个具体子箭头的距离
Vector3 playerPosPlane = new Vector3(playerTransform.position.x, 0, playerTransform.position.z);
Vector3 arrowPosPlane = new Vector3(child.position.x, 0, child.position.z);
float distance = Vector3.Distance(arrowPosPlane, playerPosPlane);

            if (distance <= destroyRadius)
            {
                // 谁被踩到了，谁就单独隐形！
                child.gameObject.SetActive(false); 
            }
        }
    }

    // 在编辑器里画出每个子箭头的感应圈
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        foreach (Transform child in transform)
        {
            Gizmos.DrawWireSphere(child.position, destroyRadius);
        }
    }
}