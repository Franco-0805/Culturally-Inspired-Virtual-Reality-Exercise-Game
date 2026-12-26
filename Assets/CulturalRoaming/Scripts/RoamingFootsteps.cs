using UnityEngine;

namespace CulturalRoaming
{
    // Sample the final position after simulator grounding and arena contact correction.
    [DefaultExecutionOrder(11000)]
    internal sealed class RoamingFootsteps : MonoBehaviour
    {
        const float StepDistance = .62f;
        CulturalRoamingModule module;
        CharacterController capsule;
        AudioSource source;
        AudioLowPassFilter filter;
        AudioClip[] clips;
        Vector3 previous, strideOrigin;
        float stationarySeconds;
        bool hasPosition;
        int soundIndex;

        public void Initialize(CulturalRoamingModule owner, AudioClip[] sounds)
        {
            module = owner;
            clips = sounds;
            capsule = owner.origin.GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            filter = gameObject.AddComponent<AudioLowPassFilter>();
        }

        void LateUpdate()
        {
            if (!module || !module.origin || clips == null || clips.Length == 0) return;
            var eye = module.origin.Camera.transform.position;
            bool walking = !module.IsTravelling && !module.IsResting && !module.PrayerInProgress &&
                (!capsule || (capsule.enabled && capsule.isGrounded));
            if (AdvanceStride(eye, Time.deltaTime, walking)) PlayStep(eye);
        }

        void OnDisable() => hasPosition = false;

        bool AdvanceStride(Vector3 eye, float seconds, bool walking)
        {
            Vector3 delta = eye - previous;
            previous = eye;
            if (!hasPosition || !walking || seconds <= 0f || delta.sqrMagnitude > 1f)
            {
                hasPosition = true;
                strideOrigin = eye;
                stationarySeconds = 0f;
                return false;
            }
            delta.y = 0f;
            float minimum = .22f * seconds;
            if (delta.sqrMagnitude < minimum * minimum)
            {
                stationarySeconds += seconds;
                if (stationarySeconds >= .2f) strideOrigin = eye;
                return false;
            }
            stationarySeconds = 0f;
            // A swivel or a lean and return covers a path but does not take a step.
            // Preserve the overshoot for smooth cadence at different refresh rates.
            Vector3 stride = eye - strideOrigin;
            stride.y = 0f;
            if (stride.sqrMagnitude < StepDistance * StepDistance) return false;
            strideOrigin += stride.normalized * StepDistance;
            return true;
        }

        void PlayStep(Vector3 eye)
        {
            var name = Physics.Raycast(eye, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.collider.name.ToLowerInvariant() : "";
            bool wood = name.Contains("plank") || name.Contains("boardwalk") || name.Contains("walkway");
            bool soft = (hit.collider && hit.collider is TerrainCollider) ||
                name.Contains("grass") || name.Contains("sand") || name.Contains("ground");
            filter.cutoffFrequency = soft ? 1450f : wood ? 3200f : 6000f;
            source.pitch = (soft ? .90f : wood ? .96f : 1.05f) + Random.Range(-.05f, .05f);
            var clip = clips[soundIndex++ % clips.Length];
            if (clip) source.PlayOneShot(clip, soft ? .22f : .32f);
        }
    }
}
