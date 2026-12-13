using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FYP2.TaiChi
{
    /// <summary>
    /// Real-time continuous hydrodynamic fluid-wake mesh generator for Tai Chi palm motion.
    /// Instead of discrete particle bubbles, builds a smooth zero-GC procedural ribbon with:
    ///   1. Leading Bow-Wave Compression Zone ahead of the moving palm (along spring-damped inertia velocity)
    ///   2. Expanding Kelvin V-Wake trailing smoothly behind the palm's swept 3D trajectory
    ///   3. Paired with FYP2/TaiChi Air Ripple GrabPass Schlieren optical refraction shader
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TaiChiFluidAirWake : MonoBehaviour
    {
        const int MaxTrailNodes = 36;
        const int BowSteps = 6;
        const int WidthDivs = 4; // 5 vertices across width for smooth volumetric 3D bow curvature!
        const int Cols = WidthDivs + 1;

        public Transform sourceHand;
        public Transform viewerCamera;
        public Material wakeMaterial;

        [Header("Hydrodynamic Fluid Tuning")]
        public float trailLifetime = 1.05f;
        public float minSampleDistance = 0.009f;
        public float minActiveSpeed = 0.016f;
        public float fullEnergySpeed = 0.18f;
        public float bowReachMax = 0.26f;
        public float palmHalfWidth = 0.16f;
        public float tailHalfWidth = 0.42f;
        public float intensityMultiplier = 1.0f;
        public bool activeWhenNotPlaying = false;

        struct SpineNode
        {
            public Vector3 pos;
            public Vector3 vel;
            public float birthTime;
            public float energy;
        }

        readonly List<SpineNode> trail = new List<SpineNode>(MaxTrailNodes + 4);
        readonly List<Vector3> spinePos = new List<Vector3>(MaxTrailNodes + BowSteps + 4);
        readonly List<Vector3> spineTan = new List<Vector3>(MaxTrailNodes + BowSteps + 4);
        readonly List<float> spineU = new List<float>(MaxTrailNodes + BowSteps + 4);
        readonly List<float> spineHalfW = new List<float>(MaxTrailNodes + BowSteps + 4);
        readonly List<float> spineEnergy = new List<float>(MaxTrailNodes + BowSteps + 4);

        MeshFilter mf;
        MeshRenderer mr;
        Mesh mesh;

        Vector3[] verts;
        Vector3[] normals;
        Vector4[] tangents;
        Vector2[] uvs;
        Color[] colors;
        int[] tris;

        Vector3 prevHandPos;
        Vector3 smoothedVel;
        Vector3 inertiaDir = Vector3.forward;
        float smoothedEnergy;
        float lastSampleTime;
        bool hasPrev;
        bool motionEnabled = true;

        public void SetMotionEnabled(bool enabled) => motionEnabled = enabled;

        void Awake()
        {
            mf = gameObject.AddComponent<MeshFilter>();
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;

            mesh = new Mesh { name = "TaiChiFluidAirWakeMesh" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;

            int maxRows = MaxTrailNodes + BowSteps + 2;
            int maxVerts = maxRows * Cols;
            verts = new Vector3[maxVerts];
            normals = new Vector3[maxVerts];
            tangents = new Vector4[maxVerts];
            uvs = new Vector2[maxVerts];
            colors = new Color[maxVerts];
            tris = new int[(maxRows - 1) * WidthDivs * 6];
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }

        void LateUpdate()
        {
            if (!sourceHand || !wakeMaterial)
            {
                if (mr) mr.enabled = false;
                return;
            }
            if (mr.sharedMaterial != wakeMaterial) mr.sharedMaterial = wakeMaterial;
            if (!viewerCamera && Camera.main) viewerCamera = Camera.main.transform;

            float now = Time.unscaledTime;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
            Vector3 handPos = sourceHand.position;

            if (!hasPrev)
            {
                prevHandPos = handPos;
                lastSampleTime = now;
                hasPrev = true;
                mr.enabled = false;
                return;
            }

            Vector3 rawVel = (handPos - prevHandPos) / dt;
            // Clamp extreme teleport/recenter spikes so the air ribbon never stretches across the room
            if (rawVel.magnitude > 6.5f)
            {
                trail.Clear();
                smoothedVel = Vector3.zero;
                smoothedEnergy = 0f;
                prevHandPos = handPos;
                mr.enabled = false;
                return;
            }
            prevHandPos = handPos;

            // Spring-damped hydrodynamic velocity & directional inertia!
            // Fast response when accelerating, silky gradual coast when slowing down into a Tai Chi settle!
            float velLerp = 1f - Mathf.Exp(-dt * (rawVel.magnitude > smoothedVel.magnitude ? 14f : 5.5f));
            smoothedVel = Vector3.Lerp(smoothedVel, rawVel, velLerp);
            float speed = smoothedVel.magnitude;
            if (speed > 0.03f)
            {
                Vector3 targetDir = smoothedVel / speed;
                inertiaDir = Vector3.Slerp(inertiaDir, targetDir, 1f - Mathf.Exp(-dt * 11f)).normalized;
            }

            float rawEnergy = (motionEnabled || activeWhenNotPlaying)
                ? Mathf.Clamp01((speed - minActiveSpeed) / Mathf.Max(0.04f, fullEnergySpeed - minActiveSpeed))
                : 0f;
            // Responsive concave curve so graceful slow Tai Chi glides produce rich silky air waves, while still hands = 0
            float targetEnergy = rawEnergy > 0f ? Mathf.Pow(rawEnergy, 0.72f) : 0f;
            float energyRate = targetEnergy > smoothedEnergy ? 11f : 2.8f;
            smoothedEnergy = Mathf.Lerp(smoothedEnergy, targetEnergy, 1f - Mathf.Exp(-dt * energyRate));

            // Advance existing trail parcels with subtle residual fluid momentum drift
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                var node = trail[i];
                float age = now - node.birthTime;
                if (age >= trailLifetime)
                {
                    trail.RemoveAt(i);
                    continue;
                }
                // Gentle hydrodynamic inertial drift + subtle upward buoyant air curl
                float damp = Mathf.Exp(-dt * 3.8f);
                node.pos += (node.vel * 0.22f + Vector3.up * 0.025f) * dt;
                node.vel *= damp;
                trail[i] = node;
            }

            // Record new continuous spine node when hand moves or carries active fluid energy
            bool needNode = trail.Count == 0
                ? smoothedEnergy > 0.03f
                : (Vector3.Distance(trail[0].pos, handPos) >= minSampleDistance || (now - lastSampleTime >= 0.024f && smoothedEnergy > 0.02f));

            if (needNode && (smoothedEnergy > 0.02f || trail.Count > 0))
            {
                trail.Insert(0, new SpineNode
                {
                    pos = handPos,
                    vel = smoothedVel,
                    birthTime = now,
                    energy = smoothedEnergy
                });
                lastSampleTime = now;
                if (trail.Count > MaxTrailNodes) trail.RemoveAt(trail.Count - 1);
            }

            if (trail.Count < 2 || (smoothedEnergy < 0.004f && trail[0].energy < 0.01f))
            {
                mr.enabled = false;
                return;
            }

            RebuildFluidWakeMesh(handPos, now);
        }

        void RebuildFluidWakeMesh(Vector3 handPos, float now)
        {
            spinePos.Clear();
            spineTan.Clear();
            spineU.Clear();
            spineHalfW.Clear();
            spineEnergy.Clear();

            // 1. LEADING BOW COMPRESSION ZONE (6 smooth rows extruded AHEAD of the moving palm along inertiaDir!)
            float bowReach = bowReachMax * Mathf.Clamp01(smoothedEnergy * 1.15f);
            float activeBowEnergy = smoothedEnergy * intensityMultiplier;
            if (bowReach > 0.015f && activeBowEnergy > 0.015f)
            {
                for (int b = BowSteps; b >= 1; b--)
                {
                    float frac = b / (float)BowSteps; // 1 at leading bow tip -> near 0 at palm
                    float uVal = -0.24f * frac;       // Matches shader [-0.24 .. 0] bow compression zone!
                    Vector3 p = handPos + inertiaDir * (bowReach * frac);
                    // Rounded hydrodynamic bow taper from palm width to sleek nose tip
                    float hw = Mathf.Lerp(palmHalfWidth, palmHalfWidth * 0.42f, frac * frac);
                    float e = activeBowEnergy * (1f - frac * 0.35f);
                    spinePos.Add(p);
                    spineTan.Add(inertiaDir);
                    spineU.Add(uVal);
                    spineHalfW.Add(hw);
                    spineEnergy.Add(e);
                }
            }

            // 2. PALM CREST + TRAILING KELVIN WAKE (expanding smoothly wider behind the swept palm path!)
            int count = trail.Count;
            for (int i = 0; i < count; i++)
            {
                var node = trail[i];
                float age01 = Mathf.Clamp01((now - node.birthTime) / trailLifetime);
                float uVal = Mathf.Clamp01(Mathf.Max(i / (float)Mathf.Max(1, count - 1), age01 * 0.85f));
                // Smooth hydrodynamic Kelvin wake expansion behind the palm!
                float hw = Mathf.Lerp(palmHalfWidth, tailHalfWidth, Mathf.Pow(uVal, 0.72f));
                float fadeAge = Mathf.Pow(1f - age01, 1.35f);
                float e = node.energy * fadeAge * intensityMultiplier;

                Vector3 p = (i == 0) ? handPos : node.pos;
                spinePos.Add(p);
                spineTan.Add(inertiaDir); // Refined below from actual curve neighbors
                spineU.Add(uVal);
                spineHalfW.Add(hw);
                spineEnergy.Add(e);
            }

            int rows = spinePos.Count;
            if (rows < 2)
            {
                mr.enabled = false;
                return;
            }

            // Compute smooth tangent along the entire continuous spine (bow tip -> palm -> tail)
            for (int r = 0; r < rows; r++)
            {
                Vector3 dir;
                if (r == 0) dir = spinePos[0] - spinePos[1];
                else if (r == rows - 1) dir = spinePos[r - 1] - spinePos[r];
                else dir = spinePos[r - 1] - spinePos[r + 1];
                spineTan[r] = dir.sqrMagnitude > 1e-6f ? dir.normalized : inertiaDir;
            }

            Vector3 camPos = viewerCamera ? viewerCamera.position : (handPos - Vector3.forward * 2f);
            Vector3 prevSide = Vector3.right;
            bool hasPrevSide = false;

            int vIdx = 0;
            for (int r = 0; r < rows; r++)
            {
                Vector3 center = spinePos[r];
                Vector3 tan = spineTan[r];
                Vector3 toCam = camPos - center;
                if (toCam.sqrMagnitude < 1e-5f) toCam = Vector3.back;
                toCam.Normalize();

                Vector3 side = Vector3.Cross(tan, toCam);
                if (side.sqrMagnitude < 1e-5f)
                    side = Vector3.Cross(tan, Vector3.up);
                if (side.sqrMagnitude < 1e-5f)
                    side = Vector3.right;
                side.Normalize();

                // Prevent ribbon twist flips between consecutive cross-sections
                if (hasPrevSide && Vector3.Dot(side, prevSide) < 0f) side = -side;
                prevSide = side;
                hasPrevSide = true;

                float hw = spineHalfW[r];
                float uVal = spineU[r];
                float energy = Mathf.Clamp01(spineEnergy[r]);
                Vector4 tan4 = new Vector4(tan.x, tan.y, tan.z, 1f);

                for (int c = 0; c < Cols; c++)
                {
                    float frac = c / (float)WidthDivs;        // 0..1
                    float vSigned = frac * 2f - 1f;           // -1..+1
                    // Subtle convex fluid dome bow toward the viewer so wake has real 3D stereo volume in VR!
                    float bulge = (1f - vSigned * vSigned) * (hw * 0.22f);
                    // Subtle hydro-sweep pullback at outer edges of wake!
                    float sweepBack = (vSigned * vSigned) * (hw * 0.28f);

                    verts[vIdx] = center + side * (vSigned * hw) + toCam * bulge - tan * sweepBack;
                    // Encode world-space side axis in normal & world-space flow axis in tangent for exact screen-space refraction!
                    normals[vIdx] = side;
                    tangents[vIdx] = tan4;
                    uvs[vIdx] = new Vector2(uVal, frac);
                    colors[vIdx] = new Color(1f, 1f, 1f, energy);
                    vIdx++;
                }
            }

            int tIdx = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                int rowA = r * Cols;
                int rowB = (r + 1) * Cols;
                for (int c = 0; c < WidthDivs; c++)
                {
                    int a0 = rowA + c;
                    int a1 = a0 + 1;
                    int b0 = rowB + c;
                    int b1 = b0 + 1;
                    tris[tIdx++] = a0; tris[tIdx++] = b0; tris[tIdx++] = a1;
                    tris[tIdx++] = a1; tris[tIdx++] = b0; tris[tIdx++] = b1;
                }
            }

            // Zero-out unused trailing indices cleanly without reallocating buffers
            mesh.Clear();
            mesh.SetVertices(verts, 0, vIdx);
            mesh.SetNormals(normals, 0, vIdx);
            mesh.SetTangents(tangents, 0, vIdx);
            mesh.SetUVs(0, uvs, 0, vIdx);
            mesh.SetColors(colors, 0, vIdx);
            mesh.SetTriangles(tris, 0, tIdx, 0);
            mesh.RecalculateBounds();
            mr.enabled = true;
        }
    }
}
