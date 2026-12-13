using FYP2.AI;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Lantern
{
    public sealed class LanternStation : MonoBehaviour
    {
        public LanternGardenGame game;
        public LanternRiddle riddle;
        public int stationNumber = 1;
        public Transform panelAnchor;
        public Renderer[] lanternSurfaces;
        public Light glow;
        public float unlitLightIntensity = .35f, litLightIntensity = 2.5f;
        public float unlitLightRange = 2.3f, litLightRange = 5;
        public Color unlitTint = new Color(.38f, .075f, .04f), litTint = new Color(1f, .43f, .14f);
        public Color unlitEmission = new Color(.16f, .025f, .008f), litEmission = new Color(2.2f, .61f, .12f);
        public bool Solved { get; private set; }
        public bool Dismissed { get; private set; }
        public Canvas Panel { get; private set; }
        public bool PaperReady => paperInput && paperInput.interactable;
        public Vector3 WickPosition => transform.TransformPoint(new Vector3(0, 1.22f, -.68f));
        public const float WickContactRadius = .14f;
        const float WickReleaseRadius = .22f;
        const float PaperRevealDuration = .45f;
        public float ContactRadius => WickContactRadius;
        public bool ContactArmed { get; private set; }
        public Button[] AnswerButtons { get; private set; }
        public Button ContinueButton { get; private set; }
        public Button HintButton { get; private set; }
        public TMP_Text QuestionText { get; private set; }
        public RiddleBankEntry BankEntry { get; set; }
        public int HintsUsed { get; private set; }
        public bool HadWrongAttempt { get; private set; }
        TMP_Text eyebrow, hint;
        Button closeButton;
        int eliminatedAnswer = -1;
        string activeHintEn = "", activeHintZh = "";
        CanvasGroup paperInput;
        GameObject wick;
        Vector3 paperEnd;
        Quaternion paperEndRotation;
        float paperElapsed, paperScale;
        static readonly Color Ink = new Color(.19f, .10f, .065f);
        static readonly Color Seal = new Color(.47f, .12f, .082f);
        static readonly Vector2 PaperSize = new Vector2(880, 670);
        bool incorrect;
        MaterialPropertyBlock properties;
        GameObject numberLabel;

        void Start()
        {
            numberLabel = transform.Find("Lantern number")?.gameObject;
            BuildWick(); BuildPanel(); SessionLanguage.Changed += Refresh;
            ResetStation(); Panel.gameObject.SetActive(false);
        }
        void OnDestroy() { SessionLanguage.Changed -= Refresh; }
        void BuildWick()
        {
            wick = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wick.name = "Torch contact wick";
            wick.transform.SetParent(transform, false);
            wick.transform.position = WickPosition;
            wick.transform.localScale = new Vector3(.15f, .21f, .14f);
            var shape = wick.GetComponent<Collider>();
            shape.enabled = false;
            if (Application.isPlaying) Destroy(shape);
            else DestroyImmediate(shape);
            var renderer = wick.GetComponent<Renderer>();
            renderer.sharedMaterial = game.WickMaterial(renderer.sharedMaterial);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wick.SetActive(false);
        }

        void BuildPanel()
        {
            Panel = GardenUI.Canvas("Riddle paper", panelAnchor, PaperSize, .00110f,
                game.head.GetComponent<Camera>(), game.font);
            paperInput = Panel.gameObject.AddComponent<CanvasGroup>();
            var paper = GardenUI.Box("Paper surface", Panel.transform, Vector2.zero, PaperSize, Color.white, true);
            paper.sprite = game.PaperSurface();
            GardenUI.Box("Upper paper edge", Panel.transform, new Vector2(0, 325), new Vector2(826, 5), Seal);
            GardenUI.Box("Lower paper edge", Panel.transform, new Vector2(0, -324), new Vector2(826, 4), Seal);
            eyebrow = GardenUI.Text("Eyebrow", Panel.transform, "", new Vector2(-206, 275), new Vector2(375, 42),
                27, game.font, Seal, TextAlignmentOptions.MidlineLeft);
            HintButton = GardenUI.Button("Ask hint", Panel.transform, "", new Vector2(68, 275),
                new Vector2(132, 48), game.font);
            HintButton.onClick.AddListener(RequestHint);
            StylePaperButton(HintButton, false);
            var language = GardenUI.Button("Language", Panel.transform, "EN / 中文", new Vector2(214, 275),
                new Vector2(142, 48), game.font);
            language.onClick.AddListener(SessionLanguage.Toggle);
            StylePaperButton(language, false);
            closeButton = GardenUI.Button("Close", Panel.transform, "", new Vector2(352, 275), new Vector2(116, 48), game.font);
            closeButton.onClick.AddListener(() => game.DismissPaper(this));
            StylePaperButton(closeButton, false);
            foreach (var control in new[] { HintButton, language, closeButton })
            {
                var caption = control.GetComponentInChildren<TMP_Text>();
                caption.fontSize = 23;
                caption.enableWordWrapping = false;
            }
            QuestionText = GardenUI.Text("Question", Panel.transform, "", new Vector2(0, 143), new Vector2(775, 210),
                38, game.font, Ink);
            AnswerButtons = new Button[3];
            for (int i = 0; i < AnswerButtons.Length; i++)
            {
                int index = i;
                var button = GardenUI.Button("Answer " + (i + 1), Panel.transform, "", new Vector2(0, -3 - i * 82),
                    new Vector2(770, 66), game.font);
                StylePaperButton(button, false);
                button.onClick.AddListener(() => TryAnswer(index));
                AnswerButtons[i] = button;
            }
            ContinueButton = GardenUI.Button("Continue", Panel.transform, "", new Vector2(0, -181), new Vector2(770, 68),
                game.font, true);
            ContinueButton.onClick.AddListener(Continue);
            StylePaperButton(ContinueButton, true);
            hint = GardenUI.Text("Feedback", Panel.transform, "", new Vector2(0, -278), new Vector2(775, 70),
                28, game.font, Ink);
        }

        static void StylePaperButton(Button button, bool primary)
        {
            button.image.color = primary ? Seal : new Color(.91f, .76f, .54f);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = colors.selectedColor = new Color(1f, .87f, .68f);
            colors.pressedColor = new Color(.91f, .76f, .62f);
            colors.disabledColor = new Color(.88f, .88f, .88f);
            button.colors = colors;
            button.GetComponentInChildren<TMP_Text>().color = primary ? GardenUI.Paper : Ink;
        }

        public bool TryAnswer(int index)
        {
            if (!game || !game.CanAnswer(this) || Solved || !riddle || index < 0 || index >= riddle.answers.Length) return false;
            bool correct = index == riddle.correctAnswer;
            game.RecordAttempt(correct);
            incorrect = !correct;
            if (!correct) HadWrongAttempt = true;
            if (correct)
            {
                Solved = true;
                ApplyLight();
                game.StationSolved(this);
            }
            Refresh(); return correct;
        }
        public void RequestHint()
        {
            if (!game || !game.CanAnswer(this) || Solved || !riddle || HintsUsed >= 3) return;
            HintsUsed++;
            int tier = HintsUsed;
            string rawEn, rawZh;
            if (BankEntry != null && BankEntry.hintsEn != null && tier - 1 < BankEntry.hintsEn.Length)
            {
                rawEn = BankEntry.hintsEn[tier - 1];
                rawZh = BankEntry.hintsZh != null && tier - 1 < BankEntry.hintsZh.Length ? BankEntry.hintsZh[tier - 1] : rawEn;
            }
            else
            {
                rawEn = tier == 1 ? "Focus on the core object or seasonal imagery described in the riddle."
                    : tier == 2 ? "Think about which Malaysian Chinese festival custom matches this clue."
                    : "One misleading option has been crossed out for you!";
                rawZh = tier == 1 ? "细看谜面描绘的形状、动作或季节意象。"
                    : tier == 2 ? "联想马来西亚华人传统节庆与民俗中的常见事物。"
                    : "已为你排除一个干扰项，再仔细比对剩下的选项！";
            }
            if (tier == 3 && eliminatedAnswer < 0)
            {
                eliminatedAnswer = (riddle.correctAnswer + 1) % riddle.answers.Length;
            }
            var resp = CulturalCoachAgent.Shared.AskSync(AgentIntent.SocraticHint, null,
                new JObject { ["tier"] = tier, ["hintEn"] = rawEn, ["hintZh"] = rawZh }, scene: "lantern_riddle");
            activeHintEn = resp.textEn;
            activeHintZh = resp.textZh;
            Refresh();
        }
        public void Continue()
        {
            if (!Solved || !game || !game.CanAnswer(this)) return;
            Dismissed = true; game.DismissPaper(this); game.ContinueFrom(this);
        }
        public void ResetStation()
        {
            Solved = false; Dismissed = false; incorrect = false; ContactArmed = false;
            HintsUsed = 0; HadWrongAttempt = false; eliminatedAnswer = -1;
            activeHintEn = activeHintZh = "";
            ClosePaper();
            ApplyLight(); Refresh();
        }
        public void LeaveRange() { Dismissed = false; }
        public void SetWickVisible(bool visible)
        {
            if (wick && wick.activeSelf != visible) wick.SetActive(visible);
        }

        public void ResetContact(Vector3 tip)
        {
            ContactArmed = (tip - WickPosition).sqrMagnitude >= WickReleaseRadius * WickReleaseRadius;
        }

        public void RearmContact(Vector3 tip)
        {
            if (!ContactArmed) ResetContact(tip);
        }

        public void OpenPaper(Vector3 torchGrip)
        {
            if (!Panel || !game.head) return;
            if (numberLabel) numberLabel.SetActive(false);
            SetWickVisible(false);

            Vector3 towardWick = Vector3.ProjectOnPlane(WickPosition - game.head.position, Vector3.up);
            float distance = towardWick.magnitude;
            Vector3 toward = distance > .01f ? towardWick / distance : Vector3.ProjectOnPlane(game.head.forward, Vector3.up);
            float readingDistance = Mathf.Clamp(distance - .18f, .50f, .95f);
            paperEnd = game.head.position + toward.normalized * readingDistance - Vector3.up * .10f;
            Vector3 across = Vector3.Cross(Vector3.up, toward).normalized;
            float torchSide = Vector3.Dot(torchGrip - game.head.position, across);
            if (Mathf.Abs(torchSide) > .035f)
                paperEnd -= across * Mathf.Sign(torchSide) * Mathf.Min(.18f, readingDistance * .23f);
            paperEndRotation = Quaternion.LookRotation(paperEnd - game.head.position, Vector3.up);
            paperScale = .00110f * Mathf.Clamp(readingDistance / .92f, .65f, 1f);

            paperElapsed = 0f;
            SetPaperInput(false);
            Panel.gameObject.SetActive(true);
            AdvancePaper(0f);
        }

        public void ClosePaper()
        {
            if (numberLabel) numberLabel.SetActive(true);
            if (!Panel) return;
            Panel.gameObject.SetActive(false);
            SetPaperInput(false);
        }

        void Update()
        {
            if (Panel && Panel.gameObject.activeSelf && !PaperReady)
                AdvancePaper(Time.unscaledDeltaTime);
        }

        void AdvancePaper(float seconds)
        {
            paperElapsed += seconds;
            float progress = Mathf.Clamp01(paperElapsed / PaperRevealDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 position = Vector3.Lerp(WickPosition, paperEnd, eased);
            position += Vector3.up * (.13f * Mathf.Sin(progress * Mathf.PI));
            Quaternion rotation = paperEndRotation * Quaternion.Euler(0f, 45f * (1f - eased), -20f * (1f - eased));
            panelAnchor.SetPositionAndRotation(position, rotation);
            Panel.transform.localScale = Vector3.one * (paperScale * Mathf.Lerp(.28f, 1f, eased));
            paperInput.alpha = Mathf.Lerp(.2f, 1f, eased);
            if (progress >= 1f) SetPaperInput(true);
        }

        void SetPaperInput(bool enabled)
        {
            paperInput.interactable = enabled;
            paperInput.blocksRaycasts = enabled;
        }

        void ApplyLight()
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", Solved ? litTint : unlitTint);
            properties.SetColor("_EmissionColor", Solved ? litEmission : unlitEmission);
            foreach (var surface in lanternSurfaces) if (surface) surface.SetPropertyBlock(properties);
            if (glow) { glow.intensity = Solved ? litLightIntensity : unlitLightIntensity; glow.range = Solved ? litLightRange : unlitLightRange; }
        }
        public void Refresh()
        {
            if (!Panel || !riddle) return;
            eyebrow.text = SessionLanguage.Text("LANTERN ", "灯笼 ") + stationNumber.ToString("00") + "  /  " +
                SessionLanguage.Text(Solved ? "LIT" : "A RIDDLE AWAITS", Solved ? "已点亮" : "猜一猜");
            QuestionText.text = Solved ? riddle.fact.Value : riddle.question.Value;
            QuestionText.rectTransform.anchoredPosition = new Vector2(0, Solved ? 80 : 143);
            QuestionText.rectTransform.sizeDelta = new Vector2(775, Solved ? 300 : 210);
            QuestionText.fontSize = Solved ? 34 : 38;
            for (int i = 0; i < AnswerButtons.Length; i++)
            {
                AnswerButtons[i].gameObject.SetActive(!Solved);
                bool eliminated = !Solved && i == eliminatedAnswer;
                AnswerButtons[i].interactable = !eliminated;
                string prefix = eliminated ? "×   " : ((char)('A' + i)) + "   ";
                GardenUI.Label(AnswerButtons[i], prefix + riddle.answers[i].Value);
            }
            if (HintButton)
            {
                HintButton.gameObject.SetActive(!Solved);
                HintButton.interactable = !Solved && HintsUsed < 3;
                GardenUI.Label(HintButton, SessionLanguage.Text($"HINT {HintsUsed}/3", $"提示 {HintsUsed}/3"));
            }
            ContinueButton.gameObject.SetActive(Solved);
            closeButton.gameObject.SetActive(!Solved);
            GardenUI.Label(closeButton, SessionLanguage.Text("CLOSE", "关闭"));
            GardenUI.Label(ContinueButton, game.SolvedCount == game.stations.Length ?
                SessionLanguage.Text("SEE YOUR RESULTS", "查看本局结果") : SessionLanguage.Text("KEEP EXPLORING", "继续探索"));
            hint.color = incorrect ? Seal : Ink;
            hint.text = Solved ? SessionLanguage.Text("Lantern lit! A Kongming sky lantern rises into the night.", "灯笼点亮！一盏祈福孔明灯正载梦升空。") :
                !string.IsNullOrEmpty(activeHintEn) ? SessionLanguage.Text(activeHintEn, activeHintZh) :
                incorrect ? SessionLanguage.Text("Not quite. Try another answer, or tap HINT for Master Lin.", "还差一点，可再试一次或点「提示」请教林师傅。") :
                SessionLanguage.Text("Lower the torch. Use your free hand to answer.", "放低火把，用空闲手柄答题。");
        }
    }
}
