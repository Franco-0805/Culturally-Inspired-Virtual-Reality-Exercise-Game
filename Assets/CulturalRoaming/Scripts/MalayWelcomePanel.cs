using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CulturalRoaming
{
    // A brief, dismissible introduction shown only after arriving in the Malay track.
    public sealed class MalayWelcomePanel : MonoBehaviour
    {
        GameObject panel;
        bool primaryWasDown;
        public bool IsOpen => panel && panel.activeSelf;

        public void Initialize(Camera view)
        {
            var root = new GameObject("Malay Track Welcome", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            panel = root;
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(view.transform, false);
            rect.sizeDelta = new Vector2(680, 450);
            rect.localPosition = new Vector3(0, -.075f, 1.25f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * .00165f;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            canvas.sortingOrder = 300;

            ImageBlock(rect, "Background", Vector2.zero, new Vector2(680, 450), new Color(.025f, .075f, .082f, .96f));
            ImageBlock(rect, "Accent", new Vector2(0, 215), new Vector2(680, 20), new Color(.11f, .66f, .69f));
            Text(rect, "Kampung Melayu", new Vector2(0, 165), new Vector2(600, 56), 37, new Color(.98f, .91f, .72f), FontStyles.Bold);
            Text(rect, "Explore the Malay coastal village", new Vector2(0, 113), new Vector2(600, 36), 22, new Color(.7f, .87f, .86f));
            Text(rect, "Walk freely and visit each signposted place.\nAt the restaurant, explore halal food choices.\nAt the beach, pick up cans and put them in the black bin.\nVisit the prayer and Quran display, then try Kapak throwing.",
                new Vector2(0, -10), new Vector2(600, 150), 21, Color.white);
            Text(rect, "Keep moving. Staying idle for 20 seconds costs 2 points.",
                new Vector2(0, -113), new Vector2(600, 35), 18, new Color(.7f, .87f, .86f));

            var buttonRect = ImageBlock(rect, "Start Exploring", new Vector2(0, -179), new Vector2(260, 58), new Color(.12f, .57f, .6f));
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(Hide);
            Text(buttonRect, "START EXPLORING (A / X)", Vector2.zero, new Vector2(250, 50), 17, Color.white, FontStyles.Bold);

            // The same button can be selected by an XR ray, even if the scene has no UI EventSystem.
            var collider = buttonRect.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(260, 58, 20);
            var xrButton = buttonRect.gameObject.AddComponent<XRSimpleInteractable>();
            xrButton.selectEntered.AddListener(_ => Hide());

            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("Malay Welcome UI Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            root.SetActive(false);
        }

        public void Show() { primaryWasDown = PrimaryDown(); if (panel) panel.SetActive(true); }
        static bool PrimaryDown()
        {
            return Pressed(UnityEngine.XR.XRNode.RightHand) || Pressed(UnityEngine.XR.XRNode.LeftHand);
        }
        static bool Pressed(UnityEngine.XR.XRNode node)
        {
            return UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node)
                .TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out var down) && down;
        }
        public void Hide() { if (panel) panel.SetActive(false); }

        void Update()
        {
            if (!IsOpen) return;
            bool down = PrimaryDown();
            if (down && !primaryWasDown) Hide();
            primaryWasDown = down;
            if (Keyboard.current != null &&
                (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                Hide();
        }

        void OnDestroy() { if (panel) Destroy(panel); }

        static RectTransform ImageBlock(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rect;
        }

        static void Text(Transform parent, string content, Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = content;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }
    }
}
