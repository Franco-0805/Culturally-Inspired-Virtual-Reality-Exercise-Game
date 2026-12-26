using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace CulturalRoaming
{
    // Session values live independently of the view so gameplay can award points/food.
    public class CulturalRoamingHud : MonoBehaviour
    {
        public float moveSpeed = 3f;
        public float gameMinutesPerSecond = 3f;
        public float chineseStartMinutes = ChineseTrackSchedule.StartMinute;
        public float chineseMinutesPerSecond = ChineseTrackSchedule.MinutesPerSecond;
        public float ChineseMinutes { get; private set; }
        public float ChineseQi { get; private set; } = 100f;
        public float ChineseKarma => module && module.ChineseScore ? module.ChineseScore.Karma : 10f;
        public float staminaDrainPerSecond = .05f;
        public float staminaDrainPerMetre = .15f;
        public float Score { get; private set; } = 10f;
        public int CollectedCans { get; private set; }
        public float Stamina { get; private set; } = 100f;
        public float GameMinutes { get; private set; } = 480f;
        public string ActionHint { get; set; }
        public float CurrentMoveSpeed
        {
            get
            {
                if (!module || !module.InMalay) return moveSpeed;
                if (Stamina <= 15f) return moveSpeed * .35f;
                return module.Rest && module.Rest.IsSleepy ? moveSpeed * .4f : moveSpeed;
            }
        }
        CulturalRoamingModule module;
        Camera view;
        RectTransform panel;
        TMP_Text heading, values, inactivityNotice;
        RectTransform fill;
        ContinuousMoveProviderBase[] movers;
        XRDeviceSimulator simulator;
        IslandDayNightCycle dayNight;
        Vector3 previousPosition;
        bool wasRunning, layoutInitialized, chineseLayout, timerOnly;
        int shownSeconds = -1;
        (bool chinese, int minute, int remaining, float points, int energy, int cans, string hint) lastDisplay;
        bool displayReady;
        XRBaseController leftController, rightController;
        readonly RoamingInactivity inactivity = new RoamingInactivity();
        float penaltyShownUntil, lastPenalty;

        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            view = owner.origin.Camera;
            movers = owner.origin.GetComponentsInChildren<ContinuousMoveProviderBase>(true);
            foreach (var controller in owner.origin.GetComponentsInChildren<XRBaseController>(true))
            {
                if (controller.name == "Left Controller") leftController = controller;
                if (controller.name == "Right Controller") rightController = controller;
            }
            simulator = FindObjectOfType<XRDeviceSimulator>();
            dayNight = FindObjectOfType<IslandDayNightCycle>();
            var root = new GameObject("Cultural Roaming HUD", typeof(RectTransform), typeof(Canvas));
            panel = root.GetComponent<RectTransform>();
            panel.SetParent(view.transform, false);
            panel.sizeDelta = new Vector2(270, 205);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            canvas.sortingOrder = 200;
            var background = root.AddComponent<Image>();
            background.color = new Color(.025f, .065f, .06f, .94f);
            background.raycastTarget = false;
            heading = Label("Track", new Vector2(16, -12), new Vector2(238, 22), 15);
            heading.color = new Color(.61f, .82f, .72f);
            values = Label("Values", new Vector2(16, -39), new Vector2(238, 175), 21);
            values.lineSpacing = 1;
            var bar = new GameObject("Stamina Bar", typeof(RectTransform), typeof(Image));
            fill = bar.GetComponent<RectTransform>();
            fill.SetParent(panel, false);
            fill.anchorMin = fill.anchorMax = new Vector2(0, 0);
            fill.pivot = Vector2.zero;
            fill.anchoredPosition = new Vector2(16, 10);
            fill.sizeDelta = new Vector2(238, 3);
            var image = bar.GetComponent<Image>();
            image.color = new Color(.38f, .76f, .59f);
            image.raycastTarget = false;
            inactivityNotice = Label("Inactivity Notice", Vector2.zero, new Vector2(238, 24), 15);
            inactivityNotice.color = new Color(1f, .83f, .50f);
            var noticeRect = inactivityNotice.rectTransform;
            noticeRect.anchorMin = noticeRect.anchorMax = Vector2.zero;
            noticeRect.pivot = Vector2.zero;
            noticeRect.anchoredPosition = new Vector2(16, 16);
            inactivityNotice.gameObject.SetActive(false);
        }

        TMP_Text Label(string name, Vector2 position, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = new Color(.95f, .94f, .86f);
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            return text;
        }

        public void AddScore(float amount) => Score = Mathf.Max(0f, Score + amount);
        public void SetScore(float score) => Score = Mathf.Clamp(score, 0f, 100f);
        public void SetCleanupCount(int collected) { CollectedCans = collected; }
        public void RestoreStamina(float amount) => Stamina = Mathf.Clamp(Stamina + amount, 0, 100);
        public void ResetChineseClock() { chineseStartMinutes=ChineseTrackSchedule.StartMinute; chineseMinutesPerSecond=ChineseTrackSchedule.MinutesPerSecond; ChineseMinutes = ChineseTrackSchedule.MinuteAt(0); ChineseQi = 100f; ResetInactivity(); }
        public void RestoreChineseQi(float amount) {if(module&&module.InChinese&&module.ChineseScore&&!module.ChineseScore.Running)return;ChineseQi = Mathf.Clamp(ChineseQi + amount, 0f, 100f); }
        public void AddChineseKarma(float amount,string reason="Karma adjustment") => module.ChineseScore.AdjustKarma(amount,reason);
        public void ResetSession()
        {
            Score = 10f;
            CollectedCans = 0;
            Stamina = 100f;
            GameMinutes = 480f;
            ResetInactivity();
        }

        void ResetInactivity()
        {
            inactivity.Reset();
            penaltyShownUntil = 0;
        }

        static Vector3? TrackedHand(XRBaseController controller) =>
            controller && controller.isActiveAndEnabled && controller.currentControllerState.isTracked
                ? controller.transform.position
                : (Vector3?)null;

        bool UpdateInactivity(bool chinese)
        {
            bool active = module.CountsInactivity && Time.deltaTime > 0;
            if (!active) ResetInactivity();
            if (inactivity.Tick(Time.deltaTime, active, view.transform.position,
                    TrackedHand(leftController), TrackedHand(rightController)))
            {
                lastPenalty = module.ApplyInactivityPenalty();
                if (lastPenalty > 0) penaltyShownUntil = Time.time + 4f;
            }

            bool penalized = active && Time.time < penaltyShownUntil;
            float remaining = RoamingInactivity.IntervalSeconds - inactivity.IdleSeconds;
            bool warning = active && remaining <= 5f && (chinese ? ChineseKarma : Score) > 0;
            inactivityNotice.gameObject.SetActive(penalized || warning);
            if (penalized) inactivityNotice.text = $"INACTIVITY  -{lastPenalty:0.#} {(chinese ? "KARMA" : "PTS")}";
            else if (warning) inactivityNotice.text = $"KEEP MOVING  {Mathf.CeilToInt(remaining)}s";
            return penalized || warning;
        }

        void LateUpdate()
        {
            if (!module || !view) return;
            panel.gameObject.SetActive(module.InChinese||module.InMalay);
            bool chinese = module.InChinese;
            bool praying = module.PrayerInProgress;
            if (!layoutInitialized || chinese != chineseLayout || timerOnly != praying)
            {
                layoutInitialized = true;
                chineseLayout = chinese;
                timerOnly = praying;
                shownSeconds = -1;
                heading.fontSize = timerOnly ? 21f : chinese ? 16f : 15f;
                heading.rectTransform.sizeDelta = timerOnly ? new Vector2(152, 30) : new Vector2(238, 22);
                heading.rectTransform.anchoredPosition = timerOnly ? new Vector2(14, -7) : new Vector2(16, -12);
                heading.alignment = timerOnly ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                values.gameObject.SetActive(!timerOnly);
                values.fontSize = chinese ? 23f : 21f;
            }
            bool showingInactivity = UpdateInactivity(chinese);
            panel.sizeDelta = timerOnly ? new Vector2(180, 44) :
                new Vector2(270, (chinese ? 170 : 220) + (showingInactivity ? 25 : 0));
            fill.gameObject.SetActive(!chinese && !timerOnly);
            if(chinese)ChineseMinutes=ChineseTrackSchedule.MinuteAt(module.ChineseScore.Elapsed);
            if (chinese && module.ChineseTasksActive && !(module.ChineseGuide && module.ChineseGuide.IntroOpen))
            {
                RestoreChineseQi(-Time.deltaTime * staminaDrainPerSecond);
            }
            bool running = module.InMalay && !module.IsTravelling && !module.IsResting;
            var position = view.transform.position;
            if (running)
            {
                GameMinutes = dayNight ? dayNight.CurrentHour * 60f :
                    Mathf.Repeat(GameMinutes + Time.deltaTime * gameMinutesPerSecond, 1440);
                float distance = wasRunning ? Vector3.ProjectOnPlane(position - previousPosition, Vector3.up).magnitude : 0;
                // Teleports must not count as physical exertion.
                if (distance > 2f) distance = 0;
                RestoreStamina(-Time.deltaTime * staminaDrainPerSecond - distance * staminaDrainPerMetre);
            }
            previousPosition = position;
            wasRunning = running;
            foreach (var mover in movers) if (mover) mover.moveSpeed = CurrentMoveSpeed;
            if (simulator) simulator.keyboardBodyTranslateMultiplier = CurrentMoveSpeed / Mathf.Max(.01f, simulator.keyboardZTranslateSpeed);
            // Avoid rebuilding and formatting identical TMP strings at headset refresh rate.
            int minute = Mathf.FloorToInt(chinese ? ChineseMinutes : GameMinutes);
            int remaining = Mathf.CeilToInt(Mathf.Max(0f, chinese ?
                ChineseTrackSchedule.RoundSeconds - module.ChineseScore.Elapsed :
                CulturalRoamingModule.MalayRoundSeconds - module.RoundElapsedSeconds));
            // Keep the clock visible without masking the left guide. Movement, score
            // and energy updates above continue even while the full readout is hidden.
            float depth = Mathf.Max(1.2f, view.nearClipPlane + .1f);
            if (timerOnly)
            {
                if (remaining != shownSeconds)
                {
                    shownSeconds = remaining;
                    heading.text = $"REMAIN  {remaining / 60:00}:{remaining % 60:00}";
                }
                panel.localScale = Vector3.one * (.00124f * depth);
                panel.localPosition = new Vector3(-.52f * depth, .2f * depth, depth);
                return;
            }
            heading.text = chinese ? "CHINESE TRACK" : module.InMalay ? "MALAY TRACK" : "CULTURAL ROAMING";
            int energy = Mathf.CeilToInt(chinese ? ChineseQi : Stamina);
            float points = chinese ? ChineseKarma : Score;
            var display = (chinese, minute, remaining, points, energy, CollectedCans, ActionHint);
            if (!displayReady || display != lastDisplay)
            {
                displayReady = true;
                lastDisplay = display;
                values.text = chinese
                    ? $"TIME          {minute / 60:00}:{minute % 60:00}\nREMAIN    {remaining / 60:00}:{remaining % 60:00}\nKARMA      {points:0.#}\nQI               {energy}%"
                    : $"TIME          {minute / 60:00}:{minute % 60:00}\nREMAIN    {remaining / 60:00}:{remaining % 60:00}\nSCORE       {points:0.#}\nSTAMINA   {energy}%\nCLEANED   {CollectedCans}\n{ActionHint}";
            }
            fill.sizeDelta = new Vector2(238 * Stamina / 100f, 3);
            // Use visual angles so stereo aspect ratios cannot push the panel offscreen.
            float unit = Mathf.Tan((chinese ? 10f : 8f) * Mathf.Deg2Rad) * depth / 135f;
            panel.localScale = Vector3.one * unit;
            panel.localRotation = Quaternion.identity;
            panel.localPosition = new Vector3(-depth * Mathf.Tan((chinese ? 13f : 16f) * Mathf.Deg2Rad),
                -depth * Mathf.Tan((chinese ? 11f : 14f) * Mathf.Deg2Rad), depth);
        }

        void OnDestroy() { if (panel) Destroy(panel.gameObject); }
    }
}
