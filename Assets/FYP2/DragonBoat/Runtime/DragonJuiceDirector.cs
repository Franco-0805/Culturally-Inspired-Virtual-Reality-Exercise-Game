using System.Collections.Generic;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.Dragon
{
    /// <summary>
    /// AAA volumetric & luminous-halo VFX director for Dragon Boat ("Beat Saber / Synth Riders" feel):
    /// Uses genuine radial flare, halo ring, volumetric mist, and silk ribbon textures (Casual_Hit pack)
    /// — zero plain opaque spheres or crude solid shapes.
    /// </summary>
    public sealed class DragonJuiceDirector : MonoBehaviour
    {
        const int OrbPoolSize = 10;
        const int GatePoolSize = 6;
        const int ShockPoolSize = 8;
        const int PopupPoolSize = 6;
        const float LeadTimeSeconds = 1.55f;

        static readonly float[] PentatonicHz = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f, 1174.66f, 1318.51f };
        static readonly Color LeftLaneColor = new Color(0.24f, 0.90f, 1.00f, 1f);
        static readonly Color RightLaneColor = new Color(1.00f, 0.56f, 0.18f, 1f);
        static readonly Color SurgeGoldColor = new Color(1.00f, 0.86f, 0.30f, 1f);
        static readonly Color PerfectColor = new Color(0.38f, 1.00f, 0.68f, 1f);
        static readonly Color MissColor = new Color(1.00f, 0.42f, 0.32f, 1f);

        class RhythmNoteSlot
        {
            public GameObject root;
            public MeshRenderer ringQuad;
            public MeshRenderer starQuad;
            public MeshRenderer haloQuad;
            public int beatIndex = -1;
            public int hand;
            public bool active;
        }

        class WaterGateSlot
        {
            public GameObject root;
            public MeshRenderer haloQuad;
            public int beatIndex = -1;
            public bool active;
        }

        class ShockSlot
        {
            public Transform quad;
            public MeshRenderer renderer;
            public float age, duration, maxScale;
            public Color color;
            public bool active;
        }

        class PopupSlot
        {
            public Canvas canvas;
            public TMP_Text label;
            public float age, duration;
            public Vector3 basePos;
            public bool active;
        }

        Transform boat, head, drum, drumTop, paddleBlade;
        TMP_FontAsset font;
        Texture2D ringTex, starTex, mistTex, hitTex, trailTex;

        Transform laneGroup;
        LineRenderer leftLaneLine, rightLaneLine;
        TrailRenderer bladeTrail;
        ParticleSystem hitStarVfx, hitMistVfx, dragonMistVfx, speedLinesVfx, fireworkVfx;
        AudioSource sfxSource;
        AudioClip[] pentatonicClips;
        AudioClip surgeWhooshClip, fireworkPopClip;

        Material ringAdditiveMat, starAdditiveMat, mistAdditiveMat, hitAdditiveMat, trailAdditiveMat;
        MaterialPropertyBlock mpb;

        readonly List<RhythmNoteSlot> orbPool = new List<RhythmNoteSlot>();
        readonly List<WaterGateSlot> gatePool = new List<WaterGateSlot>();
        readonly List<ShockSlot> shockPool = new List<ShockSlot>();
        readonly List<PopupSlot> popupPool = new List<PopupSlot>();
        readonly HashSet<int> hitBeats = new HashSet<int>();

        float drumRecoilOffset, drumRecoilVelocity;
        float fireworkTimer;
        int fireworksRemaining;
        Vector3 fireworkAnchor;

        public static DragonJuiceDirector Install(
            Transform parent, Transform boat, Transform head, Transform drum, Transform drumTop,
            Transform playerPaddle, TMP_FontAsset font,
            Texture2D ringTex, Texture2D starTex, Texture2D mistTex, Texture2D hitTex, Texture2D trailTex)
        {
            var go = new GameObject("Dragon Luminous Halo VFX Director");
            go.transform.SetParent(parent, false);
            var dir = go.AddComponent<DragonJuiceDirector>();
            dir.boat = boat;
            dir.head = head;
            dir.drum = drum;
            dir.drumTop = drumTop;
            dir.paddleBlade = playerPaddle ? playerPaddle.Find("Water blade") : null;
            dir.font = font;
            dir.ringTex = ringTex;
            dir.starTex = starTex;
            dir.mistTex = mistTex;
            dir.hitTex = hitTex;
            dir.trailTex = trailTex;
            dir.Build();
            return dir;
        }

        void Build()
        {
            mpb = new MaterialPropertyBlock();
            ringAdditiveMat = MakeAdditiveMat("VFX Ring Halo", ringTex);
            starAdditiveMat = MakeAdditiveMat("VFX Star Flare", starTex);
            mistAdditiveMat = MakeAdditiveMat("VFX Volumetric Mist", mistTex);
            hitAdditiveMat = MakeAdditiveMat("VFX Impact Burst", hitTex);
            trailAdditiveMat = MakeAdditiveMat("VFX Ribbon Trail", trailTex ? trailTex : mistTex);

            // 1. Soft translucent energy guide rails for drumming
            laneGroup = new GameObject("Drum Luminous Lanes").transform;
            laneGroup.SetParent(transform, false);
            leftLaneLine = CreateLaneLine("Left Luminous Lane", LeftLaneColor);
            rightLaneLine = CreateLaneLine("Right Luminous Lane", RightLaneColor);
            laneGroup.gameObject.SetActive(false);

            // 2. Pooled Multi-Layered Luminous Rhythm Notes (Ring + Star Core + Soft Mist Halo — ZERO flat spheres!)
            for (int i = 0; i < OrbPoolSize; i++)
            {
                var root = new GameObject("LuminousRhythmNote_" + i);
                root.transform.SetParent(laneGroup, false);
                var halo = CreateGlowQuad("MistHalo", root.transform, 0.30f, mistAdditiveMat);
                var ring = CreateGlowQuad("EnergyRing", root.transform, 0.24f, ringAdditiveMat);
                var star = CreateGlowQuad("StarCore", root.transform, 0.19f, starAdditiveMat);
                root.SetActive(false);
                orbPool.Add(new RhythmNoteSlot { root = root, haloQuad = halo, ringQuad = ring, starQuad = star });
            }

            // 3. Pooled Luminous Water Rhythm Gates (horizontal glowing Ring_1 energy halo on water)
            for (int i = 0; i < GatePoolSize; i++)
            {
                var root = new GameObject("WaterLuminousGate_" + i);
                root.transform.SetParent(transform, false);
                var ring = CreateGlowQuad("WaterRing", root.transform, 0.68f, ringAdditiveMat);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                root.SetActive(false);
                gatePool.Add(new WaterGateSlot { root = root, haloQuad = ring });
            }

            // 4. Pooled Expanding Shockwave Halo Quads (Ring_1 radial pulse)
            for (int i = 0; i < ShockPoolSize; i++)
            {
                var q = CreateGlowQuad("ShockHalo_" + i, transform, 0.2f, ringAdditiveMat);
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.gameObject.SetActive(false);
                shockPool.Add(new ShockSlot { quad = q.transform, renderer = q });
            }

            // 5. Pooled Floating 3D Score Callouts
            for (int i = 0; i < PopupPoolSize; i++)
            {
                var canvas = GardenUI.Canvas("JuicePopup_" + i, transform, new Vector2(460, 120), 0.0012f,
                    head ? head.GetComponent<Camera>() : null, font);
                var txt = GardenUI.Text("PopupText", canvas.transform, "", Vector2.zero, new Vector2(450, 110), 48, font, SurgeGoldColor);
                txt.fontStyle = FontStyles.Bold;
                canvas.gameObject.SetActive(false);
                popupPool.Add(new PopupSlot { canvas = canvas, label = txt });
            }

            // 6. Silky Luminous Paddle Blade Ribbon (using Trail_1.png)
            if (paddleBlade)
            {
                var trailGo = new GameObject("Paddle Energy Ribbon");
                trailGo.transform.SetParent(paddleBlade, false);
                bladeTrail = trailGo.AddComponent<TrailRenderer>();
                bladeTrail.time = 0.42f;
                bladeTrail.minVertexDistance = 0.03f;
                bladeTrail.startWidth = 0.22f;
                bladeTrail.endWidth = 0.01f;
                bladeTrail.sharedMaterial = trailAdditiveMat;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(0.45f, 0.96f, 1f), 0f), new GradientColorKey(SurgeGoldColor, 0.6f), new GradientColorKey(new Color(1f, 0.72f, 0.25f), 1f) },
                    new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.42f, 0.65f), new GradientAlphaKey(0f, 1f) });
                bladeTrail.colorGradient = grad;
                bladeTrail.emitting = false;
            }

            // 7. Layered Volumetric Mist + Starburst Particle Systems (using Hit_1, Star_1 & Mist_1!)
            hitStarVfx = CreateBurstSystem("Impact Starburst", hitAdditiveMat, 75, 0.16f, 0.52f, 2.4f, 0.45f);
            hitMistVfx = CreateBurstSystem("Impact Luminous Mist", mistAdditiveMat, 45, 0.34f, 0.78f, 1.15f, -0.15f);
            fireworkVfx = CreateBurstSystem("Victory Fireworks", starAdditiveMat, 180, 0.52f, 1.65f, 11.5f, 0.32f);

            if (boat)
            {
                Transform alignedHull = boat.Find("Player racing dragon boat") ?? boat;
                var headMarker = new GameObject("Dragon Head Qi Mist Emitter").transform;
                headMarker.SetParent(alignedHull, false);
                headMarker.localPosition = new Vector3(7.4f, 1.25f, 0f);

                dragonMistVfx = CreateContinuousSystem("Dragon Luminous Mist", headMarker, Vector3.zero,
                    Quaternion.Euler(0, 90, 0), mistAdditiveMat, new Color(1f, 0.85f, 0.36f, 0.55f), 0.45f, 1.05f, 2.4f, 45, 0.22f);

                speedLinesVfx = CreateContinuousSystem("Surge Speed Ribbons", alignedHull, new Vector3(6.8f, 1.4f, 0f),
                    Quaternion.Euler(0, -90, 0), trailAdditiveMat, new Color(0.82f, 0.96f, 1f, 0.48f), 0.08f, 0.55f, 16f, 40, 2.4f);
                var speedRenderer = speedLinesVfx.GetComponent<ParticleSystemRenderer>();
                speedRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                speedRenderer.lengthScale = 7.0f;
            }

            // 8. Procedural Pentatonic Combo Audio
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 0.42f;
            pentatonicClips = new AudioClip[PentatonicHz.Length];
            for (int i = 0; i < PentatonicHz.Length; i++)
                pentatonicClips[i] = SynthesizeChime(PentatonicHz[i], 0.30f);
            surgeWhooshClip = SynthesizeSurgeChord();
            fireworkPopClip = SynthesizeFireworkBurst();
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

        LineRenderer CreateLaneLine(string name, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(laneGroup, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = trailAdditiveMat;
            lr.useWorldSpace = true;
            lr.positionCount = 12;
            lr.startWidth = 0.022f;
            lr.endWidth = 0.055f;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(col, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.02f, 0f), new GradientAlphaKey(0.45f, 0.72f), new GradientAlphaKey(0.75f, 1f) });
            lr.colorGradient = grad;
            return lr;
        }

        ParticleSystem CreateBurstSystem(string name, Material mat, int maxP, float size, float life, float speed, float grav)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = grav;
            main.maxParticles = maxP;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.08f;
            var colLife = ps.colorOverLifetime; colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;
            var sizeLife = ps.sizeOverLifetime; sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1.15f), new Keyframe(1f, 0.1f)));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        ParticleSystem CreateContinuousSystem(string name, Transform parent, Vector3 localPos, Quaternion localRot,
            Material mat, Color col, float size, float life, float speed, int maxP, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.65f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = col;
            main.maxParticles = maxP;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = radius;
            var colLife = ps.colorOverLifetime; colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        public void ResetAll()
        {
            hitBeats.Clear();
            drumRecoilOffset = drumRecoilVelocity = 0f;
            fireworksRemaining = 0;
            if (laneGroup) laneGroup.gameObject.SetActive(false);
            foreach (var o in orbPool) { o.active = false; o.beatIndex = -1; if (o.root) o.root.SetActive(false); }
            foreach (var g in gatePool) { g.active = false; g.beatIndex = -1; if (g.root) g.root.SetActive(false); }
            foreach (var s in shockPool) { s.active = false; if (s.quad) s.quad.gameObject.SetActive(false); }
            foreach (var p in popupPool) { p.active = false; if (p.canvas) p.canvas.gameObject.SetActive(false); }
            if (bladeTrail) { bladeTrail.emitting = false; bladeTrail.Clear(); }
            SetContinuousEmission(dragonMistVfx, 0f);
            SetContinuousEmission(speedLinesVfx, 0f);
        }

        public void Tick(
            DragonRacePhase phase, DragonRaceMode mode, float clock, float beatDuration,
            int combo, bool surgeActive, Vector3 waterEntryWorld, Vector3 waterExitWorld, bool bladeActive)
        {
            if (phase == DragonRacePhase.Paused) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool activePlay = phase == DragonRacePhase.Racing || phase == DragonRacePhase.Practice;

            if (bladeTrail)
            {
                bool emit = activePlay && mode == DragonRaceMode.Rowing && bladeActive;
                bladeTrail.emitting = emit;
                if (!emit && !activePlay) bladeTrail.Clear();
            }

            bool showDrumLanes = activePlay && mode == DragonRaceMode.Drumming && drumTop;
            if (laneGroup) laneGroup.gameObject.SetActive(showDrumLanes);
            if (showDrumLanes) UpdateDrummingNotes(clock, beatDuration, surgeActive, dt);
            else foreach (var o in orbPool) if (o.active) { o.active = false; o.root.SetActive(false); }

            if (activePlay && mode == DragonRaceMode.Rowing) UpdateWaterGates(clock, beatDuration, waterEntryWorld, surgeActive);
            else foreach (var g in gatePool) if (g.active) { g.active = false; g.root.SetActive(false); }

            bool awakened = activePlay && (combo >= 5 || surgeActive);
            SetContinuousEmission(dragonMistVfx, awakened ? (surgeActive ? 28f : 14f) : 0f);
            SetContinuousEmission(speedLinesVfx, activePlay && surgeActive ? 22f : 0f);

            if (Mathf.Abs(drumRecoilOffset) > 0.0002f || Mathf.Abs(drumRecoilVelocity) > 0.0002f)
            {
                drumRecoilVelocity += (-165f * drumRecoilOffset - 18f * drumRecoilVelocity) * dt;
                drumRecoilOffset += drumRecoilVelocity * dt;
                if (drum)
                {
                    var visual = drum.Find("Sculpted dragon drum");
                    if (visual) visual.localPosition = new Vector3(0f, drumRecoilOffset, 0f);
                }
            }

            UpdateShockwaves(dt);
            UpdatePopups(dt);
            UpdateFireworks(dt);
        }

        void UpdateDrummingNotes(float clock, float beatDuration, bool surgeActive, float dt)
        {
            Vector3 forward = Vector3.right;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            for (int hand = 0; hand < 2; hand++)
            {
                var line = hand == 0 ? leftLaneLine : rightLaneLine;
                for (int i = 0; i < 12; i++) line.SetPosition(i, SampleDrumLane(hand, i / 11f, forward, side));
            }

            int firstBeat = Mathf.Max(0, Mathf.FloorToInt((clock - 0.14f) / beatDuration));
            int lastBeat = Mathf.FloorToInt((clock + LeadTimeSeconds) / beatDuration);
            foreach (var slot in orbPool)
                if (slot.active && (slot.beatIndex < firstBeat || slot.beatIndex > lastBeat || hitBeats.Contains(slot.beatIndex)))
                { slot.active = false; slot.root.SetActive(false); }

            for (int b = firstBeat; b <= lastBeat; b++)
            {
                if (hitBeats.Contains(b)) continue;
                var slot = FindOrbForBeat(b);
                if (slot == null)
                {
                    slot = AcquireOrbSlot();
                    if (slot == null) break;
                    slot.beatIndex = b; slot.hand = b % 2; slot.active = true;
                    slot.root.SetActive(true);
                }
                float timeToHit = b * beatDuration - clock;
                float u = Mathf.Clamp01(1f - timeToHit / LeadTimeSeconds);
                Vector3 pos = SampleDrumLane(slot.hand, u, forward, side);
                slot.root.transform.position = pos;
                if (head)
                {
                    Vector3 toCam = pos - head.position;
                    if (toCam.sqrMagnitude > 0.001f) slot.root.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                }
                float scale = Mathf.Lerp(0.45f, 1.15f, u) * (Mathf.Abs(timeToHit) < 0.14f ? 1.25f : 1f);
                slot.root.transform.localScale = Vector3.one * scale;
                slot.ringQuad.transform.Rotate(0f, 0f, 160f * dt, Space.Self);
                slot.starQuad.transform.Rotate(0f, 0f, -95f * dt, Space.Self);

                Color c = surgeActive ? SurgeGoldColor : (slot.hand == 0 ? LeftLaneColor : RightLaneColor);
                float alpha = Mathf.SmoothStep(0f, 1f, u * 3f);
                ApplyTint(slot.ringQuad, new Color(c.r, c.g, c.b, 0.95f * alpha));
                ApplyTint(slot.starQuad, new Color(1f, 0.98f, 0.90f, 0.95f * alpha));
                ApplyTint(slot.haloQuad, new Color(c.r, c.g, c.b, 0.42f * alpha));
            }
        }

        Vector3 SampleDrumLane(int hand, float u, Vector3 forward, Vector3 side)
        {
            float padSide = hand == 0 ? -0.145f : 0.145f;
            Vector3 target = drumTop.position + side * padSide + Vector3.up * 0.055f;
            Vector3 origin = drumTop.position + forward * 1.95f + side * (padSide * 2.2f) + Vector3.up * 0.56f;
            Vector3 p = Vector3.Lerp(origin, target, u);
            p.y += Mathf.Sin(u * Mathf.PI) * 0.22f;
            return p;
        }

        void UpdateWaterGates(float clock, float beatDuration, Vector3 entryWorld, bool surgeActive)
        {
            Vector3 forward = Vector3.right;
            int firstBeat = Mathf.Max(0, Mathf.FloorToInt((clock - 0.18f) / beatDuration));
            int lastBeat = Mathf.FloorToInt((clock + LeadTimeSeconds) / beatDuration);
            foreach (var g in gatePool)
                if (g.active && (g.beatIndex < firstBeat || g.beatIndex > lastBeat || hitBeats.Contains(g.beatIndex)))
                { g.active = false; g.root.SetActive(false); }

            for (int b = firstBeat; b <= lastBeat; b++)
            {
                if (hitBeats.Contains(b)) continue;
                var slot = FindGateForBeat(b);
                if (slot == null)
                {
                    slot = AcquireGateSlot();
                    if (slot == null) break;
                    slot.beatIndex = b; slot.active = true; slot.root.SetActive(true);
                }
                float timeToHit = b * beatDuration - clock;
                float u = Mathf.Clamp01(1f - timeToHit / LeadTimeSeconds);
                slot.root.transform.position = Vector3.Lerp(entryWorld + forward * 4.8f, entryWorld, u) + Vector3.up * 0.04f;
                slot.root.transform.localScale = Vector3.one * Mathf.Lerp(0.62f, 1.18f, u);
                Color col = surgeActive ? SurgeGoldColor : Color.Lerp(LeftLaneColor, SurgeGoldColor, Mathf.Clamp01(1f - Mathf.Abs(timeToHit) * 3f));
                col.a = Mathf.SmoothStep(0f, 0.92f, u * 2.5f);
                ApplyTint(slot.haloQuad, col);
            }
        }

        public void OnRhythmAction(int hand, int beatIndex, RhythmGrade grade, int combo, bool surgeActive, bool surgeJustTriggered, Vector3 impactPos)
        {
            if (grade != RhythmGrade.Miss) hitBeats.Add(beatIndex);
            if (hand >= 0) { drumRecoilOffset = -0.024f; drumRecoilVelocity = -0.18f; }

            Color fxCol = grade == RhythmGrade.Miss ? MissColor : (surgeActive ? SurgeGoldColor : (grade == RhythmGrade.Perfect ? PerfectColor : LeftLaneColor));
            SpawnShockwave(impactPos + Vector3.up * 0.03f, fxCol, grade == RhythmGrade.Perfect ? 0.92f : 0.62f, 0.42f);

            if (hitStarVfx)
            {
                hitStarVfx.transform.position = impactPos + Vector3.up * 0.05f;
                var m = hitStarVfx.main; m.startColor = fxCol;
                hitStarVfx.Emit(grade == RhythmGrade.Perfect ? 22 : grade == RhythmGrade.Good ? 12 : 5);
            }
            if (hitMistVfx && grade != RhythmGrade.Miss)
            {
                hitMistVfx.transform.position = impactPos + Vector3.up * 0.06f;
                var m = hitMistVfx.main; m.startColor = new Color(fxCol.r, fxCol.g, fxCol.b, 0.55f);
                hitMistVfx.Emit(grade == RhythmGrade.Perfect ? 10 : 5);
            }

            string text = surgeJustTriggered ? SessionLanguage.Text("DRAGON SURGE! ×" + combo, "龙腾冲刺! ×" + combo)
                : grade == RhythmGrade.Perfect ? (combo >= 3 ? SessionLanguage.Text($"PERFECT! ×{combo}", $"完美! ×{combo}") : SessionLanguage.Text("PERFECT!", "完美!"))
                : grade == RhythmGrade.Good ? SessionLanguage.Text("GOOD!", "节奏合拍!")
                : SessionLanguage.Text("MISS", "失拍");
            SpawnPopup(impactPos + Vector3.up * 0.28f, text, surgeJustTriggered ? SurgeGoldColor : fxCol, surgeJustTriggered ? 0.95f : 0.68f);

            if (sfxSource)
            {
                if (surgeJustTriggered && surgeWhooshClip) sfxSource.PlayOneShot(surgeWhooshClip, 0.85f);
                else if (grade != RhythmGrade.Miss && pentatonicClips != null && pentatonicClips.Length > 0)
                    sfxSource.PlayOneShot(pentatonicClips[Mathf.Clamp((combo - 1) % pentatonicClips.Length, 0, pentatonicClips.Length - 1)], grade == RhythmGrade.Perfect ? 0.58f : 0.36f);
            }
        }

        public void TriggerFinishCelebration(Vector3 finishArchWorld, int rank)
        {
            if (rank > 3) return;
            fireworkAnchor = finishArchWorld;
            fireworksRemaining = rank == 1 ? 7 : 4;
            fireworkTimer = 0.05f;
            SpawnPopup(finishArchWorld + Vector3.up * 3.5f,
                rank == 1 ? SessionLanguage.Text("GOLD DRAGON CHAMPION!", "金龙冠军!") : SessionLanguage.Text("PODIUM FINISH!", "荣登前三!"),
                SurgeGoldColor, 2.4f);
        }

        void UpdateFireworks(float dt)
        {
            if (fireworksRemaining <= 0) return;
            fireworkTimer -= dt;
            if (fireworkTimer > 0f) return;
            fireworksRemaining--;
            fireworkTimer = Random.Range(0.32f, 0.55f);
            Vector3 burstPos = fireworkAnchor + new Vector3(Random.Range(-6f, 6f), Random.Range(6.5f, 12.5f), Random.Range(-11f, 11f));
            Color[] palette = { SurgeGoldColor, RightLaneColor, LeftLaneColor, new Color(1f, 0.42f, 0.72f), PerfectColor };
            Color col = palette[fireworksRemaining % palette.Length];
            if (fireworkVfx) { fireworkVfx.transform.position = burstPos; var m = fireworkVfx.main; m.startColor = col; fireworkVfx.Emit(48); }
            SpawnShockwave(burstPos, col, 6.2f, 0.72f);
            if (sfxSource && fireworkPopClip) sfxSource.PlayOneShot(fireworkPopClip, 0.55f);
        }

        void SpawnShockwave(Vector3 pos, Color col, float maxScale, float duration)
        {
            ShockSlot slot = null;
            foreach (var s in shockPool) if (!s.active) { slot = s; break; }
            if (slot == null) slot = shockPool[0];
            slot.active = true; slot.age = 0f; slot.duration = duration; slot.maxScale = maxScale; slot.color = col;
            slot.quad.position = pos;
            slot.quad.localScale = Vector3.one * 0.12f;
            slot.quad.gameObject.SetActive(true);
            ApplyTint(slot.renderer, col);
        }

        void UpdateShockwaves(float dt)
        {
            foreach (var s in shockPool)
            {
                if (!s.active) continue;
                s.age += dt;
                float t = s.age / Mathf.Max(0.01f, s.duration);
                if (t >= 1f) { s.active = false; s.quad.gameObject.SetActive(false); continue; }
                float ease = 1f - (1f - t) * (1f - t);
                s.quad.localScale = Vector3.one * Mathf.Lerp(0.12f, s.maxScale, ease);
                Color c = s.color; c.a = Mathf.Clamp01(1f - t);
                ApplyTint(s.renderer, c);
            }
        }

        void SpawnPopup(Vector3 pos, string message, Color col, float duration)
        {
            PopupSlot slot = null;
            foreach (var p in popupPool) if (!p.active) { slot = p; break; }
            if (slot == null) slot = popupPool[0];
            slot.active = true; slot.age = 0f; slot.duration = duration; slot.basePos = pos;
            slot.label.text = message; slot.label.color = col;
            slot.canvas.transform.position = pos;
            slot.canvas.gameObject.SetActive(true);
        }

        void UpdatePopups(float dt)
        {
            foreach (var p in popupPool)
            {
                if (!p.active) continue;
                p.age += dt;
                float t = p.age / Mathf.Max(0.01f, p.duration);
                if (t >= 1f) { p.active = false; p.canvas.gameObject.SetActive(false); continue; }
                p.canvas.transform.position = p.basePos + Vector3.up * (0.34f * t);
                if (head)
                {
                    Vector3 toCam = p.canvas.transform.position - head.position;
                    if (toCam.sqrMagnitude > 0.001f) p.canvas.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                }
                float popScale = t < 0.16f ? Mathf.Lerp(0.3f, 1.18f, t / 0.16f) : Mathf.Lerp(1.18f, 0.92f, (t - 0.16f) / 0.84f);
                p.canvas.transform.localScale = Vector3.one * (0.00115f * popScale);
                Color c = p.label.color; c.a = t > 0.65f ? Mathf.Clamp01(1f - (t - 0.65f) / 0.35f) : 1f; p.label.color = c;
            }
        }

        void ApplyTint(Renderer r, Color col)
        {
            if (!r) return;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", col);
            r.SetPropertyBlock(mpb);
        }

        static void SetContinuousEmission(ParticleSystem ps, float rate)
        {
            if (!ps) return;
            var em = ps.emission; em.rateOverTime = rate;
            if (rate > 0f && !ps.isPlaying) ps.Play();
            else if (rate <= 0f && ps.isPlaying) ps.Stop();
        }

        RhythmNoteSlot FindOrbForBeat(int b) { foreach (var o in orbPool) if (o.active && o.beatIndex == b) return o; return null; }
        RhythmNoteSlot AcquireOrbSlot() { foreach (var o in orbPool) if (!o.active) return o; return null; }
        WaterGateSlot FindGateForBeat(int b) { foreach (var g in gatePool) if (g.active && g.beatIndex == b) return g; return null; }
        WaterGateSlot AcquireGateSlot() { foreach (var g in gatePool) if (!g.active) return g; return null; }

        static AudioClip SynthesizeChime(float freq, float dur)
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * dur); var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; float env = Mathf.Min(1f, t * 140f) * Mathf.Exp(-t * 10f); data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f) * env * 0.55f; }
            var clip = AudioClip.Create("PentatonicChime", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip SynthesizeSurgeChord()
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * 0.65f); var data = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate; float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-t * 4.2f); float s = 0f;
                for (int k = 0; k < notes.Length; k++) if (t >= k * 0.04f) s += Mathf.Sin(2f * Mathf.PI * notes[k] * (t - k * 0.04f)) * 0.25f;
                data[i] = s * env * 0.7f;
            }
            var clip = AudioClip.Create("DragonSurgeChord", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        static AudioClip SynthesizeFireworkBurst()
        {
            const int rate = 22050; int n = Mathf.RoundToInt(rate * 0.45f); var data = new float[n]; var rng = new System.Random(77);
            for (int i = 0; i < n; i++) { float t = i / (float)rate; data[i] = Mathf.Sin(2f * Mathf.PI * (120f - 85f * t) * t) * Mathf.Exp(-t * 16f) * 0.55f + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 9f) * 0.35f; }
            var clip = AudioClip.Create("FestivalFirework", n, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        void OnDestroy()
        {
            if (ringAdditiveMat) Destroy(ringAdditiveMat);
            if (starAdditiveMat) Destroy(starAdditiveMat);
            if (mistAdditiveMat) Destroy(mistAdditiveMat);
            if (hitAdditiveMat) Destroy(hitAdditiveMat);
            if (trailAdditiveMat) Destroy(trailAdditiveMat);
            if (pentatonicClips != null) foreach (var c in pentatonicClips) if (c) Destroy(c);
            if (surgeWhooshClip) Destroy(surgeWhooshClip);
            if (fireworkPopClip) Destroy(fireworkPopClip);
        }
    }
}
