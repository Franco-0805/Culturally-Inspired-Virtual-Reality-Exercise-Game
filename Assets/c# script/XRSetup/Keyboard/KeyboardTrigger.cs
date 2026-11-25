using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(TMP_InputField))]
public class KeyboardTrigger : MonoBehaviour, ISelectHandler
{
    private TMP_InputField inputField;

    void Start()
    {
        inputField = GetComponent<TMP_InputField>();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (VirtualKeyboard.Instance == null)
        {
            VirtualKeyboard.Instance = FindObjectOfType<VirtualKeyboard>(true);
        }
        
        if (VirtualKeyboard.Instance != null)
        {
            VirtualKeyboard.Instance.Show(inputField);
        }
    }
}
