using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class VirtualKey : MonoBehaviour
{
    public string normalChar;
    public string shiftChar;
    
    public enum KeyType { Character, Backspace, Enter, Shift, Space }
    public KeyType keyType = KeyType.Character;

    private TextMeshProUGUI keyText;

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(OnKeyClicked);
        keyText = GetComponentInChildren<TextMeshProUGUI>();
        
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.RegisterKey(this);
        }
        
        UpdateDisplay(false);
    }

    public void UpdateDisplay(bool isShifted)
    {
        if (keyText == null) keyText = GetComponentInChildren<TextMeshProUGUI>();
        
        if (keyType == KeyType.Character && keyText != null)
        {
            keyText.text = isShifted ? shiftChar : normalChar;
        }
    }

    void OnKeyClicked()
    {
        if (VirtualKeyboard.Instance == null) return;

        switch (keyType)
        {
            case KeyType.Backspace:
                VirtualKeyboard.Instance.OnBackspace();
                break;
            case KeyType.Enter:
                VirtualKeyboard.Instance.Hide();
                break;
            case KeyType.Shift:
                VirtualKeyboard.Instance.ToggleShift();
                break;
            case KeyType.Space:
                VirtualKeyboard.Instance.OnKeyPress(" ");
                break;
            case KeyType.Character:
                VirtualKeyboard.Instance.OnKeyPress(VirtualKeyboard.Instance.isShifted ? shiftChar : normalChar);
                break;
        }
    }
}
