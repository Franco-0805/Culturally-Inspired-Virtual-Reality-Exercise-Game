using UnityEngine;
using UnityEngine.Rendering;

namespace Silat
{
    // A camera-local cue for the guide, independent of the player's tracked hands.
    internal sealed class SilatOffscreenHandCue
    {
        const float CueDepth = 1.2f;
        const float PulseSeconds = .42f;
        const float LaneOffset = .026f;
        static readonly Vector2 EdgeInset = new Vector2(.435f, .425f);
        static readonly Vector3[] Arrow =
        {
            new Vector3(-.59f, .44f), new Vector3(-.32f, .50f), new Vector3(.63f, 0f),
            new Vector3(-.32f, -.50f), new Vector3(-.59f, -.44f), new Vector3(.13f, 0f)
        };

        readonly Camera camera;
        readonly Color color;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly float lane;
        readonly Color32[] colors = new Color32[Arrow.Length * 2];
        Vector2 lastDirection;
        float shownAt = -1f;
        byte lastOpacity;

        public SilatOffscreenHandCue(Camera camera, Color color, string name, bool playerLeft = false)
        {
            this.camera = camera;
            this.color = color;
            lane = playerLeft ? -LaneOffset : LaneOffset;
            lastDirection = playerLeft ? Vector2.left : Vector2.right;
            var shader = Resources.Load<Shader>("SilatTrainingReticle");
            if (!camera || !shader || !shader.isSupported) return;

            var cue = new GameObject(name);
            cue.transform.SetParent(camera.transform, false);
            mesh = CreateMesh();
            cue.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(shader);
            renderer = cue.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.enabled = false;
        }

        public void Update(Vector3 handPosition)
        {
            if (!renderer || !camera) return;
            if (InView(handPosition))
            {
                Hide();
                return;
            }

            // A perspective projection flips when the point crosses behind the camera.
            // Camera-space offsets keep the cue on the correct side on both sides of that plane.
            Vector3 relative = Quaternion.Inverse(camera.transform.rotation) * (handPosition - camera.transform.position);
            var direction = new Vector2(relative.x / Mathf.Max(.01f, camera.aspect), relative.y);
            if (direction.sqrMagnitude > .000001f) lastDirection = direction;
            Vector2 edge = EdgeViewportPosition(lastDirection);
            if (Mathf.Abs(edge.x - .5f) >= EdgeInset.x - .001f)
                edge.y = Mathf.Clamp(edge.y, .1f, .9f) + lane;
            else
                edge.x = Mathf.Clamp(edge.x, .1f, .9f) + lane;
            float depth = Mathf.Max(CueDepth, camera.nearClipPlane + .15f);
            Vector3 origin = camera.ViewportToWorldPoint(new Vector3(edge.x, edge.y, depth));
            Vector3 top = camera.ViewportToWorldPoint(new Vector3(edge.x, edge.y + .04f, depth));
            var cue = renderer.transform;
            Vector2 visualDirection = new Vector2(lastDirection.x * camera.aspect, lastDirection.y);
            float angle = Mathf.Atan2(visualDirection.y, visualDirection.x) * Mathf.Rad2Deg;
            cue.SetPositionAndRotation(origin, camera.transform.rotation * Quaternion.AngleAxis(angle, Vector3.forward));
            cue.localScale = Vector3.one * Vector3.Distance(origin, top);

            if (!renderer.enabled) shownAt = Time.unscaledTime;
            float pulse = Mathf.SmoothStep(.82f, .32f, (Time.unscaledTime - shownAt) / PulseSeconds);
            SetOpacity((byte)Mathf.RoundToInt(pulse * 255f));
            renderer.enabled = true;
        }

        bool InView(Vector3 handPosition)
        {
            if (camera.stereoEnabled)
                return IsOnScreen(camera.WorldToViewportPoint(handPosition, Camera.MonoOrStereoscopicEye.Left)) ||
                    IsOnScreen(camera.WorldToViewportPoint(handPosition, Camera.MonoOrStereoscopicEye.Right));
            return IsOnScreen(camera.WorldToViewportPoint(handPosition));
        }

        bool IsOnScreen(Vector3 point)
            => point.z > camera.nearClipPlane && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;

        internal static Vector2 EdgeViewportPosition(Vector2 direction)
        {
            if (direction.sqrMagnitude <= Mathf.Epsilon) return new Vector2(.5f, .5f);
            float scale = 1f / Mathf.Max(Mathf.Abs(direction.x) / EdgeInset.x, Mathf.Abs(direction.y) / EdgeInset.y);
            return new Vector2(.5f, .5f) + direction * scale;
        }

        void SetOpacity(byte opacity)
        {
            if (opacity == lastOpacity) return;
            lastOpacity = opacity;
            var tint = (Color32)Color.Lerp(color, Color.white, .20f);
            tint.a = opacity;
            var transparent = tint;
            transparent.a = 0;
            for (int i = 0; i < Arrow.Length; i++)
            {
                colors[i] = tint;
                colors[Arrow.Length + i] = transparent;
            }
            mesh.colors32 = colors;
        }

        public void Hide()
        {
            if (renderer) renderer.enabled = false;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            if (mesh) Object.Destroy(mesh);
            if (material) Object.Destroy(material);
        }

        static Mesh CreateMesh()
        {
            const float glow = 1.58f;
            int count = Arrow.Length;
            var vertices = new Vector3[count * 2];
            int[] face = { 0, 1, 2, 0, 2, 5, 5, 2, 3, 5, 3, 4 };
            var triangles = new int[face.Length + count * 6];
            face.CopyTo(triangles, 0);
            for (int i = 0; i < count; i++)
            {
                vertices[i] = Arrow[i];
                vertices[count + i] = Arrow[i] * glow;
                int next = (i + 1) % count;
                int j = face.Length + i * 6;
                triangles[j] = i;
                triangles[j + 1] = next;
                triangles[j + 2] = count + next;
                triangles[j + 3] = i;
                triangles[j + 4] = count + next;
                triangles[j + 5] = count + i;
            }
            var mesh = new Mesh { name = "Silat offscreen hand glow" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            return mesh;
        }
    }
}
