using System.Linq;
using UnityEngine;

namespace FYP2.Lantern
{
    public sealed class FestivalNpcIdle : MonoBehaviour
    {
        public Transform head, spine, rightArm, player;
        Quaternion headRest, spineRest;
        float gazeYaw, gazePitch, torsoYaw;

        void Awake()
        {
            if (head) headRest = head.localRotation;
            if (spine) spineRest = spine.localRotation;
            PoseArms();
        }

        void LateUpdate()
        {
            if (!head || !player) return;
            Vector3 forward = -transform.forward;
            Vector3 up = transform.up;
            Vector3 toPlayer = player.position - head.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(toPlayer, up);
            float distance = horizontal.magnitude;
            float angle = Vector3.SignedAngle(forward, horizontal, up);
            // Natural warm eye contact across the entire southern lakeside promenade (up to 12.5m!)
            float attention = Mathf.InverseLerp(128f, 68f, Mathf.Abs(angle)) *
                              Mathf.InverseLerp(12.5f, 3.8f, distance);
            if (distance < .18f) attention = 0f;

            float yaw = Mathf.Clamp(angle, -52f, 52f) * attention;
            float elevation = Mathf.Atan2(Vector3.Dot(toPlayer, up), Mathf.Max(distance, .18f)) * Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(-elevation, -16f, 18f) * attention;
            float blend = 1f - Mathf.Exp(-5.5f * Time.unscaledDeltaTime);
            gazeYaw = Mathf.Lerp(gazeYaw, yaw, blend);
            gazePitch = Mathf.Lerp(gazePitch, pitch, blend);
            torsoYaw = Mathf.Lerp(torsoYaw, yaw * .26f, blend);

            Vector3 right = Vector3.Cross(up, forward);
            if (spine)
            {
                var rest = spine.parent.rotation * spineRest;
                float breathing = .33f * Mathf.Sin(Time.time * 1.6f);
                spine.rotation = Quaternion.AngleAxis(torsoYaw, up) * Quaternion.AngleAxis(breathing, right) * rest;
            }

            var headBase = head.parent.rotation * headRest;
            head.rotation = Quaternion.AngleAxis(gazeYaw - torsoYaw, up) *
                Quaternion.AngleAxis(gazePitch, right) * headBase;
        }

        void PoseArms()
        {
            var bones = GetComponentsInChildren<Transform>(true);
            PoseArm(rightArm, bones.FirstOrDefault(bone => bone.name == "Forearm_R"),
                bones.FirstOrDefault(bone => bone.name == "Hand_R"), true);
            PoseArm(bones.FirstOrDefault(bone => bone.name == "UpperArm_L"),
                bones.FirstOrDefault(bone => bone.name == "Forearm_L"),
                bones.FirstOrDefault(bone => bone.name == "Hand_L"), false);
        }

        void PoseArm(Transform arm, Transform elbow, Transform hand, bool greeting)
        {
            if (!spine || !arm || !elbow || !hand) return;
            Vector3 up = transform.up;
            Vector3 forward = -transform.forward;
            Vector3 outside = Vector3.ProjectOnPlane(arm.position - spine.position, up).normalized;
            Vector3 upper = -up + outside * .14f + forward * .10f;
            arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, upper) * arm.rotation;

            Vector3 lower = greeting
                ? -up * .52f - outside * .30f + forward * .68f
                : -up - outside * .02f + forward * .13f;
            elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, lower) * elbow.rotation;
        }
    }
}
