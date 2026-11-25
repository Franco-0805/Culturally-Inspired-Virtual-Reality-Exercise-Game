using UnityEngine;
using UnityEngine.Rendering;

namespace CulturalRoaming
{
    internal sealed class BeachHouseWakeFocus : MonoBehaviour
    {
        Material material;
        public float Defocus { get; private set; }

        public void SetAmount(float amount)
        {
            Defocus = Mathf.Clamp01(amount);
            if (Defocus > 0 && !material)
            {
                var shader = Resources.Load<Shader>("BeachHouse/WakeFocus");
                if (shader && shader.isSupported) material = new Material(shader);
            }
            enabled = Defocus > 0 && material;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            material.SetFloat("_Defocus", Defocus * 7f * source.height / 720f);
            if (source.dimension != TextureDimension.Tex2DArray || !destination || destination.dimension != TextureDimension.Tex2DArray)
            {
                if (source.dimension == TextureDimension.Tex2DArray) Graphics.Blit(source, destination);
                else Graphics.Blit(source, destination, material);
                return;
            }

            // Each eye is processed independently on devices that return a texture array.
            var descriptor = source.descriptor;
            descriptor.dimension = TextureDimension.Tex2D;
            descriptor.volumeDepth = 1;
            descriptor.vrUsage = VRTextureUsage.None;
            descriptor.depthBufferBits = 0;
            descriptor.msaaSamples = 1;
            var eye = RenderTexture.GetTemporary(descriptor);
            try
            {
                for (int slice = 0; slice < Mathf.Min(source.volumeDepth, destination.volumeDepth); slice++)
                {
                    Graphics.Blit(source, eye, slice, 0);
                    Graphics.Blit(eye, destination, material, 0, slice);
                }
            }
            finally { RenderTexture.ReleaseTemporary(eye); }
        }

        void OnDestroy() { if (material) Destroy(material); }
    }
}
