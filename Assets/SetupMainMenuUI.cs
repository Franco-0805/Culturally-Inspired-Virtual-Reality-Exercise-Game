using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SetupMainMenuUI
{
    public static void Execute()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("Canvas not found!");
            return;
        }

        // 检查是否已经存在 MainMenuPanel
        Transform existingPanel = canvas.transform.Find("MainMenuPanel");
        if (existingPanel != null)
        {
            Debug.Log("MainMenuPanel already exists.");
            return;
        }

        // 1. 创建 MainMenuPanel
        GameObject mainMenuPanel = new GameObject("MainMenuPanel");
        mainMenuPanel.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = mainMenuPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;
        panelRect.anchoredPosition = Vector2.zero;

        // 2. 创建 Wau Flying 按钮
        GameObject wauButtonObj = new GameObject("WauFlyingButton");
        wauButtonObj.transform.SetParent(mainMenuPanel.transform, false);
        
        Image btnImage = wauButtonObj.AddComponent<Image>();
        btnImage.color = new Color(0.2f, 0.6f, 0.3f, 1f); // 绿色按钮
        
        Button wauButton = wauButtonObj.AddComponent<Button>();
        wauButton.targetGraphic = btnImage;
        
        RectTransform btnRect = wauButtonObj.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(300, 80);
        btnRect.anchoredPosition = new Vector2(0, 0); // 居中

        // 3. 创建按钮上的文字
        GameObject textObj = new GameObject("Text (TMP)");
        textObj.transform.SetParent(wauButtonObj.transform, false);
        
        TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
        tmpText.text = "Wau Flying";
        tmpText.fontSize = 36;
        tmpText.alignment = TextAlignmentOptions.Center;
        tmpText.color = Color.white;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        // 4. 配置 MainMenuController
        MainMenuController controller = canvas.GetComponent<MainMenuController>();
        if (controller == null)
        {
            controller = canvas.AddComponent<MainMenuController>();
        }
        
        // 找到 LoginPanel
        Transform loginPanel = canvas.transform.Find("LoginPanel");
        if (loginPanel != null)
        {
            controller.loginPanel = loginPanel.gameObject;
        }
        
        controller.mainMenuPanel = mainMenuPanel;
        controller.wauFlyingButton = wauButton;

        // 初始隐藏 MainMenuPanel
        mainMenuPanel.SetActive(false);

        Debug.Log("Main Menu UI setup successfully!");
    }
}
