Shader "FYP2/Cinematic ACES Grade"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FluidTex ("GPU Fluid Wave Field (R=h)", 2D) = "black" {}
        _FluidActive ("Fluid Active (0/1)", Float) = 0.0
        _FluidRefract ("Air Refraction Scale", Range(0, 0.03)) = 0.0115
        _FluidGlint ("Curved Air Crest Reflection", Range(0, 0.40)) = 0.15
        _Exposure ("Exposure", Range(0.5, 2.0)) = 1.16
        _Contrast ("Filmic Contrast", Range(0.8, 1.5)) = 1.10
        _Saturation ("Vibrance / Saturation", Range(0.5, 1.6)) = 0.94
        _ShadowTint ("Shadow Split Tint", Color) = (0.90, 0.96, 1.00, 1)
        _HighlightTint ("Highlight Split Tint", Color) = (0.98, 1.00, 1.02, 1)
        _Vignette ("Subtle Vignette", Range(0, 0.45)) = 0.10
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            UNITY_DECLARE_SCREENSPACE_TEXTURE(_MainTex);
            half4 _MainTex_ST;
            float4 _MainTex_TexelSize;

            sampler2D _FluidTex;
            float4 _FluidTex_TexelSize;
            half _FluidActive;
            half _FluidRefract;
            half _FluidGlint;

            half _Exposure;
            half _Contrast;
            half _Saturation;
            half4 _ShadowTint;
            half4 _HighlightTint;
            half _Vignette;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // Krzysztof Narkowicz fitted ACES Filmic Tonemapping curve (operates in Linear HDR space)
            float3 ACESFilm(float3 x)
            {
                const float a = 2.51;
                const float b = 0.03;
                const float c = 2.43;
                const float d = 0.59;
                const float e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 baseUV = i.uv;
                float2 refractOffset = float2(0.0, 0.0);
                float schlierenShade = 0.0;
                float airSpecular = 0.0;

                // Silky, 100% polygon-free optical air refraction from GPU 2D fluid-wave PDE heightfield!
                if (_FluidActive > 0.5)
                {
                    float2 fluidUV = baseUV;
                    float yFlipSign = 1.0;
                    #if UNITY_UV_STARTS_AT_TOP
                    if (_MainTex_TexelSize.y < 0.0)
                    {
                        fluidUV.y = 1.0 - fluidUV.y;
                        yFlipSign = -1.0;
                    }
                    #endif

                    float2 ft = _FluidTex_TexelSize.xy * 1.45;
                    float hL = tex2D(_FluidTex, fluidUV + float2(-ft.x, 0.0)).r;
                    float hR = tex2D(_FluidTex, fluidUV + float2( ft.x, 0.0)).r;
                    float hD = tex2D(_FluidTex, fluidUV + float2(0.0, -ft.y)).r;
                    float hU = tex2D(_FluidTex, fluidUV + float2(0.0,  ft.y)).r;

                    float2 grad = float2(hR - hL, (hU - hD) * yFlipSign);
                    float slopeMag = length(grad);

                    // Soft tanh-like saturation so refraction stays silky smooth (NEVER tears or double-images!)
                    float2 smoothGrad = grad / (1.0 + slopeMag * 1.15);
                    refractOffset = clamp(-smoothGrad * _FluidRefract, -0.014, 0.014);

                    // Smooth curved water-surface-like air specular reflection + ultra-delicate Schlieren optical contrast
                    // (pure colorless silver overcast sky reflection along smooth curved wave arcs!)
                    float3 waveNormal = normalize(float3(-smoothGrad.x * 3.4, -smoothGrad.y * 3.4 * yFlipSign, 1.0));
                    float3 skyHalfDir = normalize(float3(-0.32, 0.68, 0.66));
                    float specCore = pow(saturate(dot(waveNormal, skyHalfDir)), 14.0);
                    float wavePresence = smoothstep(0.018, 0.24, slopeMag);
                    airSpecular = specCore * wavePresence * _FluidGlint;
                    schlierenShade = clamp(dot(float2(smoothGrad.x, smoothGrad.y * yFlipSign), float2(-0.48, 0.78)), -0.35, 0.35) * 0.22;
                }

                float2 sampleUV = saturate(baseUV + refractOffset);
                float2 suv = UnityStereoScreenSpaceUVAdjust(sampleUV, _MainTex_ST);
                float4 src = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_MainTex, suv);

                // Apply silky colorless air-wave optical shading & specular arc sheen in Linear HDR space
                float3 hdrCol = max(0.0, src.rgb) * (1.0 + schlierenShade) + float3(0.84, 0.90, 0.94) * airSpecular;

                // 1. Pre-tonemap exposure in Linear HDR space
                float3 col = hdrCol * _Exposure;

                // 2. ACES Filmic Tonemapping (smoothly rolls off bright highlights, deepens cinematic shadow roll-off)
                col = ACESFilm(col);

                // 3. Perceptual mid-grey S-curve contrast in gamma space for Pangzhen ink-slate shadow weight
                float3 gammaCol = pow(max(col, 1e-5), 1.0 / 2.2);
                gammaCol = saturate((gammaCol - 0.5) * _Contrast + 0.5);

                // 4. Cool-slate shadow / subtle silver-neutral highlight split toning
                float luma = dot(gammaCol, float3(0.2126, 0.7152, 0.0722));
                float3 splitTint = lerp(_ShadowTint.rgb, _HighlightTint.rgb, smoothstep(0.12, 0.78, luma));
                gammaCol *= splitTint;

                // 5. Restrained Pangzhen foliage & wet-stone saturation
                float luma2 = dot(gammaCol, float3(0.2126, 0.7152, 0.0722));
                gammaCol = saturate(lerp(float3(luma2, luma2, luma2), gammaCol, _Saturation));

                // 6. Gentle optical lens vignette (VR-safe)
                float2 centered = i.uv * 2.0 - 1.0;
                float r2 = dot(centered, centered);
                gammaCol *= saturate(1.0 - r2 * _Vignette);

                // Convert back to Linear target buffer
                float3 outLinear = pow(max(gammaCol, 0.0), 2.2);
                return fixed4(outLinear, src.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
