using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    // Only hide ornamental meshes. Colliders, doors and the prayer area stay active.
    public sealed class MalayMosqueDetails : MonoBehaviour
    {
        struct Detail
        {
            public Renderer renderer;
            public float range;
        }

        readonly List<Detail> details = new List<Detail>();
        Transform head;
        Vector3 lastEye;
        bool sampled;

        public void Initialize(Transform cameraTransform)
        {
            head = cameraTransform;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.forceRenderingOff) continue;
                if (r.name.StartsWith("Helix", System.StringComparison.Ordinal) && Under(r.transform, "Mosque Ancient Arch Courtyard"))
                    details.Add(new Detail { renderer = r, range = 12f });
                else if ((r.name == "frange1" || r.name == "frange2") && Under(r.transform, "Small Mosque - Preview"))
                    details.Add(new Detail { renderer = r, range = 3f });
            }
            if (isActiveAndEnabled) LateUpdate();
        }

        bool Under(Transform child, string group)
        {
            for (var t = child.parent; t && t != transform; t = t.parent)
                if (t.name == group) return true;
            return false;
        }

        void LateUpdate()
        {
            if (!head) return;
            var eye = head.position;
            if (sampled && (eye - lastEye).sqrMagnitude < .04f) return;
            lastEye = eye;
            foreach (var item in details)
            {
                var r = item.renderer;
                if (!r) continue;
                // Hysteresis avoids flicker from small head movements at the boundary.
                float limit = item.range + (sampled && !r.forceRenderingOff ? .75f : 0f);
                bool hide = r.bounds.SqrDistance(eye) > limit * limit;
                if (hide != r.forceRenderingOff) r.forceRenderingOff = hide;
            }
            sampled = true;
        }

        void OnDisable()
        {
            foreach (var item in details)
                if (item.renderer) item.renderer.forceRenderingOff = false;
            sampled = false;
        }
    }
}
