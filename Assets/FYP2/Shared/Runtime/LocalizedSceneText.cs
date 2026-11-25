using TMPro;
using UnityEngine;

namespace FYP2.Shared
{
    public sealed class LocalizedSceneText : MonoBehaviour
    {
        public LocalizedText content;
        TMP_Text label;
        void OnEnable() { label = GetComponent<TMP_Text>(); SessionLanguage.Changed += Refresh; Refresh(); }
        void OnDisable() { SessionLanguage.Changed -= Refresh; }
        void Refresh() { if (label) label.text = content.Value; }
    }
}
