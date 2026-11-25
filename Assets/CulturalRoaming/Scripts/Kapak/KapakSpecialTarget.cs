using UnityEngine;

namespace CulturalRoaming
{
    public sealed class KapakSpecialTarget : MonoBehaviour
    {
        KapakSpecialTargets course;
        Collider hitbox;
        public bool IsFlying { get; private set; }
        internal bool WasHit { get; private set; }

        internal void Initialize(KapakSpecialTargets owner, Collider targetCollider, bool flying)
        {
            course = owner;
            hitbox = targetCollider;
            IsFlying = flying;
            hitbox.isTrigger = true;
            hitbox.enabled = false;
        }

        internal void SetExposed(bool exposed) => hitbox.enabled = exposed && !WasHit;
        internal void ResetPass() => WasHit = false;

        internal bool CanIntercept(KapakAxe axe, bool preview) =>
            hitbox.enabled && course.CanIntercept(axe, IsFlying, preview);

        internal bool TryHit(KapakAxe axe)
        {
            if (!CanIntercept(axe, false) || !course.TryScore(axe, this)) return false;
            WasHit = true;
            hitbox.enabled = false;
            return true;
        }
    }
}
