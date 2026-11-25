using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(CharacterController))]
public class XRPlayerJump : MonoBehaviour
{
    [Header("Jump Settings")]
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;
    
    [Header("Input")]
    public InputActionProperty jumpAction = new InputActionProperty(new InputAction("Jump", expectedControlType: "Button"));

    private CharacterController characterController;
    private float verticalVelocity;
    private ActionBasedContinuousMoveProvider moveProvider;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        moveProvider = GetComponent<ActionBasedContinuousMoveProvider>();
        
        if (moveProvider != null)
        {
            moveProvider.useGravity = false;
        }

        if (jumpAction.action != null && jumpAction.action.bindings.Count == 0)
        {
            jumpAction.action.AddBinding("<Keyboard>/space");
            jumpAction.action.AddBinding("<XRController>{RightHand}/primaryButton");
            jumpAction.action.AddBinding("<XRController>{LeftHand}/primaryButton");
        }

        if (jumpAction.action != null)
        {
            jumpAction.action.Enable();
        }
    }

    void OnDestroy()
    {
        if (jumpAction.action != null)
        {
            jumpAction.action.Disable();
        }
    }

    void Update()
    {
        if(characterController==null||!characterController.enabled){verticalVelocity=0;return;}
        // 强制限制移动速度，防止速度过快导致物理引擎穿模
        // 注意：这里不能强制把速度设为5，否则会覆盖 AuthSystem 中锁定的 0 速度
        if (moveProvider != null && moveProvider.moveSpeed > 3f)
        {
            // 只有当速度大于3时才限制，这样就不会影响 AuthSystem 把速度设为0
            moveProvider.moveSpeed = 3f; 
        }

        // 探测地面
        bool isGrounded = characterController.isGrounded;
        RaycastHit hit;
        Vector3 rayStart = transform.position + characterController.center;
        float rayDistance = (characterController.height / 2f) + 0.3f; 
        
        int layerMask = Physics.DefaultRaycastLayers;
        bool hitGround = Physics.SphereCast(rayStart, characterController.radius * 0.9f, Vector3.down, out hit, rayDistance, layerMask, QueryTriggerInteraction.Ignore);

        // 处理重力与跳跃
        if (hitGround || isGrounded)
        {
            if (verticalVelocity < 0)
            {
                verticalVelocity = -1f; 
            }

            if (jumpAction.action != null && jumpAction.action.WasPressedThisFrame())
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        if (verticalVelocity < -20f)
        {
            verticalVelocity = -20f;
        }

        // 执行移动
        Vector3 move = new Vector3(0, verticalVelocity, 0) * Time.deltaTime;
        characterController.Move(move);
    }
}
