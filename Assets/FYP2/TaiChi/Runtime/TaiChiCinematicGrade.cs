using UnityEngine;

namespace FYP2.TaiChi
{
    /// <summary>
    /// Lightweight single-pass VR-compatible ACES Filmic Tonemapping & Cool-Jade Daoist Cinema Grade
    /// for Unity Built-in Render Pipeline (Linear HDR). Eliminates washed-out highlights and restores
    /// deep Black-Myth-style mossy forest contrast without requiring Post-Processing Stack v2.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class TaiChiCinematicGrade : MonoBehaviour
    {
        public Shader gradeShader;
        public TaiChiFluidAirSim fluidSim;

        [Header("GPU Fluid Air Refraction")]
        [Range(0f, 0.025f)] public float fluidRefract = 0.0115f;
        [Range(0f, 0.40f)] public float fluidGlint = 0.15f;

        [Header("ACES Filmic Color Grading")]
        [Range(0.5f, 2.0f)] public float exposure = 1.34f;
        [Range(0.8f, 1.5f)] public float contrast = 1.05f;
        [Range(0.5f, 1.6f)] public float saturation = 0.96f;
        public Color shadowTint = new Color(0.93f, 0.97f, 1.00f, 1f);
        public Color highlightTint = new Color(0.99f, 1.00f, 1.01f, 1f);
        [Range(0f, 0.45f)] public float vignette = 0.06f;

        Material runtimeMat;

        void OnEnable()
        {
            var cam = GetComponent<Camera>();
            if (cam) cam.allowHDR = true;
            if (!fluidSim) fluidSim = GetComponent<TaiChiFluidAirSim>();
            EnsureMaterial();
        }

        void OnDisable()
        {
            if (runtimeMat)
            {
                if (Application.isPlaying) Destroy(runtimeMat);
                else DestroyImmediate(runtimeMat);
                runtimeMat = null;
            }
        }

        void EnsureMaterial()
        {
            if (runtimeMat) return;
            Shader s = gradeShader ? gradeShader : Shader.Find("FYP2/Cinematic ACES Grade");
            if (!s) return;
            runtimeMat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            EnsureMaterial();
            if (!runtimeMat)
            {
                Graphics.Blit(src, dst);
                return;
            }

            bool hasFluid = fluidSim && fluidSim.HasActiveEnergy && fluidSim.FluidTexture;
            runtimeMat.SetFloat("_FluidActive", hasFluid ? 1f : 0f);
            if (hasFluid)
            {
                runtimeMat.SetTexture("_FluidTex", fluidSim.FluidTexture);
                runtimeMat.SetFloat("_FluidRefract", fluidRefract);
                runtimeMat.SetFloat("_FluidGlint", fluidGlint);
            }

            runtimeMat.SetFloat("_Exposure", exposure);
            runtimeMat.SetFloat("_Contrast", contrast);
            runtimeMat.SetFloat("_Saturation", saturation);
            runtimeMat.SetColor("_ShadowTint", shadowTint);
            runtimeMat.SetColor("_HighlightTint", highlightTint);
            runtimeMat.SetFloat("_Vignette", vignette);
            Graphics.Blit(src, dst, runtimeMat);
        }
    }
}
