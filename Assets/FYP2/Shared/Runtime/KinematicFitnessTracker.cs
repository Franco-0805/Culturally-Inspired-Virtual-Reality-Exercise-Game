using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.Shared
{
    public enum FitnessActivity
    {
        HubExploring,
        LanternWalking,
        TaiChi,
        DragonBoatDrumming,
        DragonBoatRowing
    }

    /// <summary>
    /// Real-time 6-DoF kinematic energy expenditure and Ainsworth MET calorie estimator (FR-04).
    /// Pure C# domain model decoupled from MonoBehaviour for deterministic Edit Mode testing.
    /// </summary>
    public sealed class KinematicFitnessTracker
    {
        public const float DefaultBodyMassKg = 68f;
        const float MinMet = 1.5f;
        const float MaxMet = 11.5f;
        const float MaxSampleDt = 0.5f;
        const float MaxLimbSpeedMs = 6.5f;
        const float MaxHeadSpeedMs = 3.5f;
        const float EffectiveArmMassKg = 3.6f; // ~5.3% of 68kg average upper-limb effective inertial mass

        readonly FitnessActivity activity;
        readonly float bodyMassKg;
        Vector3 prevHead, prevLeft, prevRight;
        bool hasSample;
        float smoothedLimbSpeed;
        float smoothedMet;

        public float TotalKcal { get; private set; }
        public float ActiveSeconds { get; private set; }
        public float TotalWorkJoules { get; private set; }
        public float CurrentMet => smoothedMet;
        public float PeakMet { get; private set; }
        public float Intensity01 => Mathf.Clamp01((smoothedMet - MinMet) / (MaxMet - MinMet));
        public float BodyMassKg => bodyMassKg;
        public FitnessActivity Activity => activity;

        public KinematicFitnessTracker(FitnessActivity activityType, float massKg = DefaultBodyMassKg)
        {
            activity = activityType;
            bodyMassKg = float.IsNaN(massKg) || float.IsInfinity(massKg) ? DefaultBodyMassKg : Mathf.Clamp(massKg, 35f, 160f);
            smoothedMet = BaseMet(activity);
            PeakMet = smoothedMet;
        }

        public static float BaseMet(FitnessActivity type)
        {
            switch (type)
            {
                case FitnessActivity.DragonBoatRowing: return 5.8f;
                case FitnessActivity.DragonBoatDrumming: return 4.0f;
                case FitnessActivity.TaiChi: return 3.0f;
                case FitnessActivity.LanternWalking: return 2.5f;
                default: return 2.1f;
            }
        }

        public void Reset()
        {
            hasSample = false;
            smoothedLimbSpeed = 0f;
            smoothedMet = BaseMet(activity);
            PeakMet = smoothedMet;
            TotalKcal = 0f;
            ActiveSeconds = 0f;
            TotalWorkJoules = 0f;
        }

        /// <summary>
        /// Advances energy and calorie integration by one tracking frame.
        /// Formula: kcal/min = (MET_eff * 3.5 * massKg) / 200 (Ainsworth Compendium).
        /// </summary>
        public void Sample(float dt, Vector3 headPos, Vector3 leftHandPos, Vector3 rightHandPos, float cadenceHz = 0f, bool active = true)
        {
            if (dt <= 1e-5f || dt > MaxSampleDt || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (!IsFinite(headPos) || !IsFinite(leftHandPos) || !IsFinite(rightHandPos)) return;
            if (float.IsNaN(cadenceHz) || float.IsInfinity(cadenceHz)) cadenceHz = 0f;
            cadenceHz = Mathf.Clamp(cadenceHz, 0f, 5f);

            if (!hasSample)
            {
                prevHead = headPos;
                prevLeft = leftHandPos;
                prevRight = rightHandPos;
                hasSample = true;
                return;
            }

            float vHead = Mathf.Min(MaxHeadSpeedMs, Vector3.Distance(headPos, prevHead) / dt);
            float vLeft = Mathf.Min(MaxLimbSpeedMs, Vector3.Distance(leftHandPos, prevLeft) / dt);
            float vRight = Mathf.Min(MaxLimbSpeedMs, Vector3.Distance(rightHandPos, prevRight) / dt);

            prevHead = headPos;
            prevLeft = leftHandPos;
            prevRight = rightHandPos;

            float meanLimbSpeed = 0.5f * (vLeft + vRight);
            float alpha = 1f - Mathf.Exp(-dt * 4f);
            smoothedLimbSpeed = Mathf.Lerp(smoothedLimbSpeed, meanLimbSpeed, alpha);

            if (!active)
            {
                smoothedMet = Mathf.Lerp(smoothedMet, MinMet, alpha);
                return;
            }

            ActiveSeconds += dt;
            // Mechanical kinetic-power proxy for bilateral upper-limb motion plus trunk translation
            float instantPowerWatts = 0.5f * EffectiveArmMassKg * (vLeft * vLeft + vRight * vRight)
                                      + 0.25f * bodyMassKg * (vHead * vHead) * 0.15f;
            TotalWorkJoules += instantPowerWatts * dt;

            float targetMet = BaseMet(activity)
                              + 1.35f * smoothedLimbSpeed
                              + 0.45f * vHead
                              + 0.55f * cadenceHz;
            targetMet = Mathf.Clamp(targetMet, MinMet, MaxMet);
            smoothedMet = Mathf.Lerp(smoothedMet, targetMet, alpha);
            if (smoothedMet > PeakMet) PeakMet = smoothedMet;

            float kcalPerMinute = (smoothedMet * 3.5f * bodyMassKg) / 200f;
            TotalKcal += kcalPerMinute * (dt / 60f);
        }

        public static float EstimateFallbackKcal(string gameId, float durationSeconds, float massKg = DefaultBodyMassKg)
        {
            if (durationSeconds <= 0f || float.IsNaN(durationSeconds)) return 0f;
            FitnessActivity act = gameId == "dragonboat" ? FitnessActivity.DragonBoatRowing
                : gameId == "tai_chi" ? FitnessActivity.TaiChi
                : gameId == "lantern_riddle" ? FitnessActivity.LanternWalking
                : FitnessActivity.HubExploring;
            float met = BaseMet(act);
            return (met * 3.5f * Mathf.Clamp(massKg, 35f, 160f) / 200f) * (durationSeconds / 60f);
        }

        public JObject ToJson() => new JObject
        {
            ["activity"] = activity.ToString(),
            ["kcal"] = Math.Round(TotalKcal, 2),
            ["activeSeconds"] = Math.Round(ActiveSeconds, 1),
            ["meanMet"] = ActiveSeconds > 0.1f ? Math.Round((TotalKcal * 200.0 * 60.0) / (3.5 * bodyMassKg * ActiveSeconds), 2) : Math.Round(BaseMet(activity), 2),
            ["peakMet"] = Math.Round(PeakMet, 2),
            ["workJoules"] = Math.Round(TotalWorkJoules, 1),
            ["bodyMassKg"] = Math.Round(bodyMassKg, 1)
        };

        static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }
}
