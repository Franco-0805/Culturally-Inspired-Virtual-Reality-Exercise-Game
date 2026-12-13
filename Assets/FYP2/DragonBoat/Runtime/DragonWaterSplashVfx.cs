using UnityEngine;

namespace FYP2.Dragon
{
    /// <summary>
    /// Lightweight GPU-friendly water splash bursts, bow spray, and Dragon Surge golden wake VFX.
    /// Zero per-frame heap allocation to protect 90 FPS PCVR performance (NFR-01).
    /// </summary>
    public sealed class DragonWaterSplashVfx : MonoBehaviour
    {
        ParticleSystem paddleSplash;
        ParticleSystem bowWake;
        ParticleSystem surgeAura;
        Material splashMaterial;
        Texture2D softDisc;

        public static DragonWaterSplashVfx Create(Transform boatRoot)
        {
            var go = new GameObject("Dragon Hydro VFX");
            go.transform.SetParent(boatRoot, false);
            var vfx = go.AddComponent<DragonWaterSplashVfx>();
            vfx.Build();
            return vfx;
        }

        void Build()
        {
            softDisc = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                float a = Mathf.Clamp01(1f - d);
                softDisc.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            softDisc.Apply(false, true);

            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            splashMaterial = new Material(shader) { name = "Hydro splash particle" };
            splashMaterial.mainTexture = softDisc;
            if (splashMaterial.HasProperty("_Mode")) splashMaterial.SetFloat("_Mode", 2f);
            splashMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            splashMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            splashMaterial.SetInt("_ZWrite", 0);
            splashMaterial.EnableKeyword("_ALPHABLEND_ON");
            splashMaterial.renderQueue = 3000;

            paddleSplash = MakeSystem("Paddle Splash", new Vector3(0, 0, 0), new Color(.84f, .96f, 1f, .82f), 0.14f, 0.55f, 1.8f, 60, true);
            bowWake = MakeSystem("Bow Spray", new Vector3(5.6f, 0.05f, 0f), new Color(.86f, .95f, 1f, .55f), 0.18f, 0.75f, 1.1f, 45, false);
            surgeAura = MakeSystem("Dragon Surge Wake", new Vector3(1.5f, 0.12f, 0f), new Color(1f, .74f, .24f, .78f), 0.20f, 0.85f, 1.4f, 55, false);
        }

        ParticleSystem MakeSystem(string name, Vector3 localPos, Color color, float size, float lifetime, float speed, int maxParticles, bool burstOnly)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-75f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = !burstOnly;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.25f);
            main.startColor = color;
            main.gravityModifier = burstOnly ? 0.55f : 0.25f;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = burstOnly ? 32f : 22f;
            shape.radius = burstOnly ? 0.12f : 0.35f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = splashMaterial;
            return ps;
        }

        public void EmitPaddleSplash(Vector3 worldPos, float intensity01, bool surgeActive)
        {
            if (!paddleSplash) return;
            paddleSplash.transform.position = worldPos;
            var main = paddleSplash.main;
            main.startColor = surgeActive ? new Color(1f, .86f, .42f, .88f) : new Color(.84f, .96f, 1f, .82f);
            int count = Mathf.RoundToInt(Mathf.Lerp(6, 22, Mathf.Clamp01(intensity01)));
            paddleSplash.Emit(count);
        }

        public void UpdateWake(float boatSpeedMs, bool racing, bool surgeActive)
        {
            if (bowWake)
            {
                var em = bowWake.emission;
                em.rateOverTime = racing && boatSpeedMs > 0.6f ? Mathf.Clamp(boatSpeedMs * 10f, 0f, 38f) : 0f;
                if (racing && !bowWake.isPlaying) bowWake.Play();
                else if (!racing && bowWake.isPlaying) bowWake.Stop();
            }
            if (surgeAura)
            {
                var em = surgeAura.emission;
                em.rateOverTime = racing && surgeActive ? 30f : 0f;
                if (racing && surgeActive && !surgeAura.isPlaying) surgeAura.Play();
                else if ((!racing || !surgeActive) && surgeAura.isPlaying) surgeAura.Stop();
            }
        }

        void OnDestroy()
        {
            if (splashMaterial) Destroy(splashMaterial);
            if (softDisc) Destroy(softDisc);
        }
    }
}
