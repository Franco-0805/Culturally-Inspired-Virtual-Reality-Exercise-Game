using UnityEngine;
namespace CulturalRoaming
{
    public sealed class KapakTarget : MonoBehaviour
    {
        public Vector3 faceCenter;
        public Vector3 faceNormal = Vector3.back;
        public float radius = .7f;
        KapakTargetMotion motion;
        void Awake() { motion = GetComponentInParent<KapakTargetMotion>(); }
        public void RegisterHit(KapakAxe axe)
        {
            if (motion && motion.TryKnockDown(axe))
            {
                var challenge = motion.GetComponentInParent<KapakChallenge>();
                if (challenge) challenge.OnTargetHit(axe);
            }
        }
        public bool Accepts(Vector3 point, Vector3 impactVelocity)
        {
            if (motion && !motion.CanBeHit) return false;
            Vector3 offset = point - transform.TransformPoint(faceCenter);
            Vector3 normal = transform.TransformDirection(faceNormal).normalized;
            float depth = Vector3.Dot(offset, normal);
            return Mathf.Abs(depth) < .22f && Vector3.ProjectOnPlane(offset, normal).magnitude <= radius && impactVelocity.sqrMagnitude > 1f;
        }
    }
}
