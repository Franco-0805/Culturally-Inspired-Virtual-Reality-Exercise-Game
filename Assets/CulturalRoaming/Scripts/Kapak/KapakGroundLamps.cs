using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CulturalRoaming
{
    /// <summary>Pelita buluh inspired ground lamps for the Kapak table.</summary>
    internal sealed class KapakGroundLamps : MonoBehaviour
    {
        readonly List<Object> generated = new List<Object>();

        internal void Build(Bounds table, Terrain terrain, Vector3 forward, Vector3 right, float fallbackY)
        {
            var bamboo = Material(new Color(.34f, .39f, .16f), .23f);
            var node = Material(new Color(.46f, .42f, .21f), .32f);
            var brass = Material(new Color(.52f, .30f, .12f), .51f, .62f);
            var blackened = Material(new Color(.085f, .051f, .031f), .22f, .32f);
            var flame = Material(new Color(1f, .38f, .055f), .05f);
            flame.EnableKeyword("_EMISSION");
            flame.SetColor("_EmissionColor", new Color(1f, .36f, .045f) * 2.5f);
            var wickLight = Material(new Color(1f, .81f, .39f), 0);
            wickLight.EnableKeyword("_EMISSION");
            wickLight.SetColor("_EmissionColor", new Color(1f, .79f, .38f) * 3f);

            var baseMesh = Profile("Weathered stone footing",
                new Vector2(.14f, 0), new Vector2(.155f, .024f), new Vector2(.148f, .067f),
                new Vector2(.112f, .095f), new Vector2(.04f, .103f));
            var shaft = Profile("Tapered bamboo stem",
                new Vector2(.043f, .065f), new Vector2(.05f, .10f), new Vector2(.045f, .32f),
                new Vector2(.047f, .345f), new Vector2(.043f, .36f), new Vector2(.04f, .67f),
                new Vector2(.042f, .69f), new Vector2(.038f, .706f), new Vector2(.034f, 1.02f),
                new Vector2(.038f, 1.043f), new Vector2(.033f, 1.064f), new Vector2(.034f, 1.27f));
            var band = Profile("Rounded bamboo node", new Vector2(.043f, -.012f), new Vector2(.051f, -.005f),
                new Vector2(.051f, .006f), new Vector2(.043f, .014f));
            var cup = Profile("Turned brass pelita cup",
                new Vector2(.031f, 1.23f), new Vector2(.051f, 1.242f), new Vector2(.056f, 1.265f),
                new Vector2(.083f, 1.282f), new Vector2(.104f, 1.314f), new Vector2(.105f, 1.333f),
                new Vector2(.093f, 1.342f), new Vector2(.084f, 1.334f), new Vector2(.071f, 1.304f),
                new Vector2(.031f, 1.295f));
            var insert = Profile("Dark bowl insert", new Vector2(.067f, 1.302f), new Vector2(.001f, 1.306f));
            var outerFlame = Profile("Tapered amber flame", new Vector2(.009f, 0), new Vector2(.022f, .026f),
                new Vector2(.018f, .064f), new Vector2(.011f, .1f), new Vector2(0, .142f));
            var innerFlame = Profile("Bright wick glow", new Vector2(.005f, 0), new Vector2(.023f, .019f),
                new Vector2(.019f, .051f), new Vector2(0, .081f));

            float tableHalfSpan = Vector3.Dot(table.extents, new Vector3(Mathf.Abs(right.x), 0, Mathf.Abs(right.z)));
            for (int side = -1; side <= 1; side += 2)
            {
                var position = table.center + right * (side * (tableHalfSpan + .52f)) - forward * .25f;
                position.y = terrain ? terrain.transform.position.y + terrain.SampleHeight(position) : fallbackY;
                var lamp = new GameObject(side < 0 ? "Pelita buluh • left" : "Pelita buluh • right").transform;
                lamp.SetParent(transform, false);
                lamp.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
                AddMesh(lamp, baseMesh, blackened, Vector3.zero);
                AddMesh(lamp, shaft, bamboo, Vector3.zero);
                foreach (float height in new[] { .344f, .69f, 1.044f, 1.232f })
                    AddMesh(lamp, band, node, Vector3.up * height);
                AddMesh(lamp, cup, brass, Vector3.zero);
                AddMesh(lamp, insert, blackened, Vector3.zero);
                var fire = AddMesh(lamp, outerFlame, flame, Vector3.up * 1.314f);
                fire.localRotation = Quaternion.Euler(0, side * 65f, side * 12f);
                AddMesh(lamp, innerFlame, wickLight, Vector3.up * 1.31f);

                var light = new GameObject("Pelita warm light", typeof(Light)).GetComponent<Light>();
                light.transform.SetParent(lamp, false);
                light.transform.localPosition = new Vector3(-side * .15f, 1.47f, .07f);
                light.type = LightType.Point;
                light.color = new Color(1f, .80f, .57f);
                light.intensity = 2.65f;
                light.range = 5f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
            }
        }

        Material Material(Color color, float smoothness, float metallic = 0f)
        {
            var material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            generated.Add(material);
            return material;
        }

        Mesh Profile(string name, params Vector2[] rings)
        {
            const int sides = 24;
            var vertices = new Vector3[sides * rings.Length];
            var indices = new List<int>();
            for (int r = 0; r < rings.Length; r++)
            {
                for (int i = 0; i < sides; i++)
                {
                    float angle = (float)i / sides * 2f * Mathf.PI;
                    int index = r * sides + i;
                    vertices[index] = new Vector3(Mathf.Sin(angle) * rings[r].x, rings[r].y, Mathf.Cos(angle) * rings[r].x);
                    if (r == 0) continue;
                    int next = r * sides + (i + 1) % sides;
                    indices.Add(index - sides);
                    indices.Add(next - sides);
                    indices.Add(index);
                    indices.Add(next - sides);
                    indices.Add(next);
                    indices.Add(index);
                }
            }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices.ToArray() };
            mesh.RecalculateNormals();
            generated.Add(mesh);
            return mesh;
        }

        static Transform AddMesh(Transform parent, Mesh mesh, Material material, Vector3 position)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        void OnDestroy()
        {
            foreach (var asset in generated) Destroy(asset);
        }
    }
}
