using UnityEngine;

namespace FYP2.Dragon
{
    public sealed class DragonPaddleGrip
    {
        public const float RestHandSpan = .28f;
        const float MinimumHandSpacing = .12f;
        const float MinimumAxisLength = .004f;
        const float GripPress = .65f, GripRelease = .40f;
        const float SettleSeconds = .16f;

        Quaternion rotation;
        float lastSpan;
        bool hasAxis, armed;
        float strokeReadyAt;

        public bool UpperHeld { get; private set; }
        public bool LowerHeld { get; private set; }
        public bool HandsTracked { get; private set; }
        public bool HasStrokeSpacing { get; private set; }
        public bool CanStroke(float time) => armed && time >= strokeReadyAt;

        public void Reset()
        {
            hasAxis = armed = false;
            UpperHeld = LowerHeld = HandsTracked = HasStrokeSpacing = false;
        }

        public bool TryUpdate(Vector3 upperHand, bool upperTracked, float upperGrip,
            Vector3 lowerHand, bool lowerTracked, float lowerGrip, Quaternion bladeReference,
            float time, out Pose paddle, out float handSpan)
        {
            upperTracked &= upperHand.sqrMagnitude < float.PositiveInfinity;
            lowerTracked &= lowerHand.sqrMagnitude < float.PositiveInfinity;
            HandsTracked = upperTracked && lowerTracked;
            UpperHeld = upperTracked && upperGrip >= (UpperHeld ? GripRelease : GripPress);
            LowerHeld = lowerTracked && lowerGrip >= (LowerHeld ? GripRelease : GripPress);
            Vector3 shaft = upperHand - lowerHand;
            handSpan = HandsTracked ? shaft.magnitude : hasAxis ? lastSpan : RestHandSpan;
            HasStrokeSpacing = HandsTracked && handSpan >= MinimumHandSpacing;

            bool bothHeld = UpperHeld && LowerHeld && HasStrokeSpacing;
            if (bothHeld && !armed) strokeReadyAt = time + SettleSeconds;
            armed = bothHeld;

            Quaternion facing = hasAxis ? rotation : bladeReference;
            if (HandsTracked && handSpan >= MinimumAxisLength)
            {
                // The endpoints set the shaft exactly. Transport the blade face around that axis.
                Vector3 up = shaft / handSpan;
                Vector3 forward = Vector3.ProjectOnPlane(facing * Vector3.forward, up);
                if (forward.sqrMagnitude < .01f) forward = Vector3.ProjectOnPlane(facing * Vector3.right, up);
                facing = rotation = Quaternion.LookRotation(forward, up);
                lastSpan = handSpan;
                hasAxis = true;
            }

            // If one pose drops out, keep the paddle carried at the remaining tracked grip.
            Vector3 origin = lowerTracked ? lowerHand : upperHand - facing * (Vector3.up * handSpan);
            paddle = new Pose(origin, facing);
            return upperTracked || lowerTracked;
        }
    }
}
