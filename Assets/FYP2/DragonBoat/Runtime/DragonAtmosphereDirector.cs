using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Dragon
{
    /// <summary>
    /// Bright, natural, HDR-balanced atmospheric lighting and Poly Haven 2K Pure-Sky HDRI
    /// director for the 5 Dragon Boat championship rivers.
    /// Guarantees crisp reflections, vibrant clear water, and zero muddy/dim discoloration.
    /// </summary>
    public sealed class DragonAtmosphereDirector : MonoBehaviour
    {
        struct RiverLighting
        {
            public int skySlot; // 0 = Bright Partly Cloudy Day, 1 = Crisp Morning, 2 = Vibrant Clean Dusk
            public float skyExposure;
            public float skyRotation;
            public Color sunColor;
            public float sunIntensity;
            public Vector3 sunEuler;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public Color fogColor;
            public float fogStart;
            public float fogEnd;
        }

        static readonly RiverLighting[] Presets =
        {
            // 0. Sarawak River — Bright Crystal-Clear Equatorial Daylight
            new RiverLighting
            {
                skySlot = 0, skyExposure = 1.18f, skyRotation = 42f,
                sunColor = new Color(1.00f, 0.97f, 0.90f), sunIntensity = 1.40f, sunEuler = new Vector3(38f, 52f, 0f),
                ambientSky = new Color(0.62f, 0.78f, 0.94f), ambientEquator = new Color(0.58f, 0.68f, 0.70f), ambientGround = new Color(0.28f, 0.34f, 0.28f),
                fogColor = new Color(0.74f, 0.85f, 0.94f), fogStart = 185f, fogEnd = 620f
            },
            // 1. Pearl River — Clean Luminous Rose-Azure Twilight (HDR-calibrated exposure 0.38 for qwantani_dusk_2 p90=2.4)
            new RiverLighting
            {
                skySlot = 2, skyExposure = 0.38f, skyRotation = 115f,
                sunColor = new Color(1.00f, 0.86f, 0.72f), sunIntensity = 1.22f, sunEuler = new Vector3(22f, 74f, 0f),
                ambientSky = new Color(0.52f, 0.58f, 0.78f), ambientEquator = new Color(0.66f, 0.56f, 0.60f), ambientGround = new Color(0.26f, 0.26f, 0.30f),
                fogColor = new Color(0.68f, 0.66f, 0.78f), fogStart = 170f, fogEnd = 560f
            },
            // 2. Yarra River — Crisp Melbourne Morning Blue
            new RiverLighting
            {
                skySlot = 1, skyExposure = 1.22f, skyRotation = 18f,
                sunColor = new Color(1.00f, 0.98f, 0.92f), sunIntensity = 1.44f, sunEuler = new Vector3(34f, 60f, 0f),
                ambientSky = new Color(0.64f, 0.82f, 0.96f), ambientEquator = new Color(0.64f, 0.74f, 0.76f), ambientGround = new Color(0.30f, 0.36f, 0.30f),
                fogColor = new Color(0.78f, 0.88f, 0.95f), fogStart = 195f, fogEnd = 640f
            },
            // 3. Mekong River — Fresh Emerald Sunrise Mist
            new RiverLighting
            {
                skySlot = 1, skyExposure = 1.16f, skyRotation = 195f,
                sunColor = new Color(1.00f, 0.95f, 0.84f), sunIntensity = 1.36f, sunEuler = new Vector3(28f, 68f, 0f),
                ambientSky = new Color(0.58f, 0.78f, 0.82f), ambientEquator = new Color(0.64f, 0.74f, 0.66f), ambientGround = new Color(0.28f, 0.35f, 0.26f),
                fogColor = new Color(0.74f, 0.86f, 0.84f), fogStart = 165f, fogEnd = 560f
            },
            // 4. River Thames — Crisp Golden-Blue Late Afternoon
            new RiverLighting
            {
                skySlot = 2, skyExposure = 0.44f, skyRotation = 250f,
                sunColor = new Color(1.00f, 0.92f, 0.80f), sunIntensity = 1.30f, sunEuler = new Vector3(26f, 78f, 0f),
                ambientSky = new Color(0.56f, 0.66f, 0.84f), ambientEquator = new Color(0.64f, 0.64f, 0.68f), ambientGround = new Color(0.26f, 0.28f, 0.30f),
                fogColor = new Color(0.72f, 0.76f, 0.84f), fogStart = 175f, fogEnd = 580f
            }
        };

        Light sunLight;
        Material[] skyMaterials;
        int currentMoodIndex = -1;

        public static DragonAtmosphereDirector Install(Transform parent, Material daySky, Material morningSky, Material duskSky)
        {
            var go = new GameObject("Dragon HDRI Atmosphere Director");
            go.transform.SetParent(parent, false);
            var director = go.AddComponent<DragonAtmosphereDirector>();
            director.skyMaterials = new[] { daySky, morningSky, duskSky };
            foreach (var l in FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional) { director.sunLight = l; break; }
            }
            director.ApplyRiverMood(0);
            return director;
        }

        public void ApplyRiverMood(int stageIndex)
        {
            int idx = Mathf.Clamp(stageIndex, 0, Presets.Length - 1);
            if (idx == currentMoodIndex) return;
            currentMoodIndex = idx;
            var preset = Presets[idx];

            if (skyMaterials != null && preset.skySlot < skyMaterials.Length && skyMaterials[preset.skySlot])
            {
                var sky = skyMaterials[preset.skySlot];
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", preset.skyExposure);
                if (sky.HasProperty("_Rotation")) sky.SetFloat("_Rotation", preset.skyRotation);
                RenderSettings.skybox = sky;
            }

            if (sunLight)
            {
                sunLight.color = preset.sunColor;
                sunLight.intensity = preset.sunIntensity;
                sunLight.transform.rotation = Quaternion.Euler(preset.sunEuler);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.ambientSky;
            RenderSettings.ambientEquatorColor = preset.ambientEquator;
            RenderSettings.ambientGroundColor = preset.ambientGround;
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = preset.fogColor;
            RenderSettings.fogStartDistance = preset.fogStart;
            RenderSettings.fogEndDistance = preset.fogEnd;
            DynamicGI.UpdateEnvironment();
        }
    }
}
