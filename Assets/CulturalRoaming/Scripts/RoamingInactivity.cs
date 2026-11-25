using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Times continuous idle play from tracked head and hand positions.</summary>
    public sealed class RoamingInactivity
    {
        public const float IntervalSeconds = 20f;
        public const int Points = 2;
        public const string Reason = "Inactivity";
        const float HeadTravel = .25f;
        const float HandTravel = .25f;

        Vector3 headAtActivity;
        Vector3? leftAtActivity, rightAtActivity;
        bool sampled;
        public float IdleSeconds { get; private set; }

        public void Reset()
        {
            sampled = false;
            IdleSeconds = 0;
        }

        public bool Tick(float seconds, bool active, Vector3 head, Vector3? left, Vector3? right)
        {
            if (!active)
            {
                Reset();
                return false;
            }

            if (!sampled || (head - headAtActivity).sqrMagnitude >= HeadTravel * HeadTravel ||
                Moved(left, leftAtActivity) || Moved(right, rightAtActivity))
            {
                sampled = true;
                headAtActivity = head;
                leftAtActivity = left;
                rightAtActivity = right;
                IdleSeconds = 0;
                return false;
            }

            // Reacquiring a controller establishes a baseline, rather than counting as exercise.
            if (!left.HasValue || !leftAtActivity.HasValue) leftAtActivity = left;
            if (!right.HasValue || !rightAtActivity.HasValue) rightAtActivity = right;
            IdleSeconds += Mathf.Max(0, seconds);
            if (IdleSeconds < IntervalSeconds) return false;
            IdleSeconds %= IntervalSeconds;
            return true;
        }

        static bool Moved(Vector3? current, Vector3? baseline) =>
            current.HasValue && baseline.HasValue &&
            (current.Value - baseline.Value).sqrMagnitude >= HandTravel * HandTravel;
    }
}
