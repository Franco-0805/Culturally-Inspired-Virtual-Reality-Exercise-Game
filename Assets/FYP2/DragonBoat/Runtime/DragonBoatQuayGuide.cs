using System;
using System.Linq;
using UnityEngine;

namespace FYP2.Dragon
{
    public sealed class DragonBoatQuayGuide : MonoBehaviour
    {
        const string LegacyGuideName = "china comp";
        const float GuideHeight = 1.73f;
        // Measurements of the standing DragonBaldCrew source rig, in metres.
        const float SourceMeshHeight = 1.721f;
        const float SourceAnkleHeight = .09f;
        const float SourceHeadToAnkleHeight = 1.39f;
        const float AttentionRange = 3.4f;
        const float LeaveRange = 4.1f;
        const float CloseRange = .85f;

        Transform visitor, spine, chest, head;
        Quaternion spineRest, chestRest, headRest;
        Material robe;
        bool attending;
        float targetYaw, targetPitch, yaw, pitch, yawSpeed, pitchSpeed;

        public static void Install(Transform raceRoot, Transform visitor, GameObject model, Material linen,
            Material skin, Material scalp, GameObject hatModel = null, Vector3 fallbackAnchor = default)
        {
            if (!visitor || !model || !linen || !skin || !scalp) return;
            var oldGuide = raceRoot.gameObject.scene.GetRootGameObjects().FirstOrDefault(root => root.name == LegacyGuideName);
            if (!oldGuide) return;
            Vector3 feet = fallbackAnchor;
            if (feet.sqrMagnitude < 0.01f)
            {
                bool wasActive = oldGuide.activeSelf;
                if (!wasActive) oldGuide.SetActive(true);
                var body = oldGuide.GetComponentsInChildren<Renderer>(true).OrderByDescending(item => item.bounds.size.y).FirstOrDefault();
                if (!body) { oldGuide.SetActive(false); return; }
                Bounds bounds = body.bounds;
                feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
            if (Physics.Raycast(feet + Vector3.up * .35f, Vector3.down, out RaycastHit floor, .7f, ~0,
                    QueryTriggerInteraction.Ignore) && floor.normal.y > .75f)
                feet.y = floor.point.y + .004f;

            Vector3 towardVisitor = Vector3.ProjectOnPlane(visitor.position - feet, Vector3.up);
            Quaternion facing = towardVisitor.sqrMagnitude > .05f
                ? Quaternion.LookRotation(towardVisitor)
                : oldGuide.transform.rotation;
            var stand = new GameObject("Dragon Boat quay guide");
            stand.transform.SetParent(raceRoot, false);
            stand.transform.SetPositionAndRotation(feet, facing);
            var guide = stand.AddComponent<DragonBoatQuayGuide>();
            if (!guide.Prepare(visitor, model, linen, skin, scalp, hatModel))
            {
                Destroy(stand);
                return;
            }

            oldGuide.SetActive(false);
        }

        bool Prepare(Transform target, GameObject model, Material linen, Material skin, Material scalp, GameObject hatModel)
        {
            visitor = target;
            var character = Instantiate(model, transform);
            character.name = "Standing regatta attendant";
            foreach (var animator in character.GetComponentsInChildren<Animator>()) animator.enabled = false;

            var bones = character.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name) => Array.Find(bones, bone => bone.name == name);
            spine = Bone("Spine");
            chest = Bone("Chest");
            head = Bone("Head");
            var leftArm = Bone("UpperArm_L");
            var rightArm = Bone("UpperArm_R");
            var renderers = character.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (!spine || !chest || !head || !leftArm || !rightArm || renderers.Length == 0) return false;

            Vector3 right = Vector3.ProjectOnPlane(rightArm.position - leftArm.position, Vector3.up);
            if (right.sqrMagnitude < .001f) return false;
            character.transform.rotation = Quaternion.FromToRotation(right, transform.right) * character.transform.rotation;
            PoseArm(leftArm, Bone("Forearm_L"), Bone("Hand_L"), -1);
            PoseArm(rightArm, Bone("Forearm_R"), Bone("Hand_R"), 1);

            var leftFoot = Bone("Foot_L");
            var rightFoot = Bone("Foot_R");
            if (!leftFoot || !rightFoot || !FitStandingHeight(character.transform, leftFoot, rightFoot)) return false;
            robe = new Material(linen) { name = "Quay guide indigo linen", color = new Color(.23f, .39f, .55f) };
            foreach (var renderer in renderers)
            {
                renderer.updateWhenOffscreen = true;
                renderer.sharedMaterials = Array.ConvertAll(renderer.sharedMaterials, material =>
                    material && material.name.Contains("White Cloth") ? robe :
                    material && material.name.Contains("Scalp") ? scalp : skin);
            }

            spineRest = spine.localRotation;
            chestRest = chest.localRotation;
            headRest = head.localRotation;
            if (hatModel)
            {
                var hat = Instantiate(hatModel, head);
                hat.name = "Quay boatman bamboo hat";
                hat.transform.position = head.position + Vector3.up * 0.145f;
                hat.transform.rotation = transform.rotation;
                hat.transform.localScale = Vector3.one / Mathf.Max(0.01f, head.lossyScale.x) * 1.05f;
            }
            return true;
        }

