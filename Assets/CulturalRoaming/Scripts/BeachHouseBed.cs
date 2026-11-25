using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    internal sealed class BeachHouseBed : MonoBehaviour
    {
        readonly List<Material> materials = new List<Material>();
        Mesh upholsteredMesh;
        public Vector3 Approach => transform.TransformPoint(new Vector3(-1.02f, 0, -.05f));
        public Vector3 RestingEye => transform.TransformPoint(new Vector3(0, .91f, .67f));

        internal void Build(Transform house)
        {
            transform.SetParent(house, false);
            transform.localPosition = new Vector3(2.74f, 0, 1.35f);

            var floor = house.Find("Floor");
            var floorRenderer = floor ? floor.GetComponent<Renderer>() : null;
            if (floorRenderer) transform.position = new Vector3(transform.position.x, floorRenderer.bounds.max.y, transform.position.z);
            var timber = CreateMaterial(new Color(.25f, .135f, .07f), .25f);
            if (floorRenderer && floorRenderer.sharedMaterial && floorRenderer.sharedMaterial.mainTexture)
                timber.mainTexture = floorRenderer.sharedMaterial.mainTexture;
            var linen = CreateMaterial(new Color(.82f, .76f, .64f), .19f);
            var bolster = CreateMaterial(new Color(.95f, .88f, .75f), .19f);
            var quilt = CreateMaterial(new Color(.14f, .33f, .29f), .22f);
            var trim = CreateMaterial(new Color(.61f, .43f, .22f), .25f);
            upholsteredMesh = RoundedBox();

            Box("Timber bed frame", new Vector3(0, .34f, 0), new Vector3(1.43f, .21f, 2.22f), timber, true);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Box("Bed leg", new Vector3(x * .61f, .145f, z * .95f), new Vector3(.13f, .29f, .13f), timber);
            Box("Headboard rail", new Vector3(0, .88f, 1.045f), new Vector3(1.49f, .095f, .12f), timber);
            for (int i = -4; i <= 4; i++)
                Box("Headboard slat", new Vector3(i * .165f, .63f, 1.045f),
                    new Vector3(.085f, Mathf.Abs(i) == 4 ? .57f : .48f, .089f), timber);
            Box("Headboard lip", new Vector3(0, .934f, 1.045f), new Vector3(1.51f, .028f, .137f), trim);
            Box("Mattress", new Vector3(0, .48f, -.028f), new Vector3(1.34f, .19f, 2.04f), linen);
            Box("Folded teal coverlet", new Vector3(0, .586f, -.36f), new Vector3(1.31f, .067f, 1.34f), quilt);
            foreach (float z in new[] { -.86f, -.805f, .15f, .205f })
                Box("Woven gold stripe", new Vector3(0, .619f, z), new Vector3(1.23f, .009f, .017f), trim);
            var pillow = Box("Linen pillow", new Vector3(0, .632f, .72f), new Vector3(.93f, .14f, .41f), bolster);
            pillow.localRotation = Quaternion.Euler(0, -4f, 0);
        }

        Material CreateMaterial(Color color, float gloss)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", gloss);
            materials.Add(material);
            return material;
        }

        Transform Box(string name, Vector3 position, Vector3 size, Material material, bool collision = false)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = upholsteredMesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collision)
            {
                var collider = gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0, .2925f, 0);
                collider.size = new Vector3(size.x, .585f, size.z);
            }
            return part.transform;
        }

        // Each face is rounded around an inset cube. All parts share the same mesh.
        static Mesh RoundedBox()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            float[] stops = { -.5f, -.46f, -.37f, .37f, .46f, .5f };
            const float radius = .13f;
            foreach (var normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 axis = Vector3.Cross(Mathf.Abs(normal.y) > .5f ? Vector3.forward : Vector3.up, normal).normalized;
                Vector3 other = Vector3.Cross(normal, axis);
                int start = points.Count;
                for (int y = 0; y < stops.Length; y++)
                    for (int x = 0; x < stops.Length; x++)
                    {
                        var corner = normal * .5f + axis * stops[x] + other * stops[y];
                        var inset = new Vector3(Mathf.Clamp(corner.x, -.37f, .37f),
                            Mathf.Clamp(corner.y, -.37f, .37f), Mathf.Clamp(corner.z, -.37f, .37f));
                        var roundedNormal = (corner - inset).normalized;
                        points.Add(inset + roundedNormal * radius);
                        normals.Add(roundedNormal);
                        uv.Add(new Vector2(stops[x] + .5f, stops[y] + .5f));
                        if (x == 0 || y == 0) continue;
                        int index = start + y * stops.Length + x;
                        triangles.AddRange(new[] { index - stops.Length - 1, index - stops.Length, index,
                            index - stops.Length - 1, index, index - 1 });
                    }
            }
            var mesh = new Mesh { name = "Rounded timber and upholstery", vertices = points.ToArray(),
                normals = normals.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            return mesh;
        }

        void OnDestroy()
        {
            foreach (var material in materials) Destroy(material);
            Destroy(upholsteredMesh);
        }
    }
}
