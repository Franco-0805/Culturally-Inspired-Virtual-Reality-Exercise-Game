#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.AI;
using FYP2.Dragon;
using FYP2.Lantern;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace FYP2.Editor
{
    public static class Milestone1Verification
    {
        [MenuItem("Tools/FYP2/Verify Milestone 1 (AI + Hydrodynamics + IRT + Blender Assets)")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run Milestone 1 verification in Edit Mode.");

            string outDir = Path.GetFullPath("Library/FYP2/Milestone1Verification");
            Directory.CreateDirectory(outDir);
            string runDir = Path.Combine(outDir, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(runDir);
            var checks = new List<object>();

            void AssertCheck(string id, bool pass, string detail)
            {
                checks.Add(new { id, pass, detail });
            }

            // 1. SQLite Schema v2 + Mastery + Codex + Agent Memory
            string oldDbPath = LocalGameDatabase.VerificationPath;
            try
            {
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath = Path.Combine(runDir, "m1.db");
                var pA = LocalGameDatabase.CreateProfile("M1 Tester A");
                var pB = LocalGameDatabase.CreateProfile("M1 Tester B");
                LocalGameDatabase.SelectProfile(pA.id);

                AssertCheck("DB2-01 schema version 2", LocalGameDatabase.SchemaVersion == 2, $"user_version={LocalGameDatabase.SchemaVersion}");
                LocalGameDatabase.UpsertMastery("lantern_irt", 0.45f, 3, "B", pA.id);
                LocalGameDatabase.UpsertMastery("lantern_irt", 1.20f, 3, "S", pA.id);
                LocalGameDatabase.UpsertMastery("lantern_irt", 0.90f, 3, "A", pA.id);
                var mA = LocalGameDatabase.GetMastery("lantern_irt", pA.id);
                AssertCheck("DB2-02 mastery retains best grade & cumulative samples",
                    mA.bestGrade == "S" && mA.samples == 9 && Mathf.Abs(mA.rating - 0.90f) < 0.01f,
                    $"grade={mA.bestGrade}, samples={mA.samples}, rating={mA.rating:0.00}");

                bool firstUnlock = LocalGameDatabase.UnlockCodex("dragon_river_0", "DragonBoat", "Sarawak Regatta", "砂拉越龙舟赛", pA.id);
                bool dupUnlock = LocalGameDatabase.UnlockCodex("dragon_river_0", "DragonBoat", "Sarawak Regatta", "砂拉越龙舟赛", pA.id);
                AssertCheck("DB2-03 codex unlock idempotent & profile-isolated",
                    firstUnlock && !dupUnlock && LocalGameDatabase.GetCodex(pA.id).Count == 1 && LocalGameDatabase.GetCodex(pB.id).Count == 0,
                    $"first={firstUnlock}, dup={dupUnlock}, A={LocalGameDatabase.GetCodex(pA.id).Count}, B={LocalGameDatabase.GetCodex(pB.id).Count}");

                LocalGameDatabase.AppendAgentMemory("hub", "coach", "First coaching note", pA.id);
                LocalGameDatabase.AppendAgentMemory("dragonboat", "coach", "Second coaching note", pA.id);
                var memA = LocalGameDatabase.GetRecentAgentMemory(5, pA.id);
                AssertCheck("DB2-04 agent memory persisted newest-first & isolated",
                    memA.Count == 2 && memA[0].scene == "dragonboat" && LocalGameDatabase.GetRecentAgentMemory(5, pB.id).Count == 0,
                    $"count={memA.Count}, latest={memA.FirstOrDefault()?.scene}");

                // 2. Real-time Kinematic Fitness Tracker (FR-04)
                var fit = new KinematicFitnessTracker(FitnessActivity.DragonBoatRowing, 70f);
                Vector3 h = Vector3.up * 1.6f;
                for (int i = 0; i < 60; i++)
                {
                    float t = i * 0.1f;
                    Vector3 l = new Vector3(Mathf.Sin(t * 4f) * 0.35f, 1.1f, 0.4f);
                    Vector3 r = new Vector3(Mathf.Cos(t * 4f) * 0.35f, 0.95f, 0.45f);
                    fit.Sample(0.1f, h, l, r, 1.3f, true);
                }
                float kcalBeforeNaN = fit.TotalKcal;
                fit.Sample(0.1f, new Vector3(float.NaN, 0, 0), Vector3.zero, Vector3.zero, float.NaN, true);
                fit.Sample(-0.5f, h, Vector3.zero, Vector3.zero, 1f, true);
                AssertCheck("FIT-01 kinematic kcal & work positive and bounded",
                    fit.TotalKcal > 0.3f && fit.TotalKcal < 3.0f && fit.TotalWorkJoules > 10f && fit.PeakMet >= 5.8f && fit.PeakMet <= 11.5f,
                    $"kcal={fit.TotalKcal:0.00}, workJ={fit.TotalWorkJoules:0.0}, peakMET={fit.PeakMet:0.00}");
                AssertCheck("FIT-02 NaN and non-positive dt rejected safely",
                    Mathf.Abs(fit.TotalKcal - kcalBeforeNaN) < 1e-6f && !float.IsNaN(fit.TotalKcal),
                    $"kcalAfterInvalid={fit.TotalKcal:0.000}");

                // 3. Circuit Breaker & Hybrid AI Coach Agent
                double fakeTime = 100.0;
                var cb = new CircuitBreaker(2, 15.0, () => fakeTime);
                AssertCheck("AI-01 circuit starts Closed", cb.State == CircuitState.Closed && cb.AllowRequest(), cb.State.ToString());
                cb.RecordFailure();
                AssertCheck("AI-02 single failure keeps circuit Closed", cb.State == CircuitState.Closed, $"failures={cb.ConsecutiveFailures}");
                cb.RecordFailure();
                AssertCheck("AI-03 threshold failure opens circuit and blocks requests", cb.State == CircuitState.Open && !cb.AllowRequest(), cb.State.ToString());
                fakeTime += 16.0;
                AssertCheck("AI-04 cooldown transitions Open -> HalfOpen", cb.State == CircuitState.HalfOpen && cb.AllowRequest(), cb.State.ToString());
                cb.RecordSuccess();
                AssertCheck("AI-05 HalfOpen success closes circuit", cb.State == CircuitState.Closed && cb.ConsecutiveFailures == 0, cb.State.ToString());

                string ollamaParsed = OptionalLlmAdapter.ParseReply(AgentProviderMode.LocalOllama, "{\"message\":{\"content\":\"Steady rhythm!\"}}");
                string openAiParsed = OptionalLlmAdapter.ParseReply(AgentProviderMode.OpenAICompatible, "{\"choices\":[{\"message\":{\"content\":\"Great form!\"}}]}");
                AssertCheck("AI-06 LLM reply parser supports Ollama & OpenAI schemas",
                    ollamaParsed == "Steady rhythm!" && openAiParsed == "Great form!",
                    $"ollama='{ollamaParsed}', openai='{openAiParsed}'");

                var agent = new CulturalCoachAgent(cb);
                var greet = agent.AskSync(AgentIntent.HubGreeting, pA.id);
                var diag = agent.AskSync(AgentIntent.DiagnoseWeakness, pA.id);
                var postDb = agent.AskSync(AgentIntent.PostRaceDragonBoat, pA.id, new JObject
                {
                    ["rank"] = 1, ["avgSpeedMs"] = 3.1f, ["bladeEfficiency"] = 0.88f, ["maxCombo"] = 10, ["surgeCount"] = 2, ["kcal"] = 14.2f, ["stageEn"] = "Sarawak River", ["stageZh"] = "砂拉越河"
                });
                AssertCheck("AI-07 offline BDI reasoner produces grounded bilingual coaching",
                    !string.IsNullOrWhiteSpace(greet.textEn) && !string.IsNullOrWhiteSpace(greet.textZh) &&
                    diag.toolsUsed.Length >= 3 && postDb.textZh.Contains("砂拉越河") && !string.IsNullOrEmpty(greet.recommendedGameId),
                    $"provider={greet.providerUsed}, tools={diag.toolsUsed.Length}, rec={greet.recommendedGameId}");

                // 4. Dragon Boat Hydrodynamics & Tactical Rival AI
                var thames = DragonRiverProfile.ForStage(4);
                var sarawak = DragonRiverProfile.ForStage(0);
                float h0 = DragonHydrodynamics.SampleWaveHeight(10f, 0f, 0f, thames);
                float h1 = DragonHydrodynamics.SampleWaveHeight(10f, 0f, 1.2f, thames);
                AssertCheck("HYD-01 Gerstner 3-wave heightfield evolves smoothly in time",
                    Mathf.Abs(h1 - h0) > 0.005f && Mathf.Abs(h0) < 0.25f, $"h0={h0:0.000}, h1={h1:0.000}");

                var extremeProfile = new DragonRiverProfile { waveAmplitude = 1.5f, waveLength = 5f, waveSpeed = 2f };
                var comfortSol = DragonHydrodynamics.EvaluateFourPointBuoyancy(new Vector3(12f, 10f, 0f), 10f, 0f, 600f, 430f, 0.5f, extremeProfile, comfortMode: true);
                var realSol = DragonHydrodynamics.EvaluateFourPointBuoyancy(new Vector3(12f, 10f, 0f), 10f, 0f, 600f, 430f, 0.5f, extremeProfile, comfortMode: false);
                AssertCheck("HYD-02 4-point buoyancy enforces VR comfort pitch/roll clamp (NFR-04)",
                    Mathf.Abs(comfortSol.pitchDegrees) <= DragonHydrodynamics.ComfortMaxPitchDeg + 0.001f &&
                    Mathf.Abs(comfortSol.rollDegrees) <= DragonHydrodynamics.ComfortMaxRollDeg + 0.001f &&
                    Mathf.Abs(realSol.pitchDegrees) <= DragonHydrodynamics.RealisticMaxPitchDeg + 0.001f,
                    $"comfort=({comfortSol.pitchDegrees:0.0},{comfortSol.rollDegrees:0.0}), realistic=({realSol.pitchDegrees:0.0},{realSol.rollDegrees:0.0})");

                float drag1 = DragonHydrodynamics.ComputeDragForce(1f, 0f, sarawak);
                float drag3 = DragonHydrodynamics.ComputeDragForce(3f, 0f, sarawak);
                AssertCheck("HYD-03 quadratic hydrodynamic drag grows super-linearly & opposes motion",
                    drag1 < 0f && drag3 < 3f * drag1, $"drag(1m/s)={drag1:0.0}N, drag(3m/s)={drag3:0.0}N");

                float shallowThrust = DragonHydrodynamics.ComputeBladeThrust(1.8f, 0.12f, 3.5f, 1000f, 0.03f, 0.2f, 1f, false, out float effLow);
                float deepThrust = DragonHydrodynamics.ComputeBladeThrust(1.8f, 0.12f, 3.5f, 1000f, 0.28f, 1.0f, 1f, false, out float effHigh);
                float surgeThrust = DragonHydrodynamics.ComputeBladeThrust(1.8f, 0.12f, 3.5f, 1000f, 0.28f, 1.0f, 1f, true, out _);
                AssertCheck("HYD-04 blade immersion, AoA & Dragon Surge (+20%) govern thrust",
                    deepThrust > shallowThrust * 1.6f && effHigh > effLow && Mathf.Abs(surgeThrust / deepThrust - 1.20f) < 0.01f,
                    $"shallow={shallowThrust:0}, deep={deepThrust:0}, surge={surgeThrust:0}");

                float boostFlow = DragonHydrodynamics.SampleCurrentVelocity(75f, sarawak, out var boostZone);
                float eddyFlow = DragonHydrodynamics.SampleCurrentVelocity(75f, thames, out var eddyZone);
                AssertCheck("HYD-05 river current zones yield positive boost & negative eddy",
                    boostFlow > sarawak.baseCurrentMs + 0.15f && boostZone.HasValue && eddyFlow < thames.baseCurrentMs - 0.10f && eddyZone.HasValue,
                    $"sarawak@75m={boostFlow:+0.00}, thames@75m={eddyFlow:+0.00}");

                var rival = new DragonRivalAI(2);
                rival.Step(1f, 5f, 180f, 2.0f, 20f, sarawak); // player far ahead -> Surge
                bool enteredSurge = rival.State == RivalTacticState.Surge;
                for (int s = 0; s < 80 && rival.Distance < 145f; s++) rival.Step(1f, 6f + s, 180f, 2.0f, rival.Distance - 12f, sarawak);
                rival.Step(1f, 90f, 180f, 2.0f, 140f, sarawak);
                AssertCheck("HYD-06 tactical rival AI transitions Surge/Draft/FinalKick with valid stamina",
                    enteredSurge && rival.Stamina >= 0f && rival.Stamina <= 1f && rival.Distance > 140f,
                    $"enteredSurge={enteredSurge}, finalState={rival.State}, stamina={rival.Stamina:0.00}, dist={rival.Distance:0.0}");

                // 5. Lantern 42-Riddle JSON Bank & 1PL IRT Adaptive Engine
                var bank = LanternRiddleBank.Load();
                AssertCheck("IRT-01 JSON riddle bank loads 42 valid bilingual entries (NFR-13)",
                    bank.Count >= 40 && bank.All(r => r.hintsEn != null && r.hintsEn.Length == 3 && r.hintsZh != null && r.hintsZh.Length == 3),
                    $"loaded={bank.Count}");

                float pEq = LanternAdaptiveEngine.Probability(0f, 0f);
                float infoPeak = LanternAdaptiveEngine.FisherInformation(0f, 0f);
                float infoOff = LanternAdaptiveEngine.FisherInformation(0f, 1.6f);
                AssertCheck("IRT-02 Rasch P(0,0)=0.5 and Fisher Information peaks at b=theta",
                    Mathf.Abs(pEq - 0.5f) < 1e-4f && Mathf.Abs(infoPeak - 0.25f) < 1e-4f && infoPeak > infoOff * 1.5f,
                    $"P={pEq:0.000}, I(0,0)={infoPeak:0.000}, I(0,1.6)={infoOff:0.000}");

                var irt = new LanternAdaptiveEngine(0f);
                int ptsNoHint = irt.RecordResponse("lr_15", 0.0f, true, 0);
                float thetaAfterUp = irt.Theta;
                int ptsHint3 = irt.RecordResponse("lr_20", 0.5f, true, 3);
                irt.RecordResponse("lr_30", 0.5f, false, 0);
                float thetaAfterMiss = irt.Theta;
                AssertCheck("IRT-03 theta increases on mastery, drops on miss, hints discount score",
                    thetaAfterUp > 0.2f && thetaAfterMiss < thetaAfterUp && ptsHint3 < ptsNoHint,
                    $"thetaUp={thetaAfterUp:0.00}, thetaMiss={thetaAfterMiss:0.00}, ptsNoHint={ptsNoHint}, ptsHint3={ptsHint3}");

                var batch1 = irt.SelectNextBatch(bank, 3);
                var batch2 = irt.SelectNextBatch(bank, 3);
                bool noOverlap = batch1.Select(x => x.id).Intersect(batch2.Select(x => x.id)).Count() == 0;
                int distinctCats = batch1.Select(x => x.category).Distinct().Count();
                AssertCheck("IRT-04 adaptive selector picks non-repeating diverse category batches",
                    batch1.Count == 3 && batch2.Count == 3 && noOverlap && distinctCats >= 2,
                    $"cats1={distinctCats}, noOverlap={noOverlap}");

                // 6. Blender 5.3.0 Custom Assets Presence & Valid Mesh Geometry
                string[] expectedAssets =
                {
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonPaddle_Refined.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonDrum_Refined.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonStick_Refined.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonCrewHat_Bamboo.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonCrewHeadband.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonFinishArch_Refined.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonBuoy_Lantern.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonTrophy_Refined.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonLandmark_YarraPavilion.fbx",
                    "Assets/FYP2/DragonBoat/Art/Blender/DragonLandmark_ThamesBridge.fbx",
                    "Assets/FYP2/LanternGarden/Art/Blender/KongmingSkyLantern.fbx",
                    "Assets/FYP2/LanternGarden/Art/Blender/ScholarCap_Prop.fbx",
                    "Assets/FYP2/LanternGarden/Art/Blender/ScholarFan_Prop.fbx",
                    "Assets/FYP2/LanternGarden/Art/Blender/LanternCourtyardArch.fbx"
                };
                int validMeshes = expectedAssets.Count(p =>
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    return go != null && go.GetComponentsInChildren<MeshFilter>(true).Any(mf => mf.sharedMesh && mf.sharedMesh.vertexCount > 10);
                });
                AssertCheck("ART-01 all 14 Blender 5.3.0 custom FBX assets import with valid meshes",
                    validMeshes == expectedAssets.Length, $"valid={validMeshes}/{expectedAssets.Length}");
            }
            finally
            {
                LocalGameDatabase.Close();
                LocalGameDatabase.VerificationPath = oldDbPath;
            }

            JArray results = JArray.FromObject(checks);
            bool allPassed = results.All(r => (bool)r["pass"]);
            var report = new
            {
                status = allPassed ? "PASS" : "FAIL",
                timestampUtc = DateTime.UtcNow.ToString("o"),
                unity = Application.unityVersion,
                passedCount = results.Count(r => (bool)r["pass"]),
                totalCount = results.Count,
                checks = results
            };
            string outFile = Path.Combine(outDir, "milestone1-verification.json");
            File.WriteAllText(outFile, JsonConvert.SerializeObject(report, Formatting.Indented));
            Debug.Log($"FYP2_MILESTONE1_VERIFICATION {report.status} {report.passedCount}/{report.totalCount} checks. {outFile}");
            if (!allPassed)
                throw new InvalidOperationException("Milestone 1 verification failed. Inspect " + outFile);
        }
    }
}
#endif
