using System;
using UnityEngine;

namespace FYP2.Dragon
{
    public struct BuoyancySolution
    {
        public float heaveForceNewtons;
        public float meanWaveOffsetMetres;
        public float pitchDegrees;
        public float rollDegrees;
    }

    /// <summary>
    /// Pure-C# analytical fluid dynamics engine for Dragon Boat Racing:
    /// - 3-component Gerstner wave heightfield
    /// - 4-point hull buoyancy (bow, stern, port, starboard) with VR comfort clamping (NFR-04)
    /// - Quadratic form drag + linear viscous drag
    /// - Blade immersion depth & angle-of-attack hydrodynamic propulsion
    /// - Parameterized river current zones
    /// </summary>
    public static class DragonHydrodynamics
    {
        public const float WaterDensity = 1000f; // kg/m^3
        public const float ComfortMaxPitchDeg = 3.0f;
        public const float ComfortMaxRollDeg = 2.0f;
        public const float RealisticMaxPitchDeg = 6.5f;
        public const float RealisticMaxRollDeg = 4.2f;

        /// <summary>
        /// Evaluates a 3-component directional Gerstner wave surface offset (metres) around nominal water plane.
        /// </summary>
        public static float SampleWaveHeight(float worldX, float worldZ, float timeSeconds, DragonRiverProfile profile)
        {
            if (profile == null) return 0f;
            float amp = Math.Max(0f, profile.waveAmplitude);
            float wl = Math.Max(2f, profile.waveLength);
            float spd = profile.waveSpeed;

            float k1 = 2f * Mathf.PI / wl;
            float w1 = k1 * spd;
            float h1 = amp * Mathf.Sin(k1 * (worldX * 0.94f + worldZ * 0.34f) - w1 * timeSeconds);

            float k2 = 2f * Mathf.PI / (wl * 0.58f);
            float w2 = k2 * (spd * 1.18f);
            float h2 = (amp * 0.42f) * Mathf.Sin(k2 * (worldX * 0.72f - worldZ * 0.69f) - w2 * timeSeconds + 1.3f);

            float k3 = 2f * Mathf.PI / (wl * 0.31f);
            float w3 = k3 * (spd * 0.85f);
            float h3 = (amp * 0.18f) * Mathf.Sin(k3 * (worldX * 0.35f + worldZ * 0.93f) - w3 * timeSeconds + 2.7f);

            return h1 + h2 + h3;
        }

        /// <summary>
        /// Samples local river current speed along +X (m/s), returning the active zone label if inside a current feature.
        /// </summary>
        public static float SampleCurrentVelocity(float distanceMetres, DragonRiverProfile profile, out RiverCurrentZone? activeZone)
        {
            activeZone = null;
            if (profile == null) return 0f;
            float flow = profile.baseCurrentMs;
            if (profile.zones == null) return flow;

            for (int i = 0; i < profile.zones.Length; i++)
            {
                var z = profile.zones[i];
                if (distanceMetres < z.startMetres || distanceMetres > z.endMetres) continue;
                float span = Math.Max(1f, z.endMetres - z.startMetres);
                float u = (distanceMetres - z.startMetres) / span;
                // Smooth ramp-in and ramp-out over first/last 15% of the zone
                float env = u < 0.15f ? Smooth01(u / 0.15f) : u > 0.85f ? Smooth01((1f - u) / 0.15f) : 1f;
                flow += z.speedDeltaMs * env;
                activeZone = z;
                break;
            }
            return flow;
        }

