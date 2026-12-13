using UnityEngine;

namespace CulturalRoaming
{
    [DefaultExecutionOrder(9000)]
    internal sealed class RoamingFootsteps : MonoBehaviour
    {
        const float StepDistance = .62f;
        CulturalRoamingModule module;
        CharacterController capsule;
        AudioSource source;
        AudioLowPassFilter filter;
        AudioClip[] clips;
        Vector3 previous;
        float progress;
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
            var delta = eye - previous;
            previous = eye;
            if (!hasPosition || module.IsTravelling || module.IsResting || delta.sqrMagnitude > 1f)
            {
                hasPosition = true;
                progress = 0;
                return;
            }
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance < .22f * Time.deltaTime || (capsule && !capsule.isGrounded)) return;
            progress += distance;
            if (progress < StepDistance) return;
            progress -= StepDistance;
            PlayStep(eye);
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
