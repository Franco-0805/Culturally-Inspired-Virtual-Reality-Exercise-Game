using System.Linq;
using UnityEngine;

namespace FYP2.Shared
{
    /// <summary>
    /// Anatomically clamped smooth Head & Neck gaze controller so cultural NPC guides
    /// (Tai Chi Grandmaster, Lantern Master Lin, Dragon Boat Quay Coach) naturally turn
    /// their gaze to maintain warm eye contact with the VR player in LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class NpcHeadGazeController : MonoBehaviour
    {
        [Tooltip("Optional explicit player eye/head transform; auto-resolves Camera.main if unset.")]
        public Transform targetHead;

        [Tooltip("Optional explicit neck & head bones; auto-resolved by bone name if unset.")]
        public Transform neckBone;
        public Transform headBone;

        [Range(10f, 65f)] public float maxYawDegrees = 48f;
        [Range(5f, 30f)] public float maxPitchDegrees = 18f;
        [Range(0.5f, 12f)] public float trackSpeed = 5.5f;
        [Range(2f, 25f)] public float engageDistance = 14f;

        [Tooltip("If true, the rig's forward face aligns with -transform.forward (e.g. VillageHeadRigged/TaiChiGuideRig).")]
        public bool faceIsNegativeForward = false;

        float currentYaw;
        float currentPitch;
        bool bonesResolved;

        // Track base local pose vs. last-written gaze pose so static/paused rigs (UI menus, Pause, Briefing)
        // never accumulate additive rotation across frames and spin 360 degrees.
        Quaternion baseNeckLocalRot = Quaternion.identity;
        Quaternion baseHeadLocalRot = Quaternion.identity;
        Quaternion lastWrittenNeckLocalRot = Quaternion.identity;
        Quaternion lastWrittenHeadLocalRot = Quaternion.identity;
        bool hasWrittenNeck;
        bool hasWrittenHead;

        void ResolveBones()
        {
            if (bonesResolved) return;
            bonesResolved = true;
            if (!headBone)
            {
                headBone = GetComponentsInChildren<Transform>(false)
                    .FirstOrDefault(t => t.name == "Head" && t.GetComponent<MeshRenderer>() == null)
                    ?? GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name.EndsWith("Head"));
            }
            if (!neckBone && headBone && headBone.parent)
            {
                neckBone = headBone.parent.name.IndexOf("Neck", System.StringComparison.OrdinalIgnoreCase) >= 0
                    ? headBone.parent
                    : GetComponentsInChildren<Transform>(false)
                        .FirstOrDefault(t => t.name == "Neck" && t.GetComponent<MeshRenderer>() == null);
            }
            if (neckBone) baseNeckLocalRot = neckBone.localRotation;
            if (headBone) baseHeadLocalRot = headBone.localRotation;
        }

        void OnDisable()
        {
            if (hasWrittenNeck && neckBone) neckBone.localRotation = baseNeckLocalRot;
            if (hasWrittenHead && headBone) headBone.localRotation = baseHeadLocalRot;
            hasWrittenNeck = false;
            hasWrittenHead = false;
        }

        void LateUpdate()
        {
            ResolveBones();
            if (!headBone) return;

            // Restore cached base pose if no animation/rig updated the bones this frame (e.g., Pause or UI menus).
            if (neckBone && neckBone != headBone)
            {
                if (hasWrittenNeck && Quaternion.Angle(neckBone.localRotation, lastWrittenNeckLocalRot) < 0.08f)
                    neckBone.localRotation = baseNeckLocalRot;
                else
                    baseNeckLocalRot = neckBone.localRotation;
            }

            if (hasWrittenHead && Quaternion.Angle(headBone.localRotation, lastWrittenHeadLocalRot) < 0.08f)
                headBone.localRotation = baseHeadLocalRot;
            else
                baseHeadLocalRot = headBone.localRotation;

            if (!targetHead && Camera.main) targetHead = Camera.main.transform;
            if (!targetHead) return;

            Vector3 eyeOrigin = headBone.position + Vector3.up * 0.14f;
            Vector3 toPlayer = targetHead.position - eyeOrigin;
            float dist = toPlayer.magnitude;

            float desiredYaw = 0f;
            float desiredPitch = 0f;

            if (dist > 0.25f && dist < engageDistance)
            {
                Vector3 bodyForward = faceIsNegativeForward ? -transform.forward : transform.forward;
                Vector3 flatBodyFwd = Vector3.ProjectOnPlane(bodyForward, Vector3.up);
                if (flatBodyFwd.sqrMagnitude < 0.001f) flatBodyFwd = Vector3.forward;
                flatBodyFwd.Normalize();

                Vector3 flatToPlayer = Vector3.ProjectOnPlane(toPlayer, Vector3.up);
                if (flatToPlayer.sqrMagnitude > 0.001f)
                {
                    float rawYaw = Vector3.SignedAngle(flatBodyFwd, flatToPlayer.normalized, Vector3.up);
                    // Only engage eye contact when player is within natural 125-degree front hemisphere
                    if (Mathf.Abs(rawYaw) < 125f)
                    {
                        desiredYaw = Mathf.Clamp(rawYaw, -maxYawDegrees, maxYawDegrees);
                        float horiz = flatToPlayer.magnitude;
                        float rawPitch = -Mathf.Atan2(toPlayer.y, Mathf.Max(0.25f, horiz)) * Mathf.Rad2Deg;
                        desiredPitch = Mathf.Clamp(rawPitch, -maxPitchDegrees, maxPitchDegrees);
                    }
                }
            }

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float blend = 1f - Mathf.Exp(-trackSpeed * dt);
            currentYaw = Mathf.Lerp(currentYaw, desiredYaw, blend);
            currentPitch = Mathf.Lerp(currentPitch, desiredPitch, blend);

            // Apply single clamped world-space rotation relative to restored base pose: 35% neck, 65% head
            Vector3 rightAxis = Vector3.Cross(Vector3.up, faceIsNegativeForward ? -transform.forward : transform.forward).normalized;
            if (rightAxis.sqrMagnitude < 0.001f) rightAxis = transform.right;

            if (neckBone && neckBone != headBone)
            {
                Quaternion neckRot = Quaternion.AngleAxis(currentYaw * 0.35f, Vector3.up) *
                                     Quaternion.AngleAxis(currentPitch * 0.35f, rightAxis);
                neckBone.rotation = neckRot * neckBone.rotation;
                lastWrittenNeckLocalRot = neckBone.localRotation;
                hasWrittenNeck = true;
            }

            Quaternion headRot = Quaternion.AngleAxis(currentYaw * 0.65f, Vector3.up) *
                                 Quaternion.AngleAxis(currentPitch * 0.65f, rightAxis);
            headBone.rotation = headRot * headBone.rotation;
            lastWrittenHeadLocalRot = headBone.localRotation;
            hasWrittenHead = true;
        }
    }
}
