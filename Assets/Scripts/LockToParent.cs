// LockToParent v2
using UnityEngine;

/// <summary>
/// 每帧强制锁定本物体相对父级的位置/旋转，防止任何外部输入移动此 GameObject。
/// 将 XR Origin 作为此脚本所在物体的子物体，即可将视角绑定到父级（船）。
/// </summary>
[DefaultExecutionOrder(1000)]
public class LockToParent : MonoBehaviour
{
    [Tooltip("相对父级的本地位移（通常保持 0,0,0）")]
    public Vector3 localPositionOffset = Vector3.zero;

    void LateUpdate()
    {
        transform.localPosition = localPositionOffset;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }
}
