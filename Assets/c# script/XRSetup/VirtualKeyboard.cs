using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class VirtualKeyboard : MonoBehaviour
{
    public static VirtualKeyboard Instance;
    private TMP_InputField activeInputField;
    public bool isShifted = false;
    private List<VirtualKey> keys = new List<VirtualKey>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // 初始时隐藏键盘
        if(activeInputField==null)gameObject.SetActive(false);
    }

    public void Show(TMP_InputField inputField)
    {
        activeInputField = inputField;
        gameObject.SetActive(true);
        
        // 将键盘放置在玩家视野正前方
        if (Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            // 放在相机前方0.8米，偏下0.3米的位置
            transform.position = cam.position + cam.forward * 0.8f + Vector3.down * 0.3f;
            // 让键盘面向玩家
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        activeInputField = null;
    }

    public void OnKeyPress(string key)
    {
        if (activeInputField != null)
        {
            activeInputField.text += key;
            activeInputField.caretPosition = activeInputField.text.Length;
        }
    }

    public void OnBackspace()
    {
        if (activeInputField != null && activeInputField.text.Length > 0)
        {
            activeInputField.text = activeInputField.text.Substring(0, activeInputField.text.Length - 1);
            activeInputField.caretPosition = activeInputField.text.Length;
        }
    }

    public void ToggleShift()
    {
        isShifted = !isShifted;
        foreach (var key in keys)
        {
            key.UpdateDisplay(isShifted);
        }
    }

    public void RegisterKey(VirtualKey key)
    {
        if (!keys.Contains(key))
        {
            keys.Add(key);
        }
    }
}
