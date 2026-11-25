using UnityEngine;

public class MovePlayerToCanvas
{
    public static void Execute()
    {
        GameObject canvas = GameObject.Find("Canvas");
        GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");

        if (canvas != null && xrOrigin != null)
        {
            // Canvas 的位置
            Vector3 canvasPos = canvas.transform.position;
            
            // 计算玩家应该站的位置：Canvas 正前方 8.0 米处
            // Canvas 的 forward 默认是 Z 轴正方向，所以前方是 -forward
            Vector3 targetPos = canvasPos - canvas.transform.forward * 8.0f;
            
            // 确保玩家站在地面上
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                float terrainHeight = terrain.SampleHeight(targetPos) + terrain.transform.position.y;
                // 加上一点点高度防止穿模
                targetPos.y = terrainHeight + 0.1f;
            }
            else
            {
                // 如果没有地形，就用 Canvas 的高度稍微往下一点
                targetPos.y = canvasPos.y - 1.5f;
            }

            // 移动玩家
            xrOrigin.transform.position = targetPos;
            
            // 让玩家看向 Canvas
            Vector3 lookDir = canvasPos - targetPos;
            lookDir.y = 0; // 保持水平
            xrOrigin.transform.rotation = Quaternion.LookRotation(lookDir);

            Debug.Log($"Moved XR Origin to {targetPos} facing Canvas.");
        }
        else
        {
            Debug.LogError("Could not find Canvas or XR Origin.");
        }
    }
}
