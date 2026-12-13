using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace FYP2.Shared
{
    public static class GardenUI
    {
        public static readonly Color Ink = new Color(.055f, .075f, .12f, 1f);
        public static readonly Color Gold = new Color(1f, .73f, .36f);
        public static readonly Color Paper = new Color(1f, .94f, .82f);
        public static readonly Color Muted = new Color(.73f, .75f, .78f);
        public static Canvas Canvas(string name, Transform parent, Vector2 size, float scale, Camera camera, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<RectTransform>().sizeDelta = size;
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
            go.AddComponent<GraphicRaycaster>(); go.AddComponent<TrackedDeviceGraphicRaycaster>();
            return canvas;
        }
        public static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchoredPosition = position; rt.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = raycast;
            return image;
        }
        public static TMP_Text Text(string name, Transform parent, string value, Vector2 position, Vector2 size, float fontSize,
            TMP_FontAsset font, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchoredPosition = position; rt.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = color; text.alignment = alignment; text.raycastTarget = false;
            text.enableWordWrapping = true; text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }
        public static Button Button(string name, Transform parent, string value, Vector2 position, Vector2 size, TMP_FontAsset font, bool primary = false)
        {
            var image = Box(name, parent, position, size, primary ? new Color(.7f, .24f, .1f) : new Color(.13f, .17f, .23f), true);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1.3f, 1.22f, 1.12f);
            colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.75f, .8f, .85f); colors.disabledColor = new Color(.45f, .45f, .45f);
            button.colors = colors; var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            Text("Label", image.transform, value, Vector2.zero, size - new Vector2(22, 8), 32, font, Paper);
            return button;
        }
        public static void Label(Button button, string value) { button.GetComponentInChildren<TMP_Text>(true).text = value; }
    }
}
