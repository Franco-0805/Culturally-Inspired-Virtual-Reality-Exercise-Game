using System;
using UnityEngine;

namespace FYP2.Dragon
{
    public enum RivalTacticState { Steady, Draft, Surge, FinalKick }

    /// <summary>
    /// Tactical 4-state AI controller with stamina budget and river-current awareness for Dragon Boat rivals.
    /// Deterministic pure-C# model for reproducible testing and exciting, neck-and-neck races.
    /// </summary>
    public sealed class DragonRivalAI
    {
        public int LaneIndex { get; }
        public float SkillFactor { get; }
        public RivalTacticState State { get; private set; } = RivalTacticState.Steady;
        public float Stamina { get; private set; } = 1f;
        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float FinishTime { get; private set; }

        readonly float phaseSeed;

        public DragonRivalAI(int laneIndex)
        {
            LaneIndex = laneIndex;
            // Spread across 5 boats: slower boats (0.78..0.88) to competitive leaders (0.96..1.10)
            SkillFactor = 0.79f + laneIndex * 0.075f;
            phaseSeed = 1.1f + laneIndex * 1.37f;
        }

        public void Reset()
        {
            State = RivalTacticState.Steady;
            Stamina = 1f;
            Distance = 0f;
            Speed = 0f;
            FinishTime = 0f;
        }

        public float Step(float dt, float clockSeconds, float courseLength, float stageBaseSpeed, float playerDistance, DragonRiverProfile profile)
        {
            if (dt <= 0f || float.IsNaN(dt) || Distance >= courseLength) return Distance;
            float progress = Mathf.Clamp01(Distance / Math.Max(1f, courseLength));
            float gapToPlayer = playerDistance - Distance; // >0 means player is ahead

            // Tactical state transitions
            if (progress >= 0.76f && Stamina > 0.12f)
                State = RivalTacticState.FinalKick;
            else if (gapToPlayer > 6.5f && Stamina > 0.35f)
                State = RivalTacticState.Surge;
            else if (gapToPlayer < -9.0f && Stamina < 0.85f)
                State = RivalTacticState.Draft;
            else if (State == RivalTacticState.Surge && (gapToPlayer < 1.5f || Stamina < 0.22f))
                State = RivalTacticState.Steady;
            else if (State == RivalTacticState.Draft && (gapToPlayer > -3.0f || Stamina > 0.92f))
                State = RivalTacticState.Steady;

            float tacticMul;
            switch (State)
            {
                case RivalTacticState.Draft:
                    tacticMul = 0.93f;
                    Stamina = Mathf.Min(1f, Stamina + dt * 0.045f);
                    break;
                case RivalTacticState.Surge:
                    tacticMul = 1.10f;
                    Stamina = Mathf.Max(0f, Stamina - dt * 0.065f);
                    break;
                case RivalTacticState.FinalKick:
                    tacticMul = 1.14f;
                    Stamina = Mathf.Max(0f, Stamina - dt * 0.055f);
                    break;
                default:
                    tacticMul = 1.00f;
                    Stamina = Mathf.Min(1f, Stamina + dt * 0.015f);
                    break;
            }

            float currentFlow = DragonHydrodynamics.SampleCurrentVelocity(Distance, profile, out _);
            float cadenceWave = 1f + 0.045f * Mathf.Sin(clockSeconds * 0.55f + phaseSeed);
            float targetSpeed = Mathf.Max(0.9f, stageBaseSpeed * SkillFactor * tacticMul * cadenceWave + currentFlow * 0.55f);
            Speed = Mathf.MoveTowards(Speed <= 0.01f ? targetSpeed * 0.6f : Speed, targetSpeed, dt * 1.4f);

            Distance = Mathf.Min(courseLength, Distance + Speed * dt);
            if (Distance >= courseLength && FinishTime <= 0f) FinishTime = clockSeconds;
            return Distance;
        }
    }
}
