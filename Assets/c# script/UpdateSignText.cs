using UnityEngine;
using TMPro;

/// <summary>
/// 用于更新场景中 signs 对象上的文字
/// 可以直接挂载到 signs 对象上，或者通过代码调用
/// </summary>
public class UpdateSignText : MonoBehaviour
{
    [Header("文字设置")]
    [TextArea(3, 10)]
    [Tooltip("在这里输入你想显示的文字内容")]
    public string signText = "欢迎来到风筝飞行场景！\nWelcome to Wau Flying!";
    
    [Tooltip("字体大小")]
    public float fontSize = 24f;
    
    [Tooltip("文字颜色")]
    public Color textColor = Color.white;
    
    [Tooltip("文字对齐方式")]
    public TextAlignmentOptions alignment = TextAlignmentOptions.Center;
    
    private TextMeshProUGUI textComponent;
    
    void Start()
    {
        // 查找 Canvas 下的 Text (TMP) 组件
        Transform canvasTransform = transform.Find("Canvas");
        if (canvasTransform != null)
        {
            Transform textTransform = canvasTransform.Find("Text (TMP)");
            if (textTransform != null)
            {
                textComponent = textTransform.GetComponent<TextMeshProUGUI>();
                if (textComponent != null)
                {
                    UpdateText();
                }
                else
                {
                    Debug.LogError("找不到 TextMeshProUGUI 组件！");
                }
            }
            else
            {
                Debug.LogError("找不到 Text (TMP) 对象！");
            }
        }
        else
        {
            Debug.LogError("找不到 Canvas 对象！");
        }
    }
    
    /// <summary>
    /// 更新文字内容和样式
    /// </summary>
    public void UpdateText()
    {
        if (textComponent != null)
        {
            textComponent.text = signText;
            textComponent.fontSize = fontSize;
            textComponent.color = textColor;
            textComponent.alignment = alignment;
            
            Debug.Log($"文字已更新为: {signText}");
        }
    }
    
    /// <summary>
    /// 在编辑器中修改参数时自动更新文字
    /// </summary>
    void OnValidate()
    {
        // 只在编辑器模式下运行
        if (!Application.isPlaying)
        {
            Transform canvasTransform = transform.Find("Canvas");
            if (canvasTransform != null)
            {
                Transform textTransform = canvasTransform.Find("Text (TMP)");
                if (textTransform != null)
                {
                    textComponent = textTransform.GetComponent<TextMeshProUGUI>();
                    if (textComponent != null)
                    {
                        UpdateText();
                    }
                }
            }
        }
    }
}
