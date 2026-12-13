using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.TaiChi
{
    public enum StepObservation { Unobserved, Incomplete, Partial, WrongFoot, WrongDirection, Matched }

    // Anatomical indices are from MediaPipe Pose (11/12 shoulders, 23/24 hips, 25/26 knees,
    // 27/28 ankles, 29/30 heels, 31/32 foot_index). Lengths are normalized by calibrated leg length.
    public sealed class TaiChiFootwork
    {
        public const double MaxAge = .45;
        public const float MinConfidence = .60f;
        const float MinFootTipConfidence = .55f;
        const double BriefGap = .26;
        const int CalibrationMinFrames = 7;
        const double CalibrationMinSeconds = .7;
        const float MaxCameraTiltDegrees = 30f;
        const int BaselineBufferCapacity = 5;
        const float AvatarLegLength = .85f;

        static readonly int[] FilteredWorldIndices = { 11, 12, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32 };
        static readonly int[] FilteredImageIndices = { 23, 24, 25, 26, 27, 28, 29, 30, 31, 32 };

        public bool Calibrated { get; private set; }
        public bool MissedStart { get; private set; }
        public int FramesReceived { get; private set; }
        public int FramesWithVisibleLegs { get; private set; }
        public TaiChiCameraPose VisibleSkeleton { get; private set; }
        public float LeftBend { get; private set; }
        public float RightBend { get; private set; }
        public Vector3 LeftFootOffset { get; private set; }
        public Vector3 RightFootOffset { get; private set; }
        public Vector3 LeftKneeHint { get; private set; } = Vector3.forward;
        public Vector3 RightKneeHint { get; private set; } = Vector3.forward;
        public float LeftFootYaw { get; private set; }
        public float RightFootYaw { get; private set; }
        public float LeftFootPitch { get; private set; }
        public float RightFootPitch { get; private set; }
        public float CameraTiltDegrees { get; private set; }
        public string ModelId { get; set; } = "mediapipe_pose_full_v2";
        public int CalibrationPercent => Mathf.Clamp(Mathf.RoundToInt(
            Mathf.Min(stableCount / (float)CalibrationMinFrames, (float)(lastTime - stableSince) / (float)CalibrationMinSeconds) * 100), 0, 100);
        public readonly StepObservation[] Observations = new StepObservation[TaiChiRoutine.Count];
        public float CameraSeconds { get; private set; }
        public float TrackedSeconds { get; private set; }
        public bool Used { get; private set; }
        public int EvaluatedDrills => Array.FindAll(Observations, s => s != StepObservation.Unobserved && s != StepObservation.Partial).Length;
        public bool IsTracked(double now) => Calibrated && visible && now >= lastTime && now - lastTime <= MaxAge;
        public bool HasFreshSkeleton(double now) => VisibleSkeleton != null && now >= lastTime && now - lastTime <= MaxAge;

        readonly OneEuroVector3[] worldFilters = new OneEuroVector3[TaiChiCameraPose.Count];
        readonly OneEuroVector2[] imageFilters = new OneEuroVector2[TaiChiCameraPose.Count];
        readonly OneEuroScalar leftYawFilter = new OneEuroScalar(1.8f, 2.5f, 1.0f);
        readonly OneEuroScalar rightYawFilter = new OneEuroScalar(1.8f, 2.5f, 1.0f);
        readonly OneEuroScalar leftPitchFilter = new OneEuroScalar(1.8f, 2.5f, 1.0f);
        readonly OneEuroScalar rightPitchFilter = new OneEuroScalar(1.8f, 2.5f, 1.0f);
        readonly Vector3[] filteredWorld = new Vector3[TaiChiCameraPose.Count];
        readonly Vector2[] filteredImage = new Vector2[TaiChiCameraPose.Count];
        readonly List<CalibrationSample> calibrationSamples = new List<CalibrationSample>(16);
        readonly List<BaselineSample> baselineSamples = new List<BaselineSample>(BaselineBufferCapacity);

        struct CalibrationSample
        {
            public Vector3 hipL, hipR, ankleL, ankleR, shoulderL, shoulderR;
            public Vector3 heelL, toeL, heelR, toeR;
            public bool hasShoulders, hasFootL, hasFootR;
            public Vector2 imgHipL, imgHipR, imgAnkleL, imgAnkleR;
            public float scale, bodyLength;
        }

        struct BaselineSample
        {
            public Vector3 leftLocal, rightLocal;
            public Vector2 leftImage, rightImage;
            public float leftBend, rightBend;
        }

        float leftBendSeconds, rightBendSeconds;
        bool visible, hasStart, raisedExpected, raisedOther;
        double lastGood = -1;
        int stableCount, drill = -1;
        double lastTime = -1, stableSince, candidateSince;
        float bodyLength, imageLength, xSign;
        Vector3 rightAxis = Vector3.left, upAxis = Vector3.down, forwardAxis = Vector3.back;
        Vector3 restLeft, restRight, smoothLeft, smoothRight;
        Vector2 stableLeft, stableRight, neutralLeftImage, neutralRightImage;
        Vector2 leftImage, rightImage, startLeftImage, startRightImage;
        Vector3 leftLocal, rightLocal, startLeft, startRight;
        float startLeftBend, startRightBend;
        float restLeftFootPitch, restRightFootPitch;
        StepObservation candidate;

        public TaiChiFootwork()
        {
            foreach (int i in FilteredWorldIndices) worldFilters[i] = new OneEuroVector3(1.6f, 3.5f, 1.0f);
            foreach (int i in FilteredImageIndices) imageFilters[i] = new OneEuroVector2(1.8f, 4.0f, 1.0f);
        }

        void ResetFilters()
        {
            foreach (int i in FilteredWorldIndices) worldFilters[i].Reset();
            foreach (int i in FilteredImageIndices) imageFilters[i].Reset();
            leftYawFilter.Reset();
            rightYawFilter.Reset();
            leftPitchFilter.Reset();
            rightPitchFilter.Reset();
        }

        public void Recalibrate()
        {
            Calibrated = visible = MissedStart = false;
            stableCount = 0;
            VisibleSkeleton = null;
            lastGood = lastTime = -1;
            CameraTiltDegrees = 0f;
            LeftKneeHint = RightKneeHint = Vector3.forward;
            LeftFootYaw = RightFootYaw = LeftFootPitch = RightFootPitch = 0f;
            calibrationSamples.Clear();
            ResetFilters();
            BreakObservation();
        }

        public void BeginDrill(int index)
        {
            drill = index;
            MissedStart = false;
            hasStart = raisedExpected = raisedOther = false;
            baselineSamples.Clear();
            candidate = StepObservation.Unobserved;
        }

        public void RetryDrill(int index)
        {
            Observations[index] = StepObservation.Unobserved;
            BeginDrill(index);
        }

        public void Accumulate(float dt, double now)
        {
            Used = true;
            if (visible && now - lastTime > MaxAge)
            {
                visible = false;
                stableCount = 0;
                calibrationSamples.Clear();
                ResetFilters();
                BreakObservation();
            }
            CameraSeconds += dt;
            if (IsTracked(now))
            {
                float validDt = Mathf.Min(dt, (float)MaxAge);
                TrackedSeconds += validDt;
                leftBendSeconds += LeftBend * validDt;
                rightBendSeconds += RightBend * validDt;
            }
        }

        public void MarkEnabled() => Used = true;

        public static float KneeBend(Vector3 hip, Vector3 knee, Vector3 ankle) =>
            180f - Vector3.Angle(hip - knee, ankle - knee);

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
        static Vector2 Pixel(Vector2 imagePoint, float aspect) => new Vector2(imagePoint.x * aspect, imagePoint.y);
        static Vector2 Pixel(TaiChiCameraPose p, int i) => Pixel(p.Image[i], p.Aspect);
        static float Length2D(TaiChiCameraPose p, int i) =>
            Vector2.Distance(Pixel(p, i), Pixel(p, i + 2)) + Vector2.Distance(Pixel(p, i + 2), Pixel(p, i + 4));
        static float Length3D(Vector3[] w, int i) =>
            Vector3.Distance(w[i], w[i + 2]) + Vector3.Distance(w[i + 2], w[i + 4]);

        static bool LandmarkInFrame(TaiChiCameraPose p, int index, float margin, float minConf = MinConfidence)
        {
            Vector2 point = p.Image[index];
            Vector3 world = p.World[index];
            return p.Confidence[index] >= minConf && point.x > margin && point.x < 1f - margin &&
                point.y > margin && point.y < 1f - margin && Finite(world.x) && Finite(world.y) && Finite(world.z);
        }

        static bool LegVisible(TaiChiCameraPose p, int hip)
        {
            if (p == null || !p.Detected || !Finite(p.Aspect) || p.Aspect <= 0) return false;
            return LandmarkInFrame(p, hip, .008f) && LandmarkInFrame(p, hip + 2, .008f) &&
                LandmarkInFrame(p, hip + 4, .008f) && Length2D(p, hip) >= .12f &&
                Vector3.Distance(p.World[hip], p.World[hip + 2]) >= .10f &&
                Vector3.Distance(p.World[hip + 2], p.World[hip + 4]) >= .10f;
        }

        public static bool Usable(TaiChiCameraPose p) => LegVisible(p, 23) && LegVisible(p, 24);

        public static bool LegFramedForSetup(TaiChiCameraPose p, bool left)
        {
            int hip = left ? 23 : 24;
            // A visible ankle can sit just above the lower edge while the foot is cut off.
            return LegVisible(p, hip) && (LandmarkInFrame(p, hip + 6, .025f) || LandmarkInFrame(p, hip + 8, .025f));
        }

        // Projects a MediaPipe World point (relative to hips) into the calibrated,
        // gravity-leveled player frame: +X right, +Y physically up, +Z forward toward camera.
        Vector3 Local(Vector3 point, Vector3 hips)
        {
            Vector3 delta = (point - hips) / bodyLength;
            return new Vector3(
                Vector3.Dot(delta, rightAxis),
                Vector3.Dot(delta, upAxis),
                Vector3.Dot(delta, forwardAxis));
        }

        void BreakObservation()
        {
            if (drill >= 0 && hasStart && Observations[drill] == StepObservation.Incomplete)
                Observations[drill] = StepObservation.Partial;
            hasStart = raisedExpected = raisedOther = false;
            baselineSamples.Clear();
            candidate = StepObservation.Unobserved;
        }

        public void Accept(TaiChiCameraPose p, double now, bool matching, float progress, bool preparing = false)
        {
            if (p == null || p.CapturedAt <= lastTime || p.CapturedAt > now || now - p.CapturedAt > MaxAge) return;
            float gap = lastTime >= 0 ? (float)(p.CapturedAt - lastTime) : 0f;
            if (lastTime >= 0 && gap > MaxAge)
            {
                stableCount = 0;
                calibrationSamples.Clear();
                visible = false;
                ResetFilters();
                BreakObservation();
            }

            lastTime = p.CapturedAt;
            FramesReceived++;
            VisibleSkeleton = p.Detected ? p : null;
            bool legsVisible = preparing ? LegFramedForSetup(p, true) && LegFramedForSetup(p, false) : Usable(p);
            if (!legsVisible)
            {
                if (preparing) { Calibrated = false; calibrationSamples.Clear(); }
                visible = false;
                stableCount = 0;
                candidate = StepObservation.Unobserved;
                if (lastGood >= 0 && lastTime - lastGood > BriefGap)
                {
                    ResetFilters();
                    BreakObservation();
                }
                return;
            }

            FramesWithVisibleLegs++;
            bool reacquiredAfterGap = lastGood < 0 || (!visible && lastTime - lastGood > BriefGap);
            if (reacquiredAfterGap)
                ResetFilters();

            // Apply adaptive One-Euro filtering to landmarks before calibration, knee bend,
            // foot offsets, and step evaluation so jitter never poisons baselines or HUD angles.
            float filterDt = reacquiredAfterGap ? 0f : Mathf.Clamp(gap, 1e-4f, (float)MaxAge);
            foreach (int idx in FilteredWorldIndices)
            {
                bool confident = p.Confidence[idx] >= MinFootTipConfidence &&
                    Finite(p.World[idx].x) && Finite(p.World[idx].y) && Finite(p.World[idx].z);
                if (confident) filteredWorld[idx] = worldFilters[idx].Filter(p.World[idx], filterDt);
                else worldFilters[idx].Reset();
            }
            foreach (int idx in FilteredImageIndices)
            {
                if (p.Confidence[idx] >= MinFootTipConfidence)
                    filteredImage[idx] = imageFilters[idx].Filter(p.Image[idx], filterDt);
                else
                    imageFilters[idx].Reset();
            }

            var l = Pixel(filteredImage[27], p.Aspect);
            var r = Pixel(filteredImage[28], p.Aspect);

            // A brief occlusion may resume at the last observed pose. Movement across a gap
            // cannot count as a witnessed step. The dwell timer restarts after every gap.
            if (!visible && (hasStart || baselineSamples.Count > 0) && (lastTime - lastGood > BriefGap ||
                Mathf.Max(Vector2.Distance(l, leftImage), Vector2.Distance(r, rightImage)) > .055f * imageLength))
                BreakObservation();
            lastGood = lastTime;

            var hips = (filteredWorld[23] + filteredWorld[24]) * .5f;
            float scale = (Length2D(p, 23) + Length2D(p, 24)) * .5f;
            var horizontalHip = filteredWorld[24] - filteredWorld[23];
            horizontalHip.y = 0f;
            bool facingCamera = horizontalHip.sqrMagnitude >= .01f && Mathf.Abs(horizontalHip.x) >= .65f * horizontalHip.magnitude;

            if (preparing && Calibrated && (!facingCamera || gap > MaxAge ||
                Mathf.Max(Vector2.Distance(l, neutralLeftImage), Vector2.Distance(r, neutralRightImage)) > .045f * scale))
            {
                Calibrated = false;
                visible = false;
                stableCount = 0;
                calibrationSamples.Clear();
            }

            if (!Calibrated)
            {
                if (!facingCamera)
                {
                    stableCount = 0;
                    calibrationSamples.Clear();
                    return;
                }
                if (stableCount == 0 || Mathf.Max(Vector2.Distance(l, stableLeft), Vector2.Distance(r, stableRight)) > .045f * scale)
                {
                    stableCount = 1;
                    stableSince = lastTime;
                    stableLeft = l;
                    stableRight = r;
                    calibrationSamples.Clear();
                    calibrationSamples.Add(BuildCalibrationSample(p, l, r, scale));
                    return;
                }

                stableCount++;
                calibrationSamples.Add(BuildCalibrationSample(p, l, r, scale));
                if (stableCount < CalibrationMinFrames || lastTime - stableSince < CalibrationMinSeconds) return;
                CompleteCalibration();
            }

            leftLocal = Local(filteredWorld[27], hips);
            rightLocal = Local(filteredWorld[28], hips);
            leftImage = l;
            rightImage = r;
            LeftBend = KneeBend(filteredWorld[23], filteredWorld[25], filteredWorld[27]);
            RightBend = KneeBend(filteredWorld[24], filteredWorld[26], filteredWorld[28]);

            // Leveled 3D ground-relative height: immune to 2D perspective foreshortening
            // on forward/backward steps and immune to bilateral knee-bend squats.
            float supportFloorY = Mathf.Min(leftLocal.y, rightLocal.y);
            float blend = visible ? 1f - Mathf.Exp(-Mathf.Max(0, gap) / .06f) : 1f;
            smoothLeft = Vector3.Lerp(smoothLeft, FootOffset(leftLocal, restLeft, supportFloorY), blend);
            smoothRight = Vector3.Lerp(smoothRight, FootOffset(rightLocal, restRight, supportFloorY), blend);
            LeftFootOffset = smoothLeft;
            RightFootOffset = smoothRight;

            // Measured 3D knee pole hints and heel->toe foot orientation for the teaching mirror.
            LeftKneeHint = ComputeKneeHint(Local(filteredWorld[23], hips), Local(filteredWorld[25], hips), leftLocal);
            RightKneeHint = ComputeKneeHint(Local(filteredWorld[24], hips), Local(filteredWorld[26], hips), rightLocal);
            UpdateFootOrientation(p, hips, filterDt, true);
            UpdateFootOrientation(p, hips, filterDt, false);

            visible = true;
            if (matching && drill >= 0) Evaluate(progress);
        }

        CalibrationSample BuildCalibrationSample(TaiChiCameraPose p, Vector2 ankleImgL, Vector2 ankleImgR, float scale)
        {
            bool hasShoulders = LandmarkInFrame(p, 11, .008f) && LandmarkInFrame(p, 12, .008f);
            bool hasFootL = LandmarkInFrame(p, 29, .008f, MinFootTipConfidence) && LandmarkInFrame(p, 31, .008f, MinFootTipConfidence);
            bool hasFootR = LandmarkInFrame(p, 30, .008f, MinFootTipConfidence) && LandmarkInFrame(p, 32, .008f, MinFootTipConfidence);
            return new CalibrationSample
            {
                hipL = filteredWorld[23],
                hipR = filteredWorld[24],
                ankleL = filteredWorld[27],
                ankleR = filteredWorld[28],
                shoulderL = filteredWorld[11],
                shoulderR = filteredWorld[12],
                heelL = filteredWorld[29],
                toeL = filteredWorld[31],
                heelR = filteredWorld[30],
                toeR = filteredWorld[32],
                hasShoulders = hasShoulders,
                hasFootL = hasFootL,
                hasFootR = hasFootR,
                imgHipL = filteredImage[23],
                imgHipR = filteredImage[24],
                imgAnkleL = ankleImgL,
                imgAnkleR = ankleImgR,
                scale = scale,
                bodyLength = (Length3D(filteredWorld, 23) + Length3D(filteredWorld, 24)) * .5f
            };
        }

        void CompleteCalibration()
        {
            int n = calibrationSamples.Count;
            Vector3 medHipL = MedianVec3(s => s.hipL);
            Vector3 medHipR = MedianVec3(s => s.hipR);
            Vector3 medAnkleL = MedianVec3(s => s.ankleL);
            Vector3 medAnkleR = MedianVec3(s => s.ankleR);
            Vector2 medImgHipL = MedianVec2(s => s.imgHipL);
            Vector2 medImgHipR = MedianVec2(s => s.imgHipR);
            neutralLeftImage = MedianVec2(s => s.imgAnkleL);
            neutralRightImage = MedianVec2(s => s.imgAnkleR);
            imageLength = Mathf.Max(.05f, MedianFloat(s => s.scale));
            bodyLength = Mathf.Max(.20f, MedianFloat(s => s.bodyLength));

            float sign = Mathf.Sign(medImgHipR.x - medImgHipL.x);
            xSign = sign == 0f ? -1f : sign;

            // Estimate physical gravity/up axis from the standing body to level tilted laptop cameras.
            Vector3 medHips = (medHipL + medHipR) * .5f;
            Vector3 medAnkles = (medAnkleL + medAnkleR) * .5f;
            int shoulderCount = 0;
            for (int i = 0; i < n; i++) if (calibrationSamples[i].hasShoulders) shoulderCount++;
            Vector3 downEstimate;
            if (shoulderCount * 2 >= n)
            {
                Vector3 medShoulders = (MedianVec3Filtered(s => s.hasShoulders, s => s.shoulderL) +
                                        MedianVec3Filtered(s => s.hasShoulders, s => s.shoulderR)) * .5f;
                downEstimate = medAnkles - medShoulders;
            }
            else
            {
                downEstimate = medAnkles - medHips;
            }

            // In MediaPipe World, +Y is camera-down, so un-tilted physical UP is Vector3.down (0, -1, 0).
            if (downEstimate.sqrMagnitude > .04f)
            {
                Vector3 rawUp = (-downEstimate).normalized;
                float tilt = Vector3.Angle(rawUp, Vector3.down);
                upAxis = tilt <= MaxCameraTiltDegrees
                    ? rawUp
                    : Vector3.RotateTowards(Vector3.down, rawUp, MaxCameraTiltDegrees * Mathf.Deg2Rad, 0f).normalized;
            }
            else
            {
                upAxis = Vector3.down;
            }
            CameraTiltDegrees = Vector3.Angle(upAxis, Vector3.down);

            // Orthonormal right-handed/Unity floor frame: +X right, +Y up, +Z forward (toward camera).
            Vector3 hipSpan = Vector3.ProjectOnPlane(medHipR - medHipL, upAxis);
            rightAxis = hipSpan.sqrMagnitude > 1e-4f ? hipSpan.normalized : Vector3.left;
            forwardAxis = Vector3.Cross(upAxis, rightAxis);
            forwardAxis = forwardAxis.sqrMagnitude > 1e-4f ? forwardAxis.normalized : Vector3.back;
            if (Vector3.Dot(forwardAxis, Vector3.back) < 0f) forwardAxis = -forwardAxis;

            restLeft = Local(medAnkleL, medHips);
            restRight = Local(medAnkleR, medHips);

            // Capture neutral standing foot pitch so flat feet read 0 degrees.
            restLeftFootPitch = CalibratedFootPitch(true, medHips);
            restRightFootPitch = CalibratedFootPitch(false, medHips);

            calibrationSamples.Clear();
            Calibrated = true;
        }

        float CalibratedFootPitch(bool isLeft, Vector3 medHips)
        {
            int count = 0;
            for (int i = 0; i < calibrationSamples.Count; i++)
                if (isLeft ? calibrationSamples[i].hasFootL : calibrationSamples[i].hasFootR) count++;
            if (count == 0) return 0f;
            Vector3 heel = MedianVec3Filtered(s => isLeft ? s.hasFootL : s.hasFootR, s => isLeft ? s.heelL : s.heelR);
            Vector3 toe = MedianVec3Filtered(s => isLeft ? s.hasFootL : s.hasFootR, s => isLeft ? s.toeL : s.toeR);
            Vector3 footVec = Local(toe, medHips) - Local(heel, medHips);
            float horiz = new Vector2(footVec.x, footVec.z).magnitude;
            return horiz > .02f ? Mathf.Atan2(footVec.y, horiz) * Mathf.Rad2Deg : 0f;
        }

        void UpdateFootOrientation(TaiChiCameraPose p, Vector3 hips, float dt, bool isLeft)
        {
            int heelIdx = isLeft ? 29 : 30;
            int toeIdx = isLeft ? 31 : 32;
            var yawFilter = isLeft ? leftYawFilter : rightYawFilter;
            var pitchFilter = isLeft ? leftPitchFilter : rightPitchFilter;
            float restPitch = isLeft ? restLeftFootPitch : restRightFootPitch;

            if (LandmarkInFrame(p, heelIdx, .008f, MinFootTipConfidence) &&
                LandmarkInFrame(p, toeIdx, .008f, MinFootTipConfidence))
            {
                Vector3 footVec = Local(filteredWorld[toeIdx], hips) - Local(filteredWorld[heelIdx], hips);
                float horiz = new Vector2(footVec.x, footVec.z).magnitude;
                if (horiz > .025f)
                {
                    float rawYaw = Mathf.Clamp(Mathf.Atan2(footVec.x, Mathf.Max(.02f, footVec.z)) * Mathf.Rad2Deg, -65f, 65f);
                    float rawPitch = Mathf.Clamp(Mathf.Atan2(footVec.y, horiz) * Mathf.Rad2Deg - restPitch, -35f, 35f);
                    float yaw = yawFilter.Filter(rawYaw, dt);
                    float pitch = pitchFilter.Filter(rawPitch, dt);
                    if (isLeft) { LeftFootYaw = yaw; LeftFootPitch = pitch; }
                    else { RightFootYaw = yaw; RightFootPitch = pitch; }
                    return;
                }
            }

            // Gently relax toward neutral when toes/heels are temporarily occluded.
            float relax = 1f - Mathf.Exp(-Mathf.Max(0, dt) * 4f);
            if (isLeft)
            {
                LeftFootYaw = Mathf.Lerp(LeftFootYaw, 0f, relax);
                LeftFootPitch = Mathf.Lerp(LeftFootPitch, 0f, relax);
            }
            else
            {
                RightFootYaw = Mathf.Lerp(RightFootYaw, 0f, relax);
                RightFootPitch = Mathf.Lerp(RightFootPitch, 0f, relax);
            }
        }

        static Vector3 ComputeKneeHint(Vector3 hip, Vector3 knee, Vector3 ankle)
        {
            Vector3 leg = ankle - hip;
            if (leg.sqrMagnitude < 1e-4f) return Vector3.forward;
            Vector3 bend = Vector3.ProjectOnPlane(knee - hip, leg);
            if (bend.sqrMagnitude < .0004f) return Vector3.forward;
            bend.Normalize();
            // Anatomical safety guard: keep the pole forward-facing so the knee never hyperextends backward.
            if (bend.z < .25f)
                bend = new Vector3(bend.x, bend.y, .25f).normalized;
            return bend;
        }

        static Vector3 FootOffset(Vector3 local, Vector3 rest, float supportFloorY)
        {
            Vector3 result = (local - rest) * AvatarLegLength;
            result.y = Mathf.Clamp((local.y - supportFloorY) * AvatarLegLength, 0f, .27f);
            return Vector3.ClampMagnitude(result, .55f);
        }

        void Evaluate(float progress)
        {
            if (Observations[drill] == StepObservation.Matched) return;
            float start = drill == 5 ? .68f : drill == 0 ? .10f : drill <= 2 ? .13f : .16f;

            // Collect a short rolling window right before the stepping phase begins so the
            // drill baseline is a noise-resistant median rather than one noisy frame.
            if (!hasStart && progress < start)
            {
                if (baselineSamples.Count >= BaselineBufferCapacity) baselineSamples.RemoveAt(0);
                baselineSamples.Add(new BaselineSample
                {
                    leftLocal = leftLocal,
                    rightLocal = rightLocal,
                    leftImage = leftImage,
                    rightImage = rightImage,
                    leftBend = LeftBend,
                    rightBend = RightBend
                });
                return;
            }

            if (!hasStart)
            {
                if (baselineSamples.Count == 0 && progress > start + .04f)
                {
                    MissedStart = true;
                    return;
                }
                if (baselineSamples.Count > 0)
                {
                    startLeft = MedianBaselineVec3(s => s.leftLocal);
                    startRight = MedianBaselineVec3(s => s.rightLocal);
                    startLeftImage = MedianBaselineVec2(s => s.leftImage);
                    startRightImage = MedianBaselineVec2(s => s.rightImage);
                    startLeftBend = MedianBaselineFloat(s => s.leftBend);
                    startRightBend = MedianBaselineFloat(s => s.rightBend);
                }
                else
                {
                    startLeft = leftLocal;
                    startRight = rightLocal;
                    startLeftImage = leftImage;
                    startRightImage = rightImage;
                    startLeftBend = LeftBend;
                    startRightBend = RightBend;
                }
                hasStart = true;
            }

            if (progress < start || (drill != 5 && progress > .93f)) return;
            if (Observations[drill] == StepObservation.Unobserved || Observations[drill] == StepObservation.Partial)
                Observations[drill] = StepObservation.Incomplete;

            bool left = drill != 2 && drill != 4;
            Vector2 moving = (left ? leftImage - startLeftImage : rightImage - startRightImage) / imageLength;
            Vector2 other = (left ? rightImage - startRightImage : leftImage - startLeftImage) / imageLength;
            bool forward = drill == 1 || drill == 2;
            float depth = (leftLocal.z - startLeft.z) - (rightLocal.z - startRight.z);
            if (!left) depth = -depth;

            float lift3D = left
                ? (leftLocal.y - rightLocal.y) - (startLeft.y - startRight.y)
                : (rightLocal.y - leftLocal.y) - (startRight.y - startLeft.y);
            float bendChange = left ? LeftBend - startLeftBend : RightBend - startRightBend;
            float otherBendChange = left ? RightBend - startRightBend : LeftBend - startLeftBend;

            raisedExpected |= lift3D > .045f || other.y - moving.y > .045f || bendChange - otherBendChange > 9f;
            raisedOther |= -lift3D > .045f || moving.y - other.y > .045f || otherBendChange - bendChange > 9f;

            // Cloud hands closes the right foot to the left. The last drill closes the left to the right.
            float direction = drill == 5 ? 1f : -1f;
            float signedStep = moving.x * xSign * direction;
            float changeInSeparation = (moving.x - other.x) * xSign * direction;
            bool correct = forward ? raisedExpected && depth > .13f :
                signedStep > .11f && changeInSeparation > .13f && Mathf.Abs(other.x) < Mathf.Abs(moving.x) * .78f;
            bool wrongFoot = forward ? depth < -.14f && raisedOther && !raisedExpected :
                Mathf.Abs(other.x) > .14f && Mathf.Abs(moving.x) < Mathf.Abs(other.x) * .60f;
            bool backwards = forward ? depth < -.14f && raisedExpected && !raisedOther : signedStep < -.13f;

            var next = correct ? StepObservation.Matched : wrongFoot ? StepObservation.WrongFoot :
                (backwards ? StepObservation.WrongDirection : StepObservation.Incomplete);
            if (next != candidate) { candidate = next; candidateSince = lastTime; }
            if (next != StepObservation.Incomplete && lastTime - candidateSince >= .16)
                Observations[drill] = next;
        }

        public JObject Metrics()
        {
            if (!Used) return null;
            var drills = new JArray();
            int matched = 0;
            for (int i = 0; i < Observations.Length; i++)
            {
                drills.Add(new JObject { ["drill"] = i + 1, ["observation"] = Observations[i].ToString() });
                if (Observations[i] == StepObservation.Matched) matched++;
            }
            return new JObject
            {
                ["method"] = string.IsNullOrEmpty(ModelId) ? "mediapipe_pose_full_v2" : ModelId,
                ["matchedDrills"] = matched,
                ["cameraPracticeSeconds"] = Math.Round(CameraSeconds, 2),
                ["trackedPracticeSeconds"] = Math.Round(TrackedSeconds, 2),
                ["coverage"] = CameraSeconds > 0 ? new JValue(Math.Round(TrackedSeconds / CameraSeconds, 3)) : JValue.CreateNull(),
                ["cameraTiltDegrees"] = Math.Round(CameraTiltDegrees, 1),
                ["evaluatedDrills"] = EvaluatedDrills,
                ["meanKneeBendDegrees"] = TrackedSeconds > 0 ? (JToken)new JObject
                {
                    ["left"] = Math.Round(leftBendSeconds / TrackedSeconds, 1),
                    ["right"] = Math.Round(rightBendSeconds / TrackedSeconds, 1)
                } : JValue.CreateNull(),
                ["drills"] = drills
            };
        }

        float MedianFloat(Func<CalibrationSample, float> selector)
        {
            var values = new float[calibrationSamples.Count];
            for (int i = 0; i < values.Length; i++) values[i] = selector(calibrationSamples[i]);
            return Median(values);
        }

        Vector2 MedianVec2(Func<CalibrationSample, Vector2> selector)
        {
            int n = calibrationSamples.Count;
            var xs = new float[n]; var ys = new float[n];
            for (int i = 0; i < n; i++) { var v = selector(calibrationSamples[i]); xs[i] = v.x; ys[i] = v.y; }
            return new Vector2(Median(xs), Median(ys));
        }

        Vector3 MedianVec3(Func<CalibrationSample, Vector3> selector)
        {
            int n = calibrationSamples.Count;
            var xs = new float[n]; var ys = new float[n]; var zs = new float[n];
            for (int i = 0; i < n; i++) { var v = selector(calibrationSamples[i]); xs[i] = v.x; ys[i] = v.y; zs[i] = v.z; }
            return new Vector3(Median(xs), Median(ys), Median(zs));
        }

        Vector3 MedianVec3Filtered(Func<CalibrationSample, bool> predicate, Func<CalibrationSample, Vector3> selector)
        {
            var xs = new List<float>(calibrationSamples.Count);
            var ys = new List<float>(calibrationSamples.Count);
            var zs = new List<float>(calibrationSamples.Count);
            for (int i = 0; i < calibrationSamples.Count; i++)
            {
                if (!predicate(calibrationSamples[i])) continue;
                var v = selector(calibrationSamples[i]);
                xs.Add(v.x); ys.Add(v.y); zs.Add(v.z);
            }
            if (xs.Count == 0) return Vector3.zero;
            return new Vector3(Median(xs.ToArray()), Median(ys.ToArray()), Median(zs.ToArray()));
        }

        float MedianBaselineFloat(Func<BaselineSample, float> selector)
        {
            var values = new float[baselineSamples.Count];
            for (int i = 0; i < values.Length; i++) values[i] = selector(baselineSamples[i]);
            return Median(values);
        }

        Vector2 MedianBaselineVec2(Func<BaselineSample, Vector2> selector)
        {
            int n = baselineSamples.Count;
            var xs = new float[n]; var ys = new float[n];
            for (int i = 0; i < n; i++) { var v = selector(baselineSamples[i]); xs[i] = v.x; ys[i] = v.y; }
            return new Vector2(Median(xs), Median(ys));
        }

        Vector3 MedianBaselineVec3(Func<BaselineSample, Vector3> selector)
        {
            int n = baselineSamples.Count;
            var xs = new float[n]; var ys = new float[n]; var zs = new float[n];
            for (int i = 0; i < n; i++) { var v = selector(baselineSamples[i]); xs[i] = v.x; ys[i] = v.y; zs[i] = v.z; }
            return new Vector3(Median(xs), Median(ys), Median(zs));
        }

        static float Median(float[] values)
        {
            Array.Sort(values);
            int mid = values.Length / 2;
            return values.Length % 2 == 0 ? (values[mid - 1] + values[mid]) * .5f : values[mid];
        }
    }
}
