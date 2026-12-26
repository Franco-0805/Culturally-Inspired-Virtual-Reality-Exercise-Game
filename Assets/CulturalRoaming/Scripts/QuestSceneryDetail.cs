using System;
using UnityEngine;
using Unity.XR.CoreUtils;

namespace CulturalRoaming
{
    // Baked into Android scenes only. Keep the renderer, materials, physics and
    // GameObject hierarchy intact. Only the visible mesh changes with distance.
    public sealed class QuestSceneryDetail : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Mesh close, middle, far;
            public float nearLimit, farLimit;
        }

        [SerializeField] Entry[] entries;
        [SerializeField] Camera view;
        Vector3 lastEye;
        bool sampled;
        float nextCheck;

        public void Configure(Entry[] items, Camera camera)
        {
            entries = items;
            view = camera;
        }

        void LateUpdate()
        {
            if (!view || !view.isActiveAndEnabled)
            {
                if (Time.unscaledTime < nextCheck) return;
                nextCheck = Time.unscaledTime + .5f;
                var origin = FindObjectOfType<XROrigin>();
                view = origin && origin.Camera && origin.Camera.isActiveAndEnabled ? origin.Camera : Camera.main;
                if (!view) return;
            }
            Vector3 eye = view.transform.position;
            if (sampled && (eye-lastEye).sqrMagnitude < .01f && Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .25f;
            Evaluate(eye);
        }

        public void Evaluate(Vector3 eye)
        {
            if (entries == null) return;
            lastEye = eye;
            foreach (var item in entries)
            {
                if (!item.filter || !item.renderer || !item.renderer.gameObject.activeInHierarchy ||
                    item.renderer.isPartOfStaticBatch) continue;
                var current = item.filter.sharedMesh;
                if (current != item.close && current != item.middle && current != item.far) continue;
                float d = item.renderer.bounds.SqrDistance(eye);
                float near = item.nearLimit + (sampled && current == item.close ? .45f : 0);
                float far = item.farLimit + (sampled && current != item.far ? .8f : 0);
                var desired = d < near*near ? item.close : d < far*far ? item.middle : item.far;
                if (desired != current) item.filter.sharedMesh = desired;
            }
            sampled = true;
        }

        void OnDisable()
        {
            if (entries != null)
                foreach (var e in entries)
                    if (e.filter && (e.filter.sharedMesh == e.middle || e.filter.sharedMesh == e.far))
                        e.filter.sharedMesh = e.close;
            sampled = false;
        }
    }
}
