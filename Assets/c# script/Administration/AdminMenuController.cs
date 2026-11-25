using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局管理员菜单控制器。
/// 点击 Administration 按钮后弹出此面板，列出所有可管理的模块（如 Wau Flying）。
/// 点击某个模块按钮后进入对应的 Admin 子面板，子面板的 Finish 按钮会返回此面板。
/// </summary>
public class AdminMenuController : MonoBehaviour
{
    [Header("面板引用")]
    public GameObject adminMenuPanel;   // 全局管理员菜单面板（本面板）
    public GameObject adminPanel;       // Wau Flying 管理面板（子面板）

    [Header("模块按钮")]
    public Button wauFlyingAdminButton; // Wau Flying 管理入口按钮

    void Start()
    {
        // 如果序列化引用丢失（比如改名了），按名称自动查找
        if (adminPanel == null)
        {
            GameObject found = GameObject.Find("AdminPanel");
            if (found != null) adminPanel = found;
        }
        if (adminMenuPanel == null)
        {
            GameObject found = GameObject.Find("AdminMenuPanel");
            if (found != null) adminMenuPanel = found;
        }
        if (wauFlyingAdminButton == null && adminMenuPanel != null)
        {
            Transform btnTf = adminMenuPanel.transform.Find("WauFlyingAdminButton");
            if (btnTf != null) wauFlyingAdminButton = btnTf.GetComponent<Button>();
        }

        // 初始隐藏管理员菜单
        if (adminMenuPanel != null) adminMenuPanel.SetActive(false);

        // 绑定 Wau Flying 按钮事件
        if (wauFlyingAdminButton != null)
        {
            wauFlyingAdminButton.onClick.RemoveAllListeners();
            wauFlyingAdminButton.onClick.AddListener(OnWauFlyingAdminClicked);
        }
    }

    /// <summary>
    /// 显示全局管理员菜单（由 AuthSystem 的 AdminButton 调用）
    /// </summary>
    public void ShowAdminMenu()
    {
        if (adminMenuPanel != null) adminMenuPanel.SetActive(true);
        if (adminPanel != null) adminPanel.SetActive(false);

        // 收起 VR 虚拟键盘
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Hide();
        }
    }

    /// <summary>
    /// 隐藏全局管理员菜单
    /// </summary>
    public void HideAdminMenu()
    {
        if (adminMenuPanel != null) adminMenuPanel.SetActive(false);
    }

    /// <summary>
    /// 点击 Wau Flying 管理按钮 → 打开 Wau Flying Admin Panel
    /// </summary>
    public void OnWauFlyingAdminClicked()
    {
        // 再次确保引用有效
        if (adminPanel == null)
        {
            GameObject found = GameObject.Find("AdminPanel");
            if (found != null) adminPanel = found;
        }

        if (adminMenuPanel != null) adminMenuPanel.SetActive(false);
        if (adminPanel != null) adminPanel.SetActive(true);
        else
            Debug.LogError("[AdminMenuController] adminPanel is null! Cannot open Wau Flying admin panel.");

        // 收起 VR 虚拟键盘
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Hide();
        }
    }

    /// <summary>
    /// 从子管理面板（如 Wau Flying）返回全局管理员菜单。
    /// 由 VRAdminCrudController 的 Finish 按钮调用。
    /// </summary>
    public void BackToAdminMenu()
    {
        if (adminPanel != null) adminPanel.SetActive(false);
        if (adminMenuPanel != null) adminMenuPanel.SetActive(true);

        // 收起 VR 虚拟键盘
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Hide();
        }
    }

    /// <summary>
    /// 从全局管理员菜单返回主菜单。
    /// 由 AdminMenuPanel 上的 Finish 按钮调用。
    /// </summary>
    public void BackToMainMenu()
    {
        // 隐藏管理员相关面板
        if (adminMenuPanel != null) adminMenuPanel.SetActive(false);
        if (adminPanel != null) adminPanel.SetActive(false);

        // 显示主菜单
        MainMenuController mainMenu = GetComponent<MainMenuController>();
        if (mainMenu == null) mainMenu = FindObjectOfType<MainMenuController>();
        if (mainMenu != null)
        {
            mainMenu.ShowMainMenu();
        }
        else
        {
            GameObject mainMenuPanelObj = GameObject.Find("MainMenuPanel");
            if (mainMenuPanelObj != null) mainMenuPanelObj.SetActive(true);
            else Debug.LogError("[AdminMenuController] Cannot find MainMenuPanel to return to.");
        }

        // 收起 VR 虚拟键盘
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Hide();
        }
    }
}
