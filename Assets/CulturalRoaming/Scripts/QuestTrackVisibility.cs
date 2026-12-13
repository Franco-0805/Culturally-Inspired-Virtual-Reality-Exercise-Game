using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    // Keep the objects active for scene lookups, animation, physics and interactions.
    // Only change the renderers this component owns, never the XR rig or UI.
    public sealed class QuestTrackVisibility : MonoBehaviour
    {
        [System.Serializable]
        public struct DecorationLod
        {
            public MeshFilter filter;
            public Mesh distantMesh;
            public float detailDistance;
            public float drawDistance;
        }

        [SerializeField] DecorationLod[] decorationLods;
        public void SetDecorationLods(DecorationLod[] lods) => decorationLods = lods;

        struct Item
        {
            public Renderer mesh;
            public float range;
            public Bounds fixedBounds;
            public bool moving;
            public DecorationLod lod;
            public Mesh originalMesh;
        }

        readonly List<Item> items = new List<Item>();
        Transform head;
        CulturalRoamingModule chineseOwner;
        bool outside;
        Vector3 lastEye;
        int cursor;
        float sampleTime;
        int frames, healthy;
        float distanceScale = 1f;
        bool sampled;
        Terrain[] chineseTerrain;
        bool[] terrainDraw, terrainTrees;
        bool indexed;
        public int ManagedRendererCount => items.Count;

        public void Initialize(Transform view, CulturalRoamingModule chineseTrackOwner = null)
        {
            head = view;
            chineseOwner = chineseTrackOwner;
            if (chineseOwner)
            {
                chineseTerrain = GetComponentsInChildren<Terrain>(true);
                terrainDraw = new bool[chineseTerrain.Length];
                terrainTrees = new bool[chineseTerrain.Length];
                for (int i = 0; i < chineseTerrain.Length; i++)
                {
                    var terrain = chineseTerrain[i];
                    terrainDraw[i] = terrain.drawHeightmap;
                    terrainTrees[i] = terrain.drawTreesAndFoliage;
                    // Keep the walkable shape, limiting distant foliage and terrain tessellation.
                    terrain.heightmapPixelError = Mathf.Max(terrain.heightmapPixelError, 12f);
                    terrain.detailObjectDistance = Mathf.Min(terrain.detailObjectDistance, 28f);
                    terrain.treeDistance = Mathf.Min(terrain.treeDistance, 100f);
                    terrain.treeBillboardDistance = Mathf.Min(terrain.treeBillboardDistance, 32f);
                    terrain.treeMaximumFullLODCount = Mathf.Min(terrain.treeMaximumFullLODCount, 40);
                }
            }
            var lods = new Dictionary<MeshFilter, DecorationLod>();
            if (chineseOwner && decorationLods != null)
                foreach (var lod in decorationLods)
                    if (lod.filter && lod.distantMesh) lods[lod.filter] = lod;

            foreach (var mesh in GetComponentsInChildren<Renderer>(true))
            {
                if (mesh.forceRenderingOff) continue;
                bool skinned = mesh is SkinnedMeshRenderer;
                var filter = skinned ? null : mesh.GetComponent<MeshFilter>();
                if (!skinned && (!(mesh is MeshRenderer) || !filter)) continue;
                // These two details already have shorter, hand-tuned ranges.
                if (mesh.name.StartsWith("Helix", System.StringComparison.Ordinal) ||
                    mesh.name == "frange1" || mesh.name == "frange2") continue;
                float diameter = mesh.bounds.size.magnitude;
                if (diameter < .001f) continue;
                // Keep buildings and landmarks visible, cull small props sooner.
                float range = Mathf.Clamp(12f + 6f * diameter, 14f, 125f);
                if (skinned) range = Mathf.Min(range, 40f);
                bool moving = skinned || !mesh.gameObject.isStatic;
                var bounds = mesh.bounds;
                if (!chineseOwner)
                {
                    // Keep a palm's crown and trunk together when the distance budget changes.
                    var root = mesh.transform;
                    while (root.parent && root.parent != transform) root = root.parent;
                    if (root.name.StartsWith("Coastal Palm ", System.StringComparison.Ordinal))
                    {
                        range = 60f; // Landmark range stays stable even during a slow frame.
                        bounds = new Bounds(root.position + Vector3.up * 3.5f, new Vector3(5, 7, 5));
                        moving = false;
                    }
                    else if (root.name is "Malay Terrain Vegetation" or "Natural Groundcover - replaces planter beds" or "Coastal Vegetation Clusters")
                    {
                        range = Mathf.Max(range, 28f);
                        moving = false;
                    }
                }
                DecorationLod lod = default;
                if (filter && lods.TryGetValue(filter, out lod))
                    range = Mathf.Min(range, lod.drawDistance);
                items.Add(new Item
                {
                    mesh = mesh, range = range, moving = moving, fixedBounds = bounds,
                    lod = lod, originalMesh = lod.filter ? filter.sharedMesh : null
                });
            }
            indexed = true;
            if (isActiveAndEnabled) Refresh();
        }

        void LateUpdate()
        {
            if (!head || !indexed) return;
            bool away = chineseOwner && !chineseOwner.InChinese;
            if (!sampled || away != outside || (!away && (head.position - lastEye).sqrMagnitude > 9f))
            {
                Refresh();
                return;
            }
            if (away) return;
            // Spread the cost of checking several thousand renderers over multiple frames.
            lastEye = head.position;
            if (Time.unscaledDeltaTime < .5f)
            {
                frames++;
                sampleTime += Time.unscaledDeltaTime;
            }
            if (sampleTime >= 1f)
            {
                float fps = frames / sampleTime;
                if (fps < 65f) distanceScale = Mathf.Max(.65f, distanceScale - .12f);
                healthy = fps >= 71f ? healthy + 1 : 0;
                if (healthy >= 5) { distanceScale = Mathf.Min(1f, distanceScale + .05f); healthy = 0; }
                frames = 0;
                sampleTime = 0;
            }
            int end = Mathf.Min(items.Count, cursor + Mathf.Max(96, (items.Count + 9) / 10));
            Apply(cursor, end);
            cursor = end == items.Count ? 0 : end;
        }

        public void Refresh()
        {
            if (!head || !indexed) return;
            outside = chineseOwner && !chineseOwner.InChinese;
            if (chineseTerrain != null)
                for (int i = 0; i < chineseTerrain.Length; i++)
                    if (chineseTerrain[i])
                    {
                        chineseTerrain[i].drawHeightmap = !outside && terrainDraw[i];
                        chineseTerrain[i].drawTreesAndFoliage = !outside && terrainTrees[i];
                    }
            lastEye = head.position;
            Apply(0, items.Count);
            cursor = 0;
            sampled = true;
        }

        void Apply(int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                var item = items[i];
                var r = item.mesh;
                if (!r) continue;
                // Retain landmarks and all close interactions under load.
                float range = item.range >= 60f ? item.range : Mathf.Max(12f, item.range * distanceScale);
                if (sampled && !r.forceRenderingOff) range += 2f;
                float distanceSquared = outside ? float.PositiveInfinity :
                    (item.moving ? r.bounds : item.fixedBounds).SqrDistance(lastEye);
                bool hide = distanceSquared > range * range;
                if (hide != r.forceRenderingOff) r.forceRenderingOff = hide;
                if (hide || !item.lod.filter) continue;

                // A small dead band prevents switching detail levels repeatedly at the threshold.
                var filter = item.lod.filter;
                float detail = item.lod.detailDistance;
                if (sampled && filter.sharedMesh == item.originalMesh) detail += .25f;
                var visibleMesh = distanceSquared <= detail * detail ? item.originalMesh : item.lod.distantMesh;
                if (filter.sharedMesh != visibleMesh) filter.sharedMesh = visibleMesh;
            }
        }

        void OnDisable()
        {
            foreach (var item in items)
            {
                if (item.mesh) item.mesh.forceRenderingOff = false;
                if (item.lod.filter) item.lod.filter.sharedMesh = item.originalMesh;
            }
            if (chineseTerrain != null)
                for (int i = 0; i < chineseTerrain.Length; i++)
                    if (chineseTerrain[i])
                    {
                        chineseTerrain[i].drawHeightmap = terrainDraw[i];
                        chineseTerrain[i].drawTreesAndFoliage = terrainTrees[i];
                    }
            sampled = false;
        }
    }
}
