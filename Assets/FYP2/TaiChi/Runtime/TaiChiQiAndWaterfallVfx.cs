using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.TaiChi
{
    /// <summary>
    /// Qingcheng Mountain ("青城天下幽") Natural Waterfall, Lushan Mist, Water-Splash Spray,
    /// Colorless Optical Air-Refraction Hand Ripples (GrabPass — ZERO yellow/blue smoke!),
    /// and Karplus-Strong Pentatonic Guzheng Soundscape for TaiChiPractice.unity.
    /// </summary>
    public sealed class TaiChiQiAndWaterfallVfx : MonoBehaviour
    {
        static readonly float[] PentatonicHz = { 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.25f, 783.99f };

        [Header("Wired Scene References")]
        public Renderer waterfallPrimary;
        public Renderer waterfallSecondary;
        public Renderer waterfallUpperTier;
        public Renderer springPoolRenderer;
        public Renderer baguaMedallionRenderer;
        public Transform waterfallBaseAnchor;
        public Transform waterfallUpperAnchor;
        public Texture2D vfxMistTex;
        public Texture2D vfxRingTex;
        public Texture2D vfxStarTex;
        public Texture2D vfxTrailTex;
        public Texture2D airRippleNormalTex;
        public Material airRippleMaterial;
        public Shader fluidSimShader;

        Transform leftHand, rightHand, head;
        TaiChiFluidAirSim fluidAirSim;

        ParticleSystem waterfallVaporMist;
        ParticleSystem waterfallSplashDroplets;
        ParticleSystem upperSplashDroplets;
        ParticleSystem lushanValleyMist;

        AudioSource waterfallAudio;
        AudioSource guzhengAudio;
        AudioClip waterfallLoopClip;
        AudioClip[] guzhengNotes;

        Material mistSoftAdditiveMat;
        Material dropletAdditiveMat;
        Material runtimeAirRippleMat;
        Material baguaInstanceMat;

        float uvScrollPrimary, uvScrollSecondary, uvScrollUpper;
        float nextGuzhengAt;
        int guzhengIndex;
        bool handsBound;

        void Start()
        {
            BuildMaterials();
            BuildWaterfallVaporAndSplash();
            BuildLushanMountainMist();
            BuildGuzhengSynthesizer();

            if (baguaMedallionRenderer && baguaMedallionRenderer.sharedMaterial)
            {
                baguaInstanceMat = new Material(baguaMedallionRenderer.sharedMaterial);
                baguaInstanceMat.EnableKeyword("_EMISSION");
                baguaMedallionRenderer.sharedMaterial = baguaInstanceMat;
            }
        }

        public void BindPlayer(Transform headTransform, Transform leftControllerTransform, Transform rightControllerTransform)
        {
            head = headTransform;
            leftHand = leftControllerTransform;
            rightHand = rightControllerTransform;
            if (handsBound || !leftHand || !rightHand) return;
            handsBound = true;
            BuildMaterials();

            // Attach & wire real-time GPU 2D Fluid Wave PDE Simulator (100% polygon-free silky curved air ripples!)
            if (head)
            {
                fluidAirSim = head.GetComponent<TaiChiFluidAirSim>() ?? head.gameObject.AddComponent<TaiChiFluidAirSim>();
                if (fluidSimShader) fluidAirSim.simShader = fluidSimShader;
                var guideRig = FindObjectOfType<TaiChiGuideRig>();
                Transform mLeft = guideRig ? guideRig.viewLeftHand : null;
                Transform mRight = guideRig ? guideRig.viewRightHand : null;
                fluidAirSim.BindHands(leftHand, rightHand, mLeft, mRight);

                var grade = head.GetComponent<TaiChiCinematicGrade>();
                if (grade) grade.fluidSim = fluidAirSim;
            }
        }

        void BuildMaterials()
        {
            if (mistSoftAdditiveMat) return;
            var particleShader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");

            // Pure Additive for black-background Casual_Hit Mist_1.png -> 100% soft silvery-white mountain mist, ZERO black squares!
            mistSoftAdditiveMat = MakeAdditiveParticleMat("Qingcheng Silvery Mist", particleShader, vfxMistTex);
            dropletAdditiveMat = MakeAdditiveParticleMat("Waterfall White Splash", particleShader, vfxRingTex ? vfxRingTex : vfxMistTex);

            // Colorless Optical Air-Distortion Ripple Material (GrabPass water-surface-like air wave!)
            if (airRippleMaterial)
            {
                runtimeAirRippleMat = new Material(airRippleMaterial);
            }
            else
            {
                var rippleShader = Shader.Find("FYP2/TaiChi Air Ripple");
                if (rippleShader)
                {
                    runtimeAirRippleMat = new Material(rippleShader) { name = "TaiChi Fluid Air Wake Runtime" };
                    if (airRippleNormalTex) runtimeAirRippleMat.SetTexture("_BumpMap", airRippleNormalTex);
                    runtimeAirRippleMat.SetFloat("_Distortion", 0.048f);
                    runtimeAirRippleMat.SetFloat("_RimStrength", 0.14f);
                    runtimeAirRippleMat.SetFloat("_WaveSpeed", 1.75f);
                    runtimeAirRippleMat.SetFloat("_WakeFreq", 16.0f);
                    runtimeAirRippleMat.SetFloat("_BowFreq", 42.0f);
                    runtimeAirRippleMat.SetFloat("_ChevronAngle", 10.5f);
                    runtimeAirRippleMat.SetColor("_Tint", new Color(0.94f, 0.98f, 1.0f, 1.0f));
                }
            }
        }

        static Material MakeAdditiveParticleMat(string name, Shader shader, Texture2D tex)
        {
            var m = new Material(shader) { name = name, color = Color.white };
            if (tex) m.mainTexture = tex;
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            // Strictly below Transparent (3000) so World-Space UI panels (Briefing/Pause/Pose) NEVER have waterfall mist bleeding through!
            m.renderQueue = 2950;
            return m;
        }

        // Legacy ribbon builder removed: replaced by polygon-free GPU 2D Fluid Wave PDE Simulator (TaiChiFluidAirSim)

        void BuildWaterfallVaporAndSplash()
        {
            if (!waterfallBaseAnchor) return;

            // 1. Billowing Lushan/Qingcheng translucent white vapor rising continuously off the waterfall plunge pool
            var vaporGo = new GameObject("Qingcheng Waterfall Rising Vapor");
            vaporGo.transform.SetParent(waterfallBaseAnchor, false);
            waterfallVaporMist = vaporGo.AddComponent<ParticleSystem>();
            var vMain = waterfallVaporMist.main;
            vMain.loop = true;
            vMain.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.8f);
            vMain.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.88f);
            vMain.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            vMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            vMain.startColor = new Color(0.76f, 0.84f, 0.88f, 0.085f);
            vMain.gravityModifier = -0.05f;
            vMain.maxParticles = 28;
            vMain.simulationSpace = ParticleSystemSimulationSpace.World;
            var vEm = waterfallVaporMist.emission; vEm.rateOverTime = 7.5f;
            var vShape = waterfallVaporMist.shape; vShape.shapeType = ParticleSystemShapeType.Box; vShape.scale = new Vector3(4.6f, 0.7f, 2.2f);
            var vCol = waterfallVaporMist.colorOverLifetime; vCol.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.26f), new GradientAlphaKey(0.55f, 0.68f), new GradientAlphaKey(0f, 1f) });
            vCol.color = g;
            var vSize = waterfallVaporMist.sizeOverLifetime; vSize.enabled = true;
            vSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.50f), new Keyframe(1f, 1.75f)));
            waterfallVaporMist.GetComponent<ParticleSystemRenderer>().sharedMaterial = mistSoftAdditiveMat;

            // 2. Lively white waterfall splash droplets ("瀑布水花飞溅") kicking upward at the pool impact!
            waterfallSplashDroplets = CreateSplashEmitter(waterfallBaseAnchor, "Waterfall Lower Splash Spray", 4.2f, 32f);
            if (waterfallUpperAnchor)
                upperSplashDroplets = CreateSplashEmitter(waterfallUpperAnchor, "Waterfall Upper Ledge Splash", 2.8f, 22f);

            // 3. Spatial 3D natural mountain waterfall soundscape
            waterfallAudio = waterfallBaseAnchor.gameObject.AddComponent<AudioSource>();
            waterfallAudio.spatialBlend = 0.82f;
            waterfallAudio.minDistance = 4f;
            waterfallAudio.maxDistance = 36f;
            waterfallAudio.loop = true;
            waterfallAudio.volume = 0.24f;
            waterfallLoopClip = SynthesizeWaterfallNoise();
            waterfallAudio.clip = waterfallLoopClip;
            waterfallAudio.Play();
        }

        ParticleSystem CreateSplashEmitter(Transform parent, string label, float width, float rate)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.92f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
            main.startColor = new Color(0.94f, 0.98f, 1.0f, 0.42f);
            main.gravityModifier = 0.72f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.25f, 0.9f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            vel.y = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = dropletAdditiveMat;
            return ps;
        }

        void BuildLushanMountainMist()
        {
            // Ethereal Lushan / Qingcheng silvery-white mountain cloud-mist drifting across the dark pine ridges!
            var go = new GameObject("Lushan Qingcheng Drifting Mountain Mist");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 2.8f, 9.5f);
            lushanValleyMist = go.AddComponent<ParticleSystem>();
            var main = lushanValleyMist.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSize = new ParticleSystem.MinMaxCurve(6.0f, 11.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.74f, 0.82f, 0.86f, 0.065f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = lushanValleyMist.emission; em.rateOverTime = 1.9f;
            var shape = lushanValleyMist.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 4.8f, 28f);
            var vel = lushanValleyMist.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.42f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var col = lushanValleyMist.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.82f, 0.30f), new GradientAlphaKey(0.68f, 0.70f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            lushanValleyMist.GetComponent<ParticleSystemRenderer>().sharedMaterial = mistSoftAdditiveMat;
        }

        void BuildGuzhengSynthesizer()
        {
            guzhengAudio = gameObject.AddComponent<AudioSource>();
            guzhengAudio.spatialBlend = 0f;
            guzhengAudio.volume = 0.26f;
            guzhengNotes = new AudioClip[PentatonicHz.Length];
            for (int i = 0; i < PentatonicHz.Length; i++)
                guzhengNotes[i] = SynthesizeKarplusStrongGuzheng(PentatonicHz[i], 1.45f);
        }

        public void TickVisuals(bool playing, bool matching, bool handsAligned, float qiFlow01, float smoothness01)
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);

            // 1. Animate multi-tier Qingcheng waterfall cascades + spring pool ripples
            uvScrollPrimary = (uvScrollPrimary + dt * 0.76f) % 1f;
            uvScrollSecondary = (uvScrollSecondary + dt * 1.08f) % 1f;
            uvScrollUpper = (uvScrollUpper + dt * 0.88f) % 1f;
            if (waterfallPrimary && waterfallPrimary.material)
                waterfallPrimary.material.mainTextureOffset = new Vector2(0f, uvScrollPrimary);
            if (waterfallSecondary && waterfallSecondary.material)
                waterfallSecondary.material.mainTextureOffset = new Vector2(0.18f, uvScrollSecondary);
            if (waterfallUpperTier && waterfallUpperTier.material)
                waterfallUpperTier.material.mainTextureOffset = new Vector2(0.07f, uvScrollUpper);
            if (springPoolRenderer && springPoolRenderer.material)
                springPoolRenderer.material.SetTextureOffset("_BumpMap", new Vector2(uvScrollPrimary * 0.14f, -uvScrollPrimary * 0.24f));

            // 2. Subtle natural weathered-stone mineral glow on carved Bagua grooves (never neon!)
            if (baguaInstanceMat)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.2f);
                float strength = playing
                    ? Mathf.Lerp(0.08f, 0.36f, qiFlow01) + (handsAligned ? 0.14f * breath : 0f)
                    : 0.05f + 0.04f * breath;
                baguaInstanceMat.SetColor("_EmissionColor", new Color(0.55f, 0.82f, 0.68f) * strength);
            }

            // 3. Real-Time GPU 2D Fluid-Wave PDE Air Refraction (zero polygons, silky directional curves & inertia!)
            if (fluidAirSim) fluidAirSim.SetMotionEnabled(playing);

            // 4. Serene Pentatonic Guzheng accompaniment during smooth harmonious Tai Chi flow
            if (playing && matching && handsAligned && smoothness01 > 0.55f && Time.unscaledTime >= nextGuzhengAt)
            {
                nextGuzhengAt = Time.unscaledTime + Mathf.Lerp(2.5f, 1.4f, qiFlow01);
                PlayGuzhengNote(guzhengIndex++);
            }
        }

        public void PulseFormCompleted()
        {
            PlayGuzhengNote(4);
            PlayGuzhengNote(7);
        }

        void PlayGuzhengNote(int index)
        {
            if (!guzhengAudio || guzhengNotes == null || guzhengNotes.Length == 0) return;
            guzhengAudio.PlayOneShot(guzhengNotes[index % guzhengNotes.Length], 0.30f);
        }

        static AudioClip SynthesizeKarplusStrongGuzheng(float freqHz, float durationSec)
        {
            const int sr = 22050;
            int total = Mathf.RoundToInt(sr * durationSec);
            int delayLen = Mathf.Max(8, Mathf.RoundToInt(sr / freqHz));
            var ring = new float[delayLen];
            var rng = new System.Random(Mathf.RoundToInt(freqHz * 100f));
            for (int i = 0; i < delayLen; i++)
            {
                float t = i / (float)delayLen;
                ring[i] = ((float)rng.NextDouble() * 2f - 1f) * 0.65f + Mathf.Sin(t * Mathf.PI * 2f) * 0.35f;
            }
            var samples = new float[total];
            int idx = 0;
            for (int i = 0; i < total; i++)
            {
                int next = (idx + 1) % delayLen;
                float val = 0.994f * 0.5f * (ring[idx] + ring[next]);
                ring[idx] = val;
                float attack = Mathf.Min(1f, i / (sr * 0.008f));
                float fadeOut = 1f - Mathf.Pow(i / (float)total, 2.2f);
                samples[i] = val * attack * fadeOut * 0.72f;
                idx = next;
            }
            var clip = AudioClip.Create("Guzheng_" + Mathf.RoundToInt(freqHz), total, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip SynthesizeWaterfallNoise()
        {
            const int sr = 22050;
            const int total = sr * 4;
            var data = new float[total];
            var rng = new System.Random(8848);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < total; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp1 = lp1 * 0.88f + white * 0.12f;
                lp2 = lp2 * 0.97f + lp1 * 0.03f;
                float surf = 0.82f + 0.18f * Mathf.Sin(i / (float)sr * Mathf.PI * 1.0f);
                data[i] = (lp1 * 0.36f + lp2 * 0.64f) * surf * 0.52f;
            }
            const int xf = 2048;
            for (int i = 0; i < xf; i++)
            {
                float w = i / (float)xf;
                data[i] = Mathf.Lerp(data[total - xf + i], data[i], w);
            }
            var clip = AudioClip.Create("QingchengWaterfallLoop", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
