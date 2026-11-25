using UnityEngine;

namespace Silat
{
    // Session-level hand trails, shared by warm-up and future coach-following exercises.
    // Trails live outside the controller hierarchy so old points stay in world space.
    [DefaultExecutionOrder(1200)]
    public sealed class SilatHandTrails : MonoBehaviour
    {
        public SilatActivation station;
        public Transform leftAnchor, rightAnchor;
        public TrailRenderer leftTrail, rightTrail;
        [Min(.1f)] public float lifetime = 2;
        [Min(.001f)] public float width = .012f;
        [Min(.05f)] public float teleportDistance = .4f;
        public bool IsActive { get; private set; }
        bool focused = true;
        bool leftWasTracked, rightWasTracked;
        Vector3 lastLeft, lastRight;

        void Awake() { Clear(); }
        public void SetActive(bool value)
        {
            if (IsActive == value) return;
            IsActive = value;
            Clear();
        }
        // Call at the end of a complete training session, not at warm-up completion.
        public void EndSession() { SetActive(false); }
        public void Clear()
        {
            ResetTrail(leftTrail);
            ResetTrail(rightTrail);
            leftWasTracked = rightWasTracked = false;
        }
        static void ResetTrail(TrailRenderer trail)
        {
            if (!trail) return;
            trail.emitting = false;
            trail.Clear();
        }
        void LateUpdate()
        {
            if (!station) return;
            bool leftTracked = IsActive && focused && station.ControllerTracked(true);
            bool rightTracked = IsActive && focused && station.ControllerTracked(false);
            Follow(leftTrail, leftAnchor, leftTracked, ref leftWasTracked, ref lastLeft);
            Follow(rightTrail, rightAnchor, rightTracked, ref rightWasTracked, ref lastRight);
        }
        void Follow(TrailRenderer trail, Transform anchor, bool tracked, ref bool wasTracked, ref Vector3 last)
        {
            if (!trail || !anchor) return;
            trail.time = lifetime;
            trail.widthMultiplier = width;
            if (!tracked)
            {
                trail.emitting = false;
                wasTracked = false;
                return;
            }
            var position = anchor.position;
            if (!wasTracked || Vector3.Distance(position, last) > teleportDistance) trail.Clear();
            trail.transform.position = position;
            trail.emitting = true;
            wasTracked = true;
            last = position;
        }
        void OnApplicationFocus(bool value) { focused = value; if (!value) Clear(); }
        void OnApplicationPause(bool value) { OnApplicationFocus(!value); }
        void OnDisable() { IsActive = false; Clear(); }
    }
}
