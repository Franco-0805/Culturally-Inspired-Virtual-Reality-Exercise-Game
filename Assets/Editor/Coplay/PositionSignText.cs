using System;
using UnityEngine;
using TMPro;

public class PositionSignText
{
    public static string Execute()
    {
        // 获取 Canvas
        var canvas = GameObject.Find("signs/Canvas");
        if (canvas == null)
        {
            return "找不到 Canvas！";
        }
        
        // 获取 sign1 的 Renderer 来获取其边界
        var sign1 = GameObject.Find("signs/sign1");
        if (sign1 == null)
        {
            return "找不到 sign1！";
        }
        
        var renderer = sign1.GetComponent<Renderer>();
        if (renderer == null)
        {
            return "sign1 没有 Renderer！";
        }
        
        // 获取木牌的中心位置
        Vector3 signCenter = renderer.bounds.center;
        
        // Canvas 使用世界坐标，放在木牌中心稍微前面一点
        canvas.transform.position = signCenter + new Vector3(0.3f, 0, 0);
        canvas.transform.rotation = Quaternion.Euler(0, 90, 0); // 面向左边
        canvas.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);
        
        // 设置文字
        var textObj = canvas.transform.Find("Text (TMP)");
        if (textObj != null)
        {
            var text = textObj.GetComponent<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = "欢迎\nWelcome";
                text.fontSize = 80;
                text.color = new Color(0.2f, 0.1f, 0f, 1f);
                text.alignment = TextAlignmentOptions.Center;
                text.fontStyle = FontStyles.Bold;
                
                var rectTransform = textObj.GetComponent<RectTransform>();
                rectTransform.sizeDelta = new Vector2(400, 300);
                rectTransform.anchoredPosition = Vector2.zero;
            }
        }
        
        return $"Canvas 已定位到木牌中心: {signCenter}";
    }
}
