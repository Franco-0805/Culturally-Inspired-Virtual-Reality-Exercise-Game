using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FYP2.AI;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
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
        public GameObject kongmingLanternPrefab;
        public Texture2D kongmingPaperTex;
        public Texture2D vfxRingTex, vfxStarTex, vfxMistTex, vfxHitTex, vfxTrailTex;
        [Min(1)] public float approachRadius = 2.8f;
        public Vector3 spawnPosition = new Vector3(0, .04f, -6.8f);
        public LanternStation FocusedStation { get; private set; }
        public LanternAdaptiveEngine AdaptiveEngine { get; } = new LanternAdaptiveEngine();
        public bool AdaptiveStreakMode { get; private set; }
        public int SkyLanternsReleased { get; private set; }
        public float EstimatedKcal => fitnessTracker != null ? fitnessTracker.TotalKcal : 0f;
        public int TorchContacts { get; private set; }
        public float LastContactDistance { get; private set; }
        public int Attempts { get; private set; }
        public int TotalAttempts { get; private set; }
        public int RoundIndex { get; private set; }
        public int RoundCount => AdaptiveStreakMode ? 3 : (rounds != null && rounds.Length > 0 ? rounds.Length : 1);
        public int SolvedCount => stations.Count(s => s && s.Solved);
        public bool Transitioning { get; private set; }
        public IReadOnlyList<SessionRoundResult> CompletedRounds => completedRounds;
        readonly List<SessionRoundResult> completedRounds = new List<SessionRoundResult>();
        readonly List<LanternRiddle> dynamicRiddles = new List<LanternRiddle>();
        List<RiddleBankEntry> riddleBank = new List<RiddleBankEntry>();
        KinematicFitnessTracker fitnessTracker;
        LanternMagicVfx magicVfx;
        string lastCoachNoteEn = "", lastCoachNoteZh = "";
        AudioSource audioSource;
        AudioClip correctTone, incorrectTone, contactTone;
        Sprite paperSprite;
        Texture2D paperTexture;
        Material wickMaterial;
        readonly RaycastHit[] sightHits = new RaycastHit[16];
        Vector3 previousTorchTip, previousHeadPosition;
        bool hasTorchSample;
        const float MaximumSweep = .9f;
        FestivalTorch Torch
        {
            get
            {
                if (!festivalGuide) festivalGuide = GetComponent<LanternFestivalGuide>();
                return festivalGuide ? festivalGuide.torch : null;
            }
        }
        SessionFade fade;
        float roundStartedAt;
        LanternFestivalGuide festivalGuide;

        void Start()
        {
            festivalGuide=GetComponent<LanternFestivalGuide>();
            sessionPanel.tutorial = new LocalizedText(
                "1. Take the torch from the guide or grab it from its stand.\n2. Touch the glowing wick below a numbered lantern with the flame.\n3. Use the free controller to answer on the paper. Correct answers light the lantern.",
                "1. 向引导员领取火把，或从支架拿取。\n2. 用火焰碰编号灯笼下方发光的灯芯。\n3. 用空闲手柄在纸上答题。答对后灯笼点亮。");
            flow.Changed += OnPhase; sessionPanel.ReviewRequested += Review;
            sessionPanel.NextRoundRequested += NextRound; sessionPanel.SummaryProvider = Summary;
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.spatialBlend = 0; audioSource.volume = .2f;
            correctTone = Tone("Lantern chime", 880, .6f); incorrectTone = Tone("Gentle retry", 330, .22f); contactTone = Tone("Wick catches", 660, .24f);
            fade = gameObject.AddComponent<SessionFade>(); fade.Initialize(head.GetComponent<Camera>());
            riddleBank = LanternRiddleBank.Load();
            magicVfx = LanternMagicVfx.Install(transform, head, font, vfxRingTex, vfxStarTex, vfxMistTex, vfxHitTex, vfxTrailTex);
            if (Torch && Torch.flame) magicVfx.AttachTorchTrail(Torch.flame);
            ResetExperience();
        }
        void OnDestroy()
        {
            if (flow) flow.Changed -= OnPhase;
            if (sessionPanel) { sessionPanel.ReviewRequested -= Review; sessionPanel.NextRoundRequested -= NextRound; sessionPanel.SummaryProvider = null; }
            if (correctTone) Destroy(correctTone); if (incorrectTone) Destroy(incorrectTone);
            if (contactTone) Destroy(contactTone);
            DestroyRuntimeAsset(paperSprite); DestroyRuntimeAsset(paperTexture); DestroyRuntimeAsset(wickMaterial);
            ClearDynamicRiddles();
        }
        void ClearDynamicRiddles()
        {
            for (int i = 0; i < dynamicRiddles.Count; i++) DestroyRuntimeAsset(dynamicRiddles[i]);
            dynamicRiddles.Clear();
        }
        public void SetAdaptiveStreakMode(bool enabled)
        {
            if (AdaptiveStreakMode == enabled) return;
            AdaptiveStreakMode = enabled;
            if (flow && (flow.Phase == SessionPhase.Briefing || (flow.AcceptsGameplay && SolvedCount == 0 && TotalAttempts == 0)))
                PrepareRound();
            UpdateProgress();
        }
        void LateUpdate()
        {
            var torch = Torch;
            if (!flow.AcceptsGameplay || Transitioning || !torch || !torch.IsCarried)
            {
                HideStations();
                return;
            }

            if (FocusedStation && DistanceTo(FocusedStation) > approachRadius)
                ClosePaper();

            foreach (var station in stations)
            {
                bool inRange = DistanceTo(station) <= approachRadius;
                if (!inRange) station.LeaveRange();
                station.SetWickVisible(inRange && !FocusedStation && !station.Dismissed);
            }

            if (!torch.TryGetTrackedTip(out Vector3 tip))
            {
                hasTorchSample = false;
                return;
            }
            if (fitnessTracker != null && head)
                fitnessTracker.Sample(Time.unscaledDeltaTime, head.position, tip, head.position, 0f, true);

            bool continuous = hasTorchSample &&
                (head.position - previousHeadPosition).sqrMagnitude <= .55f * .55f &&
                (tip - previousTorchTip).sqrMagnitude <= MaximumSweep * MaximumSweep;
            if (continuous)
                TryOpenFromTorchSweep(previousTorchTip, tip);
            else
                foreach (var station in stations) station.ResetContact(tip);

            hasTorchSample = true;
            previousTorchTip = tip;
            previousHeadPosition = head.position;
        }

        public static float SweepDistanceSquared(Vector3 start, Vector3 end, Vector3 target)
        {
            Vector3 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            float along = lengthSquared > .000001f
                ? Mathf.Clamp01(Vector3.Dot(target - start, segment) / lengthSquared)
                : 0f;
            return (start + along * segment - target).sqrMagnitude;
        }

        public bool TryOpenFromTorchSweep(Vector3 start, Vector3 end)
        {
            var torch = Torch;
            if (!flow.AcceptsGameplay || Transitioning || FocusedStation || !torch || !torch.IsCarried) return false;
            float travelSquared = (end - start).sqrMagnitude;
            if (travelSquared < .000001f || travelSquared > MaximumSweep * MaximumSweep) return false;

            LanternStation closest = null;
            float closestDistance = float.PositiveInfinity;
            foreach (var station in stations)
            {
                station.RearmContact(start);
                if (!station.ContactArmed || station.Dismissed || DistanceTo(station) > approachRadius) continue;
                Vector3 target = station.WickPosition;
                float distance = SweepDistanceSquared(start, end, target);
                if (distance > station.ContactRadius * station.ContactRadius || distance >= closestDistance ||
                    WickOccluded(target, torch)) continue;

                closest = station;
                closestDistance = distance;
            }

            if (!closest) return false;
            closest.ResetContact(closest.WickPosition);
            FocusedStation = closest;
            closest.OpenPaper(torch.GripPosition);
            TorchContacts++;
            LastContactDistance = Mathf.Sqrt(closestDistance);
            if (audioSource && contactTone) audioSource.PlayOneShot(contactTone);
            if (magicVfx) magicVfx.OnWickIgnited(closest.WickPosition);
            torch.PulseContact();
            return true;
        }

        bool WickOccluded(Vector3 target, FestivalTorch torch)
        {
            Vector3 offset = target - head.position;
            int hitCount = Physics.RaycastNonAlloc(head.position, offset.normalized, sightHits, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = sightHits[i].collider.transform;
                if (hit.IsChildOf(torch.transform) || (playerRig && hit.IsChildOf(playerRig))) continue;
                return true;
            }
            return false;
        }

        public float DistanceTo(LanternStation station)
        {
            Vector3 delta = head.position - station.transform.position; delta.y = 0; return delta.magnitude;
        }

        public bool CanAnswer(LanternStation station)
        {
            var torch = Torch;
            return torch && torch.IsCarried && flow.AcceptsGameplay && !Transitioning &&
                   FocusedStation == station && station.PaperReady && DistanceTo(station) <= approachRadius;
        }

        internal void DismissPaper(LanternStation station)
        {
            if (FocusedStation == station) ClosePaper();
        }

        void ClosePaper()
        {
            if (!FocusedStation) return;
            FocusedStation.ClosePaper();
            FocusedStation = null;
        }

        internal Material WickMaterial(Material fallback)
        {
            if (wickMaterial) return wickMaterial;
            var shader = Shader.Find("Unlit/Color");
            wickMaterial = shader ? new Material(shader) : new Material(fallback);
            wickMaterial.name = "Brass lantern wick glow";
            wickMaterial.color = new Color(1f, .63f, .24f);
            return wickMaterial;
        }

        internal Sprite PaperSurface()
        {
            if (paperSprite) return paperSprite;
            const int size = 128;
            paperTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Rice paper fibres",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float mottling = Mathf.PerlinNoise(x * .13f, y * .14f) * 9f;
                float grain = ((x * 43 + y * 97 + x * y * 13) % 17) * .45f;
                int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                float wear = Mathf.Max(0, 7 - edge) * 2.4f;
                int shade = Mathf.RoundToInt(mottling + grain + wear);
                pixels[y * size + x] = new Color32((byte)(250 - shade), (byte)(224 - shade), (byte)(173 - shade), 255);
            }
            paperTexture.SetPixels32(pixels);
            paperTexture.Apply(false, true);
            paperSprite = Sprite.Create(paperTexture, new Rect(0, 0, size, size), Vector2.one * .5f);
            return paperSprite;
        }

        static void DestroyRuntimeAsset(Object asset)
        {
            if (!asset) return;
            if (Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }

        public void RecordAttempt(bool correct)
        {
            Attempts++; TotalAttempts++;
            if (audioSource) audioSource.PlayOneShot(correct ? correctTone : incorrectTone);
            if (correct) InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, .25f, .08f);
            else if (magicVfx && FocusedStation) magicVfx.OnWrongAnswer(FocusedStation.WickPosition + Vector3.up * 0.42f);
        }
        public void StationSolved(LanternStation station)
        {
            if (station)
            {
                SkyLanternsReleased++;
                float diff = station.BankEntry != null ? station.BankEntry.difficulty : (RoundIndex - 1) * 0.6f;
                string rid = station.riddle ? station.riddle.riddleId : ("classic_" + RoundIndex + "_" + station.stationNumber);
                AdaptiveEngine.RecordResponse(rid, diff, !station.HadWrongAttempt, station.HintsUsed);
                if (Application.isPlaying)
                {
                    Vector3 away = head ? Vector3.ProjectOnPlane(station.transform.position - head.position, Vector3.up).normalized : Vector3.forward;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    KongmingLanternFlight.Launch(kongmingLanternPrefab, station.WickPosition + Vector3.up * 1.95f + away * 0.55f, kongmingPaperTex);
                    if (magicVfx)
                    {
                        Vector3 caster = station.WickPosition + Vector3.up * 0.12f;
                        magicVfx.CastPhoenixSolve(caster, station.WickPosition + Vector3.up * 1.12f, AdaptiveEngine.Streak);
                    }
                }
                try
                {
                    string cat = station.BankEntry != null ? station.BankEntry.category : "Festivals";
                    string titleEn = station.riddle && station.riddle.answers != null && station.riddle.correctAnswer < station.riddle.answers.Length
                        ? station.riddle.answers[station.riddle.correctAnswer].english : "Lantern Discovery";
                    string titleZh = station.riddle && station.riddle.answers != null && station.riddle.correctAnswer < station.riddle.answers.Length
                        ? station.riddle.answers[station.riddle.correctAnswer].chinese : "灯谜典故";
                    LocalGameDatabase.UnlockCodex("lantern_" + rid, cat, titleEn, titleZh);
                }
                catch { }
            }
            UpdateProgress(); foreach (var item in stations) item.Refresh();
        }
        public void ContinueFrom(LanternStation station)
        {
            if (!flow.AcceptsGameplay || SolvedCount != stations.Length || completedRounds.Count > RoundIndex) return;
            completedRounds.Add(new SessionRoundResult { round = RoundIndex + 1, correctAnswers = stations.Length,
                attempts = Attempts, score = Mathf.RoundToInt(stations.Length * 100f / Mathf.Max(stations.Length, Attempts)),
                durationSeconds = Mathf.Max(0, flow.DurationSeconds - roundStartedAt) });
            if (magicVfx && Application.isPlaying) magicVfx.CelebrateRound(new Vector3(0f, 3.2f, 5.8f));
            if (RoundIndex + 1 < RoundCount) flow.ShowRoundResults();
            else
            {
                float accuracy = stations.Length * RoundCount / (float)Mathf.Max(stations.Length * RoundCount, TotalAttempts);
                var extra = new JObject
                {
                    ["adaptiveMode"] = AdaptiveStreakMode,
                    ["skyLanternsReleased"] = SkyLanternsReleased,
                    ["irt"] = AdaptiveEngine.ToJson(),
                    ["fitness"] = fitnessTracker != null ? fitnessTracker.ToJson() : new JObject { ["kcal"] = 0 }
                };
                try { LocalGameDatabase.UpsertMastery("lantern_irt", AdaptiveEngine.Theta, AdaptiveEngine.AnsweredCount, AdaptiveEngine.MasteryGrade); } catch { }
                var coachResp = CulturalCoachAgent.Shared.AskSync(AgentIntent.PostSessionLantern, null, new JObject
                {
                    ["theta"] = AdaptiveEngine.Theta,
                    ["solved"] = AdaptiveEngine.AnsweredCount,
                    ["hintsUsed"] = AdaptiveEngine.TotalHintsUsed,
                    ["skyLanterns"] = SkyLanternsReleased,
                    ["kcal"] = EstimatedKcal
                }, persistMemory: true, scene: "lantern_riddle");
                lastCoachNoteEn = coachResp.textEn;
                lastCoachNoteZh = coachResp.textZh;
                flow.Complete(Mathf.RoundToInt(accuracy * 100), accuracy, completedRounds.ToArray(), RoundCount, RoundCount, null, extra);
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
            RoundIndex = 0; TotalAttempts = 0; TorchContacts = 0; LastContactDistance = 0; SkyLanternsReleased = 0;
            lastCoachNoteEn = lastCoachNoteZh = "";
            float startTheta = 0f;
            float massKg = KinematicFitnessTracker.DefaultBodyMassKg;
            try
            {
                startTheta = LocalGameDatabase.GetMastery("lantern_irt").rating;
                massKg = (float?)LocalGameDatabase.Config("global_settings")["body_mass_kg"] ?? massKg;
            }
            catch { }
            AdaptiveEngine.Reset(startTheta);
            fitnessTracker = new KinematicFitnessTracker(FitnessActivity.LanternWalking, massKg);
            completedRounds.Clear(); roundStartedAt = 0;
            PrepareRound();
        }
        void PrepareRound()
        {
            Attempts = 0; HideStations();
            ClearDynamicRiddles();
            List<RiddleBankEntry> adaptiveBatch = AdaptiveStreakMode && riddleBank.Count >= stations.Length
                ? AdaptiveEngine.SelectNextBatch(riddleBank, stations.Length)
                : null;
            for (int i = 0; i < stations.Length; i++)
            {
                if (adaptiveBatch != null && i < adaptiveBatch.Count)
                {
                    var entry = adaptiveBatch[i];
                    var dyn = entry.ToRuntimeRiddle();
                    dynamicRiddles.Add(dyn);
                    stations[i].BankEntry = entry;
                    stations[i].riddle = dyn;
                }
                else
                {
                    stations[i].BankEntry = null;
                    if (rounds != null && RoundIndex < rounds.Length && rounds[RoundIndex] && i < rounds[RoundIndex].riddles.Length)
                        stations[i].riddle = rounds[RoundIndex].riddles[i];
                }
                stations[i].ResetStation();
            }
            SessionRig.Recenter(playerRig, head, spawnPosition);
            GetComponent<LanternDesktopPreview>()?.ResetView(); UpdateProgress();
        }
        void UpdateProgress()
        {
            string modeSuffixEn = AdaptiveStreakMode ? $"   IRT θ={AdaptiveEngine.Theta:+0.0;-0.0;0.0}  x{AdaptiveEngine.ComboMultiplier:0.00}" : "";
            string modeSuffixZh = AdaptiveStreakMode ? $"   自适应 θ={AdaptiveEngine.Theta:+0.0;-0.0;0.0}  x{AdaptiveEngine.ComboMultiplier:0.00}" : "";
            sessionPanel.SetProgressText("ROUND " + (RoundIndex + 1) + "/" + RoundCount + "   " + SolvedCount + "/" + stations.Length + " LIT" + modeSuffixEn,
                "第 " + (RoundIndex + 1) + "/" + RoundCount + " 轮   已亮 " + SolvedCount + "/" + stations.Length + modeSuffixZh);
        }
        void HideStations()
        {
            ClosePaper();
            hasTorchSample = false;
            foreach (var station in stations)
                if (station) station.SetWickVisible(false);
        }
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
            string rows = string.Join("   ·   ", completedRounds.Select(r => SessionLanguage.Text("R" + r.round + ": ", "第" + r.round + "轮 ") + r.score));
            string coachLine = string.IsNullOrEmpty(lastCoachNoteEn) ? "" : "\n" + SessionLanguage.Text(lastCoachNoteEn, lastCoachNoteZh);
            return new SessionSummaryView {
                title = SessionLanguage.Text("All rounds complete", "三轮挑战完成"),
                body = rows + "\n" + SessionLanguage.Text("Overall: ", "总成绩：") + (saved == null ? 0 : saved.score) + "/100  ·  " +
                    SessionLanguage.Text("Grade ", "评级 ") + AdaptiveEngine.MasteryGrade + "  ·  " +
                    SessionLanguage.Text("Sky Lanterns ", "孔明灯 ") + SkyLanternsReleased +
                    coachLine + "\n" + GetComponent<SessionResultStore>().StatusText,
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
