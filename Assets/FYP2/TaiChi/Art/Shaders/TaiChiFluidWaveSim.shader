Shader "FYP2/TaiChi Fluid Wave Sim"
{
    Properties
    {
        _MainTex ("Fluid State (R=h, G=hPrev, B=vx, A=vy)", 2D) = "black" {}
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

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            // Camera rotation compensation in UV space so air ripples stay anchored in world view
            float2 _CamShift;
            float _WaveSpeedSq;    // CFL-safe <= 0.19
            float _HeightDamping;  // e.g. 0.968
            float _VelDamping;     // e.g. 0.91
            float _AdvectScale;    // Fluid inertia carry scale
            float _Aspect;         // Width / Height for circular isotropic brush distances

            // Up to 4 directional dipole hand fluid brushes:
            // _HandPos[i] = (u, v, radius, strength)
            // _HandVel[i] = (dirU, dirV, speed01, active)
            float4 _HandPos0, _HandPos1, _HandPos2, _HandPos3;
            float4 _HandVel0, _HandVel1, _HandVel2, _HandVel3;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            void ApplyDirectionalFluidBrush(float2 uv, float4 posData, float4 velData, inout float hInject, inout float2 vInject)
            {
                float active = velData.w;
                float speed01 = velData.z;
                if (active < 0.5 || speed01 < 0.001) return;

                float2 center = posData.xy;
                float radius = max(0.012, posData.z);
                float strength = posData.w * speed01;

                // Aspect-corrected isotropic displacement from hand center
                float2 delta = uv - center;
                delta.x *= _Aspect;

                float2 dir = velData.xy;
                dir.x *= _Aspect;
                float dLen = length(dir);
                if (dLen < 0.0001) return;
                dir /= dLen;
                float2 perp = float2(-dir.y, dir.x);

                // Local hydrodynamic coordinates aligned strictly with hand movement direction:
                // s > 0: leading bow compression zone ahead of moving palm
                // s < 0: trailing wake suction zone behind moving palm
                // w:     lateral spread perpendicular to movement
                float s = dot(delta, dir);
                float w = dot(delta, perp);

                // 1. Curved Leading Bow-Wave Crest (stacks smoothly AHEAD of the moving palm!)
                // Bend the bow slightly backward with w^2 to form a true hydrodynamic curved liquid arc!
                float sBow = s - radius * 0.42 + (w * w) / max(0.0005, radius * 2.4);
                float rBow2 = (sBow * sBow) / (radius * radius * 0.24) + (w * w) / (radius * radius * 1.15);
                float bowCrest = exp(-rBow2);

                // 2. Elongated Trailing Wake Trough (gentle negative pull directly behind palm -> creates expanding Kelvin arcs!)
                float sWake = s + radius * 0.52;
                float rWake2 = (sWake * sWake) / (radius * radius * 0.65) + (w * w) / (radius * radius * 0.85);
                float wakeTrough = exp(-rWake2);

                // Pure directional dipole: pushes compressed air ahead & draws gentle trough behind (ZERO static halo!)
                hInject += (bowCrest * 1.05 - wakeTrough * 0.72) * strength;

                // 3. Directional Fluid Momentum Jet (carries ripples smoothly forward along hand inertia!)
                float rJet2 = (s * s) / (radius * radius * 0.90) + (w * w) / (radius * radius * 1.05);
                float jetMask = exp(-rJet2);
                float2 unscaledDir = velData.xy;
                vInject += unscaledDir * (jetMask * strength * 0.48);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 texel = _MainTex_TexelSize.xy;

                // Sample current fluid velocity at previous camera-compensated UV for Semi-Lagrangian inertia advection
                float2 baseUV = uv - _CamShift;
                float4 curRaw = tex2D(_MainTex, baseUV);
                float2 vel = curRaw.ba;

                // Semi-Lagrangian backtrace along fluid velocity -> ripples flow smoothly with genuine liquid inertia!
                float2 advUV = baseUV - vel * _AdvectScale;
                float4 center = tex2D(_MainTex, advUV);
                float hC = center.r;
                float hPrev = center.g;

                // Isotropic 8-neighbor Laplacian (eliminates diamond grid artifacts -> 100% smooth circular/curved arcs!)
                float hL  = tex2D(_MainTex, advUV + float2(-texel.x,  0.0)).r;
                float hR  = tex2D(_MainTex, advUV + float2( texel.x,  0.0)).r;
                float hD  = tex2D(_MainTex, advUV + float2( 0.0, -texel.y)).r;
                float hU  = tex2D(_MainTex, advUV + float2( 0.0,  texel.y)).r;
                float hLD = tex2D(_MainTex, advUV + float2(-texel.x, -texel.y)).r;
                float hRD = tex2D(_MainTex, advUV + float2( texel.x, -texel.y)).r;
                float hLU = tex2D(_MainTex, advUV + float2(-texel.x,  texel.y)).r;
                float hRU = tex2D(_MainTex, advUV + float2( texel.x,  texel.y)).r;

                // Weighted isotropic stencil: 4 orthogonal (0.20 each) + 4 diagonal (0.05 each) = 1.00
                float avgNeighbors = (hL + hR + hD + hU) * 0.20 + (hLD + hRD + hLU + hRU) * 0.05;
                float laplacian = (avgNeighbors - hC) * 4.0;

                // CFL-stable damped 2D shallow-water / acoustic air-pressure wave equation
                float hNext = (2.0 * hC - hPrev + _WaveSpeedSq * laplacian) * _HeightDamping;

                // Smooth velocity diffusion & viscous decay
                float2 vL = tex2D(_MainTex, advUV + float2(-texel.x, 0.0)).ba;
                float2 vR = tex2D(_MainTex, advUV + float2( texel.x, 0.0)).ba;
                float2 vD = tex2D(_MainTex, advUV + float2( 0.0, -texel.y)).ba;
                float2 vU = tex2D(_MainTex, advUV + float2( 0.0,  texel.y)).ba;
                float2 vNext = lerp(center.ba, (vL + vR + vD + vU) * 0.25, 0.22) * _VelDamping;

                // Inject directional dipole wave + momentum from moving hands
                float hInject = 0.0;
                float2 vInject = float2(0.0, 0.0);
                ApplyDirectionalFluidBrush(uv, _HandPos0, _HandVel0, hInject, vInject);
                ApplyDirectionalFluidBrush(uv, _HandPos1, _HandVel1, hInject, vInject);
                ApplyDirectionalFluidBrush(uv, _HandPos2, _HandVel2, hInject, vInject);
                ApplyDirectionalFluidBrush(uv, _HandPos3, _HandVel3, hInject, vInject);

                hNext = clamp(hNext + hInject, -1.6, 1.6);
                vNext = clamp(vNext + vInject, -0.45, 0.45);

                // Soft absorbing boundary sponge near screen edges so waves dissolve peacefully instead of reflecting harshly
                float edgeX = smoothstep(0.0, 0.06, uv.x) * smoothstep(1.0, 0.94, uv.x);
                float edgeY = smoothstep(0.0, 0.06, uv.y) * smoothstep(1.0, 0.94, uv.y);
                float sponge = edgeX * edgeY;
                hNext *= sponge;
                vNext *= sponge;

                // Pack next state: R = new height, G = current height (becomes prev next step), B/A = advected fluid velocity
                return float4(hNext, hC * sponge, vNext.x, vNext.y);
            }
            ENDCG
        }
    }
    Fallback Off
}
