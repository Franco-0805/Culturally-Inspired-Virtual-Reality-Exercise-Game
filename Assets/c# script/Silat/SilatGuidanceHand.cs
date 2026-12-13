using UnityEngine;
using UnityEngine.Rendering;

namespace Silat
{
    // Shares the coach's live skinning. The shader mirrors the deformed hand into the practice area.
    internal sealed class SilatGuidanceHand
    {
        static readonly int PracticeFromCoachId = Shader.PropertyToID("_PracticeFromCoach");
        static readonly int NormalFromCoachId = Shader.PropertyToID("_NormalFromCoach");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        const float VisualScale = 1.12f;

        readonly SkinnedMeshRenderer renderer;
        readonly Material material;

        SilatGuidanceHand(SkinnedMeshRenderer renderer, Material material)
        {
            this.renderer = renderer;
            this.material = material;
        }

        public static SilatGuidanceHand Create(SkinnedMeshRenderer source, Shader shader, bool playerLeft)
        {
            if (!source || !shader || !shader.isSupported) return null;
            // The coach and player face each other.
            var mesh = Resources.Load<Mesh>(playerLeft ? "SilatGuidanceRightHand" : "SilatGuidanceLeftHand");
            var bones = source.bones;
            if (!mesh || mesh.bindposes.Length != bones.Length) return null;

            var guide = new GameObject(playerLeft ? "Left Guidance Hand" : "Right Guidance Hand");
            guide.transform.SetParent(source.transform, false);
            var skin = guide.AddComponent<SkinnedMeshRenderer>();
            skin.enabled = false;
            skin.sharedMesh = mesh;
            skin.rootBone = source.rootBone;
            skin.bones = bones;
            skin.quality = source.quality;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            // The vertex shader renders on the player's mat, outside the source hand bounds.
            skin.updateWhenOffscreen = true;
            var finish = new Material(shader) { name = guide.name + " Material" };
            skin.sharedMaterial = finish;
            return new SilatGuidanceHand(skin, finish);
        }

        public void Show(Matrix4x4 practiceFromCoach, Matrix4x4 normalFromCoach, Vector3 palm, Color tint)
        {
            // Enlarge the visual around the exact tracked target without changing contact distance.
            var aroundPalm = Matrix4x4.TRS(palm * (1f - VisualScale), Quaternion.identity, Vector3.one * VisualScale);
            material.SetMatrix(PracticeFromCoachId, aroundPalm * practiceFromCoach);
            material.SetMatrix(NormalFromCoachId, normalFromCoach);
            material.SetColor(TintId, tint);
            renderer.bounds = new Bounds(palm, Vector3.one);
            renderer.enabled = true;
        }

        public void Hide()
        {
            if (renderer) renderer.enabled = false;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            if (material) Object.Destroy(material);
        }
    }
}
