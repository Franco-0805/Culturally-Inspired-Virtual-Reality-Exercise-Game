using UnityEngine;

namespace FYP2.TaiChi
{
    /// <summary>
    /// Real-time GPU 2D Semi-Lagrangian Advected Shallow-Water / Air-Pressure Wave PDE Solver.
    /// Drives smooth, polygon-free, inertia-carrying curved air refraction ripples directly from
    /// 6-DoF VR hand motion (and optionally the Grandmaster's demonstrating palms).
    /// Zero 3D mesh polygons -> mathematically C-infinity smooth curved liquid-air arcs!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TaiChiFluidAirSim : MonoBehaviour
    {
        const int SimWidth = 256;
        const int SimHeight = 144;
        const float FixedSimDt = 1f / 60f;

        public Shader simShader;

        [Header("PDE Wave Physics (CFL-Safe)")]
        [Range(0.05f, 0.21f)] public float waveSpeedSq = 0.175f;
        [Range(0.90f, 0.992f)] public float heightDamping = 0.962f;
        [Range(0.80f, 0.98f)] public float velDamping = 0.915f;
        [Range(0f, 0.04f)] public float advectScale = 0.015f;

        [Header("Hand Motion Sensitivity")]
        public float minWorldSpeed = 0.025f;
        public float fullWorldSpeed = 0.34f;
        public float playerBrushStrength = 0.28f;
        public float masterBrushStrength = 0.14f;

        public RenderTexture FluidTexture => readRT;
        public bool HasActiveEnergy => activeEnergy > 0.002f;

        struct HandTracker
        {
            public Transform target;
            public float strength;
            public float baseRadius;
            public Vector3 prevWorldPos;
            public Vector3 smoothWorldVel;
            public Vector2 smoothUvVel;
            public bool hasPrev;
        }

        readonly HandTracker[] hands = new HandTracker[4];
        Camera cam;
        Material simMat;
        RenderTexture rtA, rtB;
        RenderTexture readRT, writeRT;
        Quaternion prevCamRot;
        bool hasPrevCamRot;
        float simAccum;
        float activeEnergy;
        bool motionEnabled = true;

        public void SetMotionEnabled(bool enabled) => motionEnabled = enabled;

        public void BindHands(Transform playerLeft, Transform playerRight, Transform masterLeft, Transform masterRight)
        {
            ConfigureHand(0, playerLeft, playerBrushStrength, 0.072f);
            ConfigureHand(1, playerRight, playerBrushStrength, 0.072f);
            ConfigureHand(2, masterLeft, masterBrushStrength, 0.052f);
            ConfigureHand(3, masterRight, masterBrushStrength, 0.052f);
        }

        void ConfigureHand(int index, Transform t, float strength, float radius)
        {
            hands[index] = new HandTracker
            {
                target = t,
                strength = strength,
                baseRadius = radius,
                hasPrev = false
            };
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            EnsureResources();
        }

        void OnDestroy()
        {
            if (simMat) Destroy(simMat);
            if (rtA) { rtA.Release(); Destroy(rtA); }
            if (rtB) { rtB.Release(); Destroy(rtB); }
        }

        void EnsureResources()
        {
            if (!simMat)
            {
                Shader s = simShader ? simShader : Shader.Find("FYP2/TaiChi Fluid Wave Sim");
                if (s) simMat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (!rtA)
            {
                rtA = CreateSimRT("TaiChiFluidSimA");
                rtB = CreateSimRT("TaiChiFluidSimB");
                ClearRT(rtA);
                ClearRT(rtB);
                readRT = rtA;
                writeRT = rtB;
            }
        }

        static RenderTexture CreateSimRT(string name)
        {
            var rt = new RenderTexture(SimWidth, SimHeight, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false
            };
            rt.Create();
            return rt;
        }

        static void ClearRT(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = prev;
        }

        void LateUpdate()
        {
            if (!cam) cam = GetComponent<Camera>();
            if (!cam) return;
            EnsureResources();
            if (!simMat || !readRT || !writeRT) return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);

            // Compute smooth camera rotation shift in UV space so waves stay grounded in world view when turning head
            Vector2 camShift = Vector2.zero;
            if (hasPrevCamRot)
            {
                Quaternion deltaQ = Quaternion.Inverse(prevCamRot) * cam.transform.rotation;
                Vector3 fwdDelta = deltaQ * Vector3.forward;
                float halfFovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
                float tanV = Mathf.Max(0.2f, Mathf.Tan(halfFovRad));
                float tanH = tanV * Mathf.Max(0.5f, cam.aspect);
                camShift = new Vector2(-fwdDelta.x / (2f * tanH), -fwdDelta.y / (2f * tanV));
                camShift = Vector2.ClampMagnitude(camShift, 0.08f);
            }
            prevCamRot = cam.transform.rotation;
            hasPrevCamRot = true;

            // Project each moving hand into camera UV + screen-space directional velocity
            Vector4[] posArr = new Vector4[4];
            Vector4[] velArr = new Vector4[4];
            float framePeak = 0f;

            for (int i = 0; i < 4; i++)
            {
                EvaluateHand(ref hands[i], dt, out posArr[i], out velArr[i], out float e);
                if (e > framePeak) framePeak = e;
            }

            if (framePeak > activeEnergy) activeEnergy = framePeak;
            else activeEnergy = Mathf.Max(0f, activeEnergy - dt * 0.42f);

            // Skip GPU simulation completely when air is 100% still and settled -> zero idle GPU cost!
            if (activeEnergy <= 0.001f) return;

            simAccum = Mathf.Min(simAccum + dt, FixedSimDt * 2.5f);
            int steps = 0;
            while (simAccum >= FixedSimDt && steps < 2)
            {
                simAccum -= FixedSimDt;
                steps++;

                simMat.SetVector("_CamShift", steps == 1 ? camShift : Vector2.zero);
                simMat.SetFloat("_WaveSpeedSq", Mathf.Clamp(waveSpeedSq, 0.04f, 0.20f));
                simMat.SetFloat("_HeightDamping", heightDamping);
                simMat.SetFloat("_VelDamping", velDamping);
                simMat.SetFloat("_AdvectScale", advectScale);
                simMat.SetFloat("_Aspect", Mathf.Max(0.5f, cam.aspect));

                simMat.SetVector("_HandPos0", posArr[0]); simMat.SetVector("_HandVel0", velArr[0]);
                simMat.SetVector("_HandPos1", posArr[1]); simMat.SetVector("_HandVel1", velArr[1]);
                simMat.SetVector("_HandPos2", posArr[2]); simMat.SetVector("_HandVel2", velArr[2]);
                simMat.SetVector("_HandPos3", posArr[3]); simMat.SetVector("_HandVel3", velArr[3]);

                Graphics.Blit(readRT, writeRT, simMat);
                var tmp = readRT; readRT = writeRT; writeRT = tmp;
            }
        }

        void EvaluateHand(ref HandTracker h, float dt, out Vector4 posOut, out Vector4 velOut, out float energyOut)
        {
            posOut = Vector4.zero;
            velOut = Vector4.zero;
            energyOut = 0f;
            if (!h.target || !h.target.gameObject.activeInHierarchy) return;

            Vector3 worldPos = h.target.position;
            if (!h.hasPrev)
            {
                h.prevWorldPos = worldPos;
                h.smoothWorldVel = Vector3.zero;
                h.smoothUvVel = Vector2.zero;
                h.hasPrev = true;
                return;
            }

            Vector3 rawVel = (worldPos - h.prevWorldPos) / dt;
            h.prevWorldPos = worldPos;
            // Ignore teleports / recenter jumps
            if (rawVel.magnitude > 6.0f)
            {
                h.smoothWorldVel = Vector3.zero;
                h.smoothUvVel = Vector2.zero;
                return;
            }

            float vBlend = 1f - Mathf.Exp(-dt * 12f);
            h.smoothWorldVel = Vector3.Lerp(h.smoothWorldVel, rawVel, vBlend);
            float worldSpeed = h.smoothWorldVel.magnitude;

            if (!motionEnabled || worldSpeed <= minWorldSpeed)
            {
                h.smoothUvVel = Vector2.Lerp(h.smoothUvVel, Vector2.zero, 1f - Mathf.Exp(-dt * 8f));
                return;
            }

            Vector3 vpNow = cam.WorldToViewportPoint(worldPos);
            if (vpNow.z < 0.14f || vpNow.z > 9.0f || vpNow.x < -0.15f || vpNow.x > 1.15f || vpNow.y < -0.15f || vpNow.y > 1.15f)
                return;

            // Project small future step along smoothed 3D world velocity to get true directional screen-space flow!
            Vector3 vpNext = cam.WorldToViewportPoint(worldPos + h.smoothWorldVel * 0.05f);
            Vector2 uvDir = new Vector2(vpNext.x - vpNow.x, vpNext.y - vpNow.y);
            if (uvDir.sqrMagnitude < 1e-7f) return;
            uvDir.Normalize();
            h.smoothUvVel = Vector2.Lerp(h.smoothUvVel, uvDir, 1f - Mathf.Exp(-dt * 14f));
            if (h.smoothUvVel.sqrMagnitude > 1e-6f) h.smoothUvVel.Normalize();

            float rawEnergy = Mathf.Clamp01((worldSpeed - minWorldSpeed) / Mathf.Max(0.05f, fullWorldSpeed - minWorldSpeed));
            float smoothEnergy = Mathf.Pow(rawEnergy, 0.78f);

            // Perspective-scaled smooth Gaussian brush radius (closer palm = gentler wider fluid swell, far palm = compact)
            float depthScale = Mathf.Clamp(0.65f / Mathf.Max(0.28f, vpNow.z), 0.35f, 1.35f);
            float radius = h.baseRadius * depthScale;

            posOut = new Vector4(vpNow.x, vpNow.y, radius, h.strength * Mathf.Lerp(0.65f, 1.0f, depthScale));
            velOut = new Vector4(h.smoothUvVel.x, h.smoothUvVel.y, smoothEnergy, 1f);
            energyOut = smoothEnergy;
        }
    }
}
