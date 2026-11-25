using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace CulturalRoaming
{
    internal sealed class KapakSpecialTargets : MonoBehaviour
    {
        const float PopPeriod = 3.4f;
        const float RiseTime = .3f;
        const float ExposedTime = 1.9f;
        const float FlightPeriod = 5.8f;
        const float FlightTime = 3.0f;

        readonly KapakSpecialTarget[] popUps = new KapakSpecialTarget[3];
        readonly Transform[] hinges = new Transform[3];
        CulturalRoamingModule module;
        KapakChallenge challenge;
        KapakSpecialTarget flyingTarget;
        TrailRenderer trail;
        Material wood, metal, gold, trailMaterial;
        Mesh starMesh;
        TextMeshPro feedback;
        Vector3 feedbackOrigin, flightCenter, right;
        float flightSpan, popClock, flightClock, feedbackTime;
        int popSlot, flightPass;
        Quaternion facing;

        bool IsPlaying => module && module.InMalay && !module.IsTravelling;

        internal void Initialize(CulturalRoamingModule owner, KapakChallenge game,
            Vector3 start, Vector3 forward, float halfWidth, float depth)
        {
            module = owner;
            challenge = game;
            facing = Quaternion.LookRotation(-forward, Vector3.up);
            right = Vector3.Cross(Vector3.up, forward);
            wood = MakeMaterial(new Color(.23f, .12f, .06f));
            metal = MakeMaterial(new Color(.15f, .14f, .11f));
            gold = MakeMaterial(new Color(1f, .69f, .16f), true);
            trailMaterial = new Material(Shader.Find("Sprites/Default"));

            // The table is left of the turf center. From the throwing position,
            // stagger the pop-ups between the rear targets to keep their faces readable.
            var source = challenge.targets.FirstOrDefault(target => target && target.target)?.target;
            CreatePopUp(0, source, start - right * (halfWidth * .76f) + forward * (depth * .43f));
            CreatePopUp(1, source, start - right * (halfWidth * .38f) + forward * (depth * .56f));
            CreatePopUp(2, source, start - right * (halfWidth * .03f) + forward * (depth * .49f));
            flightCenter = start + forward * (depth * .67f) + Vector3.up * 2.25f;
            flightSpan = Mathf.Min(halfWidth - .55f, 3.6f);
            CreateFlyingTarget();
            var label = new GameObject("Kapak hit feedback", typeof(TextMeshPro));
            label.transform.SetParent(transform, false);
            feedback = label.GetComponent<TextMeshPro>();
            feedback.fontSize = 3.8f;
            feedback.alignment = TextAlignmentOptions.Center;
            feedback.rectTransform.sizeDelta = new Vector2(2.4f, .8f);
            feedback.outlineWidth = .22f;
            feedback.gameObject.SetActive(false);
        }

        void CreatePopUp(int index, KapakTarget source, Vector3 position)
        {
            var hinge = new GameObject($"Kapak pop-up stand {index + 1}").transform;
            hinge.SetParent(transform, false);
            hinge.SetPositionAndRotation(position + Vector3.up * .16f, facing);
            hinges[index] = hinge;
            Piece(PrimitiveType.Cube, transform, "Timber ground shoe", position + Vector3.up * .07f,
                new Vector3(.86f, .14f, .63f), facing, wood);
            Piece(PrimitiveType.Cylinder, transform, "Dark iron hinge", position + Vector3.up * .15f,
                new Vector3(.145f, .38f, .145f), facing * Quaternion.Euler(0, 0, 90), metal);

            const float faceHeight = 1.64f;
            const float modelScale = .72f;
            var mark = new GameObject("Pop-up scoring face", typeof(BoxCollider));
            mark.transform.SetParent(hinge, false);
            mark.transform.localPosition = Vector3.up * faceHeight;
            var box = mark.GetComponent<BoxCollider>();
            box.size = new Vector3(.8f, .8f, .28f);
            popUps[index] = mark.AddComponent<KapakSpecialTarget>();
            popUps[index].Initialize(this, box, false);

            if (source && source.TryGetComponent<MeshFilter>(out var mesh) &&
                source.TryGetComponent<MeshRenderer>(out var renderer))
            {
                // Reuse the actual painted wooden target from this lane, without its
                // original colliders and knockdown behaviour.
                var art = new GameObject("Textured wooden target", typeof(MeshFilter), typeof(MeshRenderer));
                art.transform.SetParent(hinge, false);
                Quaternion rotation = Quaternion.Inverse(facing) * source.transform.rotation;
                rotation = Quaternion.FromToRotation(rotation * source.faceNormal, Vector3.forward) * rotation;
                var scale = source.transform.lossyScale * modelScale;
                art.transform.localScale = scale;
                art.transform.localRotation = rotation;
                art.transform.localPosition = mark.transform.localPosition - rotation * Vector3.Scale(source.faceCenter, scale);
                art.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                art.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;

                // The raised target stand sits on the hinge via two short timber braces.
                float lift = faceHeight - (source.transform.TransformPoint(source.faceCenter).y - renderer.bounds.min.y) * modelScale;
                for (int side = -1; side <= 1; side += 2)
                    Piece(PrimitiveType.Cube, hinge, "Timber support",
                        new Vector3(side * .23f, lift * .5f, -.34f), new Vector3(.1f, lift, .12f),
                        Quaternion.identity, wood, true);
            }
            else
            {
                Piece(PrimitiveType.Cylinder, hinge, "Wooden target", mark.transform.localPosition,
                    new Vector3(.82f, .075f, .82f), Quaternion.Euler(90, 0, 0), wood, true);
            }
            hinge.gameObject.SetActive(false);
        }

        void CreateFlyingTarget()
        {
            var marker = new GameObject("Kapak flying star", typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider));
            marker.transform.SetParent(transform, false);
            marker.transform.rotation = facing;
            var vertices = new Vector3[11];
            var triangles = new int[60];
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? .33f : .155f;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * radius;
                int next = (i + 1) % 10 + 1;
                triangles[i * 6 + 1] = i + 1;
                triangles[i * 6 + 2] = next;
                triangles[i * 6 + 4] = next;
                triangles[i * 6 + 5] = i + 1;
            }
            starMesh = new Mesh { name = "Kapak star", vertices = vertices, triangles = triangles };
            starMesh.RecalculateNormals();
            marker.GetComponent<MeshFilter>().sharedMesh = starMesh;
            var renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = gold;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var sphere = marker.GetComponent<SphereCollider>();
            sphere.radius = .29f;
            flyingTarget = marker.AddComponent<KapakSpecialTarget>();
            flyingTarget.Initialize(this, sphere, true);
            trail = marker.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = .29f;
            trail.minVertexDistance = .05f;
            trail.startWidth = .11f;
            trail.endWidth = .015f;
            trail.startColor = new Color(1, .65f, .13f, .72f);
            trail.endColor = new Color(1, .65f, .13f, 0);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            marker.SetActive(false);
        }

        static Material MakeMaterial(Color color, bool emissive = false)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.8f);
            }
            return material;
        }

        static GameObject Piece(PrimitiveType kind, Transform parent, string name, Vector3 position,
            Vector3 size, Quaternion rotation, Material material, bool local = false)
        {
            var piece = GameObject.CreatePrimitive(kind);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            if (local)
            {
                piece.transform.localPosition = position;
                piece.transform.localRotation = rotation;
            }
            else piece.transform.SetPositionAndRotation(position, rotation);
            piece.transform.localScale = size;
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece;
        }

        void FixedUpdate()
        {
            if (!IsPlaying || challenge.ScoringThrows == 0)
            {
                HideAndReset();
                return;
            }
            // Leave the last eligible axe time to land after the fifth release.
            if (challenge.ScoringThrows >= 5 && !challenge.AnyAxeInFlight)
            {
                HideTargets();
                return;
            }
            UpdatePopUps();
            if (challenge.ScoringThrows >= 2) UpdateFlight();
        }

        void UpdatePopUps()
        {
            popClock += Time.fixedDeltaTime;
            if (popClock >= PopPeriod)
            {
                hinges[popSlot].gameObject.SetActive(false);
                popSlot = (popSlot + 1) % popUps.Length;
                popUps[popSlot].ResetPass();
                popClock -= PopPeriod;
            }
            var target = popUps[popSlot];
            float showUntil = RiseTime + ExposedTime;
            float rise = Mathf.Min(popClock / RiseTime, (showUntil + RiseTime - popClock) / RiseTime);
            bool visible = rise > 0 && !target.WasHit;
            var hinge = hinges[popSlot];
            hinge.gameObject.SetActive(visible);
            if (!visible) return;
            hinge.rotation = facing * Quaternion.Euler(Mathf.Lerp(-90f, 0, Mathf.Clamp01(rise)), 0, 0);
            target.SetExposed(popClock >= RiseTime && popClock < showUntil);
        }

        void UpdateFlight()
        {
            flightClock += Time.fixedDeltaTime;
            if (flightClock >= FlightPeriod)
            {
                flightClock -= FlightPeriod;
                flightPass++;
                flyingTarget.ResetPass();
            }
            bool visible = flightClock < FlightTime && !flyingTarget.WasHit;
            float t = Mathf.Clamp01(flightClock / FlightTime);
            float side = (t * 2f - 1f) * (flightPass % 2 == 0 ? 1 : -1);
            flyingTarget.transform.position = flightCenter + right * (side * flightSpan) +
                Vector3.up * (Mathf.Sin(t * Mathf.PI) * .38f);
            if (visible && !flyingTarget.gameObject.activeSelf) trail.Clear();
            flyingTarget.gameObject.SetActive(visible);
            flyingTarget.SetExposed(visible);
        }

        internal bool CanIntercept(KapakAxe axe, bool flying, bool preview)
        {
            if (!IsPlaying) return false;
            int minimum = flying ? 3 : 2;
            return preview ? challenge.ScoringThrows >= minimum - 1 && challenge.ScoringThrows < 5 :
                challenge.CanHit(axe, minimum);
        }

        internal bool TryScore(KapakAxe axe, KapakSpecialTarget target)
        {
            if (!IsPlaying || !challenge.TryScoreSpecialHit(axe, target.IsFlying)) return false;
            feedbackOrigin = target.transform.position;
            feedback.text = target.IsFlying ? "+5\n<size=62%>BONUS HIT</size>" : "+5";
            feedbackTime = 1f;
            feedback.gameObject.SetActive(true);
            return true;
        }

        void LateUpdate()
        {
            if (!feedback || !feedback.gameObject.activeSelf) return;
            feedbackTime -= Time.unscaledDeltaTime;
            if (!IsPlaying || feedbackTime <= 0)
            {
                feedback.gameObject.SetActive(false);
                return;
            }
            var eye = module.origin.Camera.transform.position;
            Vector3 away = (feedbackOrigin - eye).normalized;
            feedback.transform.SetPositionAndRotation(feedbackOrigin - away * .35f +
                Vector3.up * (.22f + (1f - feedbackTime) * .6f), Quaternion.LookRotation(away, Vector3.up));
            feedback.color = new Color(1, .76f, .29f, Mathf.Clamp01(feedbackTime * 2f));
        }

        void HideTargets()
        {
            foreach (var hinge in hinges) if (hinge) hinge.gameObject.SetActive(false);
            if (flyingTarget) flyingTarget.gameObject.SetActive(false);
        }

        void HideAndReset()
        {
            HideTargets();
            foreach (var target in popUps) if (target) target.ResetPass();
            if (flyingTarget) flyingTarget.ResetPass();
            if (feedback) feedback.gameObject.SetActive(false);
            popClock = flightClock = 0;
            popSlot = flightPass = 0;
        }

        void OnDisable() => HideAndReset();

        void OnDestroy()
        {
            Destroy(starMesh);
            Destroy(wood);
            Destroy(metal);
            Destroy(gold);
            Destroy(trailMaterial);
        }
    }
}
