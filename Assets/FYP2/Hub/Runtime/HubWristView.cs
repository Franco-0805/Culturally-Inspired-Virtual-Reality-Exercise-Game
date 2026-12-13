using System;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.Hub
{
    // World-space surfaces use the controller pose for position and face the player's eyes.
    internal sealed class HubWristView
    {
        public Canvas Panel { get; }
        public Canvas Hint { get; }

        static readonly Color Ink = new Color(.047f, .102f, .102f);
        static readonly Color Paper = new Color(1f, .965f, .87f);
        static readonly Color Amber = new Color(1f, .75f, .43f);
        static readonly Color Jade = new Color(.57f, .92f, .76f);
        static readonly Color Row = new Color(.12f, .21f, .21f);
        static readonly Color Hover = new Color(.30f, .43f, .39f);

        readonly TMP_Text heading, pageNumber, hintText;
        readonly Button[] destinations = new Button[3];
        readonly Image pageAccent;
        readonly RectTransform ring;

        public HubWristView(Transform parent, Camera eye, TMP_FontAsset font, ActionBasedController right,
            Action<int> turnPage, Action<int> select)
        {
            Panel = CanvasAtHand("Park wrist menu", parent, eye, new Vector2(424, 368), .00065f);
            Panel.gameObject.AddComponent<WristMenuRaycaster>().rightController = right;
            var panel = Panel.transform;
            GardenUI.Box("Surface", panel, Vector2.zero, new Vector2(424, 368), Ink, true);
            pageAccent = GardenUI.Box("Culture colour", panel, new Vector2(0, 180), new Vector2(424, 8), Amber);
            heading = GardenUI.Text("Culture", panel, "", new Vector2(0, 135), new Vector2(372, 54),
                39, font, Paper, TextAlignmentOptions.Left);
            for (int i = 0; i < destinations.Length; i++)
            {
                int slot = i;
                var button = GardenUI.Button("Destination " + (i + 1), panel, "", new Vector2(0, 69 - i * 65),
                    new Vector2(374, 55), font);
                StyleButton(button);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.rectTransform.anchoredPosition = new Vector2(-1, 0);
                label.rectTransform.sizeDelta = new Vector2(332, 51);
                label.fontSize = 30;
                label.alignment = TextAlignmentOptions.Left;
                label.enableWordWrapping = false;
                label.color = Paper;
                button.onClick.AddListener(() => select(slot));
                destinations[i] = button;
            }

            GardenUI.Box("Divider", panel, new Vector2(0, -107), new Vector2(374, 2), new Color(.28f, .37f, .35f));
            AddPageButton(panel, font, false, turnPage);
            AddPageButton(panel, font, true, turnPage);
            pageNumber = GardenUI.Text("Page", panel, "", new Vector2(0, -145), new Vector2(110, 49), 25, font, Paper);

            Hint = CanvasAtHand("Left menu button hint", parent, eye, new Vector2(550, 254), .00045f);
            var tip = Hint.transform;
            var outline = new Color(.05f, .13f, .12f);
            var lead = new Vector2(46, 39);
            Stroke(tip, new Vector2(14, 10), lead, 7, outline);
            Stroke(tip, lead, new Vector2(65, 39), 7, outline);
            Stroke(tip, new Vector2(14, 10), lead, 3, Amber);
            Stroke(tip, lead, new Vector2(65, 39), 3, Amber);
            AddRing(tip, 46, outline);
            ring = AddRing(tip, 39, Amber);
            GardenUI.Box("Callout", tip, new Vector2(209, 42), new Vector2(296, 89), Ink);
            GardenUI.Box("Callout edge", tip, new Vector2(63, 42), new Vector2(4, 89), Amber);
            hintText = GardenUI.Text("First use", tip, "", new Vector2(210, 43), new Vector2(269, 82),
                22, font, Paper, TextAlignmentOptions.MidlineLeft);
        }

        public void SetPage(int page)
        {
            heading.text = page == 0 ? SessionLanguage.Text("Chinese culture", "中华文化") : SessionLanguage.Text("Malay culture", "马来文化");
            pageNumber.text = page == 0 ? "1 / 2" : "2 / 2";
            pageAccent.color = page == 0 ? Amber : Jade;
            hintText.text = SessionLanguage.Text("Raise your left hand.\nPress Menu for games.", "抬起左手，按菜单键\n即可选择游戏。");
        }

        public void SetDestination(int index, string title, bool available)
        {
            var button = destinations[index];
            GardenUI.Label(button, title);
            button.interactable = available;
        }

        public void Pulse(float time) => ring.localScale = Vector3.one * (1f + .09f * Mathf.Sin(time * 4f));

        static Canvas CanvasAtHand(string name, Transform parent, Camera eye, Vector2 size, float scale)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * scale;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eye;
            return canvas;
        }

        static void StyleButton(Button button)
        {
            ((Image)button.targetGraphic).color = Color.white;
            var colors = button.colors;
            colors.normalColor = Row;
            colors.highlightedColor = Hover;
            colors.selectedColor = Row;
            colors.pressedColor = new Color(.45f, .51f, .38f);
            colors.disabledColor = new Color(.13f, .14f, .14f);
            colors.fadeDuration = .07f;
            button.colors = colors;
        }

        static void AddPageButton(Transform panel, TMP_FontAsset font, bool next, Action<int> turnPage)
        {
            int sign = next ? 1 : -1;
            var button = GardenUI.Button(next ? "Next page" : "Previous page", panel, "", new Vector2(sign * 136, -145),
                new Vector2(103, 51), font);
            StyleButton(button);
            var point = new Vector2(sign * 6, 0);
            Stroke(button.transform, new Vector2(-sign * 6, 11), point, 4, Paper);
            Stroke(button.transform, point, new Vector2(-sign * 6, -11), 4, Paper);
            button.onClick.AddListener(() => turnPage(sign));
        }

        static RectTransform AddRing(Transform parent, float size, Color color)
        {
            var ring = new GameObject("Button ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(WristButtonRing));
            var rect = (RectTransform)ring.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = Vector2.one * size;
            var graphic = ring.GetComponent<WristButtonRing>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return rect;
        }

        static void Stroke(Transform parent, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            var line = GardenUI.Box("Stroke", parent, (a + b) * .5f, new Vector2(delta.magnitude + 1f, width), color);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }
}
