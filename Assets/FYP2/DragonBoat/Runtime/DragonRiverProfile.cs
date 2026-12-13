using System;

namespace FYP2.Dragon
{
    [Serializable]
    public struct RiverCurrentZone
    {
        public float startMetres;
        public float endMetres;
        public float speedDeltaMs; // positive = tailwind/boost current, negative = headwind/eddy
        public string labelEn;
        public string labelZh;

        public RiverCurrentZone(float start, float end, float delta, string en, string zh)
        {
            startMetres = start;
            endMetres = end;
            speedDeltaMs = delta;
            labelEn = en;
            labelZh = zh;
        }
    }

    [Serializable]
    public sealed class DragonRiverProfile
    {
        public int stageIndex;
        public string hydroTagEn;
        public string hydroTagZh;
        public float waveAmplitude;      // Primary Gerstner amplitude (m)
        public float waveLength;         // Primary wavelength (m)
        public float waveSpeed;          // Phase speed (m/s)
        public float formDragCoeff;      // Quadratic hydrodynamic Cd*A proxy
        public float viscousDragCoeff;   // Linear viscous drag proxy
        public float baseCurrentMs;      // Ambient river flow (+X assists, -X resists)
        public RiverCurrentZone[] zones;

        public static readonly DragonRiverProfile[] Profiles =
        {
            // 0: Sarawak River (Malaysia) — calm sheltered estuary, gentle boost channel
            new DragonRiverProfile
            {
                stageIndex = 0,
                hydroTagEn = "Calm Estuary · Gentle Tailwind",
                hydroTagZh = "平缓河口 · 轻柔顺流",
                waveAmplitude = 0.032f, waveLength = 11.5f, waveSpeed = 1.6f,
                formDragCoeff = 9.5f, viscousDragCoeff = 18f, baseCurrentMs = 0.06f,
                zones = new[]
                {
                    new RiverCurrentZone(55f, 95f, +0.28f, "BOOST CURRENT", "顺流加速带"),
                    new RiverCurrentZone(130f, 160f, +0.22f, "FINAL CHANNEL", "冲刺顺流")
                }
            },
            // 1: Pearl River (China) — rolling tidal swells + mid-river boost
            new DragonRiverProfile
            {
                stageIndex = 1,
                hydroTagEn = "Tidal Swells · Mid-Course Current",
                hydroTagZh = "珠江潮涌 · 中段激流",
                waveAmplitude = 0.052f, waveLength = 9.8f, waveSpeed = 2.0f,
                formDragCoeff = 10.5f, viscousDragCoeff = 20f, baseCurrentMs = 0.02f,
                zones = new[]
                {
                    new RiverCurrentZone(60f, 105f, +0.34f, "TIDAL SURGE", "潮汐顺流"),
                    new RiverCurrentZone(135f, 165f, -0.16f, "CROSS EDDY", "横流漩涡")
                }
            },
            // 2: Yarra River (Australia) — brisk breeze + alternating eddies & chutes
            new DragonRiverProfile
            {
                stageIndex = 2,
                hydroTagEn = "Brisk Chop · Alternating Eddies",
                hydroTagZh = "微风碎浪 · 交替流道",
                waveAmplitude = 0.065f, waveLength = 8.4f, waveSpeed = 2.3f,
                formDragCoeff = 11.2f, viscousDragCoeff = 21f, baseCurrentMs = -0.02f,
                zones = new[]
                {
                    new RiverCurrentZone(45f, 80f, -0.18f, "HEADWIND CHOP", "逆风碎浪"),
                    new RiverCurrentZone(105f, 155f, +0.36f, "SLIPSTREAM CHUTE", "高速顺流道"),
                    new RiverCurrentZone(190f, 225f, +0.25f, "HARBOUR SPRINT", "港湾加速带")
                }
            },
            // 3: Mekong River (Vietnam) — strong river swells + powerful delta rapids
            new DragonRiverProfile
            {
                stageIndex = 3,
                hydroTagEn = "Delta Rapids · Strong Current",
                hydroTagZh = "三角洲急流 · 大浪竞渡",
                waveAmplitude = 0.082f, waveLength = 7.6f, waveSpeed = 2.6f,
                formDragCoeff = 12.0f, viscousDragCoeff = 22f, baseCurrentMs = 0.04f,
                zones = new[]
                {
                    new RiverCurrentZone(50f, 95f, +0.42f, "DELTA RAPIDS", "三角洲激流"),
                    new RiverCurrentZone(125f, 165f, -0.24f, "BACKWATER EDDY", "回水涡流"),
                    new RiverCurrentZone(200f, 248f, +0.38f, "MONSOON PUSH", "季风助推流")
                }
            },
            // 4: River Thames (London) — challenging tidal chop + headwind test
            new DragonRiverProfile
            {
                stageIndex = 4,
                hydroTagEn = "Championship Tide · Headwind Sprint",
                hydroTagZh = "泰晤士强潮 · 冠军逆风道",
                waveAmplitude = 0.095f, waveLength = 7.0f, waveSpeed = 2.9f,
                formDragCoeff = 12.8f, viscousDragCoeff = 24f, baseCurrentMs = -0.05f,
                zones = new[]
                {
                    new RiverCurrentZone(55f, 100f, -0.22f, "THAMES HEADTIDE", "逆潮阻力区"),
                    new RiverCurrentZone(130f, 185f, +0.40f, "BRIDGE SLIPSTREAM", "拱桥顺流带"),
                    new RiverCurrentZone(220f, 275f, +0.32f, "CHAMPION SPRINT", "冠军冲刺流")
                }
            }
        };

        public static DragonRiverProfile ForStage(int index)
        {
            if (index < 0) index = 0;
            if (index >= Profiles.Length) index = Profiles.Length - 1;
            return Profiles[index];
        }
    }
}
