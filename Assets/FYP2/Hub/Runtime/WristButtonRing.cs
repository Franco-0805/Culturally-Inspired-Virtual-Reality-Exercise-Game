using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Hub
{
    public sealed class WristButtonRing : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 40;
            var radius = rectTransform.rect.width * .5f;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(direction * radius, color, Vector2.zero);
                mesh.AddVert(direction * (radius * .78f), color, Vector2.zero);
                if (i == 0) continue;
                int previous = (i - 1) * 2;
                mesh.AddTriangle(previous, previous + 1, previous + 2);
                mesh.AddTriangle(previous + 2, previous + 1, previous + 3);
            }
        }
    }
}
