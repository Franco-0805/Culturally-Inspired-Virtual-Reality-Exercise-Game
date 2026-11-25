using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

namespace FYP2.Lantern
{
    [DefaultExecutionOrder(-40)]
    public sealed class LanternGardenGame : MonoBehaviour
    {
        public SessionFlow flow;
        public SharedSessionPanel sessionPanel;
        public Transform head, playerRig;
        public TMP_FontAsset font;
        public LanternStation[] stations;
        public LanternRound[] rounds;
        [Min(1)] public float approachRadius = 2.8f;
        public Vector3 spawnPosition = new Vector3(0, .04f, -6.8f);
        public LanternStation FocusedStation { get; private set; }
        public int Attempts { get; private set; }
        public int TotalAttempts { get; private set; }
        public int RoundIndex { get; private set; }
        public int RoundCount => rounds != null && rounds.Length > 0 ? rounds.Length : 1;
        public int SolvedCount => stations.Count(s => s && s.Solved);
        public bool Transitioning { get; private set; }
        public IReadOnlyList<SessionRoundResult> CompletedRounds => completedRounds;
        readonly List<SessionRoundResult> completedRounds = new List<SessionRoundResult>();
        AudioSource audioSource;
        AudioClip correctTone, incorrectTone;
        SessionFade fade;
        float roundStartedAt;
        LanternFestivalGuide festivalGuide;

