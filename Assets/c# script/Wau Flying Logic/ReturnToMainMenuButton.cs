using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// 挂在 Wau Flying 场景里的漂浮 "返回" 按钮上。
/// 被 XR 选中（点击）时，返回 Main Menu 场景。
/// 因为能进入 Wau Flying 说明已经登录过，所以返回后直接显示已登录的 MainMenuPanel，
/// 而不是回到登录界面。
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class ReturnToMainMenuButton : MonoBehaviour
{
    [Tooltip("要返回的主菜单场景名称")]
    public string mainMenuSceneName = "Main Menu Scence";

    /// <summary>
    /// 跨场景静态标志位：为 true 时，Main Menu 场景加载后会跳过登录界面，
    /// 直接显示主菜单面板（因为用户此前已登录）。
    /// </summary>
    public static bool ReturnDirectlyToMainMenu = false;

    private XRSimpleInteractable _interactable;

    void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
    }

    void OnEnable()
    {
        if (_interactable != null)
            _interactable.selectEntered.AddListener(OnSelectEntered);
    }

    void OnDisable()
    {
        if (_interactable != null)
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        GoBackToMainMenu();
    }

    public void GoBackToMainMenu()
    {
        ReturnDirectlyToMainMenu=true;FYP2.Hub.SceneTravel.ReturnToHub();
    }
}
