using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace CulturalRoaming
{
    /// <summary>Stops the held sword at the monk's body while leaving the controller pose alone.</summary>
    public sealed class ArenaBladeContact : XRBaseGrabTransformer
    {
        ArenaDuel duel;
        XRGrabInteractable sword;
        const float Clearance = .045f;
        Vector3 grip, heel, tip;
        Pose safePose;
        bool hasSafePose;
        // At 120 Hz a deliberate 0.35 m/s swing travels less than 3 mm per frame.
        // Measure the net motion of the blade over several dynamic samples instead.
        const float MinimumTravel = .008f;
        const double SampleWindow = .08;
        readonly (Pose pose, double time)[] samples = new (Pose, double)[10];
        int nextSample, sampleCount;

        public void Initialize(ArenaDuel arena, XRGrabInteractable grab, Renderer blade)
        {
            duel = arena;
            sword = grab;
            grip = grab.transform.InverseTransformPoint(grab.attachTransform.position);
            var mesh = blade.GetComponent<MeshFilter>().sharedMesh;
            var bounds = mesh.bounds;
            Vector3 direction = (blade.bounds.center - grab.attachTransform.position).normalized;
            Vector3 localDirection = blade.transform.InverseTransformDirection(direction);
            Vector3 axis = Vector3.Scale(bounds.extents, new Vector3(
                Mathf.Abs(localDirection.x), Mathf.Abs(localDirection.y), Mathf.Abs(localDirection.z)));
            // Project the imported blade bounds onto the handle-to-blade axis, not the world AABB.
            float halfLength = axis.x + axis.y + axis.z;
            Vector3 localAxis = localDirection.normalized * halfLength;
            heel = grab.transform.InverseTransformPoint(blade.transform.TransformPoint(bounds.center - localAxis));
            tip = grab.transform.InverseTransformPoint(blade.transform.TransformPoint(bounds.center + localAxis));
        }

        public override void OnGrab(XRGrabInteractable grabInteractable)
        {
            hasSafePose = false;
            sampleCount = 0;
        }

        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase,
            ref Pose targetPose, ref Vector3 localScale)
        {
            if (!duel || !sword.isSelected || !duel.BlocksHeldSword)
            {
                hasSafePose = false;
                sampleCount = 0;
                return;
            }

            var collider = duel.OpponentBody;
            // Use the actual scale of the sword, including its scene parents.
            var scale = sword.transform.lossyScale;
            if (!hasSafePose)
            {
                safePose = new Pose(sword.transform.position, sword.transform.rotation);
                hasSafePose = true;
            }

            Pose desired = targetPose;
            ContactSweep(collider, safePose, desired, scale, out Pose reachable, out Vector3 hit, out bool blocked);
            targetPose = safePose = reachable;

            // Only the dynamic pass emits effects or damage. The before-render pass still clamps the pose.
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;
            float speed = SampleContactSpeed(desired, scale, blocked, Time.timeAsDouble);
            if (speed > 0f) duel.HeldBladeContact(hit, speed, sword.interactorsSelecting[0]);
        }

        float SampleContactSpeed(Pose desired, Vector3 scale, bool blocked, double now)
        {
            if (!blocked)
            {
                samples[nextSample] = (desired, now);
                nextSample = (nextSample + 1) % samples.Length;
                sampleCount = Mathf.Min(sampleCount + 1, samples.Length);
                return 0f;
            }

            // Consume the free swing once. Holding the sword against the guardian
            // cannot charge another hit, and tiny alternating jitters do not add up.
            int count = sampleCount;
            sampleCount = 0;
            for (int i = 1; i <= count; i++)
            {
                var sample = samples[(nextSample + samples.Length - i) % samples.Length];
                double elapsed = now - sample.time;
                if (elapsed > SampleWindow) break;
                if (elapsed <= 0) continue;
                float travel = BladeTravel(sample.pose, desired, scale);
                if (travel >= MinimumTravel) return travel / (float)elapsed;
            }
            return 0f;
        }

        void ContactSweep(CapsuleCollider collider, Pose from, Pose to, Vector3 scale,
            out Pose reachable, out Vector3 hit, out bool blocked)
        {
            var body = new Body(collider);
            Vector3 start = Point(from, grip, scale), goal = Point(to, grip, scale);
            // An advancing opponent can overlap the previous pose before the hand moves.
            if (Contact(body, from, scale, out Vector3 surface, out Vector3 normal))
                from = FollowGrip(from, start, scale, surface, normal);

            blocked = Sweep(body, from, to, scale, out reachable, out hit, out normal);
            if (!blocked || (Point(reachable, grip, scale) - goal).sqrMagnitude < .00000025f) return;

            // Keep the first hit for feedback. The palm can still slide along the contact
            // plane or withdraw even when the requested orientation is obstructed.
            reachable = FollowGrip(reachable, goal, scale, hit, normal);
            Vector3 remaining = goal - Point(reachable, grip, scale);
            if (remaining.sqrMagnitude > .000001f)
            {
                // The tangent plane is conservative where the body curves away.
                var anchored = new Pose(reachable.position + remaining, reachable.rotation);
                bool obstructed = Sweep(body, reachable, anchored, scale, out Pose slid, out _, out _);
                reachable = slid;
                if (obstructed) return;
            }
            // A clear endpoint alone is insufficient: sweep the remaining rotation too.
            Sweep(body, reachable, to, scale, out Pose restored, out _, out _);
            reachable = restored;
        }

        bool Sweep(Body body, Pose from, Pose to, Vector3 scale, out Pose reachable,
            out Vector3 hit, out Vector3 normal)
        {
            Vector3 offset = Vector3.Scale(grip, scale);
            Vector3 start = from.position + from.rotation * offset, goal = to.position + to.rotation * offset;
            float radius = Mathf.Max(Vector3.Scale(tip - grip, scale).magnitude, Vector3.Scale(heel - grip, scale).magnitude);
            float distance = Vector3.Distance(start, goal) + Quaternion.Angle(from.rotation, to.rotation) * Mathf.Deg2Rad * radius;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / Clearance));
            reachable = from;
            hit = default;
            normal = default;
            Pose At(float t)
            {
                var rotation = Quaternion.Slerp(from.rotation, to.rotation, t);
                return new Pose(Vector3.Lerp(start, goal, t) - rotation * offset, rotation);
            }
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                var next = i == steps ? to : At(t);
                if (Contact(body, next, scale, out hit, out normal))
                {
                    // Refine the last interval so a steady hand doesn't vibrate between samples.
                    float lo = (i - 1f) / steps, hi = t;
                    for (int j = 0; j < 5; j++)
                    {
                        float mid = (lo + hi) * .5f;
                        var probe = At(mid);
                        if (Contact(body, probe, scale, out var point, out var outward))
                        {
                            hi = mid;
                            hit = point;
                            normal = outward;
                        }
                        else { lo = mid; reachable = probe; }
                    }
                    return true;
                }
                reachable = next;
            }
            return false;
        }

        Pose FollowGrip(Pose pose, Vector3 goal, Vector3 scale, Vector3 surface, Vector3 normal)
        {
            Vector3 a = pose.rotation * Vector3.Scale(heel - grip, scale);
            Vector3 b = pose.rotation * Vector3.Scale(tip - grip, scale);
            float limit = Clearance + .0005f - Vector3.Dot(goal - surface, normal);
            Vector3 closest = Vector3.Dot(a, normal) < Vector3.Dot(b, normal) ? a : b;
            if (Vector3.Dot(closest, normal) < limit && closest.sqrMagnitude > .000001f)
            {
                // Rotate around the true attachment just enough to keep the leading
                // endpoint on the near side. Avoid a sudden flip on a head-on impact.
                var axis = Vector3.Cross(closest, normal);
                if (axis.sqrMagnitude > .000001f)
                {
                    float angle = Vector3.Angle(closest, normal) -
                        Mathf.Acos(Mathf.Clamp(limit / closest.magnitude, -1f, 1f)) * Mathf.Rad2Deg;
                    var pivot = Quaternion.AngleAxis(Mathf.Clamp(angle, 0f, 15f), axis.normalized);
                    pose.rotation = pivot * pose.rotation;
                    a = pivot * a;
                    b = pivot * b;
                }
            }
            // Only separate the prop from the palm by the residual penetration when
            // even the grip itself is driven too far into the body.
            float depth = limit - Mathf.Min(Vector3.Dot(a, normal), Vector3.Dot(b, normal));
            pose.position = goal + normal * Mathf.Max(0f, depth) - pose.rotation * Vector3.Scale(grip, scale);
            return pose;
        }

        // ArenaDuel creates a Y-axis capsule. Cache its world geometry once per XR pass.
        readonly struct Body
        {
            public readonly Vector3 center, up;
            public readonly float radius, half;

            public Body(CapsuleCollider body)
            {
                var transform = body.transform;
                var scale = transform.lossyScale;
                center = transform.TransformPoint(body.center);
                up = transform.up;
                radius = body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                half = Mathf.Max(0f, body.height * Mathf.Abs(scale.y) * .5f - radius);
            }
        }

        bool Contact(Body body, Pose pose, Vector3 scale, out Vector3 hit, out Vector3 normal)
        {
            Vector3 a = Point(pose, heel, scale) - body.center;
            Vector3 along = pose.rotation * Vector3.Scale(tip - heel, scale);
            // Nearest pair on the complete blade segment and capsule axis, clamping
            // to the nearer spherical cap if the infinite-axis projection lies beyond it.
            Vector3 lateral = along - body.up * Vector3.Dot(along, body.up);
            float t = Mathf.Clamp01(-Vector3.Dot(a, lateral) / Mathf.Max(lateral.sqrMagnitude, 1e-9f));
            float height = Vector3.Dot(a + along * t, body.up);
            Vector3 axis = body.up * Mathf.Clamp(height, -body.half, body.half);
            if (Mathf.Abs(height) > body.half)
                t = Mathf.Clamp01(Vector3.Dot(axis - a, along) / Mathf.Max(along.sqrMagnitude, 1e-9f));
            Vector3 delta = a + along * t - axis;
            float reach = body.radius + Clearance;
            if (delta.sqrMagnitude > reach * reach)
            {
                hit = normal = default;
                return false;
            }
            normal = delta.sqrMagnitude > .000001f ? delta.normalized : -along.normalized;
            hit = body.center + axis + normal * body.radius;
            return true;
        }

        float BladeTravel(Pose from, Pose to, Vector3 scale) =>
            Mathf.Max(Vector3.Distance(Point(from, tip, scale), Point(to, tip, scale)),
                Vector3.Distance(Point(from, heel, scale), Point(to, heel, scale)));

        static Vector3 Point(Pose pose, Vector3 point, Vector3 scale) =>
            pose.position + pose.rotation * Vector3.Scale(point, scale);
    }
}
