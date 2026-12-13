using System;
using System.Collections.Generic;
using System.Linq;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;

namespace FYP2.AI
{
    /// <summary>
    /// Deterministic read-only Tool Registry invoked by both the local BDI Reasoner
    /// and the optional LLM adapter to ground Master Lin's advice in real SQLite telemetry.
    /// </summary>
    public static class AgentToolRegistry
    {
        public static AgentToolResult GetPlayerOverview(string profileId = null)
        {
            var profile = string.IsNullOrEmpty(profileId) ? LocalGameDatabase.ActiveProfile
                : LocalGameDatabase.Profiles().FirstOrDefault(p => p.id == profileId) ?? LocalGameDatabase.ActiveProfile;
            var history = LocalGameDatabase.History(null, 500, profile.id);
            var codex = LocalGameDatabase.GetCodex(profile.id);
            var mastery = LocalGameDatabase.AllMastery(profile.id);

            var data = new JObject
            {
                ["profileName"] = profile.name,
                ["totalSessions"] = history.Count,
                ["dragonBoatSessions"] = history.Count(h => h.gameId == "dragonboat"),
                ["lanternSessions"] = history.Count(h => h.gameId == "lantern_riddle"),
                ["taiChiSessions"] = history.Count(h => h.gameId == "tai_chi"),
                ["codexUnlocked"] = codex.Count,
                ["masteryCount"] = mastery.Count
            };
            return new AgentToolResult
            {
                toolName = "GetPlayerOverview",
                data = data,
                summary = $"Player {profile.name}: {history.Count} sessions, {codex.Count} codex entries."
            };
        }

        public static AgentToolResult GetFitnessStats(string profileId = null)
        {
            string pid = profileId ?? LocalGameDatabase.ActiveProfile.id;
            var history = LocalGameDatabase.History(null, 500, pid);
            float totalKcal = 0f;
            float totalSec = 0f;
            float peakMet = 0f;

            foreach (var h in history)
            {
                totalSec += Math.Max(0f, h.durationSeconds);
                var fit = h.details?["fitness"] as JObject;
                if (fit != null && fit["kcal"] != null)
                {
                    totalKcal += (float)fit["kcal"];
                    float p = (float?)fit["peakMet"] ?? 0f;
                    if (p > peakMet) peakMet = p;
                }
                else
                {
                    totalKcal += KinematicFitnessTracker.EstimateFallbackKcal(h.gameId, h.durationSeconds);
                }
            }

            var data = new JObject
            {
                ["totalKcal"] = Math.Round(totalKcal, 1),
                ["totalMinutes"] = Math.Round(totalSec / 60f, 1),
                ["sessionCount"] = history.Count,
                ["peakMet"] = Math.Round(peakMet, 1)
            };
            return new AgentToolResult
            {
                toolName = "GetFitnessStats",
                data = data,
                summary = $"Total {totalKcal:0.0} kcal across {totalSec / 60f:0.1} active min ({history.Count} sessions)."
            };
        }

        public static AgentToolResult GetDragonBoatDiagnostics(string profileId = null)
        {
            string pid = profileId ?? LocalGameDatabase.ActiveProfile.id;
            var races = LocalGameDatabase.History("dragonboat", 20, pid);
            var latest = races.FirstOrDefault();
            int unlocked = 0;
            foreach (var r in races)
            {
                if (r.completedStages > 0 && (bool?)r.details?["qualified"] == true)
                    unlocked = Math.Max(unlocked, ((int?)r.details?["stageIndex"] ?? -1) + 1);
            }
            unlocked = Math.Min(4, unlocked);

            var data = new JObject
            {
                ["raceCount"] = races.Count,
                ["unlockedStage"] = unlocked,
                ["latestScore"] = latest?.score ?? 0,
                ["latestMode"] = (string)latest?.details?["mode"] ?? "none",
                ["latestAvgSpeed"] = (float?)latest?.details?["hydrodynamics"]?["avgSpeedMs"] ?? 0f,
                ["latestMadMs"] = (float?)latest?.details?["timing"]?["madMs"] ?? -1f,
                ["latestMedianMs"] = (float?)latest?.details?["timing"]?["medianMs"] ?? 0f,
                ["latestSurges"] = (int?)latest?.details?["hydrodynamics"]?["surgeCount"] ?? 0
            };
            return new AgentToolResult
            {
                toolName = "GetDragonBoatDiagnostics",
                data = data,
                summary = $"Dragon Boat: {races.Count} races, stage {unlocked + 1}/5 unlocked, latest score {latest?.score ?? 0}."
            };
        }

