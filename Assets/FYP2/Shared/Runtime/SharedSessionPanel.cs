using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace FYP2.Shared
{
    public sealed class SessionSummaryView
    {
        public string title, body, primaryLabel, footer;
        public int reviewPages = 1;
        public bool primaryInteractable = true;
    }
    public sealed class SharedSessionPanel : MonoBehaviour
    {
        public SessionFlow flow;
        public SessionResultStore resultStore;
        public TMP_FontAsset font;
        public Transform head;
        public LocalizedText title, briefing, tutorial;
        public bool showCompactStatus = true;
        public Canvas FullPanel { get; private set; }
        public Button PrimaryButton { get; private set; }
        public Button SecondaryButton { get; private set; }
        public Button ReturnButton { get; private set; }
        public Button LanguageButton { get; private set; }
        public Button PauseButton { get; private set; }
        public TMP_Text BodyText { get; private set; }
        TMP_Text heading, eyebrow, footer, progress;
        Canvas compact;
        Button compactLanguage;
        string progressEn = "0 / 3 LANTERNS LIT", progressZh = "已点亮 0 / 3 盏灯";
        LocalizedText tutorialEntryLabel;
        bool fitIntroText;
        bool menuHeld;
        bool reviewing;
        public int ReviewPage { get; private set; }
        int reviewPages = 1;
        public System.Func<SessionSummaryView> SummaryProvider;
        public event System.Action NextRoundRequested;
        public void ConfigureIntro(LocalizedText overview, LocalizedText instructions, LocalizedText enterLabel)
        {
            briefing = overview;
            tutorial = instructions;
            tutorialEntryLabel = enterLabel;
            fitIntroText = true;
        }
        void Start()
        {
            Build(); flow.Changed += OnPhase; SessionLanguage.Changed += Refresh;
            if (resultStore) resultStore.Changed += Refresh;
            OnPhase(flow.Phase);
        }
        void OnDestroy()
        {
            if (flow) flow.Changed -= OnPhase; SessionLanguage.Changed -= Refresh;
            if (resultStore) resultStore.Changed -= Refresh;
        }
        void Update()
        {
            bool menu = false;
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool value;
            if (left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out value)) menu |= value;
            if (right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out value)) menu |= value;
            if ((menu && !menuHeld) || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            { if (flow.Phase == SessionPhase.Paused) flow.Resume(); else flow.Pause(); }
            menuHeld = menu;
            if (compact && compact.gameObject.activeSelf && head)
            {
                Quaternion yaw = Quaternion.Euler(0, head.eulerAngles.y, 0);
                compact.transform.SetPositionAndRotation(head.position + yaw * new Vector3(0, -.35f, .6f), yaw);
            }
        }
        void Build()
        {
            var camera = head.GetComponent<Camera>();
            FullPanel = GardenUI.Canvas("Shared session panel", transform, new Vector2(980, 820), .00135f, camera, font);
            GardenUI.Box("Background", FullPanel.transform, Vector2.zero, new Vector2(980, 820), GardenUI.Ink, true);
            GardenUI.Box("Top rule", FullPanel.transform, new Vector2(0, 408), new Vector2(980, 3), GardenUI.Gold);
            eyebrow = GardenUI.Text("Eyebrow", FullPanel.transform, "LANTERN GARDEN", new Vector2(-100, 355), new Vector2(680, 40), 24, font, GardenUI.Gold, TextAlignmentOptions.Left);
            LanguageButton = GardenUI.Button("Language", FullPanel.transform, "中文", new Vector2(364, 354), new Vector2(174, 60), font);
            LanguageButton.onClick.AddListener(SessionLanguage.Toggle);
            heading = GardenUI.Text("Title", FullPanel.transform, "", new Vector2(0, 262), new Vector2(890, 100), 62, font, GardenUI.Paper);
            BodyText = GardenUI.Text("Body", FullPanel.transform, "", new Vector2(0, 52), new Vector2(860, 300), 34, font, GardenUI.Paper);
            PrimaryButton = GardenUI.Button("Primary", FullPanel.transform, "", new Vector2(-220, -198), new Vector2(405, 76), font, true);
            SecondaryButton = GardenUI.Button("Secondary", FullPanel.transform, "", new Vector2(220, -198), new Vector2(405, 76), font);
            ReturnButton = GardenUI.Button("Return", FullPanel.transform, "", new Vector2(0, -290), new Vector2(845, 64), font);
            footer = GardenUI.Text("Footer", FullPanel.transform, "", new Vector2(0, -366), new Vector2(860, 42), 24, font, GardenUI.Muted);
            PrimaryButton.onClick.AddListener(Primary); SecondaryButton.onClick.AddListener(Secondary); ReturnButton.onClick.AddListener(flow.ReturnToMenu);
            compact = GardenUI.Canvas("Session status", transform, new Vector2(920, 80), .0005f, camera, font);
            GardenUI.Box("Background", compact.transform, Vector2.zero, new Vector2(920, 80), GardenUI.Ink);
            progress = GardenUI.Text("Progress", compact.transform, "", new Vector2(-130, 0), new Vector2(590, 55), 32, font, GardenUI.Paper);
            compactLanguage = GardenUI.Button("Language", compact.transform, "中文", new Vector2(225, 0), new Vector2(145, 57), font);
            compactLanguage.onClick.AddListener(SessionLanguage.Toggle);
            PauseButton = GardenUI.Button("Pause", compact.transform, "", new Vector2(376, 0), new Vector2(137, 57), font);
            PauseButton.onClick.AddListener(flow.Pause);
        }
        void OnPhase(SessionPhase phase)
        {
            reviewing = false; ReviewPage = 0;
            if (!FullPanel) return;
            bool full = phase != SessionPhase.Playing && phase != SessionPhase.Preparing && phase != SessionPhase.Exited;
            FullPanel.gameObject.SetActive(full); compact.gameObject.SetActive(phase == SessionPhase.Playing && showCompactStatus);
            if (full && head)
            {
                Quaternion yaw = Quaternion.Euler(0, head.eulerAngles.y, 0);
                float distance = 1.25f;
                foreach (var hit in Physics.RaycastAll(head.position, yaw * Vector3.forward, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(head.root)) distance = Mathf.Min(distance, Mathf.Max(.35f, hit.distance - .12f));
                FullPanel.transform.localScale = Vector3.one * (.00135f * distance / 1.25f);
                FullPanel.transform.SetPositionAndRotation(head.position + yaw * new Vector3(0, .12f * distance, distance), yaw);
            }
            Refresh();
        }
        public void RecenterVisiblePanel() { if (FullPanel && FullPanel.gameObject.activeSelf) OnPhase(flow.Phase); }
        public void SetProgress(int solved, int total)
        {
            SetProgressText(solved + " / " + total + " LANTERNS LIT", "已点亮 " + solved + " / " + total + " 盏灯");
        }
        public void SetProgressText(string english, string chinese)
        {
            progressEn = english; progressZh = chinese;
            if (progress) progress.text = SessionLanguage.Text(progressEn, progressZh);
        }
        void Refresh()
        {
            if (!FullPanel) return;
            BodyText.fontSize = 34;
            BodyText.lineSpacing = 0;
            if (fitIntroText)
            {
                bool isIntro = flow.Phase == SessionPhase.Briefing || flow.Phase == SessionPhase.Tutorial;
                BodyText.enableAutoSizing = isIntro;
                BodyText.fontSizeMin = 26;
                BodyText.fontSizeMax = 34;
                BodyText.overflowMode = isIntro ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            }
            PrimaryButton.interactable = true;
            GardenUI.Label(LanguageButton, SessionLanguage.Text("中文", "ENGLISH"));
            GardenUI.Label(compactLanguage, SessionLanguage.Text("中文", "EN"));
            GardenUI.Label(PauseButton, SessionLanguage.Text("MENU", "菜单"));
            progress.text = SessionLanguage.Text(progressEn, progressZh);
            GardenUI.Label(ReturnButton, SessionLanguage.Text("RETURN TO MAIN MENU", "返回主菜单"));
            eyebrow.text = SessionLanguage.Text("CULTURAL EXPERIENCES", "文化体验");
            footer.text = SessionLanguage.Text("Take your time. There is no time limit.", "慢慢探索，本局没有时间限制。");
            switch (flow.Phase)
            {
                case SessionPhase.Briefing:
                    heading.text = title.Value; BodyText.text = briefing.Value;
                    GardenUI.Label(PrimaryButton, SessionLanguage.Text("HOW TO PLAY", "查看玩法"));
                    GardenUI.Label(SecondaryButton, SessionLanguage.Text("SKIP & ENTER", "跳过教学并开始")); break;
                case SessionPhase.Tutorial:
                    heading.text = SessionLanguage.Text("How to Play", "游戏玩法"); BodyText.text = tutorial.Value;
                    GardenUI.Label(PrimaryButton, fitIntroText ? tutorialEntryLabel.Value : SessionLanguage.Text("ENTER THE GARDEN", "进入庭院"));
                    GardenUI.Label(SecondaryButton, SessionLanguage.Text("BACK", "返回介绍")); break;
                case SessionPhase.Paused:
                    heading.text = SessionLanguage.Text("Take a moment", "休息片刻");
                    BodyText.text = SessionLanguage.Text("Your progress is kept while paused.\nResume when ready, or restart this experience from the beginning.", "暂停期间会保留进度。\n准备好后继续，也可以从头重新开始这次体验。");
                    GardenUI.Label(PrimaryButton, SessionLanguage.Text("RESUME", "继续游戏"));
                    GardenUI.Label(SecondaryButton, SessionLanguage.Text("RESTART", "重新开始")); break;
                case SessionPhase.Results:
                case SessionPhase.RoundResults:
                    heading.text = SessionLanguage.Text("A garden full of light", "满庭灯火");
                    var result = flow.Result;
                    if (result != null)
                    {
                        BodyText.text = SessionLanguage.Text("All three lanterns are lit.\n", "三盏灯笼全部点亮。\n") +
                            SessionLanguage.Text("Score: ", "得分：") + result.score + " / 100    " +
                            SessionLanguage.Text("Accuracy: ", "答题正确率：") + Mathf.RoundToInt(result.accuracyOrCompletion * 100) + "%\n" +
                            SessionLanguage.Text("Exploration time: ", "探索用时：") + TimeSpanText(result.durationSeconds) + "\n\n" +
                            (resultStore ? resultStore.StatusText : "");
                    }
                    GardenUI.Label(PrimaryButton, SessionLanguage.Text("PLAY AGAIN", "再玩一次"));
                    GardenUI.Label(SecondaryButton, reviewing ? SessionLanguage.Text("BACK TO RESULTS", "返回本局成绩") : SessionLanguage.Text("READ THE FACTS", "回顾文化小知识"));
                    footer.text = SessionLanguage.Text("Lanterns, riddles and a moment of discovery.", "灯火、谜语，还有发现答案的乐趣。"); break;
            }
            if (flow.Phase == SessionPhase.Results || flow.Phase == SessionPhase.RoundResults)
            {
                var summary = SummaryProvider?.Invoke();
                if (summary != null)
                {
                    heading.text = summary.title; BodyText.text = summary.body;
                    GardenUI.Label(PrimaryButton, summary.primaryLabel);
                    PrimaryButton.interactable = summary.primaryInteractable;
                    footer.text = summary.footer; reviewPages = Mathf.Max(1, summary.reviewPages);
                }
                GardenUI.Label(SecondaryButton, !reviewing ? SessionLanguage.Text("READ THE FACTS", "回顾文化知识") :
                    ReviewPage + 1 < reviewPages ? SessionLanguage.Text("NEXT FACTS", "下一页知识") : SessionLanguage.Text("BACK TO RESULTS", "返回成绩"));
                if (reviewing) ReviewRequested?.Invoke();
            }
        }
        public event System.Action ReviewRequested;
        void Primary()
        {
            if (flow.Phase == SessionPhase.Briefing) flow.ShowTutorial();
            else if (flow.Phase == SessionPhase.Tutorial) flow.BeginPlaying();
            else if (flow.Phase == SessionPhase.Paused) flow.Resume();
            else if (flow.Phase == SessionPhase.Results) flow.Restart();
            else if (flow.Phase == SessionPhase.RoundResults) NextRoundRequested?.Invoke();
        }
        void Secondary()
        {
            if (flow.Phase == SessionPhase.Briefing) flow.BeginPlaying();
            else if (flow.Phase == SessionPhase.Tutorial || flow.Phase == SessionPhase.Paused) flow.Restart();
            else if (flow.Phase == SessionPhase.Results || flow.Phase == SessionPhase.RoundResults)
            {
                if (!reviewing) { reviewing = true; ReviewPage = 0; }
                else if (ReviewPage + 1 < reviewPages) ReviewPage++;
                else { reviewing = false; ReviewPage = 0; }
                Refresh();
            }
        }
        public void ShowReview(string text) { if (flow.Phase == SessionPhase.Results || flow.Phase == SessionPhase.RoundResults) { BodyText.fontSize = SessionLanguage.IsChinese ? 29 : 26; BodyText.lineSpacing = -5; BodyText.text = text; } }
        public static string TimeSpanText(float seconds) { int total = Mathf.FloorToInt(seconds); return (total / 60).ToString("00") + ":" + (total % 60).ToString("00"); }
    }
}
