using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public GameObject loginPanel;
    public GameObject mainMenuPanel;
    public Button wauFlyingButton;
    public Button dragonBoatButton;
    public Button lanternGardenButton;

    void Awake()
    {
#if !UNITY_EDITOR
        // The simulator is useful for Play Mode on the Mac, but a standalone
        // headset build must use the real OpenXR headset and controllers.
        DestroySimulator();
#endif
    }

    void Start()
    {
        // 如果是从 Wau Flying 等已登录场景按 "返回" 回来的，
        // 直接显示主菜单，跳过登录界面（因为用户此前已登录）。
        if (ReturnToMainMenuButton.ReturnDirectlyToMainMenu)
        {
            ReturnToMainMenuButton.ReturnDirectlyToMainMenu = false; // 用完即重置
            ShowMainMenu();
        }
        else
        {
            if (loginPanel != null) loginPanel.SetActive(true);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        }

        if (wauFlyingButton != null)
            wauFlyingButton.onClick.AddListener(LoadWauFlyingScene);

        if (dragonBoatButton != null)
            dragonBoatButton.onClick.AddListener(LoadDragonBoatScene);

        if (lanternGardenButton != null)
            lanternGardenButton.onClick.AddListener(LoadLanternGardenScene);
    }

    public void ShowMainMenu()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    private void DestroySimulator()
    {
        GameObject oldSimulator = GameObject.Find("XR Device Simulator");
        if (oldSimulator != null)
            Destroy(oldSimulator);
    }

    private void LoadWauFlyingScene()
    {
        DestroySimulator();
        SceneManager.LoadScene("Wau Flying Scence");
    }

    public void LoadLanternGardenScene()
    {
        DestroySimulator();
        FYP2.Shared.SessionAccount.CaptureCurrentUser();
        SceneManager.LoadScene("LanternRiddles");
    }

    private void LoadDragonBoatScene()
    {
        SceneManager.LoadScene("DragonBoat");
    }
}
