using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Detects when the player is standing in the mosque's prayer row.</summary>
    public sealed class PrayerMatArea : MonoBehaviour
    {
        [SerializeField] XROrigin player;
        [SerializeField] Transform safPosition;
        [SerializeField] Vector2 safSize = new Vector2(.9f, .85f);
        [SerializeField] float edgeInset = .12f;
        [SerializeField] float maximumFloorDifference = .55f;
        public bool PlayerOnMat { get; private set; }
        public bool GuidedPrayerActive { get; set; }
        public Vector3 QiblaForward => safPosition
            ? Vector3.ProjectOnPlane(safPosition.forward, Vector3.up).normalized
            : Vector3.zero;

        Bounds carpetBounds;
        Vector2[] outline;
        Vector2[] detectionOutline;
        LineRenderer ring;
        ParticleSystem sparks;
        Material glowMaterial;
        float nextParticle;
        float completionGlowUntil;

        public void PulseCompletion()
        {
            completionGlowUntil = Time.time + 1.5f;
            if (!sparks || outline == null) return;
            for (int i = 0; i < 12; i++) EmitLight(new Color(1f, .82f, .42f, .9f));
        }

        void Awake()
        {
            if (!player) player = FindObjectOfType<XROrigin>();
            var points = new List<Vector2>();
            if (safPosition)
            {
                carpetBounds = new Bounds(safPosition.position, Vector3.zero);
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var world = safPosition.position
                        + safPosition.right * (x * safSize.x * .5f)
                        + QiblaForward * (z * safSize.y * .5f);
                    carpetBounds.Encapsulate(world);
                    points.Add(new Vector2(world.x, world.z));
                }
            }
            else
            {
                CollectCarpetBounds(points);
            }

            outline = ConvexHull(points);
            if (outline.Length < 3) { enabled = false; return; }
            var center = Vector2.zero;
            foreach (var point in outline) center += point;
            center /= outline.Length;
            detectionOutline = new Vector2[outline.Length];
            for (int i = 0; i < outline.Length; i++)
                detectionOutline[i] = Vector2.MoveTowards(outline[i], center, edgeInset);
            CreateGlow();
        }

        void CollectCarpetBounds(List<Vector2> points)
        {
            var filters = GetComponentsInChildren<MeshFilter>(true);
            bool first = true;
            foreach (var filter in filters)
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.enabled || !filter.sharedMesh) continue;
                if (first) { carpetBounds = renderer.bounds; first = false; }
                else carpetBounds.Encapsulate(renderer.bounds);
                var bounds = filter.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var world = filter.transform.TransformPoint(bounds.center +
                        Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                    points.Add(new Vector2(world.x, world.z));
                }
            }
        }

        void Update()
        {
            if (!player || !player.Camera) { PlayerOnMat = false; return; }
            var feet = player.Camera.transform.position - Vector3.up * player.CameraInOriginSpaceHeight;
            PlayerOnMat = (GuidedPrayerActive || Mathf.Abs(feet.y - carpetBounds.max.y) <= maximumFloorDifference) &&
                          Contains(detectionOutline, new Vector2(feet.x, feet.z));
            if (ring)
            {
                var baseColor = Time.time < completionGlowUntil ? new Color(1f, .82f, .42f, .95f) :
                    PlayerOnMat ? new Color(.38f, 1f, .7f, .9f) : new Color(.35f, .78f, 1f, .75f);
                ring.startColor = ring.endColor = baseColor;
            }
            if (sparks && Time.time >= nextParticle)
            {
                nextParticle = Time.time + .07f;
                EmitLight(Time.time < completionGlowUntil ? new Color(1f, .82f, .42f, .9f) :
                    PlayerOnMat ? new Color(.55f, 1f, .78f, .75f) : new Color(.55f, .85f, 1f, .65f));
            }
        }

        void EmitLight(Color color)
        {
            int edge = Random.Range(0, outline.Length);
            var point = Vector2.Lerp(outline[edge], outline[(edge + 1) % outline.Length], Random.value);
            var particle = new ParticleSystem.EmitParams
            {
                position = new Vector3(point.x, carpetBounds.max.y + .03f, point.y),
                velocity = new Vector3(Random.Range(-.025f, .025f), Random.Range(.12f, .22f), Random.Range(-.025f, .025f)),
                startColor = color,
                startSize = Random.Range(.018f, .035f),
                startLifetime = Random.Range(.8f, 1.4f)
            };
            sparks.Emit(particle, 1);
        }

        void CreateGlow()
        {
            var go = new GameObject("Prayer Mat Edge Glow");
            go.transform.SetParent(transform, true);
            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = outline.Length;
            ring.widthMultiplier = .018f;
            ring.numCornerVertices = 2;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            glowMaterial = new Material(Shader.Find("Sprites/Default"));
            ring.material = glowMaterial;
            for (int i = 0; i < outline.Length; i++)
                ring.SetPosition(i, new Vector3(outline[i].x, carpetBounds.max.y + .022f, outline[i].y));

            var particles = new GameObject("Rising Prayer Mat Lights");
            particles.transform.SetParent(transform, false);
            sparks = particles.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = .025f;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var particleRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sharedMaterial = glowMaterial;
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sparks.Play();
        }

        static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static Vector2[] ConvexHull(List<Vector2> points)
        {
            points.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            var hull = new List<Vector2>();
            foreach (var point in points)
            {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], point) <= 0f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            int lowerCount = hull.Count;
            for (int i = points.Count - 2; i >= 0; i--)
            {
                var point = points[i];
                while (hull.Count > lowerCount && Cross(hull[hull.Count - 2], hull[hull.Count - 1], point) <= 0f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            if (hull.Count > 1) hull.RemoveAt(hull.Count - 1);
            return hull.ToArray();
        }

        static bool Contains(Vector2[] polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                    (polygon[j].y - polygon[i].y) + polygon[i].x) inside = !inside;
            return inside;
        }

        void OnDestroy() { if (glowMaterial) Destroy(glowMaterial); }
    }
}