        public static AgentToolResult GetLanternDiagnostics(string profileId = null)
        {
            string pid = profileId ?? LocalGameDatabase.ActiveProfile.id;
            var runs = LocalGameDatabase.History("lantern_riddle", 20, pid);
            var mastery = LocalGameDatabase.GetMastery("lantern_irt", pid);
            var latest = runs.FirstOrDefault();
            float avgAcc = runs.Count > 0 ? runs.Average(r => (float?)r.details?["answerAccuracy"] ?? r.completionRate) : 0f;

            var data = new JObject
            {
                ["runCount"] = runs.Count,
                ["irtTheta"] = Math.Round(mastery.rating, 2),
                ["irtSamples"] = mastery.samples,
                ["bestGrade"] = mastery.bestGrade,
                ["averageAccuracy"] = Math.Round(avgAcc, 2),
                ["latestSkyLanterns"] = (int?)latest?.details?["skyLanternsReleased"] ?? 0
            };
            return new AgentToolResult
            {
                toolName = "GetLanternDiagnostics",
                data = data,
                summary = $"Lantern Riddles: {runs.Count} runs, IRT theta {mastery.rating:0.00}, avg accuracy {avgAcc * 100f:0}%."
            };
        }

        public static AgentToolResult GetTaiChiDiagnostics(string profileId = null)
        {
            string pid = profileId ?? LocalGameDatabase.ActiveProfile.id;
            var runs = LocalGameDatabase.History("tai_chi", 20, pid);
            var latest = runs.FirstOrDefault();
            var mc = latest?.details?["motionCapture"] as JObject;
            var data = new JObject
            {
                ["runCount"] = runs.Count,
                ["latestCoverage"] = (float?)mc?["trackingCoverage"] ?? -1f,
                ["latestMatchedSteps"] = (int?)mc?["matchedDrills"] ?? 0,
                ["latestLeftKnee"] = (float?)mc?["meanLeftKneeBend"] ?? 0f,
                ["latestRightKnee"] = (float?)mc?["meanRightKneeBend"] ?? 0f
            };
            return new AgentToolResult
            {
                toolName = "GetTaiChiDiagnostics",
                data = data,
                summary = $"Tai Chi: {runs.Count} sessions."
            };
        }

        /// <summary>
        /// Utility-based recommender balancing unvisited heritage experiences,
        /// weakest skill domain, and cardio-vs-mindfulness exercise variety.
        /// </summary>
        public static AgentToolResult RecommendNextGame(string profileId = null)
        {
            string pid = profileId ?? LocalGameDatabase.ActiveProfile.id;
            var overview = GetPlayerOverview(pid).data;
            var dragon = GetDragonBoatDiagnostics(pid).data;
            var lantern = GetLanternDiagnostics(pid).data;
            var taiChi = GetTaiChiDiagnostics(pid).data;

            int dbCount = (int)overview["dragonBoatSessions"];
            int lrCount = (int)overview["lanternSessions"];
            int tcCount = (int)overview["taiChiSessions"];

            // Utility scoring: novelty bonus + mastery gap bonus
            float uDragon = (dbCount == 0 ? 1.0f : 0.45f) + (4 - (int)dragon["unlockedStage"]) * 0.10f;
            float uLantern = (lrCount == 0 ? 0.95f : 0.40f) + (1f - (float)lantern["averageAccuracy"]) * 0.35f;
            float uTaiChi = (tcCount == 0 ? 0.90f : 0.42f) + ((float)taiChi["latestCoverage"] < 0f ? 0.15f : 0.05f);

            string best = "dragonboat";
            float top = uDragon;
            string reasonEn = "Dragon Boat offers high-energy hydrodynamic cardio and river stage unlocks.";
            string reasonZh = "赛龙舟兼具高强度有氧划桨与五条河道水文挑战，最适合激活节奏与体能。";

            if (uLantern > top)
            {
                best = "lantern_riddle";
                top = uLantern;
                reasonEn = "Lantern Riddles builds your Malaysian Chinese heritage codex with adaptive IRT difficulty.";
                reasonZh = "元宵猜灯谜可通过 IRT 自适应题库拓展南洋中华文化图鉴并放飞祈福孔明灯。";
            }
            if (uTaiChi > top)
            {
                best = "tai_chi";
                top = uTaiChi;
                reasonEn = "Tai Chi balances high-intensity exercise with mindful balance and webcam footwork tracking.";
                reasonZh = "太极练习可平衡有氧强度，配合摄像头步法追踪锤炼下盘稳定与身心舒展。";
            }

            return new AgentToolResult
            {
                toolName = "RecommendNextGame",
                data = new JObject
                {
                    ["gameId"] = best,
                    ["utility"] = Math.Round(top, 2),
                    ["reasonEn"] = reasonEn,
                    ["reasonZh"] = reasonZh
                },
                summary = $"Recommended: {best} (utility {top:0.00})"
            };
        }
    }
}
