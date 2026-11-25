using System;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    // Turns the visible meshes in the imported can collection into separate XR props.
    public sealed class BeachCleanupInteraction : MonoBehaviour
    {
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        BinLidController lid;
        int remaining;
        readonly List<CollectibleCan> cans = new List<CollectibleCan>();
        readonly List<CollectibleCan> allCans = new List<CollectibleCan>();

        public void Initialize(CulturalRoamingModule owner, CulturalRoamingHud display)
        {
            module = owner;
            hud = display;
            var area = FindChild(owner.malayArea.transform, "Beach Cleanup Area");
            if (!area) { Debug.LogError("Beach cleanup area is missing."); return; }
            var collection = FindChild(area, "Cans - Imported");
            var bin = FindChild(area, "Rubbish Bin - Imported");
            if (!collection || !bin) { Debug.LogError("Beach cleanup cans or bin are missing."); return; }

            var renderers = collection.GetComponentsInChildren<Renderer>(true);
            foreach (var mesh in renderers)
            {
                // Malay Area starts inactive in the hub; check visibility inside the FBX only.
                if (!mesh.enabled || !VisibleWithinCollection(mesh.transform, collection)) continue;
                var source = mesh.GetComponent<MeshFilter>();
                if (!source || !source.sharedMesh) { Debug.LogWarning("Skipping can without a mesh: " + mesh.name); continue; }
                var item = new GameObject("Collectible Can - " + mesh.name);
                item.transform.SetPositionAndRotation(mesh.transform.position, mesh.transform.rotation);
                item.transform.localScale = mesh.transform.lossyScale;
                item.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var renderedCan = item.AddComponent<MeshRenderer>();
                renderedCan.sharedMaterials = mesh.sharedMaterials;
                item.transform.SetParent(area, true);

                var box = item.AddComponent<BoxCollider>();
                FitBoxToRenderer(box, renderedCan);
                var body = item.AddComponent<Rigidbody>();
                body.mass = .05f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var grab = item.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                // Keep ray selection, but snap the selected can into the hand.
                grab.useDynamicAttach = false;
                var canGrip = new GameObject("Can grip point").transform;
                canGrip.SetParent(item.transform, false);
                canGrip.localPosition = box.center;
                grab.attachTransform = canGrip;
                var can = item.AddComponent<CollectibleCan>();
                can.Setup(this, grab);
                cans.Add(can);
                allCans.Add(can);
                remaining++;
                mesh.enabled = false;
            }
            if (remaining == 0) { Debug.LogError("No visible can meshes were found."); return; }
            Debug.Log("Beach cleanup ready: " + remaining + " collectible cans.");
            hud.SetCleanupCount(0);

            // The imported box collider fills the bin opening. Make it a trigger so cans
            // can enter; use a smaller trigger near the opening for the collection rule.
            foreach (var collider in bin.GetComponentsInChildren<Collider>(true)) collider.isTrigger = true;
            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var renderer in bin.GetComponentsInChildren<Renderer>(true))
            {
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!hasBounds) { Debug.LogError("The rubbish bin has no visible mesh."); return; }
            lid = bin.gameObject.AddComponent<BinLidController>();
            lid.Setup(owner, bin, bounds, cans);
            var opening = new GameObject("Can collection opening");
            opening.transform.SetParent(bin, false);
            opening.transform.position = new Vector3(bounds.center.x, bounds.max.y - .09f, bounds.center.z);
            opening.transform.rotation = Quaternion.identity;
            opening.transform.localScale = Vector3.one;
            var trigger = opening.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = Vector3.zero;
            trigger.size = new Vector3(bounds.size.x * .68f, .22f, bounds.size.z * .68f);
            opening.AddComponent<CollectionOpening>().Setup(this);
        }

        internal void TryCollect(CollectibleCan can)
        {
            if (!module || !module.InMalay || !can || can.Collected || can.Grab.isSelected) return;
            can.Collected = true;
            cans.Remove(can);
            remaining--;
            hud.SetCleanupCount(hud.CollectedCans + 1);
            if (lid) lid.CloseAfterDeposit();
            can.gameObject.SetActive(false);
        }

        public void ResetSession()
        {
            cans.Clear();
            foreach (var can in allCans)
            {
                if (!can) continue;
                can.Collected = false;
                can.ResetToStart();
                can.gameObject.SetActive(true);
                cans.Add(can);
            }
            remaining = cans.Count;
            if (hud) hud.SetCleanupCount(0);
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        static bool VisibleWithinCollection(Transform child, Transform collection)
        {
            for (var t = child; t && t != collection; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        static void FitBoxToRenderer(BoxCollider box, Renderer renderer)
        {
            // Convert the displayed mesh bounds to the collider's own local space.
            var b = renderer.bounds;
            var min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
            {
                var p = box.transform.InverseTransformPoint(new Vector3(x == 0 ? b.min.x : b.max.x, y == 0 ? b.min.y : b.max.y, z == 0 ? b.min.z : b.max.z));
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            box.center = (min + max) * .5f;
            box.size = Vector3.Max(max - min, Vector3.one * .001f);
        }
    }

    public sealed class CollectibleCan : MonoBehaviour
    {
        public XRGrabInteractable Grab { get; private set; }
        public bool Collected { get; set; }
        ControllerHandVisuals hands;
        XRRayInteractor hoveringRay;
        bool previousForceGrab;
        Vector3 startLocalPosition;
        Quaternion startLocalRotation;
        Transform startParent;

        public void Setup(BeachCleanupInteraction owner, XRGrabInteractable grab)
        {
            Grab = grab;
            startParent = transform.parent;
            startLocalPosition = transform.localPosition;
            startLocalRotation = transform.localRotation;
            hands = FindObjectOfType<ControllerHandVisuals>();
            grab.hoverEntered.AddListener(OnHoverEntered);
            grab.hoverExited.AddListener(OnHoverExited);
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        public void ResetToStart()
        {
            transform.SetParent(startParent, false);
            transform.localPosition = startLocalPosition;
            transform.localRotation = startLocalRotation;
            var body = GetComponent<Rigidbody>();
            if (body)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = false;
                body.useGravity = true;
            }
        }

        void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (!(args.interactorObject is XRRayInteractor ray)) return;
            hoveringRay = ray;
            previousForceGrab = ray.useForceGrab;
            ray.useForceGrab = true;
        }

        void OnHoverExited(HoverExitEventArgs args)
        {
            if (!Grab.isSelected && hoveringRay == args.interactorObject as XRRayInteractor)
                RestoreRay();
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRRayInteractor ray && hoveringRay != ray)
            {
                hoveringRay = ray;
                previousForceGrab = ray.useForceGrab;
                ray.useForceGrab = true;
            }
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, true);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (hands) hands.SetHoldingObject(args.interactorObject.transform, false);
            RestoreRay();
        }

        void RestoreRay()
        {
            if (hoveringRay) hoveringRay.useForceGrab = previousForceGrab;
            hoveringRay = null;
        }

        void OnDestroy()
        {
            if (!Grab) return;
            RestoreRay();
            Grab.hoverEntered.RemoveListener(OnHoverEntered);
            Grab.hoverExited.RemoveListener(OnHoverExited);
            Grab.selectEntered.RemoveListener(OnGrabbed);
            Grab.selectExited.RemoveListener(OnReleased);
        }
    }

    public sealed class CollectionOpening : MonoBehaviour
    {
        BeachCleanupInteraction owner;
        public void Setup(BeachCleanupInteraction interaction) { owner = interaction; }
        void OnTriggerStay(Collider other)
        {
            if (owner) owner.TryCollect(other.GetComponentInParent<CollectibleCan>());
        }
    }

    // Opens only while a grabbed can is close to the imported bin. The body and
    // lid are extracted from that same FBX, so its textured appearance is kept.
    public sealed class BinLidController : MonoBehaviour
    {
        const float OpenDistance = 1.15f;
        const float OpenAngle = -105f;
        const float TurnSpeed = 200f;
        CulturalRoamingModule module;
        Transform pivot;
        List<CollectibleCan> cans;
        Vector3 opening;
        readonly List<Mesh> interiorMeshes = new List<Mesh>();
        float angle;
        float lastHeldNearTime = float.NegativeInfinity;

        public void Setup(CulturalRoamingModule owner, Transform bin, Bounds originalBounds, List<CollectibleCan> items)
        {
            module = owner;
            cans = items;
            opening = new Vector3(originalBounds.center.x, originalBounds.max.y, originalBounds.center.z);
            var prefab = Resources.Load<GameObject>("Animated Trash Bin Parts");
            if (!prefab) { Debug.LogError("Animated Trash Bin Parts is missing; original bin kept."); enabled = false; return; }

            var originalRenderers = bin.GetComponentsInChildren<Renderer>(true);
            Material material = originalRenderers.Length > 0 ? originalRenderers[0].sharedMaterial : null;
            var model = Instantiate(prefab, bin);
            model.name = "Animated Bin (original mesh split)";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var body = FindPart(model.transform, "Bin Body");
            var lid = FindPart(model.transform, "Hinged Lid");
            if (!body || !lid) { Destroy(model); Debug.LogError("Animated bin body or lid is missing."); enabled = false; return; }

            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = material;
            Bounds modelBounds = RendererBounds(model);
            if (modelBounds.size.y > .001f)
            {
                model.transform.localScale *= originalBounds.size.y / modelBounds.size.y;
                modelBounds = RendererBounds(model);
                model.transform.position += originalBounds.center - modelBounds.center;
            }

            foreach (var renderer in originalRenderers) renderer.enabled = false;
            var bodyMesh = body.GetComponent<MeshFilter>();
            if (bodyMesh && bodyMesh.sharedMesh)
            {
                var solid = body.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh = bodyMesh.sharedMesh;
            }

            // The imported shell was authored with outward-facing surfaces only.
            // Add reversed faces with their own inward normals; keep the original UVs/material.
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                AddInteriorFaces(filter);
            var lidBounds = lid.GetComponent<Renderer>().bounds;
            var hinge = new GameObject("Bin lid hinge");
            pivot = hinge.transform;
            pivot.SetParent(bin, false);
            pivot.position = new Vector3(lidBounds.center.x, lidBounds.center.y, lidBounds.min.z);
            pivot.rotation = bin.rotation;
            lid.SetParent(pivot, true);
        }

        void Update()
        {
            if (!pivot || !module) return;
            bool nearWithCan = false;
            if (module.InMalay)
                foreach (var can in cans)
                    if (can && !can.Collected && can.Grab && can.Grab.isSelected &&
                        Vector3.Distance(can.transform.position, opening) <= OpenDistance)
                    { nearWithCan = true; break; }
            if (nearWithCan) lastHeldNearTime = Time.time;
            bool open = nearWithCan || Time.time - lastHeldNearTime < 1.2f;
            angle = Mathf.MoveTowards(angle, open ? OpenAngle : 0f, TurnSpeed * Time.deltaTime);
            pivot.localRotation = Quaternion.Euler(angle, 0, 0);
        }

        void AddInteriorFaces(MeshFilter filter)
        {
            var source = filter.sharedMesh;
            if (!source || !source.isReadable) return;
            int count = source.vertexCount;
            var mesh = Instantiate(source);
            mesh.name = source.name + " with visible interior";
            if (count * 2 > 65535) mesh.indexFormat = IndexFormat.UInt32;
            var vertices = new Vector3[count * 2];
            var normals = new Vector3[count * 2];
            var uv = new Vector2[count * 2];
            var sourceVertices = source.vertices;
            var sourceNormals = source.normals;
            var sourceUv = source.uv;
            for (int i = 0; i < count; i++)
            {
                vertices[i] = vertices[i + count] = sourceVertices[i];
                if (sourceNormals.Length == count) { normals[i] = sourceNormals[i]; normals[i + count] = -sourceNormals[i]; }
                if (sourceUv.Length == count) uv[i] = uv[i + count] = sourceUv[i];
            }
            mesh.vertices = vertices; mesh.normals = normals; mesh.uv = uv;
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var triangles = source.GetTriangles(sub);
                var both = new int[triangles.Length * 2];
                Array.Copy(triangles, both, triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    both[triangles.Length + i] = triangles[i] + count;
                    both[triangles.Length + i + 1] = triangles[i + 2] + count;
                    both[triangles.Length + i + 2] = triangles[i + 1] + count;
                }
                mesh.SetTriangles(both, sub);
            }
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            filter.sharedMesh = mesh; interiorMeshes.Add(mesh);
        }

        void OnDestroy() { foreach (var mesh in interiorMeshes) if (mesh) Destroy(mesh); }

        public void CloseAfterDeposit() { lastHeldNearTime = float.NegativeInfinity; }

        static Transform FindPart(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        static Bounds RendererBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
