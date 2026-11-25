using System;
using System.Collections.Generic;
using System.Globalization;
using FYP2.LocalData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Silat
{
    // Built under the existing world-space results panel to share its XR raycaster.
    internal sealed class SilatScoreHistory
    {
        public const string GameId = "silat";
        const int PageSize = 5;
        static readonly Color Accent = new Color(.22f, .87f, 1);
        static readonly Color Secondary = new Color(.68f, .83f, .88f);

        readonly GameObject panel;
        readonly TMP_Text subtitle, pageLabel;
        readonly Button previous, next;
        readonly TMP_Text[,] cells = new TMP_Text[PageSize, 5];
        List<GameRecord> records;
        int page;

        public SilatScoreHistory(SilatResultsPanel results)
        {
            var container = new GameObject("Score History Panel", typeof(RectTransform), typeof(Image));
            container.transform.SetParent(results.root.transform, false);
            var rect = (RectTransform)container.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            container.GetComponent<Image>().color = new Color(.014f, .036f, .055f, 1);
            panel = container;

            var source = results.continueButton;
            var font = results.accuracy.font;
            Button button = CloneButton(source, results.root.transform, "SCORE HISTORY", 0f);
            SetButtonPosition(results.trainAgain, -260f);
            SetButtonPosition(results.continueButton, 260f);
            button.onClick.AddListener(Open);

            AddText(panel.transform, font, "SCORE HISTORY", new Vector2(0, 165), 790, 32, Accent);
            subtitle = AddText(panel.transform, font, "", new Vector2(0, 128), 790, 22, Secondary);

            string[] headings = { "SESSION", "DATE", "SCORE", "ACCURACY", "SYNC" };
            float[] widths = { 234, 185, 103, 134, 106 };
            float left = -381f;
            for (int col = 0; col < headings.Length; col++)
            {
                float x = left + widths[col] * .5f;
                AddText(panel.transform, font, headings[col], new Vector2(x, 87), widths[col], 20, Accent);
                for (int row = 0; row < PageSize; row++)
                    cells[row, col] = AddText(panel.transform, font, "", new Vector2(x, 52 - row * 34), widths[col] - 8, 22, Color.white);
                left += widths[col];
            }

            previous = CloneButton(source, panel.transform, "PREVIOUS", -260);
            next = CloneButton(source, panel.transform, "NEXT", 260);
            var back = CloneButton(source, panel.transform, "BACK TO RESULTS", 0);
            previous.onClick.AddListener(() => { page--; RefreshPage(); });
            next.onClick.AddListener(() => { page++; RefreshPage(); });
            back.onClick.AddListener(Hide);
            pageLabel = AddText(panel.transform, font, "", new Vector2(0, -105), 790, 18, Secondary);
            Hide();
        }

        public void Hide() => panel.SetActive(false);

        void Open()
        {
            page = 0;
            try
            {
                var player = LocalGameDatabase.ActiveProfile;
                records = LocalGameDatabase.History(GameId, 10000, player.id);
                string count = records.Count == 1 ? "1 session" : $"{records.Count} sessions";
                subtitle.text = player.name + "  /  " + (records.Count == 0 ? "No saved scores yet" : count);
            }
            catch (Exception ex)
            {
                records = new List<GameRecord>();
                subtitle.text = "Score history is unavailable.";
                Debug.LogWarning("Silat score history could not be loaded: " + ex.GetType().Name);
            }
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
            RefreshPage();
        }

        void RefreshPage()
        {
            int pages = Mathf.Max(1, (records.Count + PageSize - 1) / PageSize);
            page = Mathf.Clamp(page, 0, pages - 1);
            previous.interactable = page > 0;
            next.interactable = page + 1 < pages;
            pageLabel.text = records.Count == 0 ? "" : $"Page {page + 1} / {pages}";

            for (int row = 0; row < PageSize; row++)
            {
                int index = page * PageSize + row;
                if (index >= records.Count)
                {
                    for (int col = 0; col < cells.GetLength(1); col++) cells[row, col].text = "";
                    continue;
                }
                var record = records[index];
                cells[row, 0].text = (string)record.details["routine"] ?? "Silat";
                cells[row, 1].text = DateTimeOffset.TryParse(record.completedAt, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var date) ? date.ToLocalTime().ToString("dd MMM  HH:mm") : "--";
                cells[row, 2].text = record.score + "/100";
                cells[row, 3].text = Percent((float?)record.details["accuracy"]);
                cells[row, 4].text = Percent((float?)record.details["synchronization"]);
            }
        }

        static string Percent(float? value) => value.HasValue ? $"{Mathf.RoundToInt(value.Value)}%" : "--";

        static TMP_Text AddText(Transform parent, TMP_FontAsset font, string value, Vector2 position, float width, float size, Color color)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = new Vector2(width, 36);
            label.rectTransform.anchoredPosition = position;
            label.font = font;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .76f;
            label.fontSizeMax = size;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.richText = false;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        static Button CloneButton(Button source, Transform parent, string label, float x)
        {
            var button = UnityEngine.Object.Instantiate(source, parent, false);
            button.name = label;
            button.onClick = new Button.ButtonClickedEvent();
            var text = button.GetComponentInChildren<TMP_Text>();
            if (text) text.text = label;
            SetButtonPosition(button, x);
            return button;
        }

        static void SetButtonPosition(Button button, float x)
        {
            if (!button) return;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, -151);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 236);
            var label = button.GetComponentInChildren<TMP_Text>();
            if (label) label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 226);
        }
    }
}
