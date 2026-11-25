using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Canvas))]
public class VRCanvasAutoBinder : MonoBehaviour
{
    void Start()
    {
        // 1. 先把主菜单带过来的"空壳幽灵"和缺失的点击动作彻底打通
        FixGlobalXrUiInputs();

        // 2. 执行原本的绑定相机逻辑
        BindCanvasToActiveVRCamera();
    }

    private void FixGlobalXrUiInputs()
    {
        // 🚨 补丁 A：消灭主菜单多场景残留 DontDestroyOnLoad 的重复 EventSystem 干扰
        EventSystem[] allEventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        if (allEventSystems.Length > 1)
        {
            foreach (EventSystem ev in allEventSystems)
            {
                // 如果发现这个 EventSystem 属于旧场景（比如主菜单场景残留），直接销毁它，防止它霸占控制权
                if (ev.gameObject.scene.name != UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
                {
                    Debug.LogWarning($"🔥 [底层修复] 成功摧毁主菜单偷渡过来的旧冲突 EventSystem: {ev.gameObject.name}");
                    Destroy(ev.gameObject);
                }
            }
        }

        // 🚨 补丁 B：通过硬核代码，全自动把主菜单/当前场景中 EventSystem 里所有 None 的格子全部强行填满！
        // 这样你不需要在 Inspector 里手动去拖格子绑定动作
        var uiInputModule = Object.FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>();
        if (uiInputModule != null)
        {
            Debug.Log("🛠️ [底层修复] 检测到 XR UI Input Module，开始全自动用代码强行灌注默认 UI 动作集...");
            
            // 自动去 Unity 的资源库中定位标准的 XRI Default Input Actions 文件并把对应动作强行塞进去
            var defaultActions = Resources.Load<InputActionAsset>("XRI Default Input Actions");
            if (defaultActions != null)
            {
                if (uiInputModule.pointAction == null) uiInputModule.pointAction = InputActionReference.Create(defaultActions.FindAction("UI/Point"));
                if (uiInputModule.leftClickAction == null) uiInputModule.leftClickAction = InputActionReference.Create(defaultActions.FindAction("UI/Click"));
                if (uiInputModule.scrollWheelAction == null) uiInputModule.scrollWheelAction = InputActionReference.Create(defaultActions.FindAction("UI/Scroll Wheel"));
                if (uiInputModule.submitAction == null) uiInputModule.submitAction = InputActionReference.Create(defaultActions.FindAction("UI/Submit"));
                if (uiInputModule.cancelAction == null) uiInputModule.cancelAction = InputActionReference.Create(defaultActions.FindAction("UI/Cancel"));
                
                // 强制刷新重启该模块，使刚塞进去的按键信号立刻在当前场景生效
                uiInputModule.enabled = false;
                uiInputModule.enabled = true;
                Debug.Log("✅ [底层修复] 空空的 UI Actions 格子已被脚本强行注满！Button 点击和手柄触发键已彻底恢复。");
            }
            else
            {
                Debug.LogError("❌ [错误] 找不到名为 'XRI Default Input Actions' 的动作资源，请确保它存在于你的项目中。");
            }
        }
    }

    public void BindCanvasToActiveVRCamera()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null) return;

        // 直接通过组件无缝抓取当前最核心的活相机
        Camera activeCamera = Camera.main;
        
        if (activeCamera == null)
        {
            Camera[] allCameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera cam in allCameras)
            {
                if (cam.gameObject.activeInHierarchy && cam.enabled)
                {
                    activeCamera = cam;
                    break;
                }
            }
        }

        // 强制刷新赋值，把那个死去的“前任固定相机”踢掉
        if (activeCamera != null)
        {
            canvas.worldCamera = activeCamera;
            Debug.Log($"🎯 [修复成功] 已自动将 Canvas [{gameObject.name}] 的事件相机更新为当前活着的: {activeCamera.name}");
        }
        else
        {
            Debug.LogError($"❌ [提示] 场景中目前找不到任何激活的 Camera，请确认 VR 玩家物体是否已加载。");
        }

        // 动态检查并补挂 XR 射线接收器
        Component raycaster = GetComponent("TrackedDeviceGraphicRaycaster");
        if (raycaster == null)
        {
            System.Type t = System.Type.GetType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster, UnityEngine.XR.Interaction.Toolkit");
            if (t != null)
            {
                gameObject.AddComponent(t);
                Debug.Log($"🛠️ [自动修复] 已动态为 Canvas 补挂 TrackedDeviceGraphicRaycaster。");
            }
        }
    }
}
