using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class GenerateKeyboard
{
    public static void Execute()
    {
        // 检查是否已经存在，存在则删除重新生成
        GameObject existing = GameObject.Find("VR_VirtualKeyboard");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        // 1. 创建 Canvas
        GameObject kbObj = new GameObject("VR_VirtualKeyboard");
        Canvas canvas = kbObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        kbObj.GetComponent<RectTransform>().sizeDelta = new Vector2(950, 450);
        kbObj.GetComponent<RectTransform>().localScale = Vector3.one * 0.001f;
        
        kbObj.AddComponent<CanvasScaler>();
        kbObj.AddComponent<GraphicRaycaster>();
        kbObj.AddComponent<TrackedDeviceGraphicRaycaster>(); // 允许 VR 射线点击
        
        kbObj.AddComponent<VirtualKeyboard>();

        // 2. 创建背景面板
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(kbObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vLayout = bgObj.AddComponent<VerticalLayoutGroup>();
        vLayout.childAlignment = TextAnchor.MiddleCenter;
        vLayout.childControlHeight = true;
        vLayout.childControlWidth = true;
        vLayout.childForceExpandHeight = false;
        vLayout.childForceExpandWidth = false;
        vLayout.spacing = 8;
        vLayout.padding = new RectOffset(15, 15, 15, 15);

        float keySize = 55f;

        // Row 1: 数字和符号
        GameObject row1 = CreateRow(bgObj.transform, "Row1");
        string[] r1 = { "`~", "1!", "2@", "3#", "4$", "5%", "6^", "7&", "8*", "9(", "0)", "-_", "=+" };
        foreach (string s in r1) CreateCharKey(row1.transform, s[0].ToString(), s[1].ToString(), keySize, keySize);
        CreateSpecialKey(row1.transform, "Backspace", VirtualKey.KeyType.Backspace, keySize * 2);

        // Row 2: 字母第一排
        GameObject row2 = CreateRow(bgObj.transform, "Row2");
        string[] r2 = { "qQ", "wW", "eE", "rR", "tT", "yY", "uU", "iI", "oO", "pP", "[{", "]}", "\\|" };
        foreach (string s in r2) CreateCharKey(row2.transform, s[0].ToString(), s[1].ToString(), keySize, keySize);

        // Row 3: 字母第二排
        GameObject row3 = CreateRow(bgObj.transform, "Row3");
        string[] r3 = { "aA", "sS", "dD", "fF", "gG", "hH", "jJ", "kK", "lL", ";:", "'\"" };
        foreach (string s in r3) CreateCharKey(row3.transform, s[0].ToString(), s[1].ToString(), keySize, keySize);
        CreateSpecialKey(row3.transform, "Enter", VirtualKey.KeyType.Enter, keySize * 2.2f);

        // Row 4: 字母第三排 + Shift
        GameObject row4 = CreateRow(bgObj.transform, "Row4");
        CreateSpecialKey(row4.transform, "Shift", VirtualKey.KeyType.Shift, keySize * 2);
        string[] r4 = { "zZ", "xX", "cC", "vV", "bB", "nN", "mM", ",<", ".>", "/?" };
        foreach (string s in r4) CreateCharKey(row4.transform, s[0].ToString(), s[1].ToString(), keySize, keySize);
        CreateSpecialKey(row4.transform, "Shift", VirtualKey.KeyType.Shift, keySize * 2);

        // Row 5: 底部特殊按键
        GameObject row5 = CreateRow(bgObj.transform, "Row5");
        CreateCharKey(row5.transform, "@", "@", keySize * 1.5f, keySize);
        CreateSpecialKey(row5.transform, "Space", VirtualKey.KeyType.Space, keySize * 7);
        CreateCharKey(row5.transform, ".com", ".com", keySize * 1.5f, keySize);

        // 4. 自动为场景中现有的 InputField 添加触发器
        TMP_InputField[] inputFields = Object.FindObjectsOfType<TMP_InputField>(true);
        foreach (var input in inputFields)
        {
            if (input.gameObject.GetComponent<KeyboardTrigger>() == null)
            {
                input.gameObject.AddComponent<KeyboardTrigger>();
            }
        }

        Debug.Log("Realistic Virtual Keyboard generated successfully!");
    }

    private static GameObject CreateRow(Transform parent, string name)
    {
        GameObject rowObj = new GameObject(name);
        rowObj.transform.SetParent(parent, false);
        HorizontalLayoutGroup hLayout = rowObj.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 8;
        hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.childControlHeight = true;
        hLayout.childControlWidth = true;
        hLayout.childForceExpandHeight = false;
        hLayout.childForceExpandWidth = false;
        return rowObj;
    }

    private static void CreateCharKey(Transform parent, string normal, string shift, float width, float height)
    {
        GameObject keyObj = CreateBaseKey(parent, normal, width, height);
        VirtualKey vk = keyObj.AddComponent<VirtualKey>();
        vk.keyType = VirtualKey.KeyType.Character;
        vk.normalChar = normal;
        vk.shiftChar = shift;
    }

    private static void CreateSpecialKey(Transform parent, string label, VirtualKey.KeyType type, float width)
    {
        GameObject keyObj = CreateBaseKey(parent, label, width, 55f);
        VirtualKey vk = keyObj.AddComponent<VirtualKey>();
        vk.keyType = type;
    }

    private static GameObject CreateBaseKey(Transform parent, string label, float width, float height)
    {
        GameObject keyObj = new GameObject("Key_" + label);
        keyObj.transform.SetParent(parent, false);
        
        Image img = keyObj.AddComponent<Image>();
        img.color = new Color(0.25f, 0.25f, 0.25f, 1f);
        
        Button btn = keyObj.AddComponent<Button>();
        btn.targetGraphic = img;
        
        LayoutElement le = keyObj.AddComponent<LayoutElement>();
        le.minWidth = width;
        le.minHeight = height;
        le.preferredWidth = width;
        le.preferredHeight = height;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(keyObj.transform, false);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        return keyObj;
    }
}
