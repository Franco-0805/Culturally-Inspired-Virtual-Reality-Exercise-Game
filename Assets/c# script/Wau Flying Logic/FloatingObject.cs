using UnityEngine;

public class FloatingObject : MonoBehaviour
{
    [Header("漂浮参数")]
    public float floatDegreesPerSecond = 15f; // 旋转速度
    public float floatAmplitude = 0.05f;       // 上下漂浮的幅度（5厘米）
    public float floatFrequency = 1f;          // 漂浮的频率（速度）

    private Vector3 startPosition;

    void Start()
    {
        // 记录它在桌子上的初始静止位置
        startPosition = transform.position;
    }

    void Update()
    {
        // 1. 让物体自己慢慢旋转
        transform.Rotate(new Vector3(0f, floatDegreesPerSecond, 0f) * Time.deltaTime);

        // 2. 利用数学里的正弦波（Sin），让它的 Y 轴坐标丝滑地上下起伏
        Vector3 tempPos = startPosition;
        tempPos.y += Mathf.Sin(Time.time * Mathf.PI * floatFrequency) * floatAmplitude;

        transform.position = tempPos;
    }
}