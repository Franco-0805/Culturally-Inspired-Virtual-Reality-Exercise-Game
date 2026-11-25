using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 运行时绑定 AdminMenuPanel 相关的跨脚本引用。
/// AdminMenuPanel 已预先放置在场景中（Canvas 下），此脚本只负责绑定引用和按钮事件。
/// </summary>
public class SetupAdminMenuUI : MonoBehaviour
{
    void Start()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[SetupAdminMenuUI] Canvas not found!");
            return;
        }

        // 查找场景中预先放置的 AdminMenuPanel
        GameObject adminMenuPanel = null;
        Transform adminMenuPanelTf = canvas.transform.Find("AdminMenuPanel");
        if (adminMenuPanelTf != null) adminMenuPanel = adminMenuPanelTf.gameObject;

        if (adminMenuPanel == null)
        {
            Debug.LogError("[SetupAdminMenuUI] AdminMenuPanel not found in scene! Please add it under Canvas.");
            return;
        }

        // 查找 AdminPanel
        GameObject adminPanel = null;
        Transform adminPanelTf = canvas.transform.Find("AdminPanel");
        if (adminPanelTf != null) adminPanel = adminPanelTf.gameObject;

        // 查找 WauFlyingAdminButton
        Button wauButton = null;
        Transform wauBtnTf = adminMenuPanelTf.Find("WauFlyingAdminButton");
        if (wauBtnTf != null) wauButton = wauBtnTf.GetComponent<Button>();

        // 绑定 AdminMenuController
        AdminMenuController controller = canvas.GetComponent<AdminMenuController>();
        if (controller != null)
        {
            controller.adminMenuPanel = adminMenuPanel;
            controller.adminPanel = adminPanel;
            controller.wauFlyingAdminButton = wauButton;
        }

        // 绑定到 AuthSystem
        AuthSystem authSystem = canvas.GetComponent<AuthSystem>();
        if (authSystem != null)
        {
            authSystem.adminMenuPanel = adminMenuPanel;
        }

        // 绑定到 VRAdminCrudController
        VRAdminCrudController adminCrud = canvas.GetComponent<VRAdminCrudController>();
        if (adminCrud == null)
        {
            adminCrud = FindObjectOfType<VRAdminCrudController>();
        }
        if (adminCrud != null)
        {
            adminCrud.adminMenuPanelObject = adminMenuPanel;
        }

        // 确保 AdminMenuPanel 初始隐藏
        adminMenuPanel.SetActive(false);

        Debug.Log("[SetupAdminMenuUI] AdminMenuPanel references bound successfully!");
    }
}
