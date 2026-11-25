using System;
using UnityEngine;
using TMPro;

public class AdjustSignText
{
    public static string Execute()
    {
        var canvas = GameObject.Find("signs/Canvas");
        if (canvas == null)
        {
            return "找不到 Canvas！";
        }
        
        var sign1 = GameObject.Find("signs/sign1");
        if (sign1 == null)
        {
            return "找不到 sign1！";
        }
        
        var renderer = sign1.GetComponent<Renderer>();
        Vector3 signCenter = renderer.bounds.center;
        
        // 调整 Canvas 位置，让它更靠近木牌表面
        canvas.transform.position = signCenter + new Vector3(0.15f, 0.2f, 0);
        canvas.transform.rotation = Quaternion.Euler(0, 90, 0);
        canvas.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0015f);
        
        // 设置文字
        var textObj = canvas.transform.Find("Text (TMP)");
        if (textObj != null)
        {
            var text = textObj.GetComponent<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = "欢迎来到风筝飞行场景！\nWelcome to Wau Flying!";
                text.fontSize = 60;
                text.color = new Color(1f, 0.9f, 0.7f, 1f); // 浅黄色，更容易看清
                text.alignment = TextAlignmentOptions.Center;
                text.fontStyle = FontStyles.Bold;
                
                // 添加轮廓效果让文字更清晰
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color(0.2f, 0.1f, 0f, 1f);
                
                var rectTransform = textObj.GetComponent<RectTransform>();
                rectTransform.sizeDelta = new Vector2(500, 300);
                rectTransform.anchoredPosition = Vector2.zero;
            }
        }
        
        return "文字已调整！现在应该更清晰了。";
    }
}