        /// <summary>
        /// 4-point hull buoyancy (bow, stern, port, starboard) producing vertical heave force
        /// and VR-comfort-clamped pitch & roll angles.
        /// </summary>
        public static BuoyancySolution EvaluateFourPointBuoyancy(
            Vector3 hullPos, float nominalPivotY, float verticalVelocity,
            float springK, float dampingC, float timeSeconds, DragonRiverProfile profile,
            bool comfortMode = true, float halfLengthM = 4.6f, float halfBeamM = 0.68f)
        {
            float hBow = SampleWaveHeight(hullPos.x + halfLengthM, hullPos.z, timeSeconds, profile);
            float hStern = SampleWaveHeight(hullPos.x - halfLengthM, hullPos.z, timeSeconds, profile);
            float hPort = SampleWaveHeight(hullPos.x, hullPos.z + halfBeamM, timeSeconds, profile);
            float hStarboard = SampleWaveHeight(hullPos.x, hullPos.z - halfBeamM, timeSeconds, profile);

            float meanOffset = 0.25f * (hBow + hStern + hPort + hStarboard);
            float targetY = nominalPivotY + meanOffset;
            float error = targetY - hullPos.y;
            float heaveForce = error * springK - verticalVelocity * dampingC;

            // Pitch (+ = bow lifts around +Z in boat +X-forward coordinates)
            float rawPitchDeg = Mathf.Atan2(hBow - hStern, 2f * halfLengthM) * Mathf.Rad2Deg * 2.2f;
            // Roll (+ = port lifts around +X forward axis)
            float rawRollDeg = Mathf.Atan2(hPort - hStarboard, 2f * halfBeamM) * Mathf.Rad2Deg * 1.4f;

            float maxPitch = comfortMode ? ComfortMaxPitchDeg : RealisticMaxPitchDeg;
            float maxRoll = comfortMode ? ComfortMaxRollDeg : RealisticMaxRollDeg;

            return new BuoyancySolution
            {
                heaveForceNewtons = float.IsNaN(heaveForce) ? 0f : heaveForce,
                meanWaveOffsetMetres = meanOffset,
                pitchDegrees = Mathf.Clamp(rawPitchDeg, -maxPitch, maxPitch),
                rollDegrees = Mathf.Clamp(rawRollDeg, -maxRoll, maxRoll)
            };
        }

        /// <summary>
        /// Combined quadratic hydrodynamic form drag + linear viscous hull drag opposing motion relative to water.
        /// F_drag = -(CdA_eff * v_rel * |v_rel| + c_visc * v_rel).
        /// </summary>
        public static float ComputeDragForce(float boatSpeedX, float currentSpeedX, DragonRiverProfile profile)
        {
            if (profile == null) return 0f;
            float vRel = boatSpeedX - currentSpeedX;
            float quad = profile.formDragCoeff * vRel * Mathf.Abs(vRel);
            float visc = profile.viscousDragCoeff * vRel;
            return -(quad + visc);
        }

        /// <summary>
        /// Hydrodynamic paddle blade thrust factoring immersion depth, blade orientation (angle of attack),
        /// non-linear pull velocity, combo resonance, and Dragon Surge fever bonus.
        /// </summary>
        public static float ComputeBladeThrust(
            float pullSpeedMs, float minPullSpeed, float maxPullSpeed, float baseForcePerPull,
            float immersionDepthMetres, float bladeFaceAlignment01, float comboMultiplier, bool dragonSurgeActive,
            out float efficiency01)
        {
            if (pullSpeedMs < minPullSpeed || float.IsNaN(pullSpeedMs))
            {
                efficiency01 = 0f;
                return 0f;
            }

            float effectivePull = Mathf.Clamp(pullSpeedMs, minPullSpeed, maxPullSpeed) - minPullSpeed;
            // Immersion factor: shallow skimming (<0.05m) gives reduced catch; >=0.28m gives full catch
            float immersionFactor = Mathf.Lerp(0.55f, 1.08f, Mathf.Clamp01(immersionDepthMetres / 0.28f));
            // Angle of attack: blade face perpendicular to pull gives maximum catch; feathered edge loses bite
            float aoaFactor = Mathf.Lerp(0.62f, 1.05f, Mathf.Clamp01(bladeFaceAlignment01));
            float surgeFactor = dragonSurgeActive ? 1.20f : 1.0f;

            efficiency01 = Mathf.Clamp01(0.5f * Mathf.Clamp01(immersionDepthMetres / 0.28f) + 0.5f * Mathf.Clamp01(bladeFaceAlignment01));
            // Quadratic-blended pull response keeps low pulls responsive while rewarding committed strokes
            float speedCurve = effectivePull * (0.85f + 0.12f * Mathf.Min(effectivePull, 2.5f));
            return speedCurve * baseForcePerPull * immersionFactor * aoaFactor * Math.Max(0.1f, comboMultiplier) * surgeFactor;
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
