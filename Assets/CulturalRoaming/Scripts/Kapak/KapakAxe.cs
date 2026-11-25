using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    // The arc begins above the axe and previews the same forward impulse used on release.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KapakAxe : XRGrabInteractable
    {
        public Material trajectoryMaterial;
        public float throwMultiplier = 1.6f;
        public float maximumSpeed = 20f;
        public float baseThrowSpeed = 14f;
        public Vector3 PreviewVelocity => launchVelocity;
        public bool InFlight { get; private set; }
        public bool Stuck { get; private set; }
        public bool PreviewVisible => line && line.enabled;
        public bool HasRecentFlight => InFlight && Time.time - releasedAt < 3f;
        Rigidbody body;
        LineRenderer line;
        ControllerHandVisuals hands;
        KapakChallenge challenge;
        Vector3 velocity, launchVelocity, angularVelocity, previousCenter, previousFlightCenter;
        Quaternion previousRotation;
        bool sampled, cancelled;
        Vector3 homePosition;
        Quaternion homeRotation;
        Transform homeParent;
        float releasedAt;
        readonly RaycastHit[] hits = new RaycastHit[64];

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
            homeParent = transform.parent;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            challenge = GetComponentInParent<KapakChallenge>();
            throwOnDetach = false; // Apply the exact velocity used by the preview in Detach.
            var go = new GameObject("Axe Flight Preview");
            go.transform.SetParent(transform, false);
            line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = trajectoryMaterial;
            line.useWorldSpace = true;
            line.widthMultiplier = .012f;
            line.startColor = new Color(.2f, .9f, 1f, .9f);
            line.endColor = new Color(.2f, .9f, 1f, .35f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            // Both the controller ray and a hand placed next to the axe can grab it.
            return (interactor is XRRayInteractor || interactor is XRDirectInteractor) && base.IsSelectableBy(interactor);
        }

        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            InFlight = false;
            Stuck = false;
            cancelled = false;
            sampled = false;
            velocity = launchVelocity = angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
            if (args.interactorObject is XRRayInteractor ray && ray.attachTransform)
                AlignRayGrip(ray);
            base.OnSelectEntering(args);
        }
        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            hands = FindObjectOfType<ControllerHandVisuals>();
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, true);
        }
        protected override void OnSelectExiting(SelectExitEventArgs args)
        {
            cancelled = args.isCanceled;
            line.enabled = false;
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, false);
            base.OnSelectExiting(args);
        }
        protected override void Detach()
        {
            base.Detach();
            if (cancelled || !isActiveAndEnabled) return;
            body.isKinematic = false;
            body.useGravity = true;
            body.velocity = launchVelocity;
            body.angularVelocity = angularVelocity;
            InFlight = true;
            releasedAt = Time.time;
            previousFlightCenter = body.worldCenterOfMass;
            if (!challenge) challenge = FindObjectOfType<KapakChallenge>();
            if (challenge) challenge.OnAxeThrown(this);
        }
        static void AlignRayGrip(XRRayInteractor ray)
        {
            // Ray selection can move its attach transform to the old hit point.
            // Keep that transform at the palm while this axe is selected.
            ray.attachTransform.SetPositionAndRotation(
                ray.transform.position + ray.transform.forward * .08f + ray.transform.up * .02f,
                ray.transform.rotation);
        }
        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase phase)
        {
            if (isSelected && interactorsSelecting.Count > 0 && interactorsSelecting[0] is XRRayInteractor ray && ray.attachTransform)
                AlignRayGrip(ray);
            base.ProcessInteractable(phase);
            if (phase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || !isSelected) return;
            var center = transform.TransformPoint(body.centerOfMass);
            if (sampled && Time.deltaTime > .0001f)
            {
                float blend = 1f - Mathf.Exp(-Time.deltaTime / .06f);
                velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude((center - previousCenter) / Time.deltaTime * throwMultiplier, maximumSpeed), blend);
                var delta = transform.rotation * Quaternion.Inverse(previousRotation);
                delta.ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180) angle -= 360;
                if (axis.sqrMagnitude > .001f && !float.IsInfinity(axis.x))
                    angularVelocity = Vector3.Lerp(angularVelocity, Vector3.ClampMagnitude(axis * angle * Mathf.Deg2Rad / Time.deltaTime, 30f), blend);
            }
            previousCenter = center;
            previousRotation = transform.rotation;
            sampled = true;
            var controller = interactorsSelecting.Count > 0 ? interactorsSelecting[0].transform : transform;
            var horizontal = Vector3.ProjectOnPlane(controller.forward, Vector3.up).normalized;
            if (horizontal.sqrMagnitude < .01f) horizontal = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (horizontal.sqrMagnitude < .01f) horizontal = Vector3.forward;
            // A level controller still previews a practical rising throw across the target lane.
            var direction = (horizontal + Vector3.up * Mathf.Max(.34f, controller.forward.y)).normalized;
            float swingBoost = Mathf.Max(0f, Vector3.Dot(velocity, horizontal));
            launchVelocity = direction * Mathf.Min(maximumSpeed, baseThrowSpeed + swingBoost);
            var renderer = GetComponentInChildren<Renderer>();
            var start = renderer ? new Vector3(renderer.bounds.center.x, renderer.bounds.max.y + .035f, renderer.bounds.center.z) + horizontal * .1f : center + Vector3.up * .08f;
            DrawTrajectory(start, launchVelocity);
        }
        void DrawTrajectory(Vector3 start, Vector3 previewVelocity)
        {
            const int count = 70;
            const float step = .04f;
            line.enabled = true;
            line.positionCount = count;
            line.SetPosition(0, start);
            Vector3 previous = start;
            for (int i = 1; i < count; i++)
            {
                float t = i * step;
                Vector3 point = start + previewVelocity * t + .5f * Physics.gravity * t * t;
                if (Cast(previous, point, out var hit))
                {
                    line.SetPosition(i, hit.point);
                    line.positionCount = i + 1;
                    return;
                }
                line.SetPosition(i, point);
                previous = point;
            }
        }
        bool Cast(Vector3 from, Vector3 to, out RaycastHit nearest)
        {
            nearest = default;
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < .000001f) return false;
            int count = Physics.RaycastNonAlloc(from, delta.normalized, hits, delta.magnitude, ~0, QueryTriggerInteraction.Collide);
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<XRBaseInteractor>()) continue;
                if (hit.collider.isTrigger && (!hit.collider.TryGetComponent<KapakSpecialTarget>(out var special) ||
                    !special.CanIntercept(this, isSelected))) continue;
                if (hit.distance >= distance) continue;
                nearest = hit;
                distance = hit.distance;
            }
            return distance < float.PositiveInfinity;
        }
        void FixedUpdate()
        {
            if (!InFlight || isSelected) return;
            Vector3 center = body.worldCenterOfMass;
            // Supplement continuous collision detection for thin target meshes.
            if (Cast(previousFlightCenter, center, out var hit))
            {
                if (hit.collider.TryGetComponent<KapakSpecialTarget>(out var special) && TryHitSpecial(special)) return;
                var target = hit.collider.GetComponentInParent<KapakTarget>();
                if (target && target.Accepts(hit.point, body.velocity)) Stick(target, hit.point);
            }
            previousFlightCenter = center;
            if (transform.position.y < -10 || (Time.time - releasedAt > 20 && body.IsSleeping())) ResetToTable();
        }
        void OnTriggerEnter(Collider other)
        {
            if (InFlight && other.TryGetComponent<KapakSpecialTarget>(out var special)) TryHitSpecial(special);
        }

        bool TryHitSpecial(KapakSpecialTarget special)
        {
            if (!InFlight || isSelected || body.velocity.sqrMagnitude <= 1f || !special.TryHit(this)) return false;
            ResetToTable();
            return true;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!InFlight || isSelected) return;
            var target = collision.collider.GetComponentInParent<KapakTarget>();
            if (!target) return;
            foreach (var contact in collision.contacts)
                if (target.Accepts(contact.point, collision.relativeVelocity)) { Stick(target, contact.point); break; }
        }
        void Stick(KapakTarget target, Vector3 point)
        {
            InFlight = false;
            Stuck = true;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
            // Aim the axe head into the face, then place its visible tip just inside it.
            Vector3 inward = -target.transform.TransformDirection(target.faceNormal).normalized;
            transform.rotation = Quaternion.FromToRotation(transform.forward, inward) * transform.rotation;
            var visual = GetComponentInChildren<MeshRenderer>();
            if (visual)
            {
                var bounds = visual.bounds;
                float reach = Vector3.Dot(new Vector3(Mathf.Abs(inward.x), Mathf.Abs(inward.y), Mathf.Abs(inward.z)), bounds.extents);
                Vector3 tip = bounds.center + inward * reach;
                transform.position += point + inward * .04f - tip;
            }
            transform.SetParent(target.transform, true);
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            target.RegisterHit(this);
            // Keep the contact pose as the stand topples.
        }
        public void ResetToTable()
        {
            if (isSelected) return;
            InFlight = Stuck = false;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            transform.SetParent(homeParent, false);
            transform.localPosition = homePosition;
            transform.localRotation = homeRotation;
            foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = true;
            if (line) line.enabled = false;
        }
        protected override void OnDisable()
        {
            if (line) line.enabled = false;
            InFlight = false;
            base.OnDisable();
        }
    }
}
