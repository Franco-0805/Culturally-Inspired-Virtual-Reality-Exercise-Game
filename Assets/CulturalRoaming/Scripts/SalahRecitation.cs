using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CulturalRoaming
{
    internal sealed class SalahRecitation
    {
        public enum Phrase { Takbir, Qiyam, Rukuk, Iktidal, Sujud, Duduk, Tahiyat, Salam }

        static readonly string[] Malay =
        {
            "Allah Maha Besar.",
            "Hanya kepada-Mu kami menyembah dan hanya kepada-Mu kami memohon pertolongan. Tunjukilah kami jalan yang lurus.",
            "Maha Suci Tuhanku Yang Maha Agung.",
            "Wahai Tuhan kami, segala puji bagi-Mu.",
            "Maha Suci Tuhanku Yang Maha Tinggi.",
            "Ya Tuhanku, ampunilah aku, rahmatilah aku dan berilah aku petunjuk.",
            "Ya Allah, limpahkanlah selawat ke atas Nabi Muhammad.",
            "Semoga kesejahteraan dan rahmat Allah dilimpahkan kepada kamu."
        };

        readonly RectTransform root;
        readonly RawImage arabic;
        readonly TMP_Text malay;

        public SalahRecitation(Transform parent, Vector2 position)
        {
            // The images contain shaped right-to-left text, including the vowel marks.
            root = new GameObject("Prayer recitation and translation", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchoredPosition = position;
            root.sizeDelta = new Vector2(616, 256);

            var arabicRect = AddRect(root, "Arabic recitation", new Vector2(0, 81), new Vector2(608, 91.2f));
            arabic = arabicRect.gameObject.AddComponent<RawImage>();
            arabic.raycastTarget = false;
            arabic.color = new Color(.82f, .91f, .86f);

            var malayRect = AddRect(root, "Malay translation", new Vector2(0, -45), new Vector2(600, 158));
            malay = malayRect.gameObject.AddComponent<TextMeshProUGUI>();
            malay.alignment = TextAlignmentOptions.Center;
            malay.color = new Color(1f, .96f, .82f);
            malay.fontSize = 34;
            malay.fontSizeMin = 29;
            malay.fontSizeMax = 34;
            malay.enableAutoSizing = true;
            malay.enableWordWrapping = true;
            malay.overflowMode = TextOverflowModes.Truncate;
            malay.raycastTarget = false;
            Hide();
        }

        public void Show(Phrase phrase)
        {
            arabic.texture = Resources.Load<Texture2D>("Salah/" + phrase);
            arabic.enabled = arabic.texture;
            malay.text = Malay[(int)phrase];
            root.gameObject.SetActive(true);
        }

        public void Hide() => root.gameObject.SetActive(false);

        internal static RectTransform AddRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
