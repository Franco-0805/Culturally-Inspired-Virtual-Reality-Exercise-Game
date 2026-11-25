using System.Collections;
using UnityEngine;

namespace CulturalRoaming
{
    // This pivot sits at the target stand's feet. It moves within its own lane.
    public sealed class KapakTargetMotion : MonoBehaviour
    {
        public KapakTarget target;
        public float laneHalfWidth = .55f;
        public float travelSpeed = .38f;
        public float fallAngle = 78f;
        public bool CanBeHit => state == State.Ready;
        public bool IsMoving => movementEnabled && state == State.Ready;
        public bool IsDown => state == State.Falling || state == State.Down || state == State.Rising;
        public int HitCount { get; private set; }
        public int RelocationCount { get; private set; }

        enum State { Ready, Falling, Down, Rising }
        State state;
        Vector3 homeLocalPosition;
        Quaternion homeLocalRotation;
        float laneCenter;
        float travelPhase;
        bool movementEnabled;
        Coroutine knockdown;

        void Awake()
        {
            homeLocalPosition = transform.localPosition;
            homeLocalRotation = transform.localRotation;
            travelPhase = Mathf.Abs(homeLocalPosition.x) * .7f;
        }

        void Update()
        {
            if (!IsMoving) return;
            travelPhase += Time.deltaTime * travelSpeed / Mathf.Max(.01f, laneHalfWidth);
            var p = homeLocalPosition;
            p.x += laneCenter + Mathf.Sin(travelPhase) * laneHalfWidth;
            transform.localPosition = p;
        }

        public void BeginMoving() { movementEnabled = true; }

        public void ResetSession()
        {
            if (knockdown != null) StopCoroutine(knockdown);
            knockdown = null;
            movementEnabled = false;
            state = State.Ready;
            transform.localPosition = homeLocalPosition;
            transform.localRotation = homeLocalRotation;
        }

        public bool TryKnockDown(KapakAxe axe)
        {
            if (!CanBeHit) return false;
            HitCount++;
            state = State.Falling;
            knockdown = StartCoroutine(KnockDownAndRecover());
            return true;
        }

        IEnumerator KnockDownAndRecover()
        {
            Quaternion upright = homeLocalRotation;
            Quaternion flat = upright * Quaternion.Euler(fallAngle, 0f, 0f);
            yield return Rotate(upright, flat, .5f);
            state = State.Down;
            yield return new WaitForSeconds(1f);
            state = State.Rising;
            yield return Rotate(flat, upright, .65f);
            // Hold the target upright until every recent throw has finished.
            var challenge = GetComponentInParent<KapakChallenge>();
            while (challenge && challenge.AnyAxeInFlight) yield return null;
            float next;
            int tries = 0;
            do { next = Random.Range(-laneHalfWidth, laneHalfWidth); }
            while (Mathf.Abs(next - laneCenter) < .18f && ++tries < 8);
            laneCenter = next;
            var p = homeLocalPosition;
            p.x += laneCenter;
            transform.localPosition = p;
            transform.localRotation = upright;
            RelocationCount++;
            state = State.Ready;
            knockdown = null;
        }

        IEnumerator Rotate(Quaternion from, Quaternion to, float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
                transform.localRotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
            transform.localRotation = to;
        }

        void OnDisable()
        {
            if (knockdown != null) StopCoroutine(knockdown);
            knockdown = null;
            state = State.Ready;
            transform.localRotation = homeLocalRotation;
            transform.localPosition = homeLocalPosition;
        }
    }
}
