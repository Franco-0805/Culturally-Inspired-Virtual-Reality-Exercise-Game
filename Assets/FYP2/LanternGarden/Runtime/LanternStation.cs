using FYP2.Shared;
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
        public Button[] AnswerButtons { get; private set; }
        public Button ContinueButton { get; private set; }
        public TMP_Text QuestionText { get; private set; }
        TMP_Text eyebrow, hint;
        bool incorrect;
        MaterialPropertyBlock properties;
        GameObject numberLabel;

        void Start()
        {
            numberLabel = transform.Find("Lantern number")?.gameObject;
            BuildPanel(); SessionLanguage.Changed += Refresh;
            ResetStation(); Panel.gameObject.SetActive(false);
        }
        void OnDestroy() { SessionLanguage.Changed -= Refresh; }
        void BuildPanel()
        {
            Panel = GardenUI.Canvas("Riddle panel", panelAnchor, new Vector2(880, 670), .00155f, game.head.GetComponent<Camera>(), game.font);
            GardenUI.Box("Background", Panel.transform, Vector2.zero, new Vector2(880, 670), GardenUI.Ink, true);
            GardenUI.Box("Top rule", Panel.transform, new Vector2(0, 333), new Vector2(880, 3), GardenUI.Gold);
            eyebrow = GardenUI.Text("Eyebrow", Panel.transform, "", new Vector2(-80, 285), new Vector2(660, 42), 28, game.font, GardenUI.Gold);
            var language = GardenUI.Button("Language", Panel.transform, "EN / 中文", new Vector2(316, 285), new Vector2(180, 48), game.font);
            language.onClick.AddListener(SessionLanguage.Toggle);
            QuestionText = GardenUI.Text("Question", Panel.transform, "", new Vector2(0, 143), new Vector2(775, 210), 38, game.font, GardenUI.Paper);
            AnswerButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var button = GardenUI.Button("Answer " + (i + 1), Panel.transform, "", new Vector2(0, -3 - i * 82), new Vector2(770, 66), game.font);
                button.onClick.AddListener(() => TryAnswer(index)); AnswerButtons[i] = button;
            }
            ContinueButton = GardenUI.Button("Continue", Panel.transform, "", new Vector2(0, -181), new Vector2(770, 68), game.font, true);
            ContinueButton.onClick.AddListener(Continue);
            hint = GardenUI.Text("Feedback", Panel.transform, "", new Vector2(0, -278), new Vector2(775, 70), 28, game.font, GardenUI.Muted);
        }
        public bool TryAnswer(int index)
        {
            if (!game || !game.CanAnswer(this) || Solved || !riddle || index < 0 || index >= riddle.answers.Length) return false;
            bool correct = index == riddle.correctAnswer;
            game.RecordAttempt(correct);
            incorrect = !correct;
            if (correct)
            {
                Solved = true;
                ApplyLight();
                game.StationSolved(this);
            }
            Refresh(); return correct;
        }
        public void Continue()
        {
            if (!Solved || !game || !game.CanAnswer(this)) return;
            Dismissed = true; SetFocused(false); game.ContinueFrom(this);
        }
        public void ResetStation()
        {
            Solved = false; Dismissed = false; incorrect = false;
            ApplyLight(); Refresh();
        }
        public void LeaveRange() { Dismissed = false; }
        public void SetFocused(bool focused)
        {
            if (numberLabel) numberLabel.SetActive(!focused);
            if (!Panel) return;
            Panel.gameObject.SetActive(focused);
            if (!focused || !game.head) return;
            Vector3 towardPlayer = game.head.position - transform.position;
            towardPlayer.y = 0;
            float distance = towardPlayer.magnitude;
            towardPlayer = distance > .01f ? towardPlayer / distance : -game.head.forward;
            towardPlayer.y = 0; towardPlayer.Normalize();
            float readingDistance = Mathf.Min(Mathf.Clamp(distance - 1.1f, .65f, 1.7f), Mathf.Max(.4f, distance - .4f));
            // Keep the question facing the approaching player, including seated
            // players and people walking around the sides of a lantern.
            panelAnchor.SetPositionAndRotation(game.head.position - towardPlayer * readingDistance,
                Quaternion.LookRotation(-towardPlayer, Vector3.up));
            Panel.transform.localScale = Vector3.one * (.00155f * readingDistance / 1.4f);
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
                GardenUI.Label(AnswerButtons[i], ((char)('A' + i)) + "   " + riddle.answers[i].Value);
            }
            ContinueButton.gameObject.SetActive(Solved);
            GardenUI.Label(ContinueButton, game.SolvedCount == game.stations.Length ?
                SessionLanguage.Text("SEE YOUR RESULTS", "查看本局结果") : SessionLanguage.Text("KEEP EXPLORING", "继续探索"));
            hint.color = incorrect ? new Color(1f, .68f, .45f) : GardenUI.Muted;
            hint.text = Solved ? SessionLanguage.Text("A little discovery, a little more light.", "多一点发现，多一盏灯火。") :
                incorrect ? SessionLanguage.Text("Not quite. Try another answer.", "还差一点，试试另一个答案。") :
                SessionLanguage.Text("Point and press the trigger to choose.", "指向答案，按下扳机选择。");
        }
    }
}
