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
    public sealed class MalayResultsPanel : MonoBehaviour
    {
        GameObject panel;
        TMP_Text titleText;
        TMP_Text sessionText;
        TMP_Text scoreText;
        TMP_Text detailsText;
        TMP_Text prayerHeading;
        TMP_Text prayerText;

        public void Initialize(Camera view)
        {
            panel = new GameObject("Malay Track Results", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            var rect = panel.GetComponent<RectTransform>();
            rect.SetParent(view.transform, false);
            rect.sizeDelta = new Vector2(640, 860);
            rect.localPosition = new Vector3(0f, 0f, 1.25f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * .0012f;
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            canvas.sortingOrder = 350;

            Block(rect, "Background", Vector2.zero, new Vector2(640, 860), new Color(.025f, .06f, .07f, .97f));
            Block(rect, "Accent", new Vector2(0f, 420f), new Vector2(640, 20), new Color(.82f, .63f, .26f));
            titleText = Label(rect, "MALAY TRACK COMPLETE", new Vector2(0f, 355f), new Vector2(580, 56), 35, FontStyles.Bold);
            sessionText = Label(rect, "24 hours explored in 8 minutes", new Vector2(0f, 310f), new Vector2(580, 38), 22);
            scoreText = Label(rect, "SCORE  0/100", new Vector2(0f, 250f), new Vector2(580, 62), 42, FontStyles.Bold);
            detailsText = Label(rect, "", new Vector2(0f, 119f), new Vector2(600, 184), 20);
            detailsText.lineSpacing = 8f;
            prayerHeading = Label(rect, "PRAYERS COMPLETED  0/5", new Vector2(0f, 0f), new Vector2(580, 38), 24, FontStyles.Bold);
            prayerText = Label(rect, "", new Vector2(0f, -143f), new Vector2(610, 225), 18);
            prayerText.lineSpacing = 10f;
            Label(rect, "You have returned to the starting point.", new Vector2(0f, -300f), new Vector2(580, 34), 20);
            var button = Block(rect, "Close Results", new Vector2(0f, -365f), new Vector2(250, 52), new Color(.12f, .52f, .56f));
            button.gameObject.AddComponent<Button>().onClick.AddListener(Hide);
            Label(button, "CLOSE", Vector2.zero, new Vector2(240, 48), 23, FontStyles.Bold);
            button.gameObject.AddComponent<BoxCollider>().size = new Vector3(250, 52, 15);
            button.gameObject.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => Hide());
            if (!FindObjectOfType<EventSystem>())
            {
                var events = new GameObject("Malay Results UI Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            panel.SetActive(false);
        }

        public bool IsVisible => panel && panel.activeSelf;
        public void Show(MalayScoreSnapshot score, MalayPrayerProgress prayers, bool exitedEarly = false, float elapsed = 480f)
        {
            scoreText.text = "SCORE  " + score.Total.ToString("0.#") + "/100";
            titleText.text = exitedEarly ? "MALAY TRACK · EXITED EARLY" : "MALAY TRACK · TIME LIMIT REACHED";
            titleText.enableAutoSizing = true; titleText.fontSizeMin = 25; titleText.fontSizeMax = 35;
            int seconds = Mathf.FloorToInt(Mathf.Clamp(elapsed, 0, CulturalRoamingModule.MalayRoundSeconds));
            sessionText.text = $"TIME PLAYED  {seconds / 60:00}:{seconds % 60:00} / 08:00";
            detailsText.text = $"CLEANUP  {Progress(score.cans, 15)} · {score.cans}/15 cans · {score.cleanup:0.#}/30 pts\n" +
                $"KAPAK  {Progress(score.throws, 5)} · {score.throws}/5 throws · {score.hits}/5 hits · {score.kapak:0.#}/25 pts\n" +
                $"Flying targets {score.flyingHits} · Pop-up targets {score.popUpHits}\n" +
                $"PRAYER  {Progress(score.prayers, 5)} · {score.prayers}/5 · {score.prayer:0.#}/26 pts\n" +
                $"QURAN  {Progress(score.pages, score.availableTurns)} · {score.pages}/{score.availableTurns} turns · {score.quran:0.#}/{QuranReadingProgress.MaximumBonus:0.#} pts\n" +
                $"STARTING POINTS  +10  |  INACTIVITY  -{score.inactivity:0.#} pts";
            detailsText.enableAutoSizing = true; detailsText.fontSizeMin = 16; detailsText.fontSizeMax = 20;
            var rows = new System.Text.StringBuilder();
            for (int i = 0; i < 5; i++)
            {
                var prayer = (MalayPrayerProgress.Prayer)i;
                var result = score.prayerResults != null && score.prayerResults.Length > i
                    ? score.prayerResults[i] : prayers ? prayers.GetResult(prayer) : MalayPrayerProgress.Result.Upcoming;
                bool done = result == MalayPrayerProgress.Result.Completed;
                rows.Append(MalayPrayerProgress.Name(prayer).ToUpperInvariant());
                rows.Append("  ");
                rows.Append(FormatPrayerHour(MalayPrayerProgress.StartHour(prayer)));
                rows.Append('-');
                rows.Append(FormatPrayerHour(MalayPrayerProgress.EndHour(prayer)));
                if (prayer == MalayPrayerProgress.Prayer.Subuh) rows.Append(" (next day)");
                else if (prayer == MalayPrayerProgress.Prayer.Isyak) rows.Append(" (+1 day)");
                rows.Append(done ? "  |  Completed: +5" : !exitedEarly || result == MalayPrayerProgress.Result.Missed
                    ? "  |  Not completed (window missed)" : result == MalayPrayerProgress.Result.Upcoming
                    ? "  |  Not started (upcoming)" : "  |  Not completed (exited early)");
                if (i < 4) rows.AppendLine();
            }
            prayerHeading.text = "PRAYERS COMPLETED  " + score.prayers + "/5";
            prayerText.text = rows.ToString();
            panel.SetActive(true);
        }
        static string Progress(int count, int target) => count >= target ? "COMPLETED" : count > 0 ? "PARTIAL" : "NOT STARTED";
        public void Hide() { if (panel) panel.SetActive(false); }
        void Update()
        {
            if (IsVisible && Keyboard.current != null &&
                (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) Hide();
        }
        void OnDestroy() { if (panel) Destroy(panel); }

        static string FormatPrayerHour(float hour)
        {
            int minutes = Mathf.RoundToInt(hour * 60f);
            return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
        }

        static RectTransform Block(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rect;
        }
        static TMP_Text Label(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
