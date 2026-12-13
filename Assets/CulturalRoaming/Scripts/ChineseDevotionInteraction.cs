using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Silent attendance windows and controller-driven wooden fish interaction.</summary>
    public sealed class ChineseDevotionInteraction : MonoBehaviour
    {
        public readonly struct DevotionRecord
        {
            public readonly float Minute; public readonly string Event; public readonly int KarmaChange;
            public DevotionRecord(float minute, string eventName, int change) { Minute = minute; Event = eventName; KarmaChange = change; }
        }
        public IReadOnlyList<DevotionRecord> Records => records;
        public bool MorningAttended { get; private set; }
        public bool EveningAttended { get; private set; }
        public int Strikes { get; private set; }
        readonly List<DevotionRecord> records = new List<DevotionRecord>();
        CulturalRoamingModule module; CulturalRoamingHud hud;
        Transform mallet, head, fish; XRGrabInteractable grab; ControllerHandVisuals hands;
        BuddhistPrayerZone prayerZone;
        XRRayInteractor hoveringRay; bool previousForceGrab;
        Bounds hallBounds; Renderer fishRenderer; AudioSource audioSource; TextMeshPro feedback;
        Vector3 initialPosition, initialScale, lastHead; Quaternion initialRotation;
        float previousMinute, lastStrike = -10f, popupUntil, popupStarted; bool touching, morningEvaluated, eveningEvaluated;
        const float MorningStart = ChineseTrackSchedule.MorningStart, MorningEnd = ChineseTrackSchedule.MorningEnd, EveningStart = ChineseTrackSchedule.EveningStart, EveningEnd = ChineseTrackSchedule.EveningEnd;
        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display)
        {
            module = owner; hud = display; prayerZone=FindObjectOfType<BuddhistPrayerZone>(); hands = owner.origin.GetComponent<ControllerHandVisuals>();
            var malletObject = GameObject.Find("Wooden Fish Mallet"); var fishObject = GameObject.Find("muyu"); var hall = GameObject.Find("HZ116");
            if (!malletObject || !fishObject || !hall) { Debug.LogWarning("Chinese devotion props or hall missing."); enabled = false; return; }
            mallet = malletObject.transform; fish = fishObject.transform; fishRenderer = fish.GetComponentInChildren<Renderer>();
            var hallRenderers = hall.GetComponentsInChildren<Renderer>(); hallBounds = hallRenderers[0].bounds;
            foreach (var r in hallRenderers.Skip(1)) hallBounds.Encapsulate(r.bounds);
            // Roof eaves extend well beyond the walls; use the inner footprint for attendance.
            hallBounds.Expand(new Vector3(-3f, 0f, -3f));
            var headRenderer = mallet.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.ToLowerInvariant().Contains("striking head"));
            var handleRenderer = mallet.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.ToLowerInvariant().Contains("handle"));
            if (!headRenderer || !handleRenderer || !fishRenderer) { Debug.LogWarning("Wooden fish mallet meshes missing."); enabled = false; return; }
            head = headRenderer.transform; initialPosition = mallet.localPosition; initialRotation = mallet.localRotation; initialScale = mallet.localScale;
            var box = mallet.gameObject.AddComponent<BoxCollider>();
            FitBox(box, mallet.GetComponentsInChildren<MeshFilter>());
            box.isTrigger = false;
            var body = mallet.gameObject.AddComponent<Rigidbody>(); body.isKinematic = false; body.useGravity = true; body.mass = .25f; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (!fish.GetComponentInChildren<Collider>()) { var fishCollider = fishRenderer.gameObject.AddComponent<MeshCollider>(); fishCollider.sharedMesh = fishRenderer.GetComponent<MeshFilter>()?.sharedMesh; }
            grab = mallet.gameObject.AddComponent<WoodenFishMalletGrab>(); grab.colliders.Clear(); grab.colliders.Add(box);
            // Keep the held mallet in the physics solver against the altar and wooden fish.
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            grab.useDynamicAttach = false;
            var grip = new GameObject("Mallet handle grip").transform; grip.SetParent(mallet, false);
            var direction = (handleRenderer.bounds.center - headRenderer.bounds.center).normalized;
            grip.position = handleRenderer.bounds.center + direction * Mathf.Min(.09f, handleRenderer.bounds.extents.magnitude * .5f);
            // The mallet shaft points toward the head; match it to the thumb-up fist axis.
            var shaft=(headRenderer.bounds.center-handleRenderer.bounds.center).normalized;
            var up=Vector3.ProjectOnPlane(mallet.up,shaft).normalized;
            if(up.sqrMagnitude<.01f)up=Vector3.ProjectOnPlane(mallet.forward,shaft).normalized;
            grip.rotation=Quaternion.LookRotation(shaft,up);
            grab.attachTransform = grip; grab.hoverEntered.AddListener(Hovered); grab.hoverExited.AddListener(Unhovered); grab.selectEntered.AddListener(Grabbed); grab.selectExited.AddListener(Released);
            var sound = new GameObject("Wooden fish sound"); sound.transform.SetParent(fish, false); audioSource = sound.AddComponent<AudioSource>(); audioSource.spatialBlend = 1f; audioSource.minDistance = 1; audioSource.maxDistance = 12; audioSource.playOnAwake = false; audioSource.clip = CreateWoodTap();
            var feedbackObject = new GameObject("Merit feedback"); feedback = feedbackObject.AddComponent<TextMeshPro>(); feedback.fontSize = 1.2f; feedback.alignment = TextAlignmentOptions.Center; feedback.color = new Color(1f, .82f, .35f); feedback.rectTransform.sizeDelta = new Vector2(3, 1); feedback.gameObject.SetActive(false);
            ResetSession();
        }
        static void FitBox(BoxCollider box, MeshFilter[] parts)
        {
            var min = Vector3.one * float.PositiveInfinity;
            var max = Vector3.one * float.NegativeInfinity;
            foreach (var part in parts)
            {
                if (!part.sharedMesh) continue;
                var bounds = part.sharedMesh.bounds;
                var toMallet = box.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                        for (int z = 0; z < 2; z++)
                        {
                            var point = toMallet.MultiplyPoint3x4(new Vector3(x == 0 ? bounds.min.x : bounds.max.x,
                                y == 0 ? bounds.min.y : bounds.max.y, z == 0 ? bounds.min.z : bounds.max.z));
                            min = Vector3.Min(min, point);
                            max = Vector3.Max(max, point);
                        }
            }
            if (float.IsInfinity(min.x)) return;
            box.center = (min + max) * .5f;
            box.size = max - min;
        }
        static AudioClip CreateWoodTap()
        {
            const int rate=22050; var clip=AudioClip.Create("Wooden fish tap", 3308, 1, rate, false); var samples=new float[3308];
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate; float envelope=Mathf.Exp(-t*27); samples[i]=.25f*envelope*(Mathf.Sin(2*Mathf.PI*760*t)+.45f*Mathf.Sin(2*Mathf.PI*1180*t));} clip.SetData(samples,0);return clip;
        }
        void Hovered(HoverEnterEventArgs args) { if (args.interactorObject is XRRayInteractor ray) { hoveringRay=ray; previousForceGrab=ray.useForceGrab; ray.useForceGrab=true; } }
        void Unhovered(HoverExitEventArgs args) { if (!grab.isSelected && hoveringRay == args.interactorObject as XRRayInteractor) RestoreRay(); }
        void RestoreRay() { if (hoveringRay) hoveringRay.useForceGrab=previousForceGrab; hoveringRay=null; }
        void Grabbed(SelectEnterEventArgs args) { if (hands) hands.SetHoldingObject(args.interactorObject.transform,true); lastHead=HeadPosition(); touching=false; }
        void Released(SelectExitEventArgs args) { if (hands) hands.SetHoldingObject(args.interactorObject.transform,false); touching=false; RestoreRay(); }
        Vector3 HeadPosition() { var r=head.GetComponent<Renderer>(); return r ? r.bounds.center : head.position; }
        public void ResetSession()
        {
            MorningAttended=EveningAttended=morningEvaluated=eveningEvaluated=touching=false; Strikes=0;records.Clear(); previousMinute=hud.ChineseMinutes;
            if (mallet) { var body=mallet.GetComponent<Rigidbody>(); if(body && !body.isKinematic) { body.velocity=Vector3.zero; body.angularVelocity=Vector3.zero; } mallet.localPosition=initialPosition; mallet.localRotation=initialRotation; mallet.localScale=initialScale; }
            if (head) lastHead=HeadPosition(); if (feedback) feedback.gameObject.SetActive(false);
        }
        void Update()
        {
            if (!module || !module.ChineseTasksActive || module.IsTravelling || !head || !fishRenderer) return;
            float minute=hud.ChineseMinutes; if (minute < previousMinute) { morningEvaluated=eveningEvaluated=MorningAttended=EveningAttended=false; }
            var player=module.origin.Camera.transform.position;
            bool inside=player.x>=hallBounds.min.x&&player.x<=hallBounds.max.x&&player.z>=hallBounds.min.z&&player.z<=hallBounds.max.z&&Mathf.Abs(player.y-fish.position.y)<4f;
            if (inside && minute>=MorningStart && minute<MorningEnd) MorningAttended=true;
            if (inside && minute>=EveningStart && minute<EveningEnd) EveningAttended=true;
            if (!morningEvaluated && previousMinute < MorningEnd && minute >= MorningEnd) { morningEvaluated=true; if(!MorningAttended) Penalize(MorningEnd,"Missed morning chants"); }
            if (!eveningEvaluated && previousMinute < EveningEnd && minute >= EveningEnd) { eveningEvaluated=true; if(!EveningAttended) Penalize(EveningEnd,"Missed evening devotions"); }
            previousMinute=minute;
            var pos=HeadPosition(); float speed=Vector3.Distance(pos,lastHead)/Mathf.Max(Time.deltaTime,.0001f); lastHead=pos;
            var target=fishRenderer.bounds; target.Expand(.055f); bool contact=target.Contains(pos);
            if ((!prayerZone||!prayerZone.GestureActive) && grab.isSelected && contact && !touching && speed>=.08f && Time.time-lastStrike>=.3f) RegisterStrike(minute);
            touching=contact;
            if (feedback && feedback.gameObject.activeSelf) { float t=Mathf.Clamp01((Time.time-popupStarted)/(popupUntil-popupStarted)); feedback.transform.position=fishRenderer.bounds.center+Vector3.up*(.25f+.20f*t); feedback.transform.rotation=Quaternion.LookRotation(feedback.transform.position-module.origin.Camera.transform.position); feedback.color=new Color(1f,.82f,.35f,1f-t); if(Time.time>=popupUntil) feedback.gameObject.SetActive(false); }
        }
        void Penalize(float minute,string reason) { var before = hud.ChineseKarma; hud.AddChineseKarma(-1,reason); records.Add(new DevotionRecord(minute,reason,Mathf.RoundToInt(hud.ChineseKarma-before))); }
        void RegisterStrike(float minute)
        {
            lastStrike=Time.time; Strikes++;module.ChineseScore.Strike(); records.Add(new DevotionRecord(minute,"Wooden fish strike",1));
            if(prayerZone&&prayerZone.Presentation)prayerZone.Presentation.ShowStrikeThought(Strikes);
            audioSource.PlayOneShot(audioSource.clip); feedback.text="MERIT +1"; feedback.color=new Color(1f,.82f,.35f,1f); feedback.gameObject.SetActive(true); popupStarted=Time.time; popupUntil=Time.time+1f;
        }
        void OnDestroy() { RestoreRay(); if(feedback)Destroy(feedback.gameObject); if(grab){grab.hoverEntered.RemoveListener(Hovered);grab.hoverExited.RemoveListener(Unhovered);grab.selectEntered.RemoveListener(Grabbed);grab.selectExited.RemoveListener(Released);} }
    }
}
