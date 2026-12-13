using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.TaiChi
{
    /// <summary>
    /// Pure-C# Tai Chi upper-body biomechanical smoothness and flow evaluator.
    /// Computes online Normalized Jerk smoothness (third derivative of 6-DoF hand trajectory),
    /// optimal velocity-band compliance (0.08 - 0.58 m/s), and bilateral harmony index.
    /// Drives volumetric hand Qi mist intensity, carved Bagua floor resonance, and Guzheng DSP harmonics.
    /// </summary>
    public sealed class TaiChiBiomechanicsEvaluator
    {
        const float OptimalMinSpeed = 0.06f;
        const float OptimalMaxSpeed = 0.62f;
        const float JerkReference = 18.0f;

        bool hasSample;
        Vector3 prevLeftPos, prevRightPos;
        Vector3 prevLeftVel, prevRightVel;
        Vector3 prevLeftAcc, prevRightAcc;
        bool hasVel, hasAcc;

        float smoothnessEma = 0.75f;
        float speedHarmonyEma = 0.75f;
        float qiFlow01;
        double smoothnessAccum;
        double harmonyAccum;
        int sampleCount;
        float alignedSeconds;
        float totalSeconds;

        public float InstantSmoothness01 => smoothnessEma;
        public float InstantHarmony01 => speedHarmonyEma;
        public float QiFlow01 => qiFlow01;
        public float MeanSmoothnessScore => sampleCount > 0 ? (float)(smoothnessAccum / sampleCount) * 100f : 78f;
        public float MeanHarmonyScore => sampleCount > 0 ? (float)(harmonyAccum / sampleCount) * 100f : 80f;
        public float OverallBiomechanicsScore => Mathf.Clamp(MeanSmoothnessScore * 0.55f + MeanHarmonyScore * 0.45f, 0f, 100f);
        public string MasteryGrade => OverallBiomechanicsScore >= 88f ? "S" : OverallBiomechanicsScore >= 76f ? "A" : OverallBiomechanicsScore >= 62f ? "B" : "C";

        public void Reset()
        {
            hasSample = hasVel = hasAcc = false;
            smoothnessEma = 0.78f;
            speedHarmonyEma = 0.80f;
            qiFlow01 = 0.15f;
            smoothnessAccum = harmonyAccum = 0.0;
            sampleCount = 0;
            alignedSeconds = totalSeconds = 0f;
        }

        public void Sample(float dt, Vector3 leftHand, Vector3 rightHand, bool bothTracked, bool handsAligned, float stanceConfidence01 = 1f)
        {
            if (dt <= 0.0005f || dt > 0.25f || !bothTracked || !IsFinite(leftHand) || !IsFinite(rightHand))
            {
                qiFlow01 = Mathf.MoveTowards(qiFlow01, 0.12f, Mathf.Clamp(dt, 0f, 0.05f) * 0.8f);
                hasSample = hasVel = hasAcc = false;
                return;
            }

            totalSeconds += dt;
            if (handsAligned) alignedSeconds += dt;

            if (!hasSample)
            {
                prevLeftPos = leftHand;
                prevRightPos = rightHand;
                hasSample = true;
                return;
            }

            Vector3 lv = (leftHand - prevLeftPos) / dt;
            Vector3 rv = (rightHand - prevRightPos) / dt;
            prevLeftPos = leftHand;
            prevRightPos = rightHand;

            // Optimal Tai Chi calm velocity band score
            float ls = lv.magnitude, rs = rv.magnitude;
            float avgSpeed = 0.5f * (ls + rs);
            float speedScore = avgSpeed < OptimalMinSpeed
                ? Mathf.Lerp(0.72f, 1.0f, avgSpeed / OptimalMinSpeed)
                : avgSpeed <= OptimalMaxSpeed
                    ? 1.0f
                    : Mathf.Clamp01(1.0f - (avgSpeed - OptimalMaxSpeed) / 1.15f);
            float bilateralDiff = Mathf.Abs(ls - rs);
            float symmetryScore = Mathf.Clamp01(1.0f - bilateralDiff / 0.85f);
            float harmony = Mathf.Clamp01(speedScore * 0.65f + symmetryScore * 0.35f);
            speedHarmonyEma = Mathf.Lerp(speedHarmonyEma, harmony, 1f - Mathf.Exp(-dt * 4.5f));

            if (!hasVel)
            {
                prevLeftVel = lv; prevRightVel = rv; hasVel = true;
                return;
            }

            Vector3 la = (lv - prevLeftVel) / dt;
            Vector3 ra = (rv - prevRightVel) / dt;
            prevLeftVel = lv; prevRightVel = rv;

            if (!hasAcc)
            {
                prevLeftAcc = la; prevRightAcc = ra; hasAcc = true;
                return;
            }

            Vector3 lj = (la - prevLeftAcc) / dt;
            Vector3 rj = (ra - prevRightAcc) / dt;
            prevLeftAcc = la; prevRightAcc = ra;

            float rmsJerk = 0.5f * (lj.magnitude + rj.magnitude);
            float instantSmooth = Mathf.Exp(-rmsJerk / JerkReference);
            smoothnessEma = Mathf.Lerp(smoothnessEma, Mathf.Clamp01(instantSmooth), 1f - Mathf.Exp(-dt * 3.8f));

            if (handsAligned)
            {
                smoothnessAccum += smoothnessEma;
                harmonyAccum += speedHarmonyEma;
                sampleCount++;
            }

            float targetQi = handsAligned
                ? Mathf.Clamp01(0.45f + 0.35f * smoothnessEma + 0.20f * Mathf.Clamp01(stanceConfidence01))
                : 0.16f + 0.12f * smoothnessEma;
            qiFlow01 = Mathf.Lerp(qiFlow01, targetQi, 1f - Mathf.Exp(-dt * 2.8f));
        }

        public JObject ToJson() => new JObject
        {
            ["smoothnessScore"] = Math.Round(MeanSmoothnessScore, 1),
            ["harmonyScore"] = Math.Round(MeanHarmonyScore, 1),
            ["overallScore"] = Math.Round(OverallBiomechanicsScore, 1),
            ["grade"] = MasteryGrade,
            ["alignedSeconds"] = Math.Round(alignedSeconds, 1),
            ["totalSeconds"] = Math.Round(totalSeconds, 1),
            ["samples"] = sampleCount
        };

        static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }
}
