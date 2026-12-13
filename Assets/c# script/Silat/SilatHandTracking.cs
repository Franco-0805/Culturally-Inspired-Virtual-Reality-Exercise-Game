using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Hands;

namespace Silat
{
    internal enum SilatHandShape { Unknown, OpenPalm, Fist }

    internal readonly struct SilatHandSample
    {
        public readonly Vector3 Position;
        public readonly bool HasPosition;
        public readonly bool HasFingers;
        public readonly SilatHandShape Shape;
        public readonly float PinchDistance;

        public SilatHandSample(Vector3 position, bool hasFingers, SilatHandShape shape, float pinchDistance)
        {
            Position = position;
            HasPosition = true;
            HasFingers = hasFingers;
            Shape = shape;
            PinchDistance = pinchDistance;
        }
    }

    internal static class SilatHandPose
    {
        public static bool TryMeasureFinger(Vector3 wrist, Vector3 proximal, Vector3 middle, Vector3 distal,
            out SilatHandShape shape)
        {
            shape = SilatHandShape.Unknown;
            Vector3 palm = proximal - wrist;
            Vector3 baseSegment = middle - proximal;
            Vector3 middleSegment = distal - middle;
            if (!ValidSegment(palm) || !ValidSegment(baseSegment) || !ValidSegment(middleSegment))
                return false;

            float knuckle = Vector3.Angle(palm, baseSegment);
            float bend = Vector3.Angle(baseSegment, middleSegment);
            if (knuckle <= 50f && bend <= 35f) shape = SilatHandShape.OpenPalm;
            if (knuckle >= 30f && bend >= 43f) shape = SilatHandShape.Fist;
            return true;
        }

        static bool ValidSegment(Vector3 segment)
        {
            float squared = segment.sqrMagnitude;
            return squared >= .003f * .003f && squared < float.PositiveInfinity;
        }

        public static SilatHandShape Classify(int open, int fist, bool relaxed)
        {
            int required = relaxed ? 3 : 4;
            if (open >= required && fist == 0) return SilatHandShape.OpenPalm;
            if (fist >= required && open == 0) return SilatHandShape.Fist;
            return SilatHandShape.Unknown;
        }

        public static bool Matches(SilatHandSample sample, SilatHandShape expected, Vector3 target, float radius)
        {
            return sample.HasPosition && sample.HasFingers && expected != SilatHandShape.Unknown &&
                sample.Shape == expected && (sample.Position - target).sqrMagnitude <= radius * radius;
        }
    }

    internal sealed class SilatCoachHand
    {
        readonly Transform wrist;
        readonly Transform[] fingers = new Transform[12];
        SilatHandShape lastShape = SilatHandShape.OpenPalm;

        public SilatCoachHand(Animator animator, bool left)
        {
            wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            int index = (int)(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            for (int i = 0; i < fingers.Length; i++)
                fingers[i] = animator.GetBoneTransform((HumanBodyBones)(index + i));
        }

        public Vector3 PalmPosition
        {
            get
            {
                var middleKnuckle = fingers[3];
                var ringKnuckle = fingers[6];
                // The coach rig has no palm joint. Estimate it from the wrist and middle knuckles.
                return middleKnuckle && ringKnuckle
                    ? (2f * wrist.position + middleKnuckle.position + ringKnuckle.position) * .25f
                    : wrist.position;
            }
        }

        // Keep the last clear cue during the blend between open and closed hands.
        public SilatHandShape ReadShape()
        {
            int open = 0, fist = 0;
            for (int i = 0; wrist && i < fingers.Length; i += 3)
            {
                var proximal = fingers[i];
                var middle = fingers[i + 1];
                var distal = fingers[i + 2];
                if (!proximal || !middle || !distal) continue;
                if (!SilatHandPose.TryMeasureFinger(wrist.position, proximal.position, middle.position,
                    distal.position, out var shape)) continue;
                if (shape == SilatHandShape.OpenPalm) open++;
                if (shape == SilatHandShape.Fist) fist++;
            }
            var measured = SilatHandPose.Classify(open, fist, true);
            if (measured != SilatHandShape.Unknown) lastShape = measured;
            return lastShape;
        }
    }

    internal sealed class SilatInputMode
    {
        public bool UsesBareHands { get; private set; }
        float bothHandsSince = -1f;
        float fallbackSince = -1f;

        public void Update(bool leftHand, bool rightHand, bool controllerPair, float now)
        {
            if (leftHand && rightHand)
            {
                if (bothHandsSince < 0f) bothHandsSince = now;
                if (now - bothHandsSince >= .12f) UsesBareHands = true;
            }
            else bothHandsSince = -1f;

            if (UsesBareHands && !leftHand && !rightHand && controllerPair)
            {
                if (fallbackSince < 0f) fallbackSince = now;
                if (now - fallbackSince >= .7f) UsesBareHands = false;
            }
            else fallbackSince = -1f;
        }

        public void ClearTimers()
        {
            bothHandsSince = fallbackSince = -1f;
        }
    }

    // OpenXR joint poses are in tracking space, just like the HMD's local pose.
    internal sealed class SilatHandTracking
    {
        internal const float MaxSampleAge = .15f;
        static readonly XRHandJointID[] FingerStarts =
        {
            XRHandJointID.IndexProximal, XRHandJointID.MiddleProximal,
            XRHandJointID.RingProximal, XRHandJointID.LittleProximal
        };

        readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
        readonly List<Button> buttons = new List<Button>();
        readonly SilatInputMode mode = new SilatInputMode();
        readonly Transform trackingSpace;
        XRHandSubsystem subsystem;
        SilatHandSample left, right;
        float lastUpdate = float.NegativeInfinity;
        float nextDiscovery;
        bool leftPinchArmed, rightPinchArmed;

        public SilatHandTracking(Transform head)
        {
            var origin = head ? head.GetComponentInParent<XROrigin>() : null;
            trackingSpace = origin && origin.CameraFloorOffsetObject
                ? origin.CameraFloorOffsetObject.transform : head ? head.parent : null;
        }

        public bool UsesBareHands => mode.UsesBareHands;

        public SilatHandSample GetHand(bool isLeft)
        {
            return IsFresh(lastUpdate, Time.unscaledTime) ? (isLeft ? left : right) : default;
        }

        public static bool IsFresh(float sampleTime, float now) => now - sampleTime <= MaxSampleAge;

        public void Update(SilatActivation station, bool controllerPair)
        {
            float now = Time.unscaledTime;
            if ((subsystem == null || !subsystem.running) && now >= nextDiscovery)
            {
                nextDiscovery = now + .5f;
                SubsystemManager.GetSubsystems(subsystems);
                foreach (var candidate in subsystems)
                {
                    if (!candidate.running) continue;
                    if (subsystem != null) subsystem.updatedHands -= OnHandsUpdated;
                    subsystem = candidate;
                    subsystem.updatedHands += OnHandsUpdated;
                    break;
                }
            }

            var leftHand = GetHand(true);
            var rightHand = GetHand(false);
            mode.Update(leftHand.HasPosition, rightHand.HasPosition, controllerPair, now);
            if (!UsesBareHands) return;
            bool leftClick = PinchPressed(leftHand.PinchDistance, leftHand.HasPosition, ref leftPinchArmed);
            bool rightClick = PinchPressed(rightHand.PinchDistance, rightHand.HasPosition, ref rightPinchArmed);
            if (leftClick || rightClick) ClickLookedAtButton(station);
        }

        public void ClearSamples()
        {
            lastUpdate = float.NegativeInfinity;
            leftPinchArmed = rightPinchArmed = false;
            mode.ClearTimers();
        }

        public void Stop()
        {
            if (subsystem != null) subsystem.updatedHands -= OnHandsUpdated;
            subsystem = null;
            nextDiscovery = 0f;
            ClearSamples();
        }

        void OnHandsUpdated(XRHandSubsystem source, XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType type)
        {
            if (type != XRHandSubsystem.UpdateType.Dynamic) return;
            left = (flags & XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints) != 0 ? ReadHand(source.leftHand) : default;
            right = (flags & XRHandSubsystem.UpdateSuccessFlags.RightHandJoints) != 0 ? ReadHand(source.rightHand) : default;
            lastUpdate = Time.unscaledTime;
        }

        SilatHandSample ReadHand(XRHand hand)
        {
            if (!hand.isTracked || !TryJoint(hand, XRHandJointID.Palm, out var palm)) return default;

            bool hasFingers = TryJoint(hand, XRHandJointID.Wrist, out var wrist);
            int open = 0, fist = 0;
            foreach (var start in FingerStarts)
            {
                if (!TryJoint(hand, start, out var proximal) ||
                    !TryJoint(hand, start + 1, out var middle) ||
                    !TryJoint(hand, start + 2, out var distal) ||
                    !SilatHandPose.TryMeasureFinger(wrist, proximal, middle, distal, out var shape))
                {
                    hasFingers = false;
                    break;
                }
                if (shape == SilatHandShape.OpenPalm) open++;
                if (shape == SilatHandShape.Fist) fist++;
            }
            float pinch = float.PositiveInfinity;
            if (TryJoint(hand, XRHandJointID.IndexTip, out var index) &&
                TryJoint(hand, XRHandJointID.ThumbTip, out var thumb))
                pinch = Vector3.Distance(index, thumb);

            Vector3 position = trackingSpace ? trackingSpace.TransformPoint(palm) : palm;
            return new SilatHandSample(position, hasFingers,
                hasFingers ? SilatHandPose.Classify(open, fist, false) : SilatHandShape.Unknown, pinch);
        }

        static bool TryJoint(XRHand hand, XRHandJointID id, out Vector3 position)
        {
            position = default;
            if (!hand.GetJoint(id).TryGetPose(out var pose) || !(pose.position.sqrMagnitude < float.PositiveInfinity))
                return false;
            position = pose.position;
            return true;
        }

        public static bool PinchPressed(float distance, bool tracked, ref bool armed)
        {
            if (!tracked || !(distance < float.PositiveInfinity))
            {
                armed = false;
                return false;
            }
            if (distance >= .04f) armed = true;
            if (!armed || distance > .022f) return false;
            armed = false;
            return true;
        }

        void ClickLookedAtButton(SilatActivation station)
        {
            if (!station.head || (station.training && station.training.IsRunning)) return;
            station.GetComponentsInChildren(false, buttons);
            var gaze = new Ray(station.head.position, station.head.forward);
            Button closest = null;
            float nearest = 8f;
            foreach (var button in buttons)
            {
                if (!button.IsActive() || !button.IsInteractable() || !(button.transform is RectTransform rect))
                    continue;
                var plane = new Plane(rect.forward, rect.position);
                if (!plane.Raycast(gaze, out float distance) || distance >= nearest) continue;
                if (!rect.rect.Contains(rect.InverseTransformPoint(gaze.GetPoint(distance)))) continue;
                nearest = distance;
                closest = button;
            }
            if (closest) closest.onClick.Invoke();
        }
    }
}