        void PoseArm(Transform upperArm, Transform forearm, Transform hand, int side)
        {
            if (!forearm || !hand) return;
            Aim(upperArm, forearm, transform.TransformDirection(new Vector3(side * .17f, -.96f, .03f)));
            Aim(forearm, hand, transform.TransformDirection(new Vector3(side * .06f, -.94f, side < 0 ? .19f : .31f)));
        }

        static void Aim(Transform joint, Transform child, Vector3 direction)
        {
            joint.rotation = Quaternion.FromToRotation(child.position - joint.position, direction) * joint.rotation;
        }

        bool FitStandingHeight(Transform character, Transform leftFoot, Transform rightFoot)
        {
            Vector3 ankles = (leftFoot.position + rightFoot.position) * .5f;
            float jointSpan = head.position.y - ankles.y;
            if (!(jointSpan > .001f) || float.IsInfinity(jointSpan)) return false;

            // World joint positions already include the FBX import scale.
            float visibleHeight = jointSpan * SourceMeshHeight / SourceHeadToAnkleHeight;
            character.localScale *= GuideHeight / visibleHeight;
            ankles = (leftFoot.position + rightFoot.position) * .5f;
            float soleToAnkle = GuideHeight * SourceAnkleHeight / SourceMeshHeight;
            character.position += transform.position + Vector3.up * soleToAnkle - ankles;
            return true;
        }

        void LateUpdate()
        {
            if (!visitor || !spine || !chest || !head) return;
            Vector3 displacement = visitor.position - transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(displacement, Vector3.up);
            float range = attending ? LeaveRange : AttentionRange;
            attending = flat.sqrMagnitude < range * range;
            if (!attending)
                targetYaw = targetPitch = 0;
            else if (flat.sqrMagnitude >= CloseRange * CloseRange)
            {
                float angle = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
                targetYaw = Mathf.Abs(angle) <= 100 ? Mathf.Clamp(angle, -54, 54) : 0;
                float lookHeight = visitor.position.y - head.position.y;
                targetPitch = targetYaw != 0 || Vector3.Dot(transform.forward, flat) > 0
                    ? Mathf.Clamp(-Mathf.Atan2(lookHeight, flat.magnitude) * Mathf.Rad2Deg, -10, 10)
                    : 0;
            }

            float dt = Mathf.Min(.05f, Time.deltaTime);
            yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawSpeed, .38f, 90, dt);
            pitch = Mathf.SmoothDampAngle(pitch, targetPitch, ref pitchSpeed, .35f, 40, dt);
            float breathing = Mathf.Sin(Time.time * 1.8f) * .55f;
            TurnJoint(spine, spineRest, yaw * .29f, breathing * .4f);
            TurnJoint(chest, chestRest, yaw * .30f, breathing);
            TurnJoint(head, headRest, yaw * .41f, pitch - breathing);
        }

        void TurnJoint(Transform joint, Quaternion rest, float turn, float tilt)
        {
            Quaternion offset = Quaternion.AngleAxis(turn, transform.up) * Quaternion.AngleAxis(tilt, transform.right);
            Quaternion parentRotation = joint.parent.rotation;
            joint.localRotation = Quaternion.Inverse(parentRotation) * offset * parentRotation * rest;
        }

        void OnDestroy()
        {
            if (robe) Destroy(robe);
        }
    }
}
