using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FYP2.TaiChi
{
    sealed class TaiChiMirrorRig
    {
        const float AvatarEyeHeight = 1.62f;
        readonly Transform hips, head;
        readonly Transform stage;
        readonly Vector3 hipsRest;
        readonly Quaternion hipsRestRotation, headRestRotation;
        readonly Limb leftArm, rightArm, leftLeg, rightLeg;
        Vector3 floorCenter;
        float bodyYaw;

        readonly struct BoneBinding
        {
            public readonly HumanBodyBones kind;
            public readonly string[] aliases;
            public BoneBinding(HumanBodyBones kind, params string[] aliases)
            {
                this.kind = kind;
                this.aliases = aliases;
            }
        }

        static readonly BoneBinding[] Required =
        {
            new(HumanBodyBones.Hips, "hips", "pelvis"), new(HumanBodyBones.Head, "head"),
            new(HumanBodyBones.LeftUpperArm, "upperarml", "leftupperarm", "leftarm", "lupperarm"),
            new(HumanBodyBones.LeftLowerArm, "forearml", "lowerarml", "leftforearm", "leftlowerarm", "lforearm"),
            new(HumanBodyBones.LeftHand, "handl", "lefthand", "lhand"),
            new(HumanBodyBones.RightUpperArm, "upperarmr", "rightupperarm", "rightarm", "rupperarm"),
            new(HumanBodyBones.RightLowerArm, "forearmr", "lowerarmr", "rightforearm", "rightlowerarm", "rforearm"),
            new(HumanBodyBones.RightHand, "handr", "righthand", "rhand"),
            new(HumanBodyBones.LeftUpperLeg, "thighl", "leftupperleg", "leftupleg", "lthigh"),
            new(HumanBodyBones.LeftLowerLeg, "shinl", "calfl", "leftlowerleg", "leftleg", "lshin"),
            new(HumanBodyBones.LeftFoot, "footl", "leftfoot", "lfoot"),
            new(HumanBodyBones.RightUpperLeg, "thighr", "rightupperleg", "rightupleg", "rthigh"),
            new(HumanBodyBones.RightLowerLeg, "shinr", "calfr", "rightlowerleg", "rightleg", "rshin"),
            new(HumanBodyBones.RightFoot, "footr", "rightfoot", "rfoot")
        };

        static Dictionary<HumanBodyBones, Transform> Bind(Transform root)
        {
            var result = new Dictionary<HumanBodyBones, Transform>();
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman) continue;
                foreach (var binding in Required)
                {
                    var bone = animator.GetBoneTransform(binding.kind);
                    if (bone) result[binding.kind] = bone;
                }
                if (result.Count == Required.Length) return result;
                result.Clear();
            }

            var names = new Dictionary<string, Transform>();
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                var name = transform.name.ToLowerInvariant();
                int separator = name.LastIndexOf(':');
                if (separator >= 0) name = name.Substring(separator + 1);
                if (name.StartsWith("b-")) name = name.Substring(2);
                name = name.Replace("_", "").Replace(".", "").Replace("-", "").Replace(" ", "");
                if (name.StartsWith("mixamorig")) name = name.Substring("mixamorig".Length);
                names.TryAdd(name, transform);
            }
            foreach (var binding in Required)
            {
                foreach (var name in binding.aliases)
                {
                    if (!names.TryGetValue(name, out var bone)) continue;
                    result.Add(binding.kind, bone);
                    break;
                }
            }
            return result.Count == Required.Length ? result : null;
        }

        public static TaiChiMirrorRig Create(Transform stage, Transform source, bool useTeacherRotation, int layer)
        {
            if (!source) return null;
            var model = Object.Instantiate(source, stage);
            model.name = "Tai Chi player preview";
            var bones = Bind(model);
            if (bones == null)
            {
                model.gameObject.SetActive(false);
                Object.Destroy(model.gameObject);
                return null;
            }

            model.localPosition = Vector3.zero;
            if (useTeacherRotation)
            {
                model.localRotation = Quaternion.AngleAxis(180, Vector3.up) * source.localRotation;
            }
            else
            {
                Vector3 across = bones[HumanBodyBones.RightUpperArm].position - bones[HumanBodyBones.LeftUpperArm].position;
                across = Vector3.ProjectOnPlane(across, Vector3.up);
                if (across.sqrMagnitude > 1e-6f)
                    model.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, Vector3.right, Vector3.up), Vector3.up) * model.rotation;
            }

            var footLeft = bones[HumanBodyBones.LeftFoot];
            var footRight = bones[HumanBodyBones.RightFoot];
            Vector3 Center() => (footLeft.position + footRight.position) * .5f;
            float useHeight = bones[HumanBodyBones.Head].position.y - Center().y;
            if (useHeight < .001f)
            {
                model.gameObject.SetActive(false);
                Object.Destroy(model.gameObject);
                return null;
            }
            model.localScale *= (AvatarEyeHeight - .105f) / useHeight;
            model.position += stage.position + .065f * Vector3.up - Center();

            foreach (var transform in model.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = layer;
            foreach (var behaviour in model.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true))
            {
                body.detectCollisions = false;
                body.isKinematic = true;
            }
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.updateWhenOffscreen = true;
                if (!useTeacherRotation) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i] || materials[i].shader.name != "FYP2/TaiChi White Cloth") continue;
                    var tint = new MaterialPropertyBlock();
                    tint.SetColor("_Color", new Color(.43f, .77f, .76f));
                    renderer.SetPropertyBlock(tint, i);
                }
            }
            return new TaiChiMirrorRig(stage, bones);
        }

        TaiChiMirrorRig(Transform stage, Dictionary<HumanBodyBones, Transform> bones)
        {
            this.stage = stage;
            hips = bones[HumanBodyBones.Hips];
            head = bones[HumanBodyBones.Head];
            hipsRest = stage.InverseTransformPoint(hips.position);
            hipsRestRotation = hips.rotation;
            headRestRotation = head.rotation;

            var firstArm = new Limb(bones[HumanBodyBones.LeftUpperArm], bones[HumanBodyBones.LeftLowerArm], bones[HumanBodyBones.LeftHand], stage, Vector3.down);
            var secondArm = new Limb(bones[HumanBodyBones.RightUpperArm], bones[HumanBodyBones.RightLowerArm], bones[HumanBodyBones.RightHand], stage, Vector3.down);
            bool armsOrdered = firstArm.Root.position.x < secondArm.Root.position.x;
            leftArm = armsOrdered ? firstArm : secondArm;
            rightArm = armsOrdered ? secondArm : firstArm;
            var firstLeg = new Limb(bones[HumanBodyBones.LeftUpperLeg], bones[HumanBodyBones.LeftLowerLeg], bones[HumanBodyBones.LeftFoot], stage, Vector3.forward);
            var secondLeg = new Limb(bones[HumanBodyBones.RightUpperLeg], bones[HumanBodyBones.RightLowerLeg], bones[HumanBodyBones.RightFoot], stage, Vector3.forward);
            bool legsOrdered = firstLeg.RestEnd.x < secondLeg.RestEnd.x;
            leftLeg = legsOrdered ? firstLeg : secondLeg;
            rightLeg = legsOrdered ? secondLeg : firstLeg;
        }

        public Vector3 PreviewCenter { get; private set; }
        public float EyeHeight => AvatarEyeHeight;

        public Vector3 RelaxedWrist(bool right) => stage.InverseTransformPoint(hips.position) +
            Quaternion.AngleAxis(bodyYaw, Vector3.up) * new Vector3(right ? .29f : -.29f, .13f, .21f);

        public void Reset()
        {
            floorCenter = Vector3.zero;
            bodyYaw = 0;
            PreviewCenter = Vector3.zero;
            leftArm.Reset(); rightArm.Reset(); leftLeg.Reset(); rightLeg.Reset();
        }

        public void Apply(TaiChiRoutine.Frame frame, Vector3 headOffset, Quaternion headRotation,
            Vector3 leftWrist, Vector3 rightWrist, float stanceBlend, float dt,
            Vector3 cameraLeft, Vector3 cameraRight, float cameraBlend,
            Vector3? cameraLeftKneeHint = null, Vector3? cameraRightKneeHint = null,
            float cameraLeftFootYaw = 0f, float cameraRightFootYaw = 0f,
            float cameraLeftFootPitch = 0f, float cameraRightFootPitch = 0f)
        {
            var forward = Vector3.ProjectOnPlane(headRotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude > .09f)
            {
                float wantedYaw = Vector3.SignedAngle(Vector3.forward, forward, Vector3.up);
                float yawError = Mathf.DeltaAngle(bodyYaw, wantedYaw);
                if (Mathf.Abs(yawError) > 16)
                    bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, bodyYaw + yawError * .76f, 126f * dt);
            }
            var bodyFacing = Quaternion.AngleAxis(bodyYaw, Vector3.up);
            var horizontal = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(headOffset, Vector3.up), .65f);
            var lean = horizontal - floorCenter;
            if (lean.sqrMagnitude > .19f * .19f)
                floorCenter += (lean - Vector3.ClampMagnitude(lean, .15f)) * (1 - Mathf.Exp(-dt * 9));
            PreviewCenter = Vector3.Lerp(PreviewCenter, horizontal, 1 - Mathf.Exp(-dt * 5));

            Vector3 pelvisCue = bodyFacing * Vector3.ClampMagnitude(frame.pelvis, .20f) * (stanceBlend * .42f);
            float height = Mathf.Clamp(headOffset.y, -.24f, .09f);
            hips.position = stage.TransformPoint(hipsRest + horizontal + pelvisCue + height * Vector3.up);
            hips.rotation = Quaternion.AngleAxis(frame.torsoYaw * .35f * stanceBlend, Vector3.up) * bodyFacing * hipsRestRotation;

            Vector3 leftFoot = FootTarget(leftLeg, frame.leftFoot, bodyFacing, stanceBlend);
            Vector3 rightFoot = FootTarget(rightLeg, frame.rightFoot, bodyFacing, stanceBlend);
            if (cameraBlend > 0)
            {
                // The capture frame is calibrated facing the PC; head turns must not rotate measured feet.
                leftFoot = Vector3.Lerp(leftFoot,stage.TransformPoint(horizontal + leftLeg.RestEnd + cameraLeft),cameraBlend);
                rightFoot = Vector3.Lerp(rightFoot,stage.TransformPoint(horizontal + rightLeg.RestEnd + cameraRight),cameraBlend);
            }
            for (int i = 0; i < 2; i++)
            {
                hips.position += leftLeg.SupportCorrection(leftFoot);
                hips.position += rightLeg.SupportCorrection(rightFoot);
            }

            // Carry body yaw and tracking continuity through the neck. Head roll/pitch stays bounded at extremes.
            Quaternion localHead = Quaternion.Inverse(bodyFacing) * headRotation;
            head.rotation = bodyFacing * Quaternion.RotateTowards(Quaternion.identity, localHead, 75f) * headRestRotation;

            Vector3 defaultLegHint = bodyFacing * Vector3.forward;
            Vector3 leftKneeHint = cameraBlend > 0 && cameraLeftKneeHint.HasValue
                ? Vector3.Slerp(defaultLegHint, cameraLeftKneeHint.Value.normalized, cameraBlend)
                : defaultLegHint;
            Vector3 rightKneeHint = cameraBlend > 0 && cameraRightKneeHint.HasValue
                ? Vector3.Slerp(defaultLegHint, cameraRightKneeHint.Value.normalized, cameraBlend)
                : defaultLegHint;

            leftArm.Solve(stage.TransformPoint(leftWrist), bodyFacing * new Vector3(-.35f, -1, -.22f), dt);
            rightArm.Solve(stage.TransformPoint(rightWrist), bodyFacing * new Vector3(.35f, -1, -.22f), dt);
            leftLeg.Solve(leftFoot, leftKneeHint, dt);
            rightLeg.Solve(rightFoot, rightKneeHint, dt);

            Quaternion leftRot = FootRotation(leftLeg, bodyFacing, frame.leftFootYaw, frame.leftFootPitch, stanceBlend);
            Quaternion rightRot = FootRotation(rightLeg, bodyFacing, frame.rightFootYaw, frame.rightFootPitch, stanceBlend);
            if (cameraBlend > 0)
            {
                Quaternion measuredLeft = CameraFootRotation(leftLeg, cameraLeftFootYaw, cameraLeftFootPitch);
                Quaternion measuredRight = CameraFootRotation(rightLeg, cameraRightFootYaw, cameraRightFootPitch);
                leftRot = Quaternion.Slerp(leftRot, measuredLeft, cameraBlend);
                rightRot = Quaternion.Slerp(rightRot, measuredRight, cameraBlend);
            }
            leftLeg.End.rotation = leftRot;
            rightLeg.End.rotation = rightRot;
        }

        static Quaternion CameraFootRotation(Limb leg, float yawDegrees, float pitchDegrees) =>
            Quaternion.AngleAxis(yawDegrees, Vector3.up) *
            Quaternion.AngleAxis(-pitchDegrees, Vector3.right) *
            leg.RestEndRotation;

        Vector3 FootTarget(Limb leg, Vector3 cue, Quaternion facing, float blend)
        {
            var demonstration = new Vector3(cue.x, leg.RestEnd.y + cue.y, leg.RestEnd.z + cue.z);
            return stage.TransformPoint(floorCenter + facing * Vector3.Lerp(leg.RestEnd, demonstration, blend));
        }

        static Quaternion FootRotation(Limb leg, Quaternion facing, float yaw, float pitch, float blend) =>
            facing * Quaternion.AngleAxis(-yaw * blend, Vector3.up) * Quaternion.AngleAxis(-pitch * blend, Vector3.right) * leg.RestEndRotation;

        sealed class Limb
        {
            public Transform Root { get; }
            public Transform End { get; }
            public Vector3 RestEnd { get; }
            public Quaternion RestEndRotation { get; }
            readonly Transform joint;
            readonly float upperLength, lowerLength, minimum, maximum;
            readonly Quaternion rootFrameOffset, jointFrameOffset;
            readonly Vector3 restDirection, restPole;
            Vector3 previousDirection, previousPole;

            public Limb(Transform root, Transform joint, Transform end, Transform stage, Vector3 hint)
            {
                Root = root;
                this.joint = joint;
                End = end;
                RestEnd = stage.InverseTransformPoint(end.position);
                RestEndRotation = end.rotation;
                Vector3 upper = joint.position - root.position, lower = end.position - joint.position;
                upperLength = upper.magnitude;
                lowerLength = lower.magnitude;
                minimum = Mathf.Abs(upperLength - lowerLength) + .018f;
                maximum = Mathf.Max(minimum + .004f, upperLength + lowerLength - .014f);
                restDirection = (upper + lower).sqrMagnitude > 1e-6f ? (upper + lower).normalized : root.forward;
                restPole = StablePole(restDirection, upper, hint);
                var planeNormal = Vector3.Cross(restDirection, restPole).normalized;
                rootFrameOffset = Quaternion.Inverse(Quaternion.LookRotation(upper, planeNormal)) * root.rotation;
                jointFrameOffset = Quaternion.Inverse(Quaternion.LookRotation(lower, planeNormal)) * joint.rotation;
                Reset();
            }

            public void Reset()
            {
                previousDirection = restDirection;
                previousPole = restPole;
            }

            public Vector3 SupportCorrection(Vector3 foot)
            {
                Vector3 delta = foot - Root.position;
                float distance = delta.magnitude;
                return distance > maximum ? delta * ((distance - maximum) / distance) : Vector3.zero;
            }

            public void Solve(Vector3 target, Vector3 hint, float dt)
            {
                Vector3 start = Root.position, offset = target - start;
                float distance = offset.magnitude;
                float reach = Mathf.Clamp(distance, minimum, maximum);
                // Distance blending avoids turning the elbow through 180 degrees when a wrist crosses its shoulder.
                float directionWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .14f, distance));
                Vector3 desired = distance > 1e-4f ? offset / distance : previousDirection;
                Vector3 direction = Vector3.RotateTowards(previousDirection, desired, dt * 15 * directionWeight, 0).normalized;
                Vector3 pole = StablePole(direction, previousPole, hint);
                Vector3 hintProjection = Vector3.ProjectOnPlane(hint.normalized, direction);
                if (hintProjection.sqrMagnitude > .025f)
                {
                    float weight = Mathf.InverseLerp(.16f, .55f, hintProjection.magnitude);
                    float angle = Vector3.SignedAngle(pole, hintProjection, direction);
                    pole = Quaternion.AngleAxis(Mathf.Clamp(angle, -310 * dt * weight, 310 * dt * weight), direction) * pole;
                }
                float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2 * reach);
                float bend = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
                Vector3 toJoint = direction * along + pole * bend;
                Vector3 toEnd = direction * reach - toJoint;
                Vector3 normal = Vector3.Cross(direction, pole).normalized;
                if (toJoint.sqrMagnitude > 1e-6f && toEnd.sqrMagnitude > 1e-6f)
                {
                    Root.rotation = Quaternion.LookRotation(toJoint, normal) * rootFrameOffset;
                    joint.rotation = Quaternion.LookRotation(toEnd, normal) * jointFrameOffset;
                }
                previousDirection = direction;
                previousPole = pole;
            }

            static Vector3 StablePole(Vector3 direction, Vector3 candidate, Vector3 hint)
            {
                Vector3 projection = Vector3.ProjectOnPlane(candidate, direction);
                if (projection.sqrMagnitude < .0001f) projection = Vector3.ProjectOnPlane(hint, direction);
                if (projection.sqrMagnitude < .0001f)
                    projection = Vector3.ProjectOnPlane(Mathf.Abs(direction.y) < .8f ? Vector3.up : Vector3.right, direction);
                return projection.normalized;
            }
        }
    }
}
