using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.Lantern
{
    [Serializable]
    public sealed class RiddleBankEntry
    {
        public string id;
        public string category;
        public float difficulty; // Calibrated 1PL IRT difficulty b in [-2, +2]
        public string questionEn;
        public string questionZh;
        public string[] answersEn;
        public string[] answersZh;
        public int correctAnswer;
        public string[] hintsEn;
        public string[] hintsZh;
        public string factEn;
        public string factZh;

        public LanternRiddle ToRuntimeRiddle()
        {
            var r = ScriptableObject.CreateInstance<LanternRiddle>();
            r.riddleId = id;
            r.question = new LocalizedText(questionEn ?? "", questionZh ?? questionEn ?? "");
            r.answers = new LocalizedText[3];
            for (int i = 0; i < 3; i++)
            {
                string en = answersEn != null && i < answersEn.Length ? answersEn[i] : "";
                string zh = answersZh != null && i < answersZh.Length ? answersZh[i] : en;
                r.answers[i] = new LocalizedText(en, zh);
            }
            r.correctAnswer = Mathf.Clamp(correctAnswer, 0, 2);
            r.fact = new LocalizedText(factEn ?? "", factZh ?? factEn ?? "");
            return r;
        }
    }

    public static class LanternRiddleBank
    {
        public static string DefaultJsonPath => Path.Combine(Application.streamingAssetsPath, "LanternRiddles", "riddle_bank.json");

        public static List<RiddleBankEntry> Load(string customPath = null)
        {
            string path = string.IsNullOrEmpty(customPath) ? DefaultJsonPath : customPath;
            try
            {
                if (!File.Exists(path)) return new List<RiddleBankEntry>();
                var root = JObject.Parse(File.ReadAllText(path));
                var arr = root["riddles"] as JArray;
                if (arr == null) return new List<RiddleBankEntry>();
                var list = arr.ToObject<List<RiddleBankEntry>>() ?? new List<RiddleBankEntry>();
                return list.Where(e => e != null && !string.IsNullOrWhiteSpace(e.id) &&
                    e.answersEn != null && e.answersEn.Length == 3 &&
                    e.correctAnswer >= 0 && e.correctAnswer <= 2).ToList();
            }
            catch
            {
                return new List<RiddleBankEntry>();
            }
        }
    }

    /// <summary>
    /// Online 1PL Item Response Theory (Rasch) Adaptive Difficulty & Socratic Scoring Engine.
    /// Models P(correct | theta, b) = 1 / (1 + exp(-(theta - b))) and selects maximum Fisher Information
    /// items I(theta, b) = P*(1-P) with category diversity and non-repeat filtering.
    /// </summary>
    public sealed class LanternAdaptiveEngine
    {
        public const float MinTheta = -3.0f;
        public const float MaxTheta = 3.0f;
        public const float LearningRate = 0.55f;

        public float Theta { get; private set; }
        public int AnsweredCount { get; private set; }
        public int FirstTryCorrectCount { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int TotalHintsUsed { get; private set; }
        public int TotalPoints { get; private set; }
        public float ComboMultiplier => Mathf.Clamp(1.0f + Streak * 0.25f, 1.0f, 3.0f);
        public string MasteryGrade => Theta >= 1.15f ? "S" : Theta >= 0.35f ? "A" : Theta >= -0.45f ? "B" : "C";

        readonly HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public LanternAdaptiveEngine(float initialTheta = 0f)
        {
            Theta = float.IsNaN(initialTheta) || float.IsInfinity(initialTheta) ? 0f : Mathf.Clamp(initialTheta, MinTheta, MaxTheta);
        }

        public void Reset(float initialTheta = 0f)
        {
            Theta = float.IsNaN(initialTheta) || float.IsInfinity(initialTheta) ? 0f : Mathf.Clamp(initialTheta, MinTheta, MaxTheta);
            AnsweredCount = FirstTryCorrectCount = Streak = BestStreak = TotalHintsUsed = TotalPoints = 0;
            seenIds.Clear();
        }

        /// <summary>1PL IRT Rasch probability of a correct response.</summary>
        public static float Probability(float theta, float difficultyB)
        {
            float z = Mathf.Clamp(theta - difficultyB, -12f, 12f);
            return 1f / (1f + Mathf.Exp(-z));
        }

        /// <summary>Fisher Information I(theta, b) = P * (1 - P), maximized when b == theta.</summary>
        public static float FisherInformation(float theta, float difficultyB)
        {
            float p = Probability(theta, difficultyB);
            return p * (1f - p);
        }

        /// <summary>Hint score multiplier: 0 hints = 1.00, 1 = 0.85, 2 = 0.70, 3 = 0.50.</summary>
        public static float HintMultiplier(int hintsUsed)
        {
            if (hintsUsed <= 0) return 1.0f;
            if (hintsUsed == 1) return 0.85f;
            if (hintsUsed == 2) return 0.70f;
            return 0.50f;
        }

        public int RecordResponse(string riddleId, float difficultyB, bool firstTryCorrect, int hintsUsed)
        {
            if (!string.IsNullOrEmpty(riddleId)) seenIds.Add(riddleId);
            hintsUsed = Mathf.Clamp(hintsUsed, 0, 3);
            AnsweredCount++;
            TotalHintsUsed += hintsUsed;

            if (firstTryCorrect)
            {
                FirstTryCorrectCount++;
                Streak++;
                if (Streak > BestStreak) BestStreak = Streak;
            }
            else
            {
                Streak = 0;
            }

            // Effective observation discounted by hint reliance so ability reflects independent mastery
            float observedY = firstTryCorrect ? Mathf.Max(0.25f, 1f - 0.18f * hintsUsed) : 0f;
            float expectedP = Probability(Theta, difficultyB);
            // Adaptive step decay stabilizes estimate as more items are observed
            float eta = LearningRate / Mathf.Sqrt(1f + 0.12f * AnsweredCount);
            Theta = Mathf.Clamp(Theta + eta * (observedY - expectedP), MinTheta, MaxTheta);

            float difficultyBonus = Mathf.Lerp(0.85f, 1.45f, Mathf.InverseLerp(-1.8f, 1.8f, difficultyB));
            float attemptMul = firstTryCorrect ? 1.0f : 0.55f;
            int earned = Mathf.RoundToInt(100f * difficultyBonus * HintMultiplier(hintsUsed) * attemptMul * ComboMultiplier);
            TotalPoints += earned;
            return earned;
        }

        /// <summary>
        /// Picks up to <paramref name="count"/> unseen riddles maximizing Fisher Information
        /// around current <see cref="Theta"/> while promoting distinct cultural categories.
        /// </summary>
        public List<RiddleBankEntry> SelectNextBatch(IReadOnlyList<RiddleBankEntry> pool, int count, ISet<string> externalSeen = null)
        {
            var chosen = new List<RiddleBankEntry>();
            if (pool == null || pool.Count == 0 || count <= 0) return chosen;

            var candidates = pool.Where(e => e != null && !seenIds.Contains(e.id) && (externalSeen == null || !externalSeen.Contains(e.id))).ToList();
            if (candidates.Count < count)
                candidates = pool.Where(e => e != null && !seenIds.Contains(e.id)).ToList();
            if (candidates.Count < count)
                candidates = pool.Where(e => e != null).ToList();

            var usedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int k = 0; k < count && candidates.Count > 0; k++)
            {
                RiddleBankEntry best = null;
                float bestScore = float.NegativeInfinity;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var item = candidates[i];
                    float info = FisherInformation(Theta, item.difficulty); // [0..0.25]
                    float diversityBonus = !string.IsNullOrEmpty(item.category) && !usedCategories.Contains(item.category) ? 0.04f : 0f;
                    float score = info + diversityBonus;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = item;
                    }
                }
                if (best == null) break;
                chosen.Add(best);
                seenIds.Add(best.id);
                if (!string.IsNullOrEmpty(best.category)) usedCategories.Add(best.category);
                candidates.Remove(best);
            }
            return chosen;
        }

        public JObject ToJson() => new JObject
        {
            ["theta"] = Math.Round(Theta, 3),
            ["answered"] = AnsweredCount,
            ["firstTryCorrect"] = FirstTryCorrectCount,
            ["bestStreak"] = BestStreak,
            ["hintsUsed"] = TotalHintsUsed,
            ["totalPoints"] = TotalPoints,
            ["masteryGrade"] = MasteryGrade
        };
    }
}
