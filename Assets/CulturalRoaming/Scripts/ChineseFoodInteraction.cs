using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    internal enum ChineseFoodKind { Noodles, Mandarin, Onion, Garlic, Potato }

    /// <summary>Controller-grabbable food in the Chinese track. All session values are separate from Malay.</summary>
    public sealed class ChineseFoodInteraction : MonoBehaviour
    {
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        GameObject eatingHint;TMP_Text hintText;
        readonly List<ChineseEdibleServing> servings = new List<ChineseEdibleServing>();
        public int ServingCount => servings.Count;
        internal ChineseEatingPresentation Presentation {get;private set;}
        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display)
        {
            module = owner; hud = display;
            eatingHint=new GameObject("Chinese held food instructions",typeof(RectTransform),typeof(Canvas));
            var rect=(RectTransform)eatingHint.transform;rect.SetParent(owner.origin.Camera.transform,false);rect.localPosition=new Vector3(0,-.23f,.85f);rect.localScale=Vector3.one*.0009f;rect.sizeDelta=new Vector2(650,90);
            var canvas=eatingHint.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=owner.origin.Camera;canvas.sortingOrder=205;
            var text=new GameObject("Food hint",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(rect,false);hintText=text.GetComponent<TextMeshProUGUI>();hintText.rectTransform.sizeDelta=new Vector2(650,90);hintText.fontSize=21;hintText.alignment=TextAlignmentOptions.Center;hintText.color=new Color(1,.91f,.65f);hintText.raycastTarget=false;eatingHint.SetActive(false);
            Presentation=gameObject.AddComponent<ChineseEatingPresentation>();Presentation.Initialize(this,owner);
            var table=GameObject.Find("chinese_tea_table");if(table&&!table.GetComponent<Collider>())foreach(var mesh in table.GetComponentsInChildren<MeshFilter>()){var support=mesh.gameObject.AddComponent<MeshCollider>();support.sharedMesh=mesh.sharedMesh;}
            foreach (var root in owner.gameObject.scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!TryGetFoodKind(t.name, out var foodKind)) continue;
                var renderers = t.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                var box = t.gameObject.AddComponent<BoxCollider>();
                var min = Vector3.one * float.PositiveInfinity; var max = Vector3.one * float.NegativeInfinity;
                for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
                {
                    var point = t.InverseTransformPoint(new Vector3(x == 0 ? bounds.min.x : bounds.max.x, y == 0 ? bounds.min.y : bounds.max.y, z == 0 ? bounds.min.z : bounds.max.z));
                    min = Vector3.Min(min, point); max = Vector3.Max(max, point);
                }
                box.center = (min + max) * .5f;
                // Collider size is local to the imported object. Apply a world-space
                // minimum so assets with large import scales cannot cover the room.
                var scale = t.lossyScale;
                var minimum = new Vector3(.04f / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
                    .04f / Mathf.Max(.0001f, Mathf.Abs(scale.y)),
                    .04f / Mathf.Max(.0001f, Mathf.Abs(scale.z)));
                box.size = Vector3.Max(max - min, minimum);
                var body = t.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false; body.mass = .25f;
                var grab = t.gameObject.AddComponent<XRGrabInteractable>(); grab.colliders.Clear(); grab.colliders.Add(box);
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous; grab.throwOnDetach = false; grab.useDynamicAttach = false;
                var grip = new GameObject("Chinese food grip").transform; grip.SetParent(t, false); grip.position = bounds.center;grip.rotation=Quaternion.identity; grab.attachTransform = grip;
                var serving = t.gameObject.AddComponent<ChineseEdibleServing>(); serving.Initialize(this, grab, box, foodKind); servings.Add(serving);
            }
            Debug.Log("Chinese food ready: " + servings.Count + " servings.");
        }
        void LateUpdate()
        {
            var held=CanEat&&!Presentation.IsActive?servings.FirstOrDefault(s=>s&&s.IsHeld&&!s.IsEating&&!s.Consumed):null;
            if(eatingHint)eatingHint.SetActive(held);
            if(held)hintText.text=held.MouthHoldProgress>0?$"HOLD NEAR YOUR MOUTH   {held.MouthHoldProgress*100:0}%":"RAISE FOOD TO YOUR MOUTH\nOr press trigger to eat (Simulator: left mouse button).";
        }
        internal bool IsNearMouth(ChineseEdibleServing food,BoxCollider collider)
        {
            var view=module.origin.Camera.transform;var local=view.InverseTransformPoint(food.VisualCenter);
            // Keep the held serving in front of the face; count the nearest surface, not only the bowl centre.
            if(local.z<-.08f||local.z>.55f||Mathf.Abs(local.x)>.35f||local.y>.18f||local.y<-.48f)return false;
            var nearest=collider.ClosestPoint(Mouth);return Vector3.Distance(nearest,Mouth)<=(food.IsNoodles?.24f:.20f);
        }
        void OnDestroy(){if(eatingHint)Destroy(eatingHint);}
        static bool TryGetFoodKind(string name, out ChineseFoodKind kind)
        {
            if (Matches(name, "Red Onion")) kind = ChineseFoodKind.Onion;
            else if (Matches(name, "Garlic Bulb")) kind = ChineseFoodKind.Garlic;
            else if (Matches(name, "Potato Serving")) kind = ChineseFoodKind.Potato;
            else if (Matches(name, "231117_Cold Noodles")) kind = ChineseFoodKind.Noodles;
            else if (Matches(name, "230127_CNY Mandarin")) kind = ChineseFoodKind.Mandarin;
            else { kind = default; return false; }
            return true;
        }

        static bool Matches(string name, string baseName) => name == baseName || name.StartsWith(baseName + " (");
        public void ResetSession() { Presentation.ResetMeals(); foreach (var serving in servings) if (serving) serving.ResetServing(); }
        internal bool CanEat => module && module.ChineseTasksActive;
        internal Vector3 Mouth => module.origin.Camera.transform.TransformPoint(new Vector3(0, -.13f, .18f));
        internal void Consume(ChineseFoodKind kind)
        {
            if (!CanEat) return;
            module.ChineseScore.Food(kind);
            hud.RestoreChineseQi(10f);
        }
    }

    public sealed class ChineseEdibleServing : MonoBehaviour
    {
        ChineseFoodInteraction owner; XRGrabInteractable grab; BoxCollider box; ControllerHandVisuals hands;Rigidbody body;Renderer[] visuals;
        XRRayInteractor hoveringRay; bool previousForceGrab; bool eating, consumed; float mouthTime;
        Vector3 initialPosition, initialScale,centerLocal; Quaternion initialRotation;
        public bool IsHeld=>grab&&grab.isSelected;public float MouthHoldProgress=>Mathf.Clamp01(mouthTime/.5f);
        internal ChineseFoodKind Kind { get; private set; }
        public bool IsOnion=>Kind==ChineseFoodKind.Onion;public bool IsNoodles=>Kind==ChineseFoodKind.Noodles;public bool IsEating=>eating;public bool Consumed=>consumed;
        public Vector3 VisualCenter=>transform.TransformPoint(centerLocal);public Vector3 HomeCenter{get;private set;}
        internal void Initialize(ChineseFoodInteraction parent, XRGrabInteractable interactable, BoxCollider collider, ChineseFoodKind kind)
        {
            owner=parent;grab=interactable;box=collider;Kind=kind;body=GetComponent<Rigidbody>();visuals=GetComponentsInChildren<Renderer>();centerLocal=box.center;HomeCenter=box.bounds.center;
            initialPosition=transform.localPosition;initialRotation=transform.localRotation;initialScale=transform.localScale;hands=FindObjectOfType<ControllerHandVisuals>();
            grab.hoverEntered.AddListener(Hovered);grab.hoverExited.AddListener(Unhovered);grab.selectEntered.AddListener(Grabbed);grab.selectExited.AddListener(Released);grab.activated.AddListener(Activated);
        }
        void Hovered(HoverEnterEventArgs args){if(args.interactorObject is XRRayInteractor ray){hoveringRay=ray;previousForceGrab=ray.useForceGrab;ray.useForceGrab=true;}}
        void Unhovered(HoverExitEventArgs args){if(!grab.isSelected&&hoveringRay==args.interactorObject as XRRayInteractor)RestoreRay();}
        void Grabbed(SelectEnterEventArgs args){if(hands)hands.SetHoldingObject(args.interactorObject.transform,true);}
        void Released(SelectExitEventArgs args){if(hands)hands.SetHoldingObject(args.interactorObject.transform,false);RestoreRay();mouthTime=0;if(!eating&&!consumed)StartCoroutine(EnableDroppedPhysics());}
        IEnumerator EnableDroppedPhysics(){yield return null;if(!eating&&!consumed&&!grab.isSelected){body.isKinematic=false;body.useGravity=true;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;}}
        void RestoreRay(){if(hoveringRay)hoveringRay.useForceGrab=previousForceGrab;hoveringRay=null;}
        void LateUpdate()=>TickEating(Time.deltaTime);
        internal void TickEating(float deltaTime)
        {
            if(eating||consumed||!owner.CanEat||!grab.isSelected||owner.Presentation.IsActive){mouthTime=0;return;}
            if(!owner.IsNearMouth(this,box)){mouthTime=Mathf.Max(0,mouthTime-deltaTime*2);return;}
            mouthTime+=Mathf.Max(0,deltaTime);if(mouthTime>=.5f&&!owner.Presentation.Begin(this,grab.interactorsSelecting[0]))mouthTime=0;
        }
        void Activated(ActivateEventArgs args)
        {
            if(eating||consumed||!owner.CanEat||!grab.isSelected||owner.Presentation.IsActive)return;
            owner.Presentation.Begin(this,grab.interactorsSelecting[0]);
        }
        internal void DetachForEating(){eating=true;StopAllCoroutines();if(grab.interactionManager)while(grab.isSelected)grab.interactionManager.SelectExit(grab.interactorsSelecting[0],grab);grab.enabled=false;box.enabled=false;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;body.isKinematic=true;body.useGravity=false;}
        internal void PlaceCenter(Vector3 world){transform.position+=world-VisualCenter;}
        internal void SetVisuals(bool value){foreach(var r in visuals)if(r)r.enabled=value;}
        internal void CompleteEating(){eating=false;consumed=true;gameObject.SetActive(false);}
        internal void AbortEating(){eating=false;mouthTime=0;transform.localPosition=initialPosition;transform.localRotation=initialRotation;transform.localScale=initialScale;SetVisuals(true);box.enabled=true;grab.enabled=true;body.isKinematic=true;body.useGravity=false;}
        public void ResetServing(){owner.Presentation.Cancel(this);StopAllCoroutines();RestoreRay();consumed=false;AbortEating();gameObject.SetActive(true);}
        void OnDisable(){if(eating&&owner)owner.Presentation.Cancel(this);}
        void OnDestroy(){if(owner&&owner.Presentation)owner.Presentation.Cancel(this);RestoreRay();if(!grab)return;grab.hoverEntered.RemoveListener(Hovered);grab.hoverExited.RemoveListener(Unhovered);grab.selectEntered.RemoveListener(Grabbed);grab.selectExited.RemoveListener(Released);grab.activated.RemoveListener(Activated);}
    }
}
