Shader "FYP2/Qingcheng Mossy Terrain Blend"
{
    Properties
    {
        _StoneTex ("Layer R: Mossy Stone Flagging (RGB)", 2D) = "white" {}
        [Normal] _StoneBump ("Layer R: Stone Normal", 2D) = "bump" {}
        _StoneTint ("Layer R: Stone Tint", Color) = (0.30, 0.34, 0.34, 1)
        _StoneScale ("Layer R: World Tile Scale", Float) = 0.24

        _LoamTex ("Layer G: Forest Floor Loam & Needles (RGB)", 2D) = "white" {}
        [Normal] _LoamBump ("Layer G: Loam Normal", 2D) = "bump" {}
        _LoamTint ("Layer G: Loam Tint", Color) = (0.20, 0.24, 0.19, 1)
        _LoamScale ("Layer G: World Tile Scale", Float) = 0.20

        _MossTex ("Layer B: Deep Ink-Emerald Moss & Grass (RGB)", 2D) = "white" {}
        [Normal] _MossBump ("Layer B: Moss Normal", 2D) = "bump" {}
        _MossTint ("Layer B: Moss Tint", Color) = (0.14, 0.24, 0.17, 1)
        _MossScale ("Layer B: World Tile Scale", Float) = 0.16

        _RockTex ("Layer A: Wet Dark Gorge Slate (RGB)", 2D) = "white" {}
        [Normal] _RockBump ("Layer A: Slate Normal", 2D) = "bump" {}
        _RockTint ("Layer A: Slate Tint", Color) = (0.16, 0.21, 0.22, 1)
        _RockScale ("Layer A: World Tile Scale", Float) = 0.18

        _BumpStrength ("Normal Strength", Range(0.2, 2.0)) = 1.15
        _GlossStone ("Stone Base Damp Gloss", Range(0, 1)) = 0.38
        _PuddleGloss ("Rain-Wet Puddle Sheen", Range(0, 1)) = 0.78
        _GlossMoss ("Foliage/Moss Damp Gloss", Range(0, 1)) = 0.18
        _GlossWet ("Wet Gorge Gloss", Range(0, 1)) = 0.62
        _MacroDarken ("Macro Variation Strength", Range(0, 0.6)) = 0.32
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _StoneTex, _StoneBump;
        sampler2D _LoamTex,  _LoamBump;
        sampler2D _MossTex,  _MossBump;
        sampler2D _RockTex,  _RockBump;

        fixed4 _StoneTint, _LoamTint, _MossTint, _RockTint;
        half _StoneScale, _LoamScale, _MossScale, _RockScale;
        half _BumpStrength, _GlossStone, _PuddleGloss, _GlossMoss, _GlossWet, _MacroDarken;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            float4 color : COLOR;
        };

        // Lightweight hash + smooth value noise to completely break up any planar tiling repetition
        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float vnoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = hash21(i);
            float b = hash21(i + float2(1.0, 0.0));
            float c = hash21(i + float2(0.0, 1.0));
            float d = hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 wp = IN.worldPos.xz;

            // Multi-octave world noise for organic moss patches and anti-tiling color modulation
            float nMacro = vnoise(wp * 0.085) * 0.65 + vnoise(wp * 0.23 + 17.3) * 0.35;
            float nDetail = vnoise(wp * 0.72 + 5.1);

            // Sample all 4 PBR layers in world space so seams between terrace & outer hills match 100% seamlessly!
            float2 uvR = wp * _StoneScale;
            float2 uvG = wp * _LoamScale;
            float2 uvB = wp * _MossScale;
            float2 uvA = wp * _RockScale;

            fixed3 colR = tex2D(_StoneTex, uvR).rgb * _StoneTint.rgb;
            fixed3 colG = tex2D(_LoamTex,  uvG).rgb * _LoamTint.rgb;
            fixed3 colB = tex2D(_MossTex,  uvB).rgb * _MossTint.rgb;
            fixed3 colA = tex2D(_RockTex,  uvA).rgb * _RockTint.rgb;

            // Second rotated octave on outer grass/loam to kill any visible grid pattern on slopes
            float2 rotWp = float2(wp.x * 0.80 - wp.y * 0.60, wp.x * 0.60 + wp.y * 0.80);
            fixed3 colB2 = tex2D(_MossTex, rotWp * (_MossScale * 0.53)).rgb * _MossTint.rgb;
            fixed3 colG2 = tex2D(_LoamTex, rotWp * (_LoamScale * 0.57)).rgb * _LoamTint.rgb;
            colB = lerp(colB, colB2, 0.42);
            colG = lerp(colG, colG2, 0.38);

            // Height/noise-modulated splat weights from vertex color (organic jagged stone-to-moss transitions!)
            float4 w = IN.color;
            // Subtle organic edge perturbation so stone-to-moss boundary creeps naturally into cracks
            float edgeWarp = (nDetail - 0.5) * 0.34 + (nMacro - 0.5) * 0.18;
            w.r = saturate(w.r + (w.r > 0.02 && w.r < 0.98 ? edgeWarp : 0.0));
            w.b = saturate(w.b + (nMacro - 0.48) * 0.25 * (1.0 - w.r * 0.7));
            float wSum = max(0.0001, w.r + w.g + w.b + w.a);
            w /= wSum;

            fixed3 albedo = colR * w.r + colG * w.g + colB * w.b + colA * w.a;

            // Macro forest-floor variation: rich damp mossy patches & deeper shaded earth pockets
            float macroMod = lerp(1.0 - _MacroDarken, 1.0 + _MacroDarken * 0.45, nMacro);
            albedo *= macroMod;
            // Cool moss-green tint lift inside damp patches
            albedo *= lerp(fixed3(0.92, 1.03, 0.96), fixed3(1.02, 0.98, 0.94), nDetail);

            // Blend tangent-space normals cleanly across the 4 layers
            fixed3 nR = UnpackScaleNormal(tex2D(_StoneBump, uvR), _BumpStrength);
            fixed3 nG = UnpackScaleNormal(tex2D(_LoamBump,  uvG), _BumpStrength);
            fixed3 nB = UnpackScaleNormal(tex2D(_MossBump,  uvB), _BumpStrength);
            fixed3 nA = UnpackScaleNormal(tex2D(_RockBump,  uvA), _BumpStrength * 1.15);
            fixed3 blendedNormal = normalize(nR * w.r + nG * w.g + nB * w.b + nA * w.a);

            // Phantom Blade Zero (Pangzhen) rain-wet stone dampness & shallow sheen pockets!
            float wetField = vnoise(wp * 0.32 + 11.7) * 0.65 + vnoise(wp * 0.88 - 3.4) * 0.35;
            float puddleMask = smoothstep(0.56, 0.78, wetField) * saturate(w.r + w.a * 0.85);
            // Wet stone becomes slightly darker/richer and catches crisp overcast sky reflections
            albedo *= lerp(1.0, 0.74, puddleMask);
            blendedNormal = normalize(lerp(blendedNormal, fixed3(0, 0, 1), puddleMask * 0.62));

            half baseSmooth = _GlossStone * w.r + _GlossMoss * (w.g + w.b) + _GlossWet * w.a;
            o.Albedo = albedo;
            o.Normal = blendedNormal;
            o.Metallic = puddleMask * 0.08;
            o.Smoothness = lerp(baseSmooth, _PuddleGloss, puddleMask);
            o.Occlusion = lerp(0.72, 1.0, nDetail * 0.65 + 0.35);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
