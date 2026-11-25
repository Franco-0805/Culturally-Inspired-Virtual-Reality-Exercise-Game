using UnityEngine;

public class VRDebugController : MonoBehaviour
{
    [Header("调试开关")]
    public bool isDebugMode = true;

    [Header("移动速度")]
    public float moveSpeed = 3.0f;
    public float rotateSpeed = 120.0f;

    private float yaw = 0f;
    private float pitch = 0f;

    void Start()
    {
        Vector3 currentEuler = transform.localEulerAngles;
        yaw = currentEuler.y;
        pitch = currentEuler.x;
    }

    void Update()
    {
        if (!isDebugMode) return;

        // 1. 平移控制：W/S 前后，A/D 左右，Q/E 上下（保持不变）
        float moveX = Input.GetAxis("Horizontal"); 
        float moveZ = Input.GetAxis("Vertical");   
        float moveY = 0;
        if (Input.GetKey(KeyCode.Q)) moveY = -1f;
        if (Input.GetKey(KeyCode.E)) moveY = 1f;

        Vector3 moveDirection = new Vector3(moveX, moveY, moveZ) * moveSpeed * Time.deltaTime;
        transform.Translate(moveDirection, Space.World);

        // 2. 旋转控制：【核心修改】放弃鼠标右键，改成按住键盘的左 Alt 键
        // 只要你不点鼠标右键，官方的相机视角就绝对会老老实实呆在原地纹丝不动！
        if (Input.GetKey(KeyCode.LeftAlt)) 
        {
            yaw += Input.GetAxis("Mouse X") * rotateSpeed * Time.deltaTime;
            pitch -= Input.GetAxis("Mouse Y") * rotateSpeed * Time.deltaTime;
            
            pitch = Mathf.Clamp(pitch, -80f, 80f); // 限制上下仰角
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0); // 丝滑旋转
        }
    }
}