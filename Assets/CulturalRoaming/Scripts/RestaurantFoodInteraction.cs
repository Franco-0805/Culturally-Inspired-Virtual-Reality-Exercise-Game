using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    public sealed class RestaurantFoodInteraction : MonoBehaviour
    {
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        readonly List<EdibleServing> servings = new List<EdibleServing>();
        GameObject eatingHint;
        TMP_Text hintText;
        internal MalayEatingPresentation Presentation { get; private set; }
        public int ServingCount => servings.Count;

        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display)
        {
            module = owner;
            hud = display;
            BuildHint();
            Presentation = gameObject.AddComponent<MalayEatingPresentation>();
            Presentation.Initialize(this, owner);
            var names = new[] { "240317_Gado Gado", "SM_NasiLemak", "roti canai", "250331_Sotong Kangkung" };
            foreach (var food in owner.gameObject.scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<Transform>(true)))
            {
                if (!names.Any(n => food.name == n || food.name.StartsWith(n + " - serving "))) continue;
                var renderers = food.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                var box = food.gameObject.AddComponent<BoxCollider>();
                FitBox(box, bounds);
                var body = food.gameObject.AddComponent<Rigidbody>();
                body.mass = .25f;
                body.isKinematic = true;
                body.useGravity = false;
                var grab = food.gameObject.AddComponent<XRGrabInteractable>();
                grab.colliders.Clear();
                grab.colliders.Add(box);
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                grab.throwOnDetach = false;
                grab.useDynamicAttach = false;
                var grip = new GameObject("Food grip point").transform;
                grip.SetParent(food, false);
                grip.position = bounds.center;
                grip.rotation = Quaternion.identity;
                grab.attachTransform = grip;
                var serving = food.gameObject.AddComponent<EdibleServing>();
                serving.Initialize(this, grab, box, bounds);
                servings.Add(serving);
            }
            Debug.Log("Restaurant food ready: " + servings.Count + " edible servings.");
        }

        static void FitBox(BoxCollider box, Bounds bounds)
        {
            var min = Vector3.one * float.PositiveInfinity;
            var max = Vector3.one * float.NegativeInfinity;
            for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
            {
                var p = box.transform.InverseTransformPoint(new Vector3(x == 0 ? bounds.min.x : bounds.max.x,
                    y == 0 ? bounds.min.y : bounds.max.y, z == 0 ? bounds.min.z : bounds.max.z));
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            box.center = (min + max) * .5f;
            var scale = box.transform.lossyScale;
            var minimum = new Vector3(.04f / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
                .04f / Mathf.Max(.0001f, Mathf.Abs(scale.y)), .04f / Mathf.Max(.0001f, Mathf.Abs(scale.z)));
            box.size = Vector3.Max(max - min, minimum);
        }

        internal bool CanEat => module && module.InMalay && !module.IsTravelling;
        internal Vector3 MouthPosition => module.origin.Camera.transform.TransformPoint(new Vector3(0, -.13f, .18f));
        internal bool IsNearMouth(EdibleServing food, BoxCollider box)
        {
            var local = module.origin.Camera.transform.InverseTransformPoint(food.VisualCenter);
            if (local.z < -.08f || local.z > .55f || Mathf.Abs(local.x) > .35f || local.y > .18f || local.y < -.48f) return false;
            return Vector3.Distance(box.ClosestPoint(MouthPosition), MouthPosition) <= .24f;
        }
        internal float Consume()
        {
            if (!CanEat) return 0;
            float before = hud.Stamina;
            hud.RestoreStamina(10f);
            if (module.Rest) module.Rest.RegisterMeal();
            return hud.Stamina - before;
        }
        public void ResetSession()
        {
            Presentation.ResetMeals();
            foreach (var serving in servings) if (serving) serving.ResetServing();
        }
        void BuildHint()
        {
            eatingHint = new GameObject("Malay held food instructions", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)eatingHint.transform;
            rect.SetParent(module.origin.Camera.transform, false);
            rect.localPosition = new Vector3(0, -.23f, .85f);
            rect.localScale = Vector3.one * .0009f;
            rect.sizeDelta = new Vector2(650, 90);
            var canvas = eatingHint.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = module.origin.Camera;
            canvas.sortingOrder = 205;
            var text = new GameObject("Food hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(rect, false);
            hintText = text.GetComponent<TextMeshProUGUI>();
            hintText.rectTransform.sizeDelta = new Vector2(650, 90);
            hintText.fontSize = 21;
            hintText.alignment = TextAlignmentOptions.Center;
            hintText.color = new Color(1, .91f, .65f);
            hintText.raycastTarget = false;
            eatingHint.SetActive(false);
        }
        void LateUpdate()
        {
            var held = CanEat && Presentation && !Presentation.IsActive
                ? servings.FirstOrDefault(s => s && s.IsHeld && !s.IsEating && !s.Consumed) : null;
            if (eatingHint) eatingHint.SetActive(held);
            if (held) hintText.text = held.MouthHoldProgress > 0
                ? $"HOLD NEAR YOUR MOUTH   {held.MouthHoldProgress * 100:0}%"
                : "RAISE FOOD TO YOUR MOUTH\nOr press trigger to eat (Simulator: left mouse button).";
        }
        void OnDestroy() { if (eatingHint) Destroy(eatingHint); }
    }

    public sealed class EdibleServing : MonoBehaviour
    {
        RestaurantFoodInteraction owner;
        XRGrabInteractable grab;
        BoxCollider box;
        Rigidbody body;
        Renderer[] visuals;
        ControllerHandVisuals hands;
        XRRayInteractor hoveringRay;
        bool previousForceGrab, eating, consumed;
        float mouthTime;
        Vector3 initialPosition, initialScale, centerLocal;
        Quaternion initialRotation;
        public bool IsHeld => grab && grab.isSelected;
        public bool IsEating => eating;
        public bool Consumed => consumed;
        public float MouthHoldProgress => Mathf.Clamp01(mouthTime / .5f);
        public Vector3 VisualCenter => transform.TransformPoint(centerLocal);
        public Vector3 HomeCenter { get; private set; }
        public float HomeSurfaceY { get; private set; }
        public Vector2 PlateSize { get; private set; }
        public void Initialize(RestaurantFoodInteraction interaction, XRGrabInteractable interactable, BoxCollider collider, Bounds bounds)
        {
            owner = interaction; grab = interactable; box = collider;
            body = GetComponent<Rigidbody>(); visuals = GetComponentsInChildren<Renderer>(true);
            hands = FindObjectOfType<ControllerHandVisuals>(); centerLocal = box.center;
            HomeCenter = bounds.center; HomeSurfaceY = bounds.min.y;
            PlateSize = new Vector2(Mathf.Clamp(bounds.size.x, .20f, .56f), Mathf.Clamp(bounds.size.z, .20f, .56f));
            initialPosition = transform.localPosition; initialRotation = transform.localRotation; initialScale = transform.localScale;
            grab.hoverEntered.AddListener(Hovered); grab.hoverExited.AddListener(Unhovered);
            grab.selectEntered.AddListener(Grabbed); grab.selectExited.AddListener(Released); grab.activated.AddListener(Activated);
        }
        void Hovered(HoverEnterEventArgs args)
        {
            if (!(args.interactorObject is XRRayInteractor ray)) return;
            if (RestaurantFoodGuide.Instance) RestaurantFoodGuide.Instance.PointAt(transform);
            if (hoveringRay != ray) { RestoreRay(); hoveringRay = ray; previousForceGrab = ray.useForceGrab; }
            ray.useForceGrab = true;
        }
        void Unhovered(HoverExitEventArgs args)
        { if (!grab.isSelected && hoveringRay == args.interactorObject as XRRayInteractor) RestoreRay(); }
        void Grabbed(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRRayInteractor ray && hoveringRay != ray)
            { RestoreRay(); hoveringRay = ray; previousForceGrab = ray.useForceGrab; ray.useForceGrab = true; }
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, true);
        }
        void Released(SelectExitEventArgs args)
        {
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, false);
            RestoreRay(); mouthTime = 0;
            if (!eating && !consumed) StartCoroutine(EnableDroppedPhysics());
        }
        IEnumerator EnableDroppedPhysics()
        {
            yield return null;
            if (!eating && !consumed && !grab.isSelected)
            { body.isKinematic = false; body.useGravity = true; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; }
        }
        void RestoreRay() { if (hoveringRay) hoveringRay.useForceGrab = previousForceGrab; hoveringRay = null; }
        void LateUpdate() => TickEating(Time.deltaTime);
        internal void TickEating(float deltaTime)
        {
            if (eating || consumed || !owner.CanEat || !grab.isSelected || owner.Presentation.IsActive) { mouthTime = 0; return; }
            if (!owner.IsNearMouth(this, box)) { mouthTime = Mathf.Max(0, mouthTime - deltaTime * 2); return; }
            mouthTime += Mathf.Max(0, deltaTime);
            if (mouthTime >= .5f && !owner.Presentation.Begin(this, grab.interactorsSelecting[0])) mouthTime = 0;
        }
        void Activated(ActivateEventArgs args)
        {
            if (!eating && !consumed && owner.CanEat && grab.isSelected && !owner.Presentation.IsActive)
                owner.Presentation.Begin(this, grab.interactorsSelecting[0]);
        }
        internal void DetachForEating()
        {
            eating = true; StopAllCoroutines();
            if (grab.interactionManager) while (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);
            grab.enabled = false; box.enabled = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true; body.useGravity = false;
        }
        internal void PlaceCenter(Vector3 world) { transform.position += world - VisualCenter; }
        internal void SetVisuals(bool value) { foreach (var r in visuals) if (r) r.enabled = value; }
        internal void CompleteEating() { eating = false; consumed = true; gameObject.SetActive(false); }
        internal void AbortEating()
        {
            eating = false; mouthTime = 0;
            body.isKinematic = true; body.useGravity = false;
            transform.localPosition = initialPosition; transform.localRotation = initialRotation; transform.localScale = initialScale;
            SetVisuals(true); box.enabled = true; grab.enabled = true;
        }
        public void ResetServing()
        {
            owner.Presentation.Cancel(this); StopAllCoroutines(); RestoreRay();
            if (grab.interactionManager) while (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);
            StopAllCoroutines();
            consumed = false; AbortEating(); gameObject.SetActive(true);
        }
        void OnDisable() { if (eating && owner && owner.Presentation) owner.Presentation.Cancel(this); }
        void OnDestroy()
        {
            if (owner && owner.Presentation) owner.Presentation.Cancel(this);
            RestoreRay();
            if (!grab) return;
            grab.hoverEntered.RemoveListener(Hovered); grab.hoverExited.RemoveListener(Unhovered);
            grab.selectEntered.RemoveListener(Grabbed); grab.selectExited.RemoveListener(Released); grab.activated.RemoveListener(Activated);
        }
    }
}
