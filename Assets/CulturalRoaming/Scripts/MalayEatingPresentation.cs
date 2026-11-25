using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Chinese-track style hand presentation adapted to a level serving plate.</summary>
    [DefaultExecutionOrder(13500)]
    public sealed class MalayEatingPresentation : MonoBehaviour
    {
        const float Duration = 1.25f;
        RestaurantFoodInteraction owner;
        CulturalRoamingModule module;
        EdibleServing serving;
        ControllerHandVisuals handVisuals;
        Transform hand;
        Behaviour interactor;
        bool interactorEnabled;
        Vector3 handLocalPosition, handStart, palmLocal, foodStart;
        Quaternion handLocalRotation, handStartRotation, foodStartRotation, palmBasis;
        float elapsed;
        GameObject emptyPlate, popup;
        readonly List<GameObject> plates = new List<GameObject>();
        TMP_Text feedback;
        Vector3 popupStart;
        float feedbackAt;
        Mesh plateMesh;
        Material porcelain;
        AudioSource audioSource;
        AudioClip bite;
        public bool IsActive => serving;
        public int CompletedMeals { get; private set; }
        public string LastFeedback { get; private set; } = "";

        public void Initialize(RestaurantFoodInteraction food, CulturalRoamingModule context)
        {
            owner = food; module = context;
            handVisuals = context.origin.GetComponent<ControllerHandVisuals>();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false; audioSource.spatialBlend = 0; audioSource.volume = .15f;
            bite = BuildSound(); BuildPlate(); BuildPopup();
        }
        public bool Begin(EdibleServing food, IXRSelectInteractor holder)
        {
            if (serving || !food || food.Consumed || food.IsEating || !owner.CanEat || holder == null) return false;
            bool left = holder.transform.GetComponentsInParent<Transform>().Any(t => t.name.Contains("Left"));
            hand = module.origin.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == (left ? "Left Virtual Hand" : "Right Virtual Hand"));
            if (!hand) return false;
            serving = food; elapsed = 0;
            handLocalPosition = hand.localPosition; handLocalRotation = hand.localRotation;
            handStart = hand.position; handStartRotation = hand.rotation;
            foodStart = food.VisualCenter; foodStartRotation = food.transform.rotation;
            interactor = holder as Behaviour; interactorEnabled = interactor && interactor.enabled;
            CalibratePalm(left);
            food.DetachForEating();
            if (interactor) interactor.enabled = false;
            if (handVisuals) handVisuals.SetHoldingObject(holder.transform, false);
            audioSource.clip = bite;
            return true;
        }
        void CalibratePalm(bool left)
        {
            string prefix = left ? "L_" : "R_";
            var bones = hand.GetComponentsInChildren<Transform>();
            var wrist = bones.FirstOrDefault(t => t.name == prefix + "Wrist");
            var middle = bones.FirstOrDefault(t => t.name == prefix + "MiddleProximal");
            var index = bones.FirstOrDefault(t => t.name == prefix + "IndexProximal");
            var little = bones.FirstOrDefault(t => t.name == prefix + "LittleProximal");
            var thumb = bones.FirstOrDefault(t => t.name == prefix + "ThumbProximal");
            palmLocal = Vector3.zero; palmBasis = Quaternion.identity;
            if (!wrist || !middle || !index || !little) return;
            var normal = Vector3.Cross(index.position - wrist.position, little.position - wrist.position).normalized;
            if (thumb && Vector3.Dot(normal, thumb.position - wrist.position) < 0) normal = -normal;
            palmLocal = hand.InverseTransformPoint(Vector3.Lerp(wrist.position, middle.position, .6f));
            palmBasis = Quaternion.LookRotation(hand.InverseTransformDirection((middle.position - wrist.position).normalized),
                hand.InverseTransformDirection(normal));
        }
        void LateUpdate()
        {
            TickPresentation(Time.deltaTime);
            if (!popup || !popup.activeSelf) return;
            float t = Mathf.Clamp01((Time.time - feedbackAt) / 1.4f);
            popup.transform.position = popupStart + Vector3.up * t * .16f;
            popup.transform.rotation = module.origin.Camera.transform.rotation;
            feedback.color = new Color(1, .91f, .65f, 1 - t);
            if (t >= 1 || !owner.CanEat) popup.SetActive(false);
        }
        internal void TickPresentation(float deltaTime)
        {
            if (!serving) return;
            if (!owner.CanEat || !serving.gameObject.activeInHierarchy) { Cancel(); return; }
            elapsed += Mathf.Max(0, deltaTime);
            float t = Mathf.Clamp01(elapsed / Duration);
            var camera = module.origin.Camera.transform;
            var forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .34f));
            float returning = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1, t));
            var target = owner.MouthPosition + camera.forward * .20f - Vector3.up * .065f;
            var center = Vector3.Lerp(foodStart, target, lift);
            // Plates stay nearly horizontal; they are not tipped like the noodle bowl.
            var tilt = Quaternion.AngleAxis(-6f * Mathf.Sin(t * Mathf.PI), camera.right);
            serving.transform.rotation = tilt * foodStartRotation;
            serving.PlaceCenter(center);
            var desiredRotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Inverse(palmBasis);
            var desiredHand = center - Vector3.up * .07f - desiredRotation * palmLocal;
            hand.rotation = Quaternion.Slerp(Quaternion.Slerp(handStartRotation, desiredRotation, lift),
                hand.parent.rotation * handLocalRotation, returning);
            hand.position = Vector3.Lerp(Vector3.Lerp(handStart, desiredHand, lift),
                hand.parent.TransformPoint(handLocalPosition), returning);
            if (elapsed >= .4f && audioSource.clip)
            { audioSource.PlayOneShot(audioSource.clip); audioSource.clip = null; }
            if (t >= .65f)
            {
                if (!emptyPlate) { emptyPlate = CreatePlate(serving.PlateSize); serving.SetVisuals(false); }
                emptyPlate.transform.SetPositionAndRotation(center - Vector3.up * .035f, tilt);
            }
            if (t >= 1) Complete();
        }
        void Complete()
        {
            var eaten = serving;
            float stamina = owner.Consume();
            if (emptyPlate)
            {
                var plate = emptyPlate; emptyPlate = null;
                StartCoroutine(ReturnPlate(plate, new Vector3(eaten.HomeCenter.x, eaten.HomeSurfaceY, eaten.HomeCenter.z)));
            }
            RestorePose(); serving = null; eaten.CompleteEating(); CompletedMeals++;
            LastFeedback = stamina > .01f ? $"STAMINA +{stamina:0.#}" : "STAMINA FULL";
            feedback.text = LastFeedback;
            popupStart = module.origin.Camera.transform.TransformPoint(new Vector3(0, .04f, .75f));
            feedbackAt = Time.time; popup.SetActive(true);
        }
        public void Cancel(EdibleServing expected = null)
        {
            if (!serving || (expected && serving != expected)) return;
            var current = serving;
            RestorePose(); serving = null; current.AbortEating();
            if (emptyPlate) { plates.Remove(emptyPlate); Destroy(emptyPlate); emptyPlate = null; }
            if (audioSource) audioSource.Stop();
        }
        void RestorePose()
        {
            if (hand) { hand.localPosition = handLocalPosition; hand.localRotation = handLocalRotation; }
            if (handVisuals && interactor) handVisuals.SetHoldingObject(interactor.transform, false);
            if (interactor) interactor.enabled = interactorEnabled;
            interactor = null;
        }
        public void ResetMeals()
        {
            Cancel(); StopAllCoroutines();
            foreach (var plate in plates) if (plate) Destroy(plate);
            plates.Clear(); CompletedMeals = 0; LastFeedback = "";
            if (popup) popup.SetActive(false);
        }
        IEnumerator ReturnPlate(GameObject plate, Vector3 target)
        {
            var start = plate.transform.position; var rotation = plate.transform.rotation;
            for (float t = 0; t < 1; t += Time.deltaTime / .65f)
            {
                if (!plate) yield break;
                float ease = t * t * (3 - 2 * t);
                plate.transform.position = Vector3.Lerp(start, target, ease) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .1f;
                plate.transform.rotation = Quaternion.Slerp(rotation, Quaternion.identity, ease);
                yield return null;
            }
            if (plate)
            {
                plate.transform.SetPositionAndRotation(target, Quaternion.identity);
                var box = plate.AddComponent<BoxCollider>();
                box.center = new Vector3(0, .012f, 0); box.size = new Vector3(1, .024f, 1);
            }
        }
        GameObject CreatePlate(Vector2 size)
        {
            var go = new GameObject("Empty Malay serving plate", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(module.malayArea.transform, true);
            go.transform.localScale = new Vector3(size.x, 1, size.y);
            go.GetComponent<MeshFilter>().sharedMesh = plateMesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = porcelain;
            plates.Add(go); return go;
        }
        void BuildPlate()
        {
            porcelain = new Material(Shader.Find("Standard"));
            porcelain.color = new Color(.85f, .87f, .79f); porcelain.SetFloat("_Glossiness", .3f);
            var profile = new[] { new Vector2(0, 0), new Vector2(.32f, 0), new Vector2(.50f, .018f),
                new Vector2(.50f, .024f), new Vector2(.32f, .008f), new Vector2(0, .008f) };
            var vertices = new List<Vector3>(); var triangles = new List<int>(); int count = profile.Length;
            for (int i = 0; i <= 40; i++)
            {
                float angle = i * Mathf.PI * 2 / 40;
                foreach (var p in profile) vertices.Add(new Vector3(Mathf.Cos(angle) * p.x, p.y, Mathf.Sin(angle) * p.x));
            }
            for (int i = 0; i < 40; i++) for (int j = 0; j < count - 1; j++)
            { int k = i * count + j; triangles.AddRange(new[] { k, k + count + 1, k + count, k, k + 1, k + count + 1 }); }
            plateMesh = new Mesh { name = "Empty serving plate" };
            plateMesh.SetVertices(vertices); plateMesh.SetTriangles(triangles, 0);
            plateMesh.RecalculateNormals(); plateMesh.RecalculateBounds();
        }
        void BuildPopup()
        {
            popup = new GameObject("Malay food stamina feedback", typeof(RectTransform), typeof(Canvas));
            popup.transform.SetParent(module.transform, true); popup.transform.localScale = Vector3.one * .0011f;
            var canvas = popup.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = module.origin.Camera;
            var text = new GameObject("Food feedback", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(popup.transform, false); feedback = text.GetComponent<TextMeshProUGUI>();
            feedback.rectTransform.sizeDelta = new Vector2(450, 110); feedback.fontSize = 29;
            feedback.alignment = TextAlignmentOptions.Center; feedback.raycastTarget = false; popup.SetActive(false);
        }
        static AudioClip BuildSound()
        {
            const int rate = 22050;
            var samples = new float[11025]; var random = new System.Random(31); float filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                filtered = Mathf.Lerp(filtered, (float)(random.NextDouble() * 2 - 1), .4f);
                float pulse = Mathf.Exp(-Mathf.Pow((t - .08f) / .045f, 2)) + Mathf.Exp(-Mathf.Pow((t - .27f) / .055f, 2));
                samples[i] = filtered * pulse * .55f;
            }
            var clip = AudioClip.Create("Soft Malay meal eating sound", samples.Length, 1, rate, false);
            clip.SetData(samples, 0); return clip;
        }
        void OnDisable() { Cancel(); if (popup) popup.SetActive(false); }
        void OnDestroy()
        {
            ResetMeals(); if (popup) Destroy(popup); if (bite) Destroy(bite);
            if (plateMesh) Destroy(plateMesh); if (porcelain) Destroy(porcelain);
            if (audioSource) Destroy(audioSource);
        }
    }
}
