Shader "FYP2/TaiChi Air Ripple"
{
    Properties
    {
        _BumpMap ("Fluid Flow Normal Map", 2D) = "bump" {}
        _Distortion ("Air Refraction Strength", Range(0, 0.12)) = 0.048
        _RimStrength ("Clear Air Crest Glint", Range(0, 0.35)) = 0.14
        _WaveSpeed ("Fluid Ripple Speed", Range(0, 5)) = 1.75
        _WakeFreq ("Trailing Wake Frequency", Range(4, 30)) = 16.0
        _BowFreq ("Leading Bow Compression Freq", Range(12, 65)) = 42.0
        _ChevronAngle ("Kelvin V-Wake Spread", Range(2, 18)) = 10.5
        _Tint ("Clear Air Specular Tint", Color) = (0.94, 0.98, 1.0, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+80" "RenderType"="Transparent" "IgnoreProjector"="True" }
        // Named GrabPass captures the screen ONCE per frame across all hand air-wakes (90fps VR friendly!)
        GrabPass { "_TaiChiAirGrabTex" }

        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            UNITY_DECLARE_SCREENSPACE_TEXTURE(_TaiChiAirGrabTex);
            sampler2D _BumpMap;
            float4 _BumpMap_ST;
            float _Distortion;
            float _RimStrength;
            float _WaveSpeed;
            float _WakeFreq;
            float _BowFreq;
            float _ChevronAngle;
            fixed4 _Tint;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                // tangent.xyz = world flow direction along ribbon; normal.xyz = world cross-width axis
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grabPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 screenFlowDir : TEXCOORD2;
                float2 screenSideDir : TEXCOORD3;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.uv = v.uv;
                o.color = v.color;

                // Project 3D ribbon flow & cross-width axes into screen space so optical refraction
                // bends light along the true hydrodynamic wave normal!
                float3 viewFlow = normalize(mul((float3x3)UNITY_MATRIX_V, v.tangent.xyz) + float3(0, 0, 1e-5));
                float3 viewSide = normalize(mul((float3x3)UNITY_MATRIX_V, v.normal.xyz) + float3(0, 0, 1e-5));
                float2 sf = viewFlow.xy;
                float2 ss = viewSide.xy;
                float sfLen = length(sf);
                float ssLen = length(ss);
                o.screenFlowDir = sfLen > 0.001 ? (sf / sfLen) : float2(1.0, 0.0);
                o.screenSideDir = ssLen > 0.001 ? (ss / ssLen) : float2(0.0, 1.0);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // u in [-0.25 .. 1.0]: <0 is leading bow compression ahead of palm; 0 is palm; >0 is trailing Kelvin wake
                float u = i.uv.x;
                // v in [-1 .. +1]: lateral distance across the expanding fluid wake
                float v = (i.uv.y - 0.5) * 2.0;
                float av = abs(v);

                // Curved hydrodynamic bow nose (bends backward with v^2 so leading edge is a silky liquid arc, never a flat bar!)
                float uCurved = u - v * v * 0.16;

                // Seamless 4-way feather envelope (100% invisible edges, ZERO quad outlines!)
                float frontFade = smoothstep(-0.24, -0.02, uCurved);
                float tailFade  = smoothstep(1.0, 0.14, u);
                float sideFade  = pow(saturate(1.0 - v * v), 1.55);
                float energy    = i.color.a;
                float envelope  = frontFade * tailFade * sideFade * energy;
                if (envelope <= 0.002) discard;

                float t = _Time.y * _WaveSpeed;

                // 1. LEADING BOW COMPRESSION ZONE (stacked, bunched air-pressure waves piling up ahead of the moving palm!)
                float bowZone = smoothstep(0.14, -0.04, uCurved);
                float bowDist = max(0.0, -uCurved + av * av * 0.14);
                // Compressed high-frequency stacked pressure ridges in front of the palm
                float bowPhase = bowDist * _BowFreq - t * 4.8;
                float bowSlopeU = cos(bowPhase) * (1.0 - bowDist * 2.4);
                float bowCrest  = pow(saturate(0.5 + 0.5 * sin(bowPhase)), 3.2) * bowZone;

                // 2. TRAILING KELVIN V-WAKE ZONE (fluid ripples radiating diagonally backward & outward behind the palm!)
                float wakeZone = smoothstep(-0.06, 0.10, u);
                // Classic hydrodynamic V-chevron phase: sweeps smoothly from centerline outward as u increases
                float chevron1 = (u * _WakeFreq - av * _ChevronAngle) - t * 3.6;
                float chevron2 = (u * (_WakeFreq * 1.85) - av * (_ChevronAngle * 1.45) + 1.35) - t * 5.1;
                float wakeSlopeU = (cos(chevron1) * 0.68 + cos(chevron2) * 0.32) * wakeZone;
                float wakeSlopeV = (cos(chevron1) * 0.62 - cos(chevron2) * 0.28) * sign(v) * smoothstep(0.0, 0.20, av) * wakeZone;
                float wakeCrest  = pow(saturate(0.5 + 0.5 * sin(chevron1)), 3.8) * wakeZone;

                // 3. CONTINUOUS FLOWING AIR STREAMLINES ("空气流动波纹条纹" — silky elongated density filaments!)
                float2 flowUV1 = float2(u * 2.1 - t * 0.52, v * 0.85);
                float2 flowUV2 = float2(u * 3.6 - t * 0.82, v * 1.55 + 0.37);
                float3 n1 = UnpackNormal(tex2D(_BumpMap, flowUV1));
                float3 n2 = UnpackNormal(tex2D(_BumpMap, flowUV2));
                float striation = sin(v * 14.0 + n1.x * 2.4 - u * 4.5) * 0.5 + 0.5;
                float striationSlope = cos(v * 14.0 + n1.x * 2.4 - u * 4.5);

                // Combine analytic fluid slopes (bow compression + Kelvin wake + continuous flow normals)
                float slopeAlong = bowSlopeU * 1.15 + wakeSlopeU * 0.88 + (n1.x * 0.42 + n2.x * 0.25);
                float slopeCross = wakeSlopeV * 0.92 + striationSlope * 0.22 * wakeZone + (n1.y * 0.45 + n2.y * 0.25);

                // Project wave slope into true screen-space optical refraction vector
                float2 refractVec = (i.screenFlowDir * slopeAlong + i.screenSideDir * slopeCross) * _Distortion * envelope;

                // Subtle Schlieren optical air dispersion (R/G/B slightly separated by compressed air IOR, stays crystal-clear colorless!)
                float4 uvG = i.grabPos;
                uvG.xy += refractVec * uvG.w;
                float4 uvR = i.grabPos;
                uvR.xy += refractVec * 1.09 * uvR.w;
                float4 uvB = i.grabPos;
                uvB.xy += refractVec * 0.91 * uvB.w;

                float2 screenUVR = UNITY_PROJ_COORD(uvR).xy / max(0.0001, UNITY_PROJ_COORD(uvR).w);
                float2 screenUVG = UNITY_PROJ_COORD(uvG).xy / max(0.0001, UNITY_PROJ_COORD(uvG).w);
                float2 screenUVB = UNITY_PROJ_COORD(uvB).xy / max(0.0001, UNITY_PROJ_COORD(uvB).w);

                fixed3 bg;
                bg.r = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_TaiChiAirGrabTex, screenUVR).r;
                bg.g = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_TaiChiAirGrabTex, screenUVG).g;
                bg.b = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_TaiChiAirGrabTex, screenUVB).b;

                // True Schlieren optical air contrast: delicate bright sky-glint on leading wave crests
                // paired with subtle dark refraction trough on the back slope -> crystal-clear colorless fluid wave readability!
                float ridgeGlint = saturate(bowCrest * 1.45 + wakeCrest * 1.05 + pow(striation, 3.6) * 0.32 * wakeZone);
                float schlierenContrast = clamp(slopeAlong * 0.45 + slopeCross * 0.25, -1.0, 1.0);
                fixed3 finalCol = bg * (1.0 + schlierenContrast * 0.16 * envelope) + _Tint.rgb * (ridgeGlint * _RimStrength * envelope);

                // Smooth optical blend into untouched background air
                float finalAlpha = saturate(envelope * 1.45);
                return fixed4(finalCol, finalAlpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
