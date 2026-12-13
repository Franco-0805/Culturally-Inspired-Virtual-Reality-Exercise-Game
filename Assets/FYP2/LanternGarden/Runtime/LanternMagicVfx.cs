using System.Collections.Generic;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Lantern
{
    /// <summary>
    /// AAA Luminous-Halo & Volumetric-Mist magic VFX for Lantern Riddles:
    /// Uses genuine radial flare, ring halo, volumetric mist, and silk ribbon textures (Casual_Hit pack)
    /// — zero flat spheres or opaque primitive blobs.
    /// </summary>
    public sealed class LanternMagicVfx : MonoBehaviour
    {
        class ActiveBolt
        {
            public GameObject go;
            public Vector3 p0, p1, p2;
            public float age, duration;
            public string popText;
        }

        class ShockSlot
        {
            public Transform quad;
            public MeshRenderer renderer;
            public float age, duration, maxScale;
            public Color col;
            public bool active;
        }

        class PopupSlot
        {
            public Canvas canvas;
            public TMP_Text label;
            public Vector3 basePos;
            public float age, duration;
            public bool active;
        }

        Transform head;
        TMP_FontAsset font;
        Texture2D ringTex, starTex, mistTex, hitTex, trailTex;

        Material ringMat, starMat, mistMat, hitMat, trailMat;
        MaterialPropertyBlock mpb;
        ParticleSystem sparkBurstVfx, mistBurstVfx, fireworkVfx, starfieldVfx, nightMistVfx, emberDriftVfx;
        TrailRenderer torchTrail;
        AudioSource audioSrc;
        AudioClip bellChimeClip, guzhengArpeggioClip, wrongWoodClip, fireworkClip;

        readonly List<ActiveBolt> activeBolts = new List<ActiveBolt>();
        readonly List<ShockSlot> shockPool = new List<ShockSlot>();
        readonly List<PopupSlot> popupPool = new List<PopupSlot>();
        int queuedFireworks;
        float fireworkTimer;
        Vector3 fireworkCenter;

        static readonly Color GoldGlow = new Color(1.00f, 0.86f, 0.36f, 1f);
        static readonly Color PhoenixOrange = new Color(1.00f, 0.52f, 0.16f, 1f);
        static readonly Color JadeGlow = new Color(0.42f, 0.96f, 0.82f, 1f);

        public static LanternMagicVfx Install(
            Transform parent, Transform head, TMP_FontAsset font,
            Texture2D ringTex, Texture2D starTex, Texture2D mistTex, Texture2D hitTex, Texture2D trailTex)
        {
            var go = new GameObject("Lantern Luminous Magic & Night Mist");
            go.transform.SetParent(parent, false);
            var vfx = go.AddComponent<LanternMagicVfx>();
            vfx.head = head;
            vfx.font = font;
            vfx.ringTex = ringTex;
            vfx.starTex = starTex;
            vfx.mistTex = mistTex;
            vfx.hitTex = hitTex;
            vfx.trailTex = trailTex;
            vfx.Build();
            return vfx;
        }

        void Build()
        {
            mpb = new MaterialPropertyBlock();
            ringMat = MakeAdditiveMat("Lantern Ring Halo", ringTex);
            starMat = MakeAdditiveMat("Lantern Star Flare", starTex);
            mistMat = MakeAdditiveMat("Lantern Volumetric Mist", mistTex);
            hitMat = MakeAdditiveMat("Lantern Burst Flare", hitTex);
            trailMat = MakeAdditiveMat("Lantern Ribbon Trail", trailTex ? trailTex : mistTex);

            for (int i = 0; i < 6; i++)
            {
                var q = CreateGlowQuad("LanternShockHalo_" + i, transform, 0.2f, ringMat);
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.gameObject.SetActive(false);
                shockPool.Add(new ShockSlot { quad = q.transform, renderer = q });
            }

            for (int i = 0; i < 4; i++)
            {
                var canvas = GardenUI.Canvas("LanternMagicPopup_" + i, transform, new Vector2(520, 140), 0.0014f,
                    head ? head.GetComponent<Camera>() : null, font);
                var label = GardenUI.Text("CalligraphyText", canvas.transform, "", Vector2.zero, new Vector2(500, 130), 54, font, GoldGlow);
                label.fontStyle = FontStyles.Bold;
                canvas.gameObject.SetActive(false);
                popupPool.Add(new PopupSlot { canvas = canvas, label = label });
            }

            sparkBurstVfx = CreateBurstSystem("Magic Starburst", hitMat, 80, 0.18f, 0.85f, 2.4f, 0.18f);
            mistBurstVfx = CreateBurstSystem("Magic Luminous Mist", mistMat, 40, 0.45f, 1.15f, 1.1f, -0.14f);
            fireworkVfx = CreateBurstSystem("Courtyard Fireworks", starMat, 180, 0.44f, 1.7f, 6.4f, 0.25f);

            BuildStarCanopy();
            BuildVolumetricCourtyardMist();
            BuildGoldenEmberDrift();

            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 0f;
            audioSrc.volume = 0.44f;
            bellChimeClip = SynthesizeBell(880f, 0.55f);
            guzhengArpeggioClip = SynthesizeGuzhengArpeggio();
            wrongWoodClip = SynthesizeWoodClack();
            fireworkClip = SynthesizeFirework();
        }

        Material MakeAdditiveMat(string name, Texture2D tex)
        {
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name, color = Color.white };
            if (tex) m.mainTexture = tex;
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3100;
            return m;
        }

        static MeshRenderer CreateGlowQuad(string name, Transform parent, float size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localScale = Vector3.one * size;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        public void AttachTorchTrail(Transform flameTransform)
        {
            if (!flameTransform || torchTrail) return;
            var go = new GameObject("Torch Silky Fire Ribbon");
            go.transform.SetParent(flameTransform, false);
            torchTrail = go.AddComponent<TrailRenderer>();
            torchTrail.time = 0.45f;
            torchTrail.minVertexDistance = 0.02f;
            torchTrail.startWidth = 0.11f;
            torchTrail.endWidth = 0.005f;
            torchTrail.sharedMaterial = trailMat;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.94f, 0.62f), 0f), new GradientColorKey(PhoenixOrange, 0.55f), new GradientColorKey(new Color(0.85f, 0.22f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.40f, 0.62f), new GradientAlphaKey(0f, 1f) });
            torchTrail.colorGradient = grad;
        }

        public void OnWickIgnited(Vector3 wickPos)
        {
            SpawnShockwave(wickPos, GoldGlow, 1.05f, 0.52f);
            if (sparkBurstVfx) { sparkBurstVfx.transform.position = wickPos; var m = sparkBurstVfx.main; m.startColor = GoldGlow; sparkBurstVfx.Emit(18); }
            if (mistBurstVfx) { mistBurstVfx.transform.position = wickPos; var m = mistBurstVfx.main; m.startColor = new Color(1f, 0.78f, 0.34f, 0.42f); mistBurstVfx.Emit(7); }
            if (audioSrc && bellChimeClip) audioSrc.PlayOneShot(bellChimeClip, 0.48f);
        }

        public void OnWrongAnswer(Vector3 paperPos)
        {
            if (mistBurstVfx) { mistBurstVfx.transform.position = paperPos; var m = mistBurstVfx.main; m.startColor = new Color(1f, 0.42f, 0.26f, 0.35f); mistBurstVfx.Emit(5); }
            if (audioSrc && wrongWoodClip) audioSrc.PlayOneShot(wrongWoodClip, 0.45f);
        }

        public void CastPhoenixSolve(Vector3 casterPos, Vector3 lanternPos, int streak)
        {
            // Multi-layered radiant star-flare & mist wisp (NO solid chunky blob!)
            var go = new GameObject("Phoenix Starlight Wisp");
            go.transform.SetParent(transform, false);
            go.transform.position = casterPos;
            var aura = CreateGlowQuad("Aura", go.transform, 0.32f, mistMat);
            var star = CreateGlowQuad("Flare", go.transform, 0.24f, starMat);
            ApplyTint(aura, new Color(1f, 0.62f, 0.18f, 0.65f));
            ApplyTint(star, new Color(1f, 0.96f, 0.76f, 0.95f));

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.38f;
            trail.minVertexDistance = 0.02f;
            trail.startWidth = 0.16f;
            trail.endWidth = 0.01f;
            trail.sharedMaterial = trailMat;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(GoldGlow, 0f), new GradientColorKey(PhoenixOrange, 1f) },
                new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = grad;

            Vector3 mid = (casterPos + lanternPos) * 0.5f + Vector3.up * 0.65f;
            string pop = streak >= 3
                ? SessionLanguage.Text($"BRILLIANT! ×{streak}", $"妙哉! ×{streak}连破")
                : SessionLanguage.Text("LANTERN LIT!", "妙! 灯明!");
            activeBolts.Add(new ActiveBolt { go = go, p0 = casterPos, p1 = mid, p2 = lanternPos, age = 0f, duration = 0.42f, popText = pop });
            if (audioSrc && guzhengArpeggioClip) audioSrc.PlayOneShot(guzhengArpeggioClip, 0.65f);
        }

        public void CelebrateRound(Vector3 pavilionTopPos)
        {
            fireworkCenter = pavilionTopPos;
            queuedFireworks = 4;
            fireworkTimer = 0.08f;
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            for (int i = activeBolts.Count - 1; i >= 0; i--)
            {
                var b = activeBolts[i];
                b.age += dt;
                float t = Mathf.Clamp01(b.age / b.duration);
                float u = 1f - t;
                Vector3 pos = u * u * b.p0 + 2f * u * t * b.p1 + t * t * b.p2;
                if (b.go)
                {
                    b.go.transform.position = pos;
                    if (head)
                    {
                        Vector3 toCam = pos - head.position;
                        if (toCam.sqrMagnitude > 0.001f) b.go.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                    }
                }
                if (t >= 1f)
                {
                    DetonateLantern(b.p2, b.popText);
                    if (b.go) Destroy(b.go);
                    activeBolts.RemoveAt(i);
                }
            }

            foreach (var s in shockPool)
            {
                if (!s.active) continue;
                s.age += dt;
                float t = s.age / Mathf.Max(0.01f, s.duration);
                if (t >= 1f) { s.active = false; s.quad.gameObject.SetActive(false); continue; }
                float ease = 1f - (1f - t) * (1f - t);
                s.quad.localScale = Vector3.one * Mathf.Lerp(0.14f, s.maxScale, ease);
                Color c = s.col; c.a = Mathf.Clamp01(1f - t);
                ApplyTint(s.renderer, c);
            }

            foreach (var p in popupPool)
            {
                if (!p.active) continue;
                p.age += dt;
                float t = p.age / Mathf.Max(0.01f, p.duration);
                if (t >= 1f) { p.active = false; p.canvas.gameObject.SetActive(false); continue; }
                p.canvas.transform.position = p.basePos + Vector3.up * (0.52f * t);
                if (head)
                {
                    Vector3 toCam = p.canvas.transform.position - head.position;
                    if (toCam.sqrMagnitude > 0.001f) p.canvas.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                }
                float scale = t < 0.18f ? Mathf.Lerp(0.35f, 1.18f, t / 0.18f) : Mathf.Lerp(1.18f, 0.94f, (t - 0.18f) / 0.82f);
                p.canvas.transform.localScale = Vector3.one * (0.0013f * scale);
                Color c = p.label.color; c.a = t > 0.62f ? Mathf.Clamp01(1f - (t - 0.62f) / 0.38f) : 1f; p.label.color = c;
            }

            if (queuedFireworks > 0)
            {
                fireworkTimer -= dt;
                if (fireworkTimer <= 0f)
                {
                    queuedFireworks--;
                    fireworkTimer = Random.Range(0.38f, 0.62f);
                    Vector3 pos = fireworkCenter + new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(5.5f, 9.5f), Random.Range(-3f, 4f));
                    Color[] cols = { GoldGlow, PhoenixOrange, JadeGlow, new Color(1f, 0.45f, 0.72f) };
                    Color col = cols[queuedFireworks % cols.Length];
                    if (fireworkVfx) { fireworkVfx.transform.position = pos; var m = fireworkVfx.main; m.startColor = col; fireworkVfx.Emit(48); }
                    SpawnShockwave(pos, col, 4.2f, 0.75f);
                    if (audioSrc && fireworkClip) audioSrc.PlayOneShot(fireworkClip, 0.48f);
                }
            }
        }

        void DetonateLantern(Vector3 lanternPos, string popText)
        {
            SpawnShockwave(lanternPos, GoldGlow, 2.2f, 0.62f);
            if (sparkBurstVfx) { sparkBurstVfx.transform.position = lanternPos; var m = sparkBurstVfx.main; m.startColor = GoldGlow; sparkBurstVfx.Emit(32); }
            if (mistBurstVfx) { mistBurstVfx.transform.position = lanternPos; var m = mistBurstVfx.main; m.startColor = new Color(1f, 0.78f, 0.34f, 0.48f); mistBurstVfx.Emit(12); }
            SpawnPopup(lanternPos + Vector3.up * 0.62f, popText, GoldGlow, 1.35f);
        }

        void BuildStarCanopy()
        {
            var go = new GameObject("Starry Night Canopy");
            go.transform.SetParent(transform, false);
            starfieldVfx = go.AddComponent<ParticleSystem>();
            var main = starfieldVfx.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 280;
            main.startLifetime = 99999f; main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = starfieldVfx.emission; em.enabled = false;
            starfieldVfx.GetComponent<ParticleSystemRenderer>().sharedMaterial = starMat;

            var rng = new System.Random(2026);
            var particles = new ParticleSystem.Particle[260];
            for (int i = 0; i < particles.Length; i++)
            {
                float az = (float)rng.NextDouble() * Mathf.PI * 2f;
                float el = Mathf.Lerp(0.24f, 1.48f, (float)rng.NextDouble());
                float dist = 85f + (float)rng.NextDouble() * 14f;
                Vector3 pos = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el)) * dist;
                float tint = (float)rng.NextDouble();
                Color col = tint < 0.6f ? new Color(1f, 0.97f, 0.90f, 0.85f) : new Color(0.76f, 0.90f, 1f, 0.82f);
                particles[i] = new ParticleSystem.Particle { position = pos, startSize = 0.65f + (float)rng.NextDouble() * 1.05f, startColor = col, remainingLifetime = 99999f, startLifetime = 99999f };
            }
            starfieldVfx.SetParticles(particles, particles.Length);
        }

        void BuildVolumetricCourtyardMist()
        {
            var go = new GameObject("Volumetric Nocturnal Garden Mist");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0.7f, 0.5f);
            nightMistVfx = go.AddComponent<ParticleSystem>();
            var main = nightMistVfx.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(3.4f, 5.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.74f, 0.84f, 0.96f, 0.065f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = nightMistVfx.emission; em.rateOverTime = 2.2f;
            var shape = nightMistVfx.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(16f, 1.0f, 16f);
            var colLife = nightMistVfx.colorOverLifetime; colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;
            nightMistVfx.GetComponent<ParticleSystemRenderer>().sharedMaterial = mistMat;
        }

        void BuildGoldenEmberDrift()
        {
            var go = new GameObject("Luminous Golden Fireflies");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 2.4f, 0.5f);
            emberDriftVfx = go.AddComponent<ParticleSystem>();
            var main = emberDriftVfx.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.startColor = new Color(1f, 0.86f, 0.44f, 0.72f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = emberDriftVfx.emission; em.rateOverTime = 4.5f;
            var shape = emberDriftVfx.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(13f, 3.0f, 13f);
            var noise = emberDriftVfx.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.35f;
            var colLife = emberDriftVfx.colorOverLifetime; colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;
            emberDriftVfx.GetComponent<ParticleSystemRenderer>().sharedMaterial = starMat;
        }

        ParticleSystem CreateBurstSystem(string name, Material mat, int maxP, float size, float life, float speed, float grav)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 1.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = grav;
            main.maxParticles = maxP;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.1f;
            var colLife = ps.colorOverLifetime; colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        void SpawnShockwave(Vector3 pos, Color col, float maxScale, float dur)
        {
            ShockSlot slot = null;
            foreach (var s in shockPool) if (!s.active) { slot = s; break; }
            if (slot == null) slot = shockPool[0];
            slot.active = true; slot.age = 0f; slot.duration = dur; slot.maxScale = maxScale; slot.col = col;
            slot.quad.position = pos; slot.quad.localScale = Vector3.one * 0.14f;
            slot.quad.gameObject.SetActive(true);
            ApplyTint(slot.renderer, col);
        }

        void SpawnPopup(Vector3 pos, string msg, Color col, float dur)
        {
            PopupSlot slot = null;
            foreach (var p in popupPool) if (!p.active) { slot = p; break; }
            if (slot == null) slot = popupPool[0];
            slot.active = true; slot.age = 0f; slot.duration = dur; slot.basePos = pos;
            slot.label.text = msg; slot.label.color = col;
            slot.canvas.transform.position = pos;
            slot.canvas.gameObject.SetActive(true);
        }

        void ApplyTint(Renderer r, Color col)
        {
            if (!r) return;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", col);
            r.SetPropertyBlock(mpb);
        }

        static AudioClip SynthesizeBell(float freq, float dur)
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * dur); var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; float env = Mathf.Min(1f, t * 180f) * Mathf.Exp(-t * 6.5f); data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * freq * 2.756f * t) * 0.25f) * env * 0.45f; }
            var clip = AudioClip.Create("TempleBell", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip SynthesizeGuzhengArpeggio()
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * 0.72f); var data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate; float sum = 0f;
                for (int k = 0; k < notes.Length; k++) { float dt = t - k * 0.065f; if (dt < 0f) continue; float env = Mathf.Min(1f, dt * 220f) * Mathf.Exp(-dt * 5.8f); sum += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.65f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.25f) * env * 0.26f; }
                data[i] = sum;
            }
            var clip = AudioClip.Create("GuzhengArpeggio", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip SynthesizeWoodClack()
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * 0.14f); var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; data[i] = Mathf.Sin(2f * Mathf.PI * (340f - 120f * t) * t) * Mathf.Exp(-t * 36f) * 0.45f; }
            var clip = AudioClip.Create("WoodClack", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip SynthesizeFirework()
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * 0.42f); var data = new float[n]; var rng = new System.Random(91);
            for (int i = 0; i < n; i++) { float t = i / (float)rate; data[i] = Mathf.Sin(2f * Mathf.PI * 105f * t) * Mathf.Exp(-t * 14f) * 0.45f + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 8.5f) * 0.30f; }
            var clip = AudioClip.Create("LanternFirework", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        void OnDestroy()
        {
            foreach (var b in activeBolts) if (b.go) Destroy(b.go);
            activeBolts.Clear();
            if (ringMat) Destroy(ringMat);
            if (starMat) Destroy(starMat);
            if (mistMat) Destroy(mistMat);
            if (hitMat) Destroy(hitMat);
            if (trailMat) Destroy(trailMat);
            if (bellChimeClip) Destroy(bellChimeClip);
            if (guzhengArpeggioClip) Destroy(guzhengArpeggioClip);
            if (wrongWoodClip) Destroy(wrongWoodClip);
            if (fireworkClip) Destroy(fireworkClip);
        }
    }
}
