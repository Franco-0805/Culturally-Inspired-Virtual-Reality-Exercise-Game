using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Shows a simple hand mesh at each tracked controller pose without replacing input.</summary>
    public sealed class ControllerHandVisuals : MonoBehaviour
    {
        [SerializeField] GameObject leftHandMesh;
        [SerializeField] GameObject rightHandMesh;
        [SerializeField] Color handTint = new Color(.78f, .58f, .43f, 1f);

        Transform leftController;
        Transform rightController;
        XRBaseController leftControllerInput;
        XRBaseController rightControllerInput;
        GameObject leftHand;
        GameObject rightHand;
        Renderer[] leftControllerRenderers;
        Renderer[] rightControllerRenderers;
        FingerPose leftPose;
        FingerPose rightPose;
        float leftGrip;
        float rightGrip;
        float leftTarget;
        float rightTarget;
        bool leftSwordGrip, rightSwordGrip;
        bool leftMalletGrip,rightMalletGrip;
        Transform leftSwordAttach, rightSwordAttach;
        Vector3 leftRestPosition,rightRestPosition;Quaternion leftRestRotation,rightRestRotation;

        void Start()
        {
            leftController = FindController("Left Controller");
            rightController = FindController("Right Controller");
            leftHand = Attach(leftController, leftHandMesh, "Left Virtual Hand", out leftControllerInput, out leftControllerRenderers);
            rightHand = Attach(rightController, rightHandMesh, "Right Virtual Hand", out rightControllerInput, out rightControllerRenderers);
            if (leftHand) leftPose = new FingerPose(leftHand.transform, "L_");
            if (rightHand) rightPose = new FingerPose(rightHand.transform, "R_");
            if(leftHand){leftRestPosition=leftHand.transform.localPosition;leftRestRotation=leftHand.transform.localRotation;}
            if(rightHand){rightRestPosition=rightHand.transform.localPosition;rightRestRotation=rightHand.transform.localRotation;}
        }

        void LateUpdate()
        {
            HideController(leftControllerInput, leftControllerRenderers);
            HideController(rightControllerInput, rightControllerRenderers);
            leftGrip = Mathf.MoveTowards(leftGrip, leftTarget, Time.deltaTime * 5f);
            rightGrip = Mathf.MoveTowards(rightGrip, rightTarget, Time.deltaTime * 5f);
            leftPose?.Apply(leftGrip,leftMalletGrip);
            rightPose?.Apply(rightGrip,rightMalletGrip);
        }

        public void SetHoldingObject(Transform interactor, bool holding)
        {
            if (!interactor) return;
            bool isLeft = IsUnder(interactor, leftController);
            bool isRight = IsUnder(interactor, rightController);
            if (!isLeft && !isRight && leftController && rightController)
                isLeft = (interactor.position - leftController.position).sqrMagnitude <
                         (interactor.position - rightController.position).sqrMagnitude;
            if(!holding){if(isLeft)leftMalletGrip=false;else rightMalletGrip=false;}
            if (isLeft){leftTarget=holding?1f:0f;if(!holding&&leftSwordGrip){RestoreSwordHand(true);leftSwordGrip=false;}}
            else if (isRight || rightController){rightTarget=holding?1f:0f;if(!holding&&rightSwordGrip){RestoreSwordHand(false);rightSwordGrip=false;}}
        }

        public Transform SwordPalmGrip(Transform interactor)
        {
            bool left=IsUnder(interactor,leftController);var controller=left?leftController:rightController;var hand=left?leftHand:rightHand;
            if(!controller||!hand)return null;
            RestoreSwordHand(left);if(left)leftMalletGrip=false;else rightMalletGrip=false;
            string prefix=left?"L_":"R_";var bones=hand.GetComponentsInChildren<Transform>(true);
            var wrist=bones.FirstOrDefault(t=>t.name==prefix+"Wrist");var index=bones.FirstOrDefault(t=>t.name==prefix+"IndexProximal");
            var little=bones.FirstOrDefault(t=>t.name==prefix+"LittleProximal");var middle=bones.FirstOrDefault(t=>t.name==prefix+"MiddleProximal");
            if(!wrist||!index||!little||!middle)return null;
            // Turn the visual wrist to a thumb-up sword-ready fist. Input poses and rays stay unchanged.
            var across=Vector3.ProjectOnPlane(index.position-little.position,controller.forward);
            float roll=Vector3.SignedAngle(across,controller.up,controller.forward);
            hand.transform.RotateAround(wrist.position,controller.forward,roll);
            var cached=left?leftSwordAttach:rightSwordAttach;
            if(!cached){cached=new GameObject(left?"Left Sword Palm Grip":"Right Sword Palm Grip").transform;cached.SetParent(controller,false);if(left)leftSwordAttach=cached;else rightSwordAttach=cached;}
            cached.position=Vector3.Lerp(wrist.position,middle.position,.65f);
            cached.rotation=Quaternion.LookRotation((index.position-little.position).normalized,(middle.position-wrist.position).normalized);
            if(left)leftSwordGrip=true;else rightSwordGrip=true;
            return cached;
        }

        public Transform MalletPalmGrip(Transform interactor)
        {
            var grip=SwordPalmGrip(interactor);if(!grip)return null;
            bool left=IsUnder(interactor,leftController);var hand=left?leftHand:rightHand;
            var bones=hand.GetComponentsInChildren<Transform>(true);string prefix=left?"L_":"R_";
            var wrist=bones.First(t=>t.name==prefix+"Wrist");
            var index=bones.First(t=>t.name==prefix+"IndexProximal");
            var little=bones.First(t=>t.name==prefix+"LittleProximal");
            var thumb=bones.First(t=>t.name==prefix+"ThumbProximal");
            var normal=Vector3.Cross(index.position-wrist.position,little.position-wrist.position).normalized;
            if(Vector3.Dot(normal,thumb.position-wrist.position)<0)normal=-normal;
            // Put the handle inside the curled fingers, in front of the palm skin.
            grip.position+=normal*.022f;
            if(left)leftMalletGrip=true;else rightMalletGrip=true;
            return grip;
        }

        void RestoreSwordHand(bool left)
        {
            var hand=left?leftHand:rightHand;if(!hand)return;
            hand.transform.localPosition=left?leftRestPosition:rightRestPosition;
            hand.transform.localRotation=left?leftRestRotation:rightRestRotation;
        }

        static bool IsUnder(Transform child, Transform parent)
        {
            for (var t = child; t; t = t.parent) if (t == parent) return true;
            return false;
        }

        Transform FindController(string exactName)
        {
            return GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == exactName);
        }

        GameObject Attach(Transform controller, GameObject meshPrefab, string handName, out XRBaseController controllerInput, out Renderer[] controllerRenderers)
        {
            controllerInput = controller ? controller.GetComponent<XRBaseController>() : null;
            controllerRenderers = controller ? controller.GetComponentsInChildren<Renderer>(true).Where(r => !(r is LineRenderer)) .ToArray() : new Renderer[0];
            if (!controller || !meshPrefab) return null;

            // Keep all tracked controller components and input actions intact; hide only their rendered model.
            foreach (var renderer in controllerRenderers)
                renderer.enabled = false;

            var hand = Instantiate(meshPrefab, controller, false);
            hand.name = handName;
            var bones = hand.GetComponentsInChildren<Transform>(true);
            var wrist = bones.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("wrist"));
            var middle = bones.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("middle") && t.name.ToLowerInvariant().Contains("proximal"));
            if (wrist && middle)
            {
                var forward = middle.position - wrist.position;
                hand.transform.rotation = Quaternion.FromToRotation(forward, controller.forward) * hand.transform.rotation;
                hand.transform.position += controller.position - wrist.position;

                // Place directly grabbed props in the palm rather than at the
                // controller origin, which sits back at the wrist.
                var palm = new GameObject("Virtual Palm Grip").transform;
                palm.SetParent(controller, false);
                palm.position = Vector3.Lerp(wrist.position, middle.position, .65f);
                palm.rotation = controller.rotation;
                foreach (var direct in controller.GetComponentsInChildren<XRDirectInteractor>(true))
                    direct.attachTransform = palm;
                foreach (var ray in controller.GetComponentsInChildren<XRRayInteractor>(true))
                {
                    ray.attachTransform = palm;
                    // Keep the pointing ray visible when direct interaction takes priority.
                    if (!ray.name.ToLowerInvariant().Contains("teleport"))
                        ray.disableVisualsWhenBlockedInGroup = false;
                }
            }

            foreach (var renderer in hand.GetComponentsInChildren<Renderer>(true))
            {
                renderer.material.color = handTint;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
            }
            if (controllerInput) controllerInput.hideControllerModel = true;
            return hand;
        }

        static void HideController(XRBaseController input, Renderer[] renderers)
        {
            // XRI can instantiate its controller model after this visual script starts.
            if (input) input.hideControllerModel = true;
            if (renderers == null) return;
            foreach (var renderer in renderers)
                if (renderer) renderer.enabled = false;
        }

        void OnDisable()
        {
            if (leftHand) Destroy(leftHand);
            if (rightHand) Destroy(rightHand);
        }

        sealed class FingerPose
        {
            struct Joint
            {
                public Transform bone;
                public Quaternion rest;
                public Vector3 axis;
                public float angle;
                public float swordAngle;
            }

            readonly List<Joint> joints = new List<Joint>();

            public FingerPose(Transform hand, string prefix)
            {
                var bones = hand.GetComponentsInChildren<Transform>(true);
                Transform Find(string name) => bones.FirstOrDefault(t => t.name == prefix + name);
                var wrist = Find("Wrist");
                var index = Find("IndexProximal");
                var little = Find("LittleProximal");
                var thumb = Find("ThumbProximal");
                var middle = Find("MiddleProximal");
                if (!wrist || !index || !little || !thumb || !middle) return;

                var palm = Vector3.Cross(index.position - wrist.position, little.position - wrist.position).normalized;
                if (Vector3.Dot(palm, thumb.position - wrist.position) < 0f) palm = -palm;
                foreach (var finger in new[] { "Index", "Middle", "Ring", "Little" })
                {
                    var proximal = Find(finger + "Proximal");
                    var intermediate = Find(finger + "Intermediate");
                    var distal = Find(finger + "Distal");
                    var tip = Find(finger + "Tip");
                    if (!proximal || !intermediate || !distal || !tip) continue;
                    var direction = (tip.position - proximal.position).normalized;
                    var axis = Vector3.Cross(direction, palm).normalized;
                    Add(proximal, axis, 58f,68f);
                    Add(intermediate, axis, 72f,85f);
                    Add(distal, axis, 40f,50f);
                }

                var thumbDirection = (Find("ThumbTip")?.position ?? thumb.position) - thumb.position;
                var thumbTowardPalm = middle.position - thumb.position;
                var thumbAxis = Vector3.Cross(thumbDirection, thumbTowardPalm).normalized;
                Add(Find("ThumbMetacarpal"), thumbAxis, 26f,20f);
                Add(thumb, thumbAxis, 32f,38f);
                Add(Find("ThumbDistal"), thumbAxis, 25f,30f);
            }

            void Add(Transform bone, Vector3 worldAxis, float angle,float swordAngle)
            {
                if (!bone || worldAxis.sqrMagnitude < .01f) return;
                joints.Add(new Joint { bone = bone, rest = bone.localRotation,
                    axis = bone.InverseTransformDirection(worldAxis), angle = angle, swordAngle=swordAngle });
            }

            public void Apply(float grip,bool tight=false)
            {
                foreach (var joint in joints)
                    if (joint.bone)
                        joint.bone.localRotation = joint.rest * Quaternion.AngleAxis((tight?joint.swordAngle:joint.angle) * grip, joint.axis);
            }
        }
    }
}