        void Start()
        {
            festivalGuide=GetComponent<LanternFestivalGuide>();
            flow.Changed += OnPhase; sessionPanel.ReviewRequested += Review;
            sessionPanel.NextRoundRequested += NextRound; sessionPanel.SummaryProvider = Summary;
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.spatialBlend = 0; audioSource.volume = .2f;
            correctTone = Tone("Lantern chime", 880, .6f); incorrectTone = Tone("Gentle retry", 330, .22f);
            fade = gameObject.AddComponent<SessionFade>(); fade.Initialize(head.GetComponent<Camera>());
            ResetExperience();
        }
        void OnDestroy()
        {
            if (flow) flow.Changed -= OnPhase;
            if (sessionPanel) { sessionPanel.ReviewRequested -= Review; sessionPanel.NextRoundRequested -= NextRound; sessionPanel.SummaryProvider = null; }
            if (correctTone) Destroy(correctTone); if (incorrectTone) Destroy(incorrectTone);
        }
        void Update()
        {
            if (!flow.AcceptsGameplay || Transitioning || (festivalGuide && !festivalGuide.CanUseTorch)) { HideStations(); return; }
            LanternStation next = null; float nearest = approachRadius;
            foreach (var station in stations)
            {
                float distance = DistanceTo(station);
                if (distance > approachRadius) station.LeaveRange();
                if (!station.Dismissed && distance <= nearest) { next = station; nearest = distance; }
            }
            FocusedStation = next;
            foreach (var station in stations) station.SetFocused(station == next);
        }
        public float DistanceTo(LanternStation station)
        {
            Vector3 delta = head.position - station.transform.position; delta.y = 0; return delta.magnitude;
        }
        public bool CanAnswer(LanternStation station) => (!festivalGuide || festivalGuide.CanUseTorch) && flow.AcceptsGameplay && !Transitioning && FocusedStation == station && DistanceTo(station) <= approachRadius;
        public void RecordAttempt(bool correct)
        {
            Attempts++; TotalAttempts++;
            if (audioSource) audioSource.PlayOneShot(correct ? correctTone : incorrectTone);
            if (correct) InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, .25f, .08f);
        }
        public void StationSolved(LanternStation station)
        {
            UpdateProgress(); foreach (var item in stations) item.Refresh();
        }
        public void ContinueFrom(LanternStation station)
        {
            if (!flow.AcceptsGameplay || SolvedCount != stations.Length || completedRounds.Count > RoundIndex) return;
            completedRounds.Add(new SessionRoundResult { round = RoundIndex + 1, correctAnswers = stations.Length,
                attempts = Attempts, score = Mathf.RoundToInt(stations.Length * 100f / Mathf.Max(stations.Length, Attempts)),
                durationSeconds = Mathf.Max(0, flow.DurationSeconds - roundStartedAt) });
            if (RoundIndex + 1 < RoundCount) flow.ShowRoundResults();
            else
            {
                float accuracy = stations.Length * RoundCount / (float)Mathf.Max(stations.Length * RoundCount, TotalAttempts);
                flow.Complete(Mathf.RoundToInt(accuracy * 100), accuracy, completedRounds.ToArray(), RoundCount, RoundCount);
            }
        }
        public void NextRound()
        {
            if (flow.Phase != SessionPhase.RoundResults || Transitioning || RoundIndex + 1 >= RoundCount) return;
            StartCoroutine(Advance());
        }
        IEnumerator Advance()
        {
            Transitioning = true; sessionPanel.PrimaryButton.interactable = false;
            yield return fade.To(1, .2f);
            RoundIndex++; PrepareRound();
            yield return fade.To(0, .2f);
            Transitioning = false; roundStartedAt = flow.DurationSeconds; flow.BeginNextRound();
        }
        void OnPhase(SessionPhase phase)
        {
            if (phase == SessionPhase.Briefing) ResetExperience();
            if (phase != SessionPhase.Playing) HideStations();
        }
        void ResetExperience()
        {
            StopAllCoroutines(); Transitioning = false;
            if (fade) StartCoroutine(fade.To(0, 0));
            RoundIndex = 0; TotalAttempts = 0; completedRounds.Clear(); roundStartedAt = 0;
            PrepareRound();
        }
        void PrepareRound()
        {
            Attempts = 0; FocusedStation = null;
            for (int i = 0; i < stations.Length; i++)
            {
                if (rounds != null && RoundIndex < rounds.Length && rounds[RoundIndex] && i < rounds[RoundIndex].riddles.Length)
                    stations[i].riddle = rounds[RoundIndex].riddles[i];
                stations[i].ResetStation(); stations[i].SetFocused(false);
            }
            SessionRig.Recenter(playerRig, head, spawnPosition);
            GetComponent<LanternDesktopPreview>()?.ResetView(); UpdateProgress();
        }
        void UpdateProgress()
        {
            sessionPanel.SetProgressText("ROUND " + (RoundIndex + 1) + "/" + RoundCount + "   " + SolvedCount + "/" + stations.Length + " LIT",
                "第 " + (RoundIndex + 1) + "/" + RoundCount + " 轮   已亮 " + SolvedCount + "/" + stations.Length);
        }
        void HideStations() { FocusedStation = null; foreach (var station in stations) if (station) station.SetFocused(false); }
        string RoundTitle(int index) => rounds != null && index < rounds.Length && rounds[index] ? rounds[index].title.Value : SessionLanguage.Text("Warm-up", "入门");
        SessionSummaryView Summary()
        {
            if (flow.Phase == SessionPhase.RoundResults)
            {
                var result = completedRounds.Last();
                return new SessionSummaryView {
                    title = SessionLanguage.Text("Round ", "第 ") + (RoundIndex + 1) + SessionLanguage.Text(" complete", " 轮完成"),
                    body = RoundTitle(RoundIndex) + "\n" + SessionLanguage.Text("Score: ", "本轮得分：") + result.score + " / 100\n" +
                        SessionLanguage.Text("Time: ", "本轮用时：") + SharedSessionPanel.TimeSpanText(result.durationSeconds) + "\n\n" +
                        SessionLanguage.Text("Next: ", "下一轮：") + RoundTitle(RoundIndex + 1),
                    primaryLabel = SessionLanguage.Text("NEXT ROUND", "进入下一轮"), primaryInteractable = !Transitioning,
                    footer = SessionLanguage.Text("Return to the gate for three new riddles.", "返回出生点，挑战三个新谜题。")
                };
            }
            var saved = flow.Result;
            string rows = string.Join("\n", completedRounds.Select(r => SessionLanguage.Text("Round ", "第 ") + r.round + SessionLanguage.Text(": ", " 轮：") + r.score + "/100"));
            return new SessionSummaryView {
                title = SessionLanguage.Text("All rounds complete", "三轮挑战完成"),
                body = rows + "\n" + SessionLanguage.Text("Overall: ", "总成绩：") + (saved == null ? 0 : saved.score) + "/100  " +
                    SessionLanguage.Text("Time: ", "用时：") + SharedSessionPanel.TimeSpanText(flow.DurationSeconds) + "\n" + GetComponent<SessionResultStore>().StatusText,
                primaryLabel = SessionLanguage.Text("PLAY ALL AGAIN", "重玩全部三轮"), reviewPages = RoundCount,
                footer = SessionLanguage.Text("Nine riddles, three steps of discovery.", "九道谜题，三轮发现。")
            };
        }
        void Review()
        {
            int page = flow.Phase == SessionPhase.RoundResults ? RoundIndex : sessionPanel.ReviewPage;
            var data = rounds != null && page < rounds.Length && rounds[page] ? rounds[page].riddles : stations.Select(s => s.riddle).ToArray();
            sessionPanel.ShowReview(string.Join("\n\n", data.Select((r, i) => (i + 1) + ". " + r.fact.Value)));
        }
        static AudioClip Tone(string name, float frequency, float seconds)
        {
            const int rate = 22050; var samples = new float[Mathf.CeilToInt(seconds * rate)];
            for (int i = 0; i < samples.Length; i++) { float time = i / (float)rate; samples[i] = (Mathf.Sin(2 * Mathf.PI * frequency * time) + .22f * Mathf.Sin(2 * Mathf.PI * frequency * 1.5f * time)) * Mathf.Min(1, time * 100) * Mathf.Exp(-time * 6) * .5f; }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); return clip;
        }
    }
}
