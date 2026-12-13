using System;
using System.Collections.Generic;
using System.IO;
using FYP2.Dragon;
using FYP2.Lantern;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class FinalDemoVerification
    {
        [MenuItem("Tools/FYP2/Run Final Demo Verification")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run this check in Edit Mode.");

            string evidenceDir = Path.GetFullPath("Library/FYP2/FinalDemoVerification");
            Directory.CreateDirectory(evidenceDir);
            string runDir = Path.Combine(evidenceDir, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(runDir);
            var checks = new List<object>();
            Equal(checks, "DR-01", PracticeTimingAdvice.NeedMore, Sample(-.11, -.11).advice);
            AddTiming(checks, "DR-02", -.110, .000, PracticeTimingAdvice.Early, -.11);
            AddTiming(checks, "DR-03", .110, .000, PracticeTimingAdvice.Late, .11);
            AddTiming(checks, "DR-04", .000, .120, PracticeTimingAdvice.Variable, -.12, .12);
            AddTiming(checks, "DR-05", .020, .000, PracticeTimingAdvice.Steady, .02);
            var unique = new DragonPracticeTiming();
            Equal(checks, "DR-06 first event", true, unique.Record(3, -.11));
            Equal(checks, "DR-06 repeated event", false, unique.Record(3, .11));
            Equal(checks, "DR-06 distinct count", 1, unique.Summarize(.75).count);
            unique.Reset();
            Equal(checks, "DR-07 reset", 0, unique.Summarize(.75).count);
            Equal(checks, "DR-09 invalid input", false, unique.Record(100, double.NaN));
            for (int i = 0; i < 70; i++) unique.Record(i, .02);
            Equal(checks, "DR-08 capture limit", 64, unique.Summarize(.75).count);


            CheckLantern(checks);
            CheckStorage(checks, runDir);

            bool passed = true;
            JArray results = JArray.FromObject(checks);
            foreach (var row in results) passed &= (bool)row["pass"];
            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                timestampUtc = DateTime.UtcNow.ToString("o"),
                unity = Application.unityVersion,
                environment = "Unity Editor deterministic inputs and isolated SQLite",
                checks = results
            };
            string evidence = Path.Combine(evidenceDir, "final-demo-verification.json");
            File.WriteAllText(evidence, JsonConvert.SerializeObject(report, Formatting.Indented));
            Debug.Log($"FYP2_FINAL_VERIFICATION {report.status} {checks.Count} checks. {evidence}");
            if (!passed)
                throw new InvalidOperationException("See verification JSON for mismatched cases.");
        }

        static (int count, double centre, double spread, PracticeTimingAdvice advice) Sample(params double[] offsets)
        {
            var timing = new DragonPracticeTiming();
            for (int i = 0; i < offsets.Length; i++) timing.Record(i, offsets[i]);
            return timing.Summarize(.75);
        }

        static void AddTiming(List<object> checks, string id, double centre, double spread, PracticeTimingAdvice advice, params double[] sequence)
        {
            var inputs = new double[8];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = sequence[i % sequence.Length];
            var result = Sample(inputs);
            Equal(checks, id + " advice", advice, result.advice);
            Equal(checks, id + " median ms", centre * 1000, Math.Round(result.centre * 1000, 3));
            Equal(checks, id + " MAD ms", spread * 1000, Math.Round(result.spread * 1000, 3));
        }

        static void CheckLantern(List<object> checks)
        {
            var owner = new GameObject("Lantern verification");
            var content = ScriptableObject.CreateInstance<LanternRiddle>();
            try
            {
                owner.transform.position = Vector3.up * 500f;
                var game = owner.AddComponent<LanternGardenGame>();
                game.head = owner.transform;
                owner.AddComponent<Camera>().enabled = false;
                game.flow = owner.AddComponent<SessionFlow>();
                game.sessionPanel = owner.AddComponent<SharedSessionPanel>();
                var target = new GameObject("Near station").AddComponent<LanternStation>();
                var other = new GameObject("Far station").AddComponent<LanternStation>();
                target.transform.SetParent(owner.transform);
                other.transform.SetParent(owner.transform);
                target.transform.localPosition = Vector3.forward * 1.7f;
                other.transform.localPosition = Vector3.right * 2;
                target.panelAnchor = new GameObject("Paper anchor").transform;
                target.panelAnchor.SetParent(target.transform, false);
                game.stations = new[] { other, target };
                target.game = other.game = game;
                target.lanternSurfaces = Array.Empty<Renderer>();
                other.lanternSurfaces = Array.Empty<Renderer>();
                target.riddle = other.riddle = content;
                content.correctAnswer = 1;
                target.SendMessage("Start");
                var guide = owner.AddComponent<LanternFestivalGuide>();
                var torchObject = new GameObject("Test torch");
                torchObject.transform.SetParent(owner.transform);
                torchObject.AddComponent<Rigidbody>().isKinematic = true;
                guide.torch = torchObject.AddComponent<FestivalTorch>();
                game.flow.BeginPlaying();

                Vector3 wick = target.WickPosition;
                Vector3 start = wick - Vector3.right * .30f;
                Vector3 end = wick + Vector3.right * .30f;
                Equal(checks, "LA-01 no activation without torch", false, game.TryOpenFromTorchSweep(start, end));
                guide.torch.Equip(owner.transform);
                Equal(checks, "LA-07 a sweep above the wick misses", false,
                    game.TryOpenFromTorchSweep(start + Vector3.up * .25f, end + Vector3.up * .25f));
                Equal(checks, "LA-08 sweep crosses between sampled endpoints", true, game.TryOpenFromTorchSweep(start, end));
                Equal(checks, "LA-09 opens the touched station", "Near station", game.FocusedStation?.name);
                Equal(checks, "LA-10 reveal suppresses early answers", false, target.TryAnswer(0));
                Equal(checks, "LA-11 duplicate sweep suppressed", false, game.TryOpenFromTorchSweep(start, end));
                Equal(checks, "LA-11 accepted torch contacts", 1, game.TorchContacts);
                target.SendMessage("AdvancePaper", .5f);
                Equal(checks, "LA-02 wrong answer", false, target.TryAnswer(0));
                Equal(checks, "LA-03 retry remains unsolved", false, target.Solved);
                Equal(checks, "LA-04 correct answer", true, target.TryAnswer(1));
                Equal(checks, "LA-05 repeated interaction blocked", false, target.TryAnswer(1));
                Equal(checks, "LA-05 total allowed attempts", 2, game.TotalAttempts);
                Equal(checks, "LA-06 unfocused answer rejected", false, other.TryAnswer(1));
            }
            catch (Exception exception)
            {
                Equal(checks, "LA unexpected exception", "none", exception.ToString());
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(content);
            }
        }

        static void CheckStorage(List<object> checks, string runDir)
        {
            string previousPath = LocalGameDatabase.VerificationPath;
            var owner = new GameObject("Storage verification");
            try
            {
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath = Path.Combine(runDir, "evidence.db");
                var first = LocalGameDatabase.CreateProfile("Profile A");
                var other = LocalGameDatabase.CreateProfile("Profile B");
                LocalGameDatabase.SelectProfile(first.id);
                var race = new GameRecord
                {
                    sessionId = "test-race",
                    profileId = first.id,
                    gameId = "dragonboat",
                    durationSeconds = 32,
                    completionRate = 1,
                    completedStages = 1,
                    totalStages = 1,
                    details = new JObject { ["qualified"] = true, ["stageIndex"] = 0 }
                };
                Equal(checks, "DB-01 first commit", true, LocalGameDatabase.Save(race));
                Equal(checks, "DB-02 repeated commit", false, LocalGameDatabase.Save(race));
                LocalGameDatabase.Close();
                var history = LocalGameDatabase.History("dragonboat");
                Equal(checks, "DB-03 row count after reopen", 1, history.Count);
                Equal(checks, "DB-04 retained duration (s)", 32f, history.Count == 1 ? history[0].durationSeconds : -1f);
                Equal(checks, "DB-05 saved qualification", 1, DragonRaceRules.UnlockedStage(first.id));
                LocalGameDatabase.SelectProfile(other.id);
                Equal(checks, "DB-06 profile isolation", 0, LocalGameDatabase.History("dragonboat").Count);
                Equal(checks, "DB-07 profile-specific progression", 0, DragonRaceRules.UnlockedStage(other.id));

                LocalGameDatabase.Close();
                string blocked = Path.Combine(runDir, "blocked");
                File.WriteAllText(blocked, "This file prevents creation of a directory.");
                LocalGameDatabase.VerificationPath = Path.Combine(blocked, "evidence.db");
                var store = owner.AddComponent<SessionResultStore>();
                store.Save(new SessionResult { sessionId = "blocked-lantern", gameId = "lantern_riddle", completedStages = 3, totalStages = 3 });
                Equal(checks, "DB-08 storage failure surfaced", ResultSaveStatus.LocalSaveFailed, store.Status);
            }
            catch (Exception exception)
            {
                Equal(checks, "DB unexpected exception", "none", exception.ToString());
            }
            finally
            {
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath = previousPath;
                Object.DestroyImmediate(owner);
            }
        }

        static void Equal<T>(List<object> checks, string id, T expected, T actual)
        {
            checks.Add(new { id, expected = $"{expected}", actual = $"{actual}", pass = EqualityComparer<T>.Default.Equals(expected, actual) });
        }
    }
}
